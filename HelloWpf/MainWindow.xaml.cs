using System.IO;
using System.Net.Sockets;
using System.Windows;

namespace HelloWpf;

public partial class MainWindow : Window
{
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

            // サーバーからの最初の1行（Welcome）を読む
            var welcome = await _reader.ReadLineAsync();
            AppendLog($"受信: {welcome}");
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
            var message = MessageInput.Text;
            await _writer.WriteLineAsync(message);
            AppendLog($"送信: {message}");

            var reply = await _reader.ReadLineAsync();
            AppendLog($"受信: {reply}");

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
}
