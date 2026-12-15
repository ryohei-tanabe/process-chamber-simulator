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
    using var reader = new StreamReader(stream);
    using var writer = new StreamWriter(stream) { AutoFlush = true };

    // クライアントへ Welcome を送る（コンソールには出さない）
    var welcome = new TcpMessage("welcome", "Welcome from server");
    await writer.WriteLineAsync(JsonSerializer.Serialize(welcome, jsonOptions));

    // クライアントから 1行 JSON を受け取り、エコーして返す
    var line = await reader.ReadLineAsync();
    Console.WriteLine($"recv: {line}");

    var incoming = JsonSerializer.Deserialize<TcpMessage>(line!, jsonOptions);
    var echo = new TcpMessage("echo", incoming?.Text ?? "");
    await writer.WriteLineAsync(JsonSerializer.Serialize(echo, jsonOptions));

    Console.WriteLine("client done");
}

// type と text だけ持つ簡易電文（HTTP の JSON ボディに近い）
internal record TcpMessage(string Type, string Text);
