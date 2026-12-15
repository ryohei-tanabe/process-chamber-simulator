using System.IO;
using System.Net.Sockets;
using System.Text.Json;
using System.Windows;

namespace HelloWpf;

public partial class MainWindow : Window
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    // この値を超えたらフェールセーフで自動切断（ポートフォリオの異常停止の原型）
    private const double MaxValue = 95;

    private TcpClient? _client;
    private StreamReader? _reader;
    private CancellationTokenSource? _receiveCts;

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
            await _client.ConnectAsync("127.0.0.1", 5000);

            var stream = _client.GetStream();
            _reader = new StreamReader(stream);

            _receiveCts = new CancellationTokenSource();
            StatusText.Text = "接続中（値を受信しています）";
            DisconnectButton.IsEnabled = true;

            // 受信は別ループで回し、画面は随時更新する
            _ = ReceiveLoopAsync(_receiveCts.Token);
        }
        catch (Exception ex)
        {
            CloseConnection();
            ShowDisconnectedUi($"接続失敗: {ex.Message}");
        }
    }

    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        CloseConnection();
        ShowDisconnectedUi("切断しました");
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
                    break; // サーバー側が切った
                }

                var message = JsonSerializer.Deserialize<TcpMessage>(line, JsonOptions);
                if (message?.Type == "status" && message.Value is double value)
                {
                    // 受信ループは UI スレッドとは限らないので、画面更新は Dispatcher 経由
                    Dispatcher.Invoke(() => ValueText.Text = value.ToString("F1"));

                    // しきい値超え → 自動停止（finally で切断＆画面更新）
                    if (value > MaxValue)
                    {
                        statusMessage = $"異常停止: {MaxValue} を超えました ({value:F1})";
                        break;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Disconnect でキャンセルされたとき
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
            });
        }
    }

    private void ShowDisconnectedUi(string status)
    {
        StatusText.Text = status;
        ConnectButton.IsEnabled = true;
        DisconnectButton.IsEnabled = false;
    }

    private void CloseConnection()
    {
        try { _receiveCts?.Cancel(); } catch { /* ignore */ }
        try { _reader?.Dispose(); } catch { /* ignore */ }
        try { _client?.Dispose(); } catch { /* ignore */ }
        _receiveCts = null;
        _reader = null;
        _client = null;
    }

    private sealed record TcpMessage(string Type, string? Text = null, double? Value = null);
}
