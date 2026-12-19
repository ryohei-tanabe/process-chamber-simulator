using System.IO;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Media;
using Equipment.Shared;

namespace Equipment.Controller.Wpf;

public partial class MainWindow : Window
{
    // レシピ想定より少し広い。Fキー注入(1500)で必ず超える
    private const double MinPressure = 0;
    private const double MaxPressure = 900;
    private const double MinTemperature = 0;
    private const double MaxTemperature = 200;

    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _receiveCts;
    private bool _autoStopSent;
    private string? _lastLoggedAlarm;
    private int? _lastLoggedStepIndex;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ConnectButton.IsEnabled = false;
            _client = new TcpClient();
            await _client.ConnectAsync("127.0.0.1", 5001);

            var stream = _client.GetStream();
            _reader = new StreamReader(stream);
            _writer = new StreamWriter(stream) { AutoFlush = true };

            _receiveCts = new CancellationTokenSource();
            _autoStopSent = false;
            _lastLoggedAlarm = null;
            _lastLoggedStepIndex = null;
            DisconnectButton.IsEnabled = true;
            SetStatus("接続中");
            AppendLog("Connected to 127.0.0.1:5001");
            _ = ReceiveLoopAsync(_receiveCts.Token);
        }
        catch (Exception ex)
        {
            CloseConnection();
            ShowDisconnectedUi($"接続失敗: {ex.Message}");
            AppendLog($"Connect failed: {ex.Message}");
        }
    }

    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        // 受信ループの finally が UI 更新とログを行う
        CloseConnection();
    }

    private void ClearLog_Click(object sender, RoutedEventArgs e)
    {
        EventLogList.Items.Clear();
    }

    private async void Start_Click(object sender, RoutedEventArgs e) => await SendAsync(MessageTypes.Start);

    private async void Stop_Click(object sender, RoutedEventArgs e) => await SendAsync(MessageTypes.Stop);

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        _autoStopSent = false;
        await SendAsync(MessageTypes.Reset);
    }

    private async Task SendAsync(string type)
    {
        if (_writer is null)
        {
            SetStatus("先に Connect してください", alert: true);
            return;
        }

        try
        {
            if (type is MessageTypes.Start or MessageTypes.Reset)
            {
                _autoStopSent = false;
            }

            await _writer.WriteLineAsync(LineJson.Serialize(new ProtocolMessage(type)));
            AppendLog($"Sent: {type}");
        }
        catch (Exception ex)
        {
            SetStatus($"送信失敗: {ex.Message}", alert: true);
            AppendLog($"Send failed: {ex.Message}");
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        string statusMessage = "切断しました";

        try
        {
            while (!ct.IsCancellationRequested && _reader is not null)
            {
                var line = await _reader.ReadLineAsync(ct);
                if (line is null)
                {
                    break;
                }

                var message = LineJson.Deserialize(line);
                if (message?.Type != MessageTypes.Status)
                {
                    continue;
                }

                Dispatcher.Invoke(() => ApplyStatus(message));
            }
        }
        catch (OperationCanceledException)
        {
            // disconnect
        }
        catch (Exception ex)
        {
            statusMessage = $"受信終了: {ex.GetType().Name}";
        }
        finally
        {
            Dispatcher.Invoke(() =>
            {
                CloseConnection();
                ShowDisconnectedUi(statusMessage);
                AppendLog(statusMessage);
            });
        }
    }

    private void ApplyStatus(ProtocolMessage message)
    {
        StateValue.Text = message.State ?? "-";
        PressureValue.Text = message.Pressure is double p ? $"{p:F1} Torr" : "-";
        TemperatureValue.Text = message.Temperature is double t ? $"{t:F1} °C" : "-";
        if (message.StepIndex is >= 0)
        {
            var name = string.IsNullOrWhiteSpace(message.StepName) ? "" : $" ({message.StepName})";
            StepValue.Text = $"{message.StepIndex}{name}";
            if (_lastLoggedStepIndex != message.StepIndex)
            {
                _lastLoggedStepIndex = message.StepIndex;
                AppendLog($"Recipe step {message.StepIndex}{name}");
            }
        }
        else
        {
            StepValue.Text = "-";
            _lastLoggedStepIndex = null;
        }

        if (!string.IsNullOrWhiteSpace(message.Alarm))
        {
            SetStatus(message.Alarm, alert: true);
            if (!string.Equals(_lastLoggedAlarm, message.Alarm, StringComparison.Ordinal))
            {
                _lastLoggedAlarm = message.Alarm;
                AppendLog($"Alarm: {message.Alarm}");
            }
        }
        else
        {
            _lastLoggedAlarm = null;
            // インターロック直後は Stop 反映前に Alarm が空のことがある
            if (!_autoStopSent)
            {
                SetStatus("接続中");
            }
        }

        if (message.State == EquipmentStates.Running &&
            message.Pressure is double pressure &&
            message.Temperature is double temperature)
        {
            CheckLimits(pressure, temperature);
        }

        if (message.State is EquipmentStates.Idle or EquipmentStates.Stopped)
        {
            _autoStopSent = false;
        }
    }

    private void CheckLimits(double pressure, double temperature)
    {
        if (_autoStopSent)
        {
            return;
        }

        string? reason = null;
        if (pressure < MinPressure || pressure > MaxPressure)
        {
            reason = $"Pressure out of range: {pressure:F1}";
        }
        else if (temperature < MinTemperature || temperature > MaxTemperature)
        {
            reason = $"Temperature out of range: {temperature:F1}";
        }

        if (reason is null)
        {
            return;
        }

        _autoStopSent = true;
        SetStatus(reason, alert: true);
        AppendLog($"Interlock: {reason} → auto Stop");
        _ = SendAsync(MessageTypes.Stop);
    }

    private void AppendLog(string text)
    {
        var line = $"{DateTime.Now:HH:mm:ss}  {text}";
        EventLogList.Items.Add(line);
        EventLogList.ScrollIntoView(line);
    }

    private void SetStatus(string text, bool alert = false)
    {
        StatusText.Text = text;
        if (alert)
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xED, 0xED));
            StatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xC8, 0xC8));
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x3A, 0x3A));
        }
        else
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xF0, 0xEA));
            StatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(0xC5, 0xD8, 0xCB));
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x2F, 0x6B, 0x4F));
        }
    }

    private void ShowDisconnectedUi(string status)
    {
        SetStatus(status, alert: true);
        StateValue.Text = "-";
        PressureValue.Text = "-";
        TemperatureValue.Text = "-";
        StepValue.Text = "-";
        ConnectButton.IsEnabled = true;
        DisconnectButton.IsEnabled = false;
    }

    private void CloseConnection()
    {
        try { _receiveCts?.Cancel(); } catch { /* ignore */ }
        try { _writer?.Dispose(); } catch { /* ignore */ }
        try { _reader?.Dispose(); } catch { /* ignore */ }
        try { _client?.Dispose(); } catch { /* ignore */ }
        _receiveCts = null;
        _writer = null;
        _reader = null;
        _client = null;
    }
}
