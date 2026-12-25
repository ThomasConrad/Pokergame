namespace Poker;

/// <summary>Runs Texas Hold'em. Knows nothing about networking or the console.</summary>
public class Table(IReadOnlyList<Player> players, Deck deck, int smallBlind = 100, int bigBlind = 200)
{
    private readonly List<Card> board = [];
    private int button = -1;
    private int currentBet;
    private int minRaise;

    public Action<string> Log { get; init; } = _ => { };

    private IEnumerable<Player> Seated => players.Where(p => p.Chips > 0 && p.Agent.Connected);

    /// <summary>Plays hands until only one player is left, and returns that player.</summary>
    public Player? Play()
    {
        while (Seated.Count() > 1)
            PlayHand();

        var winner = Seated.SingleOrDefault();
        Broadcast(winner == null ? "Game over." : $"Game over. {winner.Name} wins with {winner.Chips}!");
        return winner;
    }

    public void PlayHand()
    {
        var inHand = Seated.ToHashSet();
        foreach (var player in players)
        {
            player.Hole.Clear();
            player.Folded = !inHand.Contains(player);
            player.StreetBet = player.TotalBet = 0;
            player.ActedAt = null;
        }
        board.Clear();
        deck.Shuffle();

        button = NextSeat(button, inHand.Contains);
        // Heads-up, the button posts the small blind.
        int small = inHand.Count == 2 ? button : NextSeat(button, inHand.Contains);
        int big = NextSeat(small, inHand.Contains);

        Broadcast("");
        Broadcast($"--- New hand --- {players[button].Name} has the dealer button.");
        PostBlind(players[small], smallBlind, "small");
        PostBlind(players[big], bigBlind, "big");
        currentBet = minRaise = bigBlind;

        for (int i = 0; i < 2; i++)
            foreach (var player in players.Where(inHand.Contains))
                player.Hole.Add(deck.Deal());
        foreach (var player in players.Where(inHand.Contains))
            player.Agent.Notify($"Your hand: {string.Join(" and ", player.Hole)}");

        BettingRound(big);

        foreach (var (street, count) in new[] { ("Flop", 3), ("Turn", 1), ("River", 1) })
        {
            if (Contenders().Count() < 2)
                break;
            for (int i = 0; i < count; i++)
                board.Add(deck.Deal());
            Broadcast($"{street}: {string.Join(", ", board)}");

            foreach (var player in players)
            {
                player.StreetBet = 0;
                player.ActedAt = null;
            }
            currentBet = 0;
            minRaise = bigBlind;
            BettingRound(button);
        }

        Showdown();

        foreach (var player in players.Where(p => inHand.Contains(p) && p.Chips == 0))
        {
            Broadcast($"{player.Name} is out of chips.");
            player.Agent.Notify("You are out. You can stay and watch.");
        }
    }

    private IEnumerable<Player> Contenders() => players.Where(p => !p.Folded);

    private int NextSeat(int from, Func<Player, bool> wanted)
    {
        for (int step = 1; step <= players.Count; step++)
        {
            int seat = (from + step) % players.Count;
            if (wanted(players[seat]))
                return seat;
        }
        throw new InvalidOperationException("No matching seat.");
    }

    private void PostBlind(Player player, int blind, string which)
    {
        int amount = Math.Min(blind, player.Chips);
        player.Commit(amount);
        Broadcast($"{player.Name} posts the {which} blind of {amount}.");
    }

    private bool NeedsToAct(Player player)
    {
        if (player.Folded || player.Chips == 0)
            return false;
        var opponents = Contenders().Where(p => p != player).ToList();
        if (opponents.Count == 0)
            return false;
        // With every opponent all-in there is only something to do if their bet is not yet matched.
        if (opponents.All(p => p.Chips == 0))
            return player.StreetBet < opponents.Max(p => p.StreetBet);
        return player.ActedAt == null || player.StreetBet < currentBet;
    }

    private void BettingRound(int startAfter)
    {
        int seat = startAfter;
        while (Contenders().Count() > 1 && players.Any(NeedsToAct))
        {
            seat = NextSeat(seat, NeedsToAct);
            TakeTurn(players[seat]);
        }
        ReturnUncalledBet();
    }

    private void TakeTurn(Player player)
    {
        var opponents = Contenders().Where(p => p != player).ToList();
        bool opponentsAllIn = opponents.All(p => p.Chips == 0);
        int target = opponentsAllIn ? opponents.Max(p => p.StreetBet) : currentBet;

        int toCall = Math.Min(target - player.StreetBet, player.Chips);
        int maxRaiseTo = player.StreetBet + player.Chips;
        // A short all-in raise does not let players who already acted raise again.
        bool canRaise = !opponentsAllIn && maxRaiseTo > currentBet
            && (player.ActedAt == null || currentBet - player.ActedAt >= minRaise);
        var options = new TurnOptions(toCall, canRaise, Math.Min(currentBet + minRaise, maxRaiseTo), maxRaiseTo);

        player.Agent.Notify($"Pot: {players.Sum(p => p.TotalBet)}. Your chips: {player.Chips}. To call: {toCall}.");
        if (board.Count > 0)
            player.Agent.Notify($"Board: {string.Join(", ", board)}");
        player.Agent.Notify($"Your hand: {string.Join(" and ", player.Hole)}");

        var action = player.Agent.Act(options);
        if (!player.Agent.Connected)
            Broadcast($"{player.Name} disconnected.");
        if (!options.Allows(action) || !player.Agent.Connected)
            action = new PlayerAction(toCall == 0 && player.Agent.Connected ? ActionType.Check : ActionType.Fold);

        switch (action.Type)
        {
            case ActionType.Fold:
                player.Folded = true;
                Broadcast($"{player.Name} folds.");
                break;
            case ActionType.Check:
                Broadcast($"{player.Name} checks.");
                break;
            case ActionType.Call:
                player.Commit(toCall);
                Broadcast($"{player.Name} calls {toCall}{AllInNote(player)}.");
                break;
            case ActionType.Raise:
                player.Commit(action.RaiseTo - player.StreetBet);
                minRaise = Math.Max(minRaise, action.RaiseTo - currentBet);
                currentBet = action.RaiseTo;
                Broadcast($"{player.Name} raises to {currentBet}{AllInNote(player)}.");
                break;
        }
        player.ActedAt = currentBet;
    }

    private static string AllInNote(Player player) => player.Chips == 0 ? " and is all-in" : "";

    private void ReturnUncalledBet()
    {
        var byBet = players.OrderByDescending(p => p.StreetBet).ToList();
        int excess = byBet[0].StreetBet - byBet[1].StreetBet;
        if (excess == 0 || byBet[0].Folded)
            return;
        byBet[0].Commit(-excess);
        Broadcast($"{excess} uncalled chips go back to {byBet[0].Name}.");
    }

    private void Showdown()
    {
        var contenders = Contenders().ToList();
        if (contenders.Count == 0)
            return; // Everyone disconnected.

        var values = new Dictionary<Player, HandValue>();
        if (contenders.Count > 1)
        {
            foreach (var player in contenders)
            {
                values[player] = HandEvaluator.Evaluate([.. player.Hole, .. board]);
                Broadcast($"{player.Name} shows {string.Join(" and ", player.Hole)}: {values[player].Name}.");
            }
        }

        // One pot per distinct all-in level: the main pot first, then the side pots.
        var levels = contenders.Select(p => p.TotalBet).Distinct().Order().ToList();
        int previous = 0;
        foreach (int level in levels)
        {
            bool last = level == levels[^1];
            // Chips folded above the highest level still belong to the last pot.
            int pot = players.Sum(p => Math.Max(0, (last ? p.TotalBet : Math.Min(p.TotalBet, level)) - previous));
            var eligible = contenders.Where(p => p.TotalBet >= level).ToList();
            if (eligible.Count > 1)
            {
                var best = eligible.Max(p => values[p]);
                eligible = eligible.Where(p => values[p] == best).ToList();
            }
            Award(pot, eligible);
            previous = level;
        }

        Broadcast("Chips: " + string.Join(", ", players.Where(p => p.Chips > 0).Select(p => $"{p.Name} {p.Chips}")));
    }

    private void Award(int pot, List<Player> winners)
    {
        // Odd chips go to the winners closest to the left of the button.
        var ordered = winners
            .OrderBy(p => (IndexOf(p) - button - 1 + players.Count) % players.Count)
            .ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            int share = pot / ordered.Count + (i < pot % ordered.Count ? 1 : 0);
            ordered[i].Chips += share;
            Broadcast($"{ordered[i].Name} wins {share}.");
        }
    }

    private int IndexOf(Player player)
    {
        for (int i = 0; i < players.Count; i++)
            if (players[i] == player)
                return i;
        return -1;
    }

    private void Broadcast(string message)
    {
        Log(message);
        foreach (var player in players)
            player.Agent.Notify(message);
    }
}
