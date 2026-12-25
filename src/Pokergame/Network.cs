using System.Net.Sockets;
using System.Text;

namespace Poker;

// The protocol is one line of text per message.
//   Server to client:  MSG <text>  |  TURN <toCall> <canRaise 0/1> <minRaiseTo> <maxRaiseTo>  |  END
//   Client to server:  FOLD  |  CHECK  |  CALL  |  RAISE <raiseTo>

public sealed class Connection : IDisposable
{
    private readonly TcpClient client;
    private readonly StreamReader reader;
    private readonly StreamWriter writer;

    public Connection(TcpClient client)
    {
        this.client = client;
        var stream = client.GetStream();
        var encoding = new UTF8Encoding(false);
        reader = new StreamReader(stream, encoding);
        writer = new StreamWriter(stream, encoding) { AutoFlush = true, NewLine = "\n" };
    }

    public bool Connected { get; private set; } = true;

    public void Send(string line)
    {
        if (!Connected)
            return;
        try { writer.WriteLine(line); }
        catch (IOException) { Connected = false; }
    }

    /// <summary>The next line, or null once the other side is gone.</summary>
    public string? Receive()
    {
        if (!Connected)
            return null;
        try
        {
            var line = reader.ReadLine();
            Connected = line != null;
            return line;
        }
        catch (IOException)
        {
            Connected = false;
            return null;
        }
    }

    public void Dispose() => client.Dispose();
}

/// <summary>A player on the other end of a connection.</summary>
public class RemotePlayer(Connection connection) : IPlayerAgent
{
    public bool Connected => connection.Connected;

    public void Notify(string message) => connection.Send("MSG " + message);

    public PlayerAction Act(TurnOptions options)
    {
        connection.Send(Protocol.Turn(options));
        // An unreadable answer is treated like a disconnect: fold.
        return Protocol.ParseAction(connection.Receive()) ?? new PlayerAction(ActionType.Fold);
    }
}

public static class Protocol
{
    public const int DefaultPort = 31415;

    public static string Turn(TurnOptions o) =>
        $"TURN {o.ToCall} {(o.CanRaise ? 1 : 0)} {o.MinRaiseTo} {o.MaxRaiseTo}";

    public static TurnOptions ParseTurn(string line)
    {
        var parts = line.Split(' ');
        return new TurnOptions(int.Parse(parts[1]), parts[2] == "1", int.Parse(parts[3]), int.Parse(parts[4]));
    }

    public static string Action(PlayerAction action) => action.Type == ActionType.Raise
        ? $"RAISE {action.RaiseTo}"
        : action.Type.ToString().ToUpperInvariant();

    public static PlayerAction? ParseAction(string? line) => line?.Split(' ') switch
    {
        ["FOLD"] => new PlayerAction(ActionType.Fold),
        ["CHECK"] => new PlayerAction(ActionType.Check),
        ["CALL"] => new PlayerAction(ActionType.Call),
        ["RAISE", var amount] when int.TryParse(amount, out int to) => new PlayerAction(ActionType.Raise, to),
        _ => null
    };
}
