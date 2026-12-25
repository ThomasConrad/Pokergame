namespace Poker;

public enum ActionType { Fold, Check, Call, Raise }

/// <param name="RaiseTo">For a raise: the player's total bet on this street after raising.</param>
public readonly record struct PlayerAction(ActionType Type, int RaiseTo = 0);

/// <param name="ToCall">Chips needed to call, never more than the player has.</param>
/// <param name="CanRaise">False if the player may only call or fold.</param>
public readonly record struct TurnOptions(int ToCall, bool CanRaise, int MinRaiseTo, int MaxRaiseTo)
{
    public bool Allows(PlayerAction action) => action.Type switch
    {
        ActionType.Fold => true,
        ActionType.Check => ToCall == 0,
        ActionType.Call => ToCall > 0,
        ActionType.Raise => CanRaise && action.RaiseTo >= MinRaiseTo && action.RaiseTo <= MaxRaiseTo,
        _ => false
    };
}

/// <summary>Whoever makes the decisions for a seat: a network connection, or a script in the tests.</summary>
public interface IPlayerAgent
{
    bool Connected { get; }
    void Notify(string message);
    PlayerAction Act(TurnOptions options);
}

public class Player(string name, int chips, IPlayerAgent agent)
{
    public string Name { get; } = name;
    public int Chips { get; set; } = chips;
    public IPlayerAgent Agent { get; } = agent;

    public List<Card> Hole { get; } = [];
    public bool Folded { get; set; }
    public int StreetBet { get; set; }
    public int TotalBet { get; set; }
    /// <summary>The bet level when this player last acted on this street, or null if not yet.</summary>
    public int? ActedAt { get; set; }

    public bool AllIn => !Folded && Chips == 0;

    public void Commit(int amount)
    {
        Chips -= amount;
        StreetBet += amount;
        TotalBet += amount;
    }
}
