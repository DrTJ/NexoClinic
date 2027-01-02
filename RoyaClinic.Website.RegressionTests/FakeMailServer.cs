using System.Net;
using System.Net.Sockets;

namespace RoyaClinic.Website.RegressionTests;

/// <summary>A mail server on this computer that keeps what it receives.</summary>
public sealed class FakeMailServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    public FakeMailServer()
    {
        _listener.Start();
        _ = Task.Run(Accept);
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>The raw emails, with their headers.</summary>
    public List<string> Emails { get; } = new();

    public bool Refuse { get; set; }

    private async Task Accept()
    {
        try
        {
            while (true)
            {
                using var client = await _listener.AcceptTcpClientAsync();
                using var reader = new StreamReader(client.GetStream());
                await using var writer = new StreamWriter(client.GetStream()) { NewLine = "\r\n", AutoFlush = true };
                await writer.WriteLineAsync("220 test");
                while (await reader.ReadLineAsync() is { } line)
                {
                    if (line.StartsWith("RCPT") && Refuse)
                        await writer.WriteLineAsync("550 no such user");
                    else if (line == "DATA")
                    {
                        await writer.WriteLineAsync("354 go on");
                        var email = new List<string>();
                        while (await reader.ReadLineAsync() is { } text && text != ".")
                            email.Add(text);
                        lock (Emails) Emails.Add(string.Join("\n", email));
                        await writer.WriteLineAsync("250 kept");
                    }
                    else if (line.StartsWith("QUIT"))
                    {
                        await writer.WriteLineAsync("221 bye");
                        break;
                    }
                    else
                        await writer.WriteLineAsync("250 ok");
                }
            }
        }
        catch (Exception ex) when (ex is ObjectDisposedException or SocketException or IOException)
        {
        }
    }

    public void Dispose() => _listener.Stop();
}
