using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Baseline.Tests.Harness;

public enum SmtpMode
{
    /// <summary>Takes every mail.</summary>
    Accept,

    /// <summary>Answers, but refuses the recipient.</summary>
    Refuse,

    /// <summary>Lets the API connect and then says nothing.</summary>
    Hang,

    /// <summary>Not running at all: the connection is refused.</summary>
    Down,
}

public sealed record Mail(string To, string Body);

/// <summary>
/// A mail server that never passes anything on. verify.sh points the API at it
/// (Email:Host=127.0.0.1, port 2525), so the real SmtpClient code runs and no mail
/// can leave the machine. It knows just enough SMTP for that.
/// </summary>
public sealed class FakeSmtp : IAsyncDisposable
{
    public const int Port = 2525;

    private readonly TcpListener? _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly SmtpMode _mode;
    private readonly List<Mail> _mails = [];

    public FakeSmtp(SmtpMode mode = SmtpMode.Accept)
    {
        _mode = mode;
        if (mode == SmtpMode.Down) return;
        _listener = new TcpListener(IPAddress.Loopback, Port);
        _listener.Start();
        _ = Listen();
    }

    public Mail[] Mails
    {
        get { lock (_mails) return [.. _mails]; }
    }

    public ValueTask DisposeAsync()
    {
        _stop.Cancel();
        _listener?.Stop();
        return ValueTask.CompletedTask;
    }

    private async Task Listen()
    {
        try
        {
            while (true)
                _ = Talk(await _listener!.AcceptTcpClientAsync(_stop.Token));
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // the test is over
        }
    }

    private async Task Talk(TcpClient client)
    {
        using var _ = client;
        try
        {
            if (_mode == SmtpMode.Hang)
            {
                await Task.Delay(Timeout.Infinite, _stop.Token);
                return;
            }
            using var reader = new StreamReader(client.GetStream(), Encoding.Latin1);
            await using var writer = new StreamWriter(client.GetStream(), Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
            await writer.WriteLineAsync("220 fake");
            var to = "";
            while (await reader.ReadLineAsync(_stop.Token) is { } line)
            {
                var verb = line.Split(' ', ':')[0].ToUpperInvariant();
                if (verb == "RCPT")
                {
                    to = line.Split('<', '>')[1];
                    await writer.WriteLineAsync(_mode == SmtpMode.Refuse ? "550 no such mailbox" : "250 ok");
                }
                else if (verb == "DATA")
                {
                    await writer.WriteLineAsync("354 go on");
                    var lines = new List<string>();
                    while (await reader.ReadLineAsync(_stop.Token) is { } text && text != ".")
                        lines.Add(text.StartsWith('.') ? text[1..] : text);
                    lock (_mails) _mails.Add(new Mail(to, Decode(lines)));
                    await writer.WriteLineAsync("250 taken");
                }
                else if (verb == "QUIT")
                {
                    await writer.WriteLineAsync("221 bye");
                    return;
                }
                else
                {
                    await writer.WriteLineAsync("250 ok"); // EHLO, MAIL, RSET: no AUTH and no TLS on offer
                }
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // the API hung up, or the test is over
        }
    }

    private static string Decode(List<string> lines)
    {
        var blank = lines.IndexOf("");
        var encoding = lines.Take(blank).FirstOrDefault(l => l.StartsWith("Content-Transfer-Encoding:", StringComparison.OrdinalIgnoreCase)) ?? "";
        var body = lines.Skip(blank + 1).ToList();
        if (encoding.Contains("base64", StringComparison.OrdinalIgnoreCase))
            return Encoding.UTF8.GetString(Convert.FromBase64String(string.Concat(body)));
        if (!encoding.Contains("quoted-printable", StringComparison.OrdinalIgnoreCase))
            return Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(string.Join("\n", body)));

        var joined = string.Join("\n", body).Replace("=\n", "");
        var bytes = new List<byte>();
        for (var i = 0; i < joined.Length; i++)
        {
            if (joined[i] == '=' && i + 2 < joined.Length)
            {
                bytes.Add(Convert.ToByte(joined.Substring(i + 1, 2), 16));
                i += 2;
            }
            else
            {
                bytes.Add((byte)joined[i]);
            }
        }
        return Encoding.UTF8.GetString([.. bytes]);
    }
}
