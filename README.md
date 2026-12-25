# Pokergame
Poker over the internet :3

Texas Hold'em over a LAN, written in C#. A school project.

## Requirements
The [.NET SDK](https://dotnet.microsoft.com/download), version 8 or newer.

## Playing
Every computer runs the same program:

    dotnet run --project src/Pokergame

1. One person picks **Host Game** and chooses the number of players (2-16) and the starting money.
   The program prints the addresses it can be reached on.
2. Everyone else picks **Join Game** and types the host's address.
3. The game starts when the last player has joined, and ends when one player has all the chips.

The host only deals. To play on the host computer too, start the program a second time there and join `127.0.0.1`.

The host listens on TCP port 31415, so allow it through the firewall if others can't connect.

## Rules
- Blinds are 100 and 200.
- No-limit betting, with all-ins and side pots.
- A player who disconnects folds and leaves the game.
- There is no turn timer.

## Tests

    dotnet test

## Code
| File | Contents |
| --- | --- |
| `Cards.cs` | Cards and the deck |
| `HandEvaluator.cs` | Ranks hands |
| `Table.cs` | Dealing, betting and pots |
| `Network.cs` | The line-based protocol between host and players |
| `Program.cs` | Menu, host and client |
