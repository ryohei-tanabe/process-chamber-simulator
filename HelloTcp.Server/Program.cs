using System.Net;
using System.Net.Sockets;

const int Port = 5000;

var listener = new TcpListener(IPAddress.Loopback, Port);
listener.Start();
Console.WriteLine($"HelloTcp.Server listening on 127.0.0.1:{Port}");
Console.WriteLine("Ctrl+C で終了");

while (true)
{
    // クライアントが来るまで待つ
    using var client = await listener.AcceptTcpClientAsync();
    Console.WriteLine("client connected");

    await using var stream = client.GetStream();
    using var reader = new StreamReader(stream);
    await using var writer = new StreamWriter(stream) { AutoFlush = true };

    // まず歓迎メッセージを送る（中身はクライアント画面に届く）
    const string welcome = "Welcome from server";
    await writer.WriteLineAsync(welcome);
    Console.WriteLine($"send: {welcome}");

    // 1行読んで、そのままエコーして返す
    var line = await reader.ReadLineAsync();
    Console.WriteLine($"recv: {line}");
    var echo = $"Echo: {line}";
    await writer.WriteLineAsync(echo);
    Console.WriteLine($"send: {echo}");

    Console.WriteLine("client done");
}
