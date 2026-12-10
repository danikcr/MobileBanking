namespace BankingCore.Models;

/// <summary>
/// Типи фінансових операцій у системі мобільного банкінгу.
/// </summary>
public enum TransactionType
{
    Deposit,
    Withdraw,
    TransferIn,
    TransferOut,
    Interest,
    Fee,
    Cashback
}
