using Agender.Shared.Domain;

namespace Agender.Shared.Contracts;

public record BankCardDto(Guid Id, Guid AccountId, string Label, string Last4, int? ExpiryMonth, int? ExpiryYear, string Note);

public record BankCardInput(string Label, string Last4, int? ExpiryMonth, int? ExpiryYear, string Note);

public record BankAccountDto(
    Guid Id,
    string Name,
    string Bank,
    BankAccountType Type,
    IncomeCurrency Currency,
    string Emoji,
    EntryColor Color,
    string? CustomColor,
    string? Iban,
    decimal? CreditLimit,
    string Note,
    bool IsArchived,
    int SortOrder,
    IReadOnlyList<BankCardDto> Cards);

public record BankAccountInput(
    string Name,
    string Bank,
    BankAccountType Type,
    IncomeCurrency Currency,
    string Emoji,
    EntryColor Color,
    string? CustomColor,
    string? Iban,
    decimal? CreditLimit,
    string Note,
    bool IsArchived);

public record BalanceSnapshotDto(Guid Id, Guid AccountId, DateOnly Date, decimal Amount, string Note, DateTime CreatedAt = default);

public record BalanceSnapshotInput(DateOnly Date, decimal Amount, string Note);

public record BankAccountOrderInput(IReadOnlyList<Guid> AccountIds);

public record LastAccountDto(Guid? AccountId);

public static class BankMappings
{
    public static BankAccountDto ToDto(this BankAccount account, IEnumerable<BankCard> cards) =>
        new(account.Id, account.Name, account.Bank, account.Type, account.Currency, account.Emoji, account.Color, account.CustomColor,
            account.Iban, account.CreditLimit, account.Note, account.IsArchived, account.SortOrder,
            [.. cards.Where(c => c.AccountId == account.Id).OrderBy(c => c.CreatedAt).Select(c => c.ToDto())]);

    public static BankCardDto ToDto(this BankCard card) =>
        new(card.Id, card.AccountId, card.Label, card.Last4, card.ExpiryMonth, card.ExpiryYear, card.Note);

    public static BalanceSnapshotDto ToDto(this BalanceSnapshot snapshot) =>
        new(snapshot.Id, snapshot.AccountId, snapshot.Date, snapshot.Amount, snapshot.Note, snapshot.CreatedAt);
}
