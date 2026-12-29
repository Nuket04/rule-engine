namespace RuleEngine.Domain.Context;

/// <summary>
/// Sentetik masraf onay ve yetkilendirme bağlamı.
/// </summary>
public sealed record ExpenseRequest(
    string RequestId,
    decimal Amount,
    string Currency,
    string Department,
    string RequesterRole,
    bool IsWeekend,
    bool HasReceipt
);
