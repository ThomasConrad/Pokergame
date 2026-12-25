using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Poker;

const int MaxPlayers = 16;

try
{
    while (true)
    {
        Console.WriteLine("1. Join Game\n2. Host Game");
        switch (ReadLine())
        {
            case "1": Join(); return;
            case "2": Host(); return;
        }
    }
}
catch (EndOfStreamException)
{
    // Input was closed, so there is nobody left to play.
}

static string ReadLine() => Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();

static int ReadNumber(string prompt, int min, int max)
{
    while (true)
    {
        Console.WriteLine($"{prompt} ({min}-{max}):");
        if (int.TryParse(ReadLine(), out int number) && number >= min && number <= max)
            return number;
    }
}

static IEnumerable<IPAddress> LocalAddresses() =>
    from nic in NetworkInterface.GetAllNetworkInterfaces()
    where nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback
    from address in nic.GetIPProperties().UnicastAddresses
    where address.Address.AddressFamily == AddressFamily.InterNetwork
    select address.Address;

static void Host()
{
    int playerCount = ReadNumber("Enter amount of players", 2, MaxPlayers);
    int money = ReadNumber("Enter initial amount of money", 1000, 10_000_000);

    var listener = new TcpListener(IPAddress.Any, Protocol.DefaultPort);
    try
    {
        listener.Start(MaxPlayers);
    }
    catch (SocketException e)
    {
        Console.WriteLine($"Could not listen on port {Protocol.DefaultPort}: {e.Message}");
        return;
    }

    Console.WriteLine("Players can join using one of these addresses:");
    foreach (var address in LocalAddresses())
        Console.WriteLine($"  {address}");
    Console.WriteLine("  127.0.0.1 (from this computer)");
    Console.WriteLine("To play on this computer too, start the program again and join.");

    var connections = new List<Connection>();
    var players = new List<Player>();
    while (players.Count < playerCount)
    {
        Console.WriteLine($"Waiting for {playerCount - players.Count} more players...");
        var connection = new Connection(listener.AcceptTcpClient());
        connections.Add(connection);
        var player = new Player($"Player {players.Count + 1}", money, new RemotePlayer(connection));
        players.Add(player);
        player.Agent.Notify($"You are {player.Name}. Waiting for the game to start.");
        Console.WriteLine($"{player.Name} joined.");
    }
    listener.Stop();

    new Table(players, new Deck()) { Log = Console.WriteLine }.Play();

    foreach (var connection in connections)
    {
        connection.Send("END");
        connection.Dispose();
    }
}

static void Join()
{
    var client = new TcpClient(AddressFamily.InterNetwork);
    while (true)
    {
        Console.WriteLine("Enter IP of game host:");
        if (!IPAddress.TryParse(ReadLine(), out var ip))
            continue;
        try
        {
            Console.WriteLine("Attempting connection...");
            client.Connect(ip, Protocol.DefaultPort);
            break;
        }
        catch (SocketException)
        {
            Console.WriteLine("Could not connect. Is the host running?");
            client.Dispose();
            client = new TcpClient(AddressFamily.InterNetwork);
        }
    }

    using var connection = new Connection(client);
    while (connection.Receive() is { } line)
    {
        if (line == "END")
            return;
        if (line.StartsWith("MSG "))
            Console.WriteLine(line[4..]);
        else if (line.StartsWith("TURN "))
            connection.Send(Protocol.Action(AskAction(Protocol.ParseTurn(line))));
    }
    Console.WriteLine("Lost connection to the host.");
}

static PlayerAction AskAction(TurnOptions options)
{
    while (true)
    {
        var choices = new List<string>
        {
            options.ToCall == 0 ? "1 = Check" : $"2 = Call {options.ToCall}"
        };
        if (options.CanRaise)
            choices.Add("3 = Raise");
        choices.Add("4 = Fold");
        Console.WriteLine("Your turn! " + string.Join(", ", choices));

        PlayerAction? action = ReadLine() switch
        {
            "1" => new PlayerAction(ActionType.Check),
            "2" => new PlayerAction(ActionType.Call),
            "3" when options.CanRaise => new PlayerAction(ActionType.Raise, options.MinRaiseTo == options.MaxRaiseTo
                ? options.MaxRaiseTo
                : ReadNumber("Raise your bet to", options.MinRaiseTo, options.MaxRaiseTo)),
            "4" => new PlayerAction(ActionType.Fold),
            _ => null
        };
        if (action is { } chosen && options.Allows(chosen))
            return chosen;
        Console.WriteLine("Invalid choice.");
    }
}
