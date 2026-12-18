using System.Net;
using System.Net.Sockets;
using Equipment.HardwareSim;
using Equipment.Shared;

const int Port = 5001;
var chamber = new Chamber();

var listener = new TcpListener(IPAddress.Loopback, Port);
listener.Start();
Console.WriteLine($"Equipment.HardwareSim listening on 127.0.0.1:{Port}");
Console.WriteLine("Keys: F = pressure spike, Ctrl+C = quit");

while (true)
{
    using var client = await listener.AcceptTcpClientAsync();
    Console.WriteLine("client connected");

    using var stream = client.GetStream();
    using var reader = new StreamReader(stream);
    using var writer = new StreamWriter(stream) { AutoFlush = true };
    using var cts = new CancellationTokenSource();

    // コマンド受信（start/stop/reset）を別タスクで回す
    var readTask = Task.Run(async () =>
    {
        try
        {
            while (!cts.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cts.Token);
                if (line is null)
                {
                    break;
                }

                var message = LineJson.Deserialize(line);
                Console.WriteLine($"recv: {message?.Type}");
                switch (message?.Type)
                {
                    case MessageTypes.Start:
                        chamber.Start();
                        break;
                    case MessageTypes.Stop:
                        chamber.Stop("stopped by controller");
                        break;
                    case MessageTypes.Reset:
                        chamber.Reset();
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // disconnect
        }
        catch (Exception ex)
        {
            Console.WriteLine($"read ended: {ex.GetType().Name}");
        }
        finally
        {
            cts.Cancel();
        }
    }, cts.Token);

    // コンソール故障注入
    var keyTask = Task.Run(() =>
    {
        while (!cts.IsCancellationRequested)
        {
            if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.F)
            {
                chamber.InjectPressureSpike();
            }

            Thread.Sleep(50);
        }
    }, cts.Token);

    try
    {
        while (!cts.IsCancellationRequested)
        {
            chamber.Tick();
            await writer.WriteLineAsync(LineJson.Serialize(chamber.ToStatus()));
            await Task.Delay(200, cts.Token);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"client disconnected: {ex.GetType().Name}");
    }
    finally
    {
        cts.Cancel();
        try { await readTask; } catch { /* ignore */ }
        try { await keyTask; } catch { /* ignore */ }
        Console.WriteLine("client done");
    }
}
