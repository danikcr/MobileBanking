namespace BankingCore.Interfaces;

/// <summary>
/// Інтерфейс для рахунків, на залишок яких можуть нараховуватися відсотки.
/// </summary>
public interface IInterestBearing
{
    decimal InterestRate { get; }
    decimal ApplyInterest();
}
