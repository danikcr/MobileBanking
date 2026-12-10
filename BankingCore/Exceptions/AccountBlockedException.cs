namespace BankingCore.Exceptions;

/// <summary>
/// Виняток при спробі виконати операцію із заблокованим рахунком або профілем.
/// </summary>
public class AccountBlockedException : BankingException
{
    public string TargetIdentifier { get; }

    public AccountBlockedException(string targetIdentifier, string? customMessage = null)
        : base(customMessage ?? $"Рахунок або профіль «{targetIdentifier}» заблоковано.")
    {
        TargetIdentifier = targetIdentifier;
    }
}
