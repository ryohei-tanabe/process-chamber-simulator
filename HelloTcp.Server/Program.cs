using System.Net;
using System.Net.Sockets;
using System.Text.Json;

const int Port = 5000;
var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

var listener = new TcpListener(IPAddress.Loopback, Port);
listener.Start();
Console.WriteLine($"HelloTcp.Server listening on 127.0.0.1:{Port}");
Console.WriteLine("Ctrl+C で終了");

while (true)
{
    using var client = await listener.AcceptTcpClientAsync();
    Console.WriteLine("client connected");

    using var stream = client.GetStream();
    using var writer = new StreamWriter(stream) { AutoFlush = true };

    // 疑似センサ値（以前 WPF 内にあった計算をサーバー側へ移した）
    double value = 0;

    try
    {
        // 接続中は 200ms ごとに status を送り続ける
        // クライアントが切断すると Write が失敗してループを抜ける
        while (true)
        {
            value += (100 - value) * 0.1 + (Random.Shared.NextDouble() - 0.5);

            var status = new TcpMessage("status", Value: Math.Round(value, 1));
            var json = JsonSerializer.Serialize(status, jsonOptions);
            await writer.WriteLineAsync(json);

            await Task.Delay(200);
        }
    }
    catch (Exception ex)
    {
        // 切断や書き込み失敗でここに来る
        Console.WriteLine($"client disconnected: {ex.GetType().Name}");
    }
}

// text は使わないこともあるので省略可能にしている
internal record TcpMessage(string Type, string? Text = null, double? Value = null);
