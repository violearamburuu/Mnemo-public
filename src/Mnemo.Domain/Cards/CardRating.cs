namespace Mnemo.Domain.Cards;

/// <summary>How well the student knew a card, rated by the student after seeing the answer.</summary>
public enum CardRating
{
    /// <summary>"No la sabía".</summary>
    Forgot,

    /// <summary>"Más o menos".</summary>
    Partial,

    /// <summary>"La sabía".</summary>
    Knew,
}
