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

    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;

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
            _writer = new StreamWriter(stream) { AutoFlush = true };

            AppendLog("接続しました");

            var welcomeLine = await _reader.ReadLineAsync();
            var welcome = JsonSerializer.Deserialize<TcpMessage>(welcomeLine!, JsonOptions);
            AppendLog($"受信 raw: {welcomeLine}");
            AppendLog($"受信 type={welcome?.Type}, text={welcome?.Text}");
        }
        catch (Exception ex)
        {
            AppendLog($"接続失敗: {ex.Message}");
            ConnectButton.IsEnabled = true;
            CloseConnection();
        }
    }

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        if (_writer is null || _reader is null)
        {
            AppendLog("先に Connect してください");
            return;
        }

        try
        {
            var message = new TcpMessage("chat", MessageInput.Text);
            var json = JsonSerializer.Serialize(message, JsonOptions);
            await _writer.WriteLineAsync(json);
            AppendLog($"送信: {json}");

            var replyLine = await _reader.ReadLineAsync();
            var reply = JsonSerializer.Deserialize<TcpMessage>(replyLine!, JsonOptions);
            AppendLog($"受信 raw: {replyLine}");
            AppendLog($"受信 type={reply?.Type}, text={reply?.Text}");

            CloseConnection();
            ConnectButton.IsEnabled = true;
            AppendLog("切断しました（もう一度 Connect できます）");
        }
        catch (Exception ex)
        {
            AppendLog($"通信エラー: {ex.Message}");
            CloseConnection();
            ConnectButton.IsEnabled = true;
        }
    }

    private void AppendLog(string text)
    {
        LogText.AppendText(text + Environment.NewLine);
    }

    private void CloseConnection()
    {
        try { _writer?.Dispose(); } catch { /* ignore */ }
        try { _reader?.Dispose(); } catch { /* ignore */ }
        try { _client?.Dispose(); } catch { /* ignore */ }
        _writer = null;
        _reader = null;
        _client = null;
    }

    // サーバーと同じ形の簡易電文
    private sealed record TcpMessage(string Type, string Text);
}
