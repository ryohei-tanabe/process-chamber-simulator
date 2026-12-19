# One-shot demo recorder → docs/demo.gif
# Solid fullscreen backdrop so IDE/chat is not visible.
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

$ffmpegCmd = Get-Command ffmpeg -ErrorAction SilentlyContinue
$ffmpeg = $null
if ($ffmpegCmd) { $ffmpeg = $ffmpegCmd.Source }
if (-not $ffmpeg) {
    $ffmpeg = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter ffmpeg.exe -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $ffmpeg) { throw "ffmpeg not found" }

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class Win32Demo {
  public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc lpEnumFunc, IntPtr lParam);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
  [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
  public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
  public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
  public const uint SWP_NOMOVE = 0x0002;
  public const uint SWP_NOSIZE = 0x0001;
  public const uint SWP_SHOWWINDOW = 0x0040;
  public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
  public const uint MOUSEEVENTF_LEFTUP = 0x0004;
  public const int SW_RESTORE = 9;
  public const int SW_MINIMIZE = 6;

  public static IntPtr FindWindowContaining(string needle) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => {
      if (!IsWindowVisible(h)) return true;
      var sb = new StringBuilder(512);
      GetWindowText(h, sb, 512);
      if (sb.ToString().IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0) {
        found = h;
        return false;
      }
      return true;
    }, IntPtr.Zero);
    return found;
  }

  public static void MinimizeContaining(string needle) {
    EnumWindows((h, l) => {
      if (!IsWindowVisible(h)) return true;
      var sb = new StringBuilder(512);
      GetWindowText(h, sb, 512);
      if (sb.ToString().IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0) {
        ShowWindow(h, SW_MINIMIZE);
      }
      return true;
    }, IntPtr.Zero);
  }

  public static void Click(int x, int y) {
    SetCursorPos(x, y);
    mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
    mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
  }
}
"@

function Wait-Window([string]$needle, [int]$timeoutSec = 45) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $timeoutSec) {
        $h = [Win32Demo]::FindWindowContaining($needle)
        if ($h -ne [IntPtr]::Zero) { return $h }
        Start-Sleep -Milliseconds 400
    }
    throw "Timed out waiting for window containing: $needle"
}

function Invoke-ButtonByName([IntPtr]$hwnd, [string]$name) {
    $rootEl = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    $btn = $rootEl.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    if (-not $btn) { throw "Button not found: $name" }
    $pattern = $btn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $pattern.Invoke()
    Start-Sleep -Milliseconds 700
}

Write-Host "Building..."
dotnet build SemiconductorEquipmentSimulator.sln -v q
Get-Process Equipment.HardwareSim, Equipment.Controller.Wpf -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 1

[Win32Demo]::MinimizeContaining("Cursor")
[Win32Demo]::MinimizeContaining("Grok")
Start-Sleep -Milliseconds 500

New-Item -ItemType Directory -Force -Path docs | Out-Null
$raw = Join-Path $root "docs\demo-raw.mp4"
$mp4 = Join-Path $root "docs\demo.mp4"
$gif = Join-Path $root "docs\demo.gif"
Remove-Item $raw, $mp4, $gif -ErrorAction SilentlyContinue

$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$backdrop = New-Object System.Windows.Forms.Form
$backdrop.FormBorderStyle = [System.Windows.Forms.FormBorderStyle]::None
$backdrop.BackColor = [System.Drawing.Color]::FromArgb(32, 36, 40)
$backdrop.StartPosition = [System.Windows.Forms.FormStartPosition]::Manual
$backdrop.Bounds = $screen
$backdrop.TopMost = $true
$backdrop.Show()
[System.Windows.Forms.Application]::DoEvents()
Start-Sleep -Milliseconds 400

$simExe = Join-Path $root "Equipment.HardwareSim\bin\Debug\net8.0\Equipment.HardwareSim.exe"
$uiExe = Join-Path $root "Equipment.Controller.Wpf\bin\Debug\net8.0-windows\Equipment.Controller.Wpf.exe"

Write-Host "Starting apps..."
Start-Process -FilePath $simExe -WorkingDirectory (Split-Path $simExe) | Out-Null
Start-Sleep -Seconds 1
Start-Process -FilePath $uiExe -WorkingDirectory (Split-Path $uiExe) | Out-Null

$simHwnd = Wait-Window "Equipment.HardwareSim.exe"
$uiHwnd = Wait-Window "Chamber Controller"

[Win32Demo]::ShowWindow($simHwnd, [Win32Demo]::SW_RESTORE) | Out-Null
[Win32Demo]::ShowWindow($uiHwnd, [Win32Demo]::SW_RESTORE) | Out-Null
[Win32Demo]::MoveWindow($simHwnd, 20, 40, 700, 820, $true) | Out-Null
[Win32Demo]::MoveWindow($uiHwnd, 740, 20, 920, 1100, $true) | Out-Null
[Win32Demo]::SetWindowPos($simHwnd, [Win32Demo]::HWND_TOPMOST, 0, 0, 0, 0, [Win32Demo]::SWP_NOMOVE -bor [Win32Demo]::SWP_NOSIZE -bor [Win32Demo]::SWP_SHOWWINDOW) | Out-Null
[Win32Demo]::SetWindowPos($uiHwnd, [Win32Demo]::HWND_TOPMOST, 0, 0, 0, 0, [Win32Demo]::SWP_NOMOVE -bor [Win32Demo]::SWP_NOSIZE -bor [Win32Demo]::SWP_SHOWWINDOW) | Out-Null
Start-Sleep -Seconds 1

Write-Host "Recording..."
$ffArgs = @(
    "-y", "-f", "gdigrab", "-framerate", "10",
    "-offset_x", "0", "-offset_y", "0", "-video_size", "1680x1140",
    "-i", "desktop", "-t", "40", "-pix_fmt", "yuv420p", $raw
)
$ff = Start-Process -FilePath $ffmpeg -ArgumentList $ffArgs -PassThru -WindowStyle Hidden
Start-Sleep -Seconds 2

[Win32Demo]::SetForegroundWindow($uiHwnd) | Out-Null
Start-Sleep -Milliseconds 500
Write-Host "Connect"
Invoke-ButtonByName $uiHwnd "Connect"
Start-Sleep -Seconds 1
Write-Host "Start"
Invoke-ButtonByName $uiHwnd "Start"
Start-Sleep -Seconds 4

Write-Host "Fault F"
[Win32Demo]::SetForegroundWindow($simHwnd) | Out-Null
Start-Sleep -Milliseconds 300
[Win32Demo]::Click(120, 220)
Start-Sleep -Milliseconds 300
[System.Windows.Forms.SendKeys]::SendWait("f")
Start-Sleep -Seconds 6

Write-Host "Reset"
[Win32Demo]::SetForegroundWindow($uiHwnd) | Out-Null
Start-Sleep -Milliseconds 400
Invoke-ButtonByName $uiHwnd "Reset"
Start-Sleep -Seconds 3

Wait-Process -Id $ff.Id -Timeout 55 -ErrorAction SilentlyContinue

Write-Host "Encoding MP4 + GIF..."
& $ffmpeg -y -i $raw -vf "scale=1280:-2:flags=lanczos" -c:v libx264 -pix_fmt yuv420p -movflags +faststart $mp4
& $ffmpeg -y -i $raw -vf "fps=8,scale=960:-1:flags=lanczos" -loop 0 $gif

[Win32Demo]::SetWindowPos($simHwnd, [Win32Demo]::HWND_NOTOPMOST, 0, 0, 0, 0, [Win32Demo]::SWP_NOMOVE -bor [Win32Demo]::SWP_NOSIZE) | Out-Null
[Win32Demo]::SetWindowPos($uiHwnd, [Win32Demo]::HWND_NOTOPMOST, 0, 0, 0, 0, [Win32Demo]::SWP_NOMOVE -bor [Win32Demo]::SWP_NOSIZE) | Out-Null
Get-Process Equipment.HardwareSim, Equipment.Controller.Wpf -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
$backdrop.Close()
$backdrop.Dispose()
Remove-Item $raw -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force (Join-Path $root "docs\demo-frames") -ErrorAction SilentlyContinue

if (-not (Test-Path $gif)) { throw "demo.gif was not created" }
if (-not (Test-Path $mp4)) { throw "demo.mp4 was not created" }
Write-Host "Done: $gif ($([math]::Round((Get-Item $gif).Length/1KB)) KB)"
Write-Host "Done: $mp4 ($([math]::Round((Get-Item $mp4).Length/1KB)) KB)"
