using Agender.Shared.Domain;

namespace Agender.Shared.Contracts;

public record IncomeSourceDto(Guid Id, string Name, string Emoji, EntryColor Color, bool IsArchived, int SortOrder, IncomeCurrency Currency = IncomeCurrency.Eur, bool ExcludeFromReport = false, string? CustomColor = null, bool PartialWithdrawals = false, decimal? MinimumWithdrawal = null);

public record IncomeSourceInput(string Name, string Emoji, EntryColor Color, bool IsArchived, IncomeCurrency Currency = IncomeCurrency.Eur, bool ExcludeFromReport = false, string? CustomColor = null, bool PartialWithdrawals = false, decimal? MinimumWithdrawal = null);

public record IncomeEntryDto(Guid Id, Guid SourceId, DateOnly Date, decimal Amount, string Platform, string Note, IncomeEntryStatus Status = IncomeEntryStatus.Earned, decimal? ConvertedAmount = null, Guid? AccountId = null, DateOnly? ReceivedOn = null, DateTime UpdatedAt = default);

public record IncomeEntryInput(Guid SourceId, DateOnly Date, decimal Amount, string Platform, string Note, IncomeEntryStatus Status = IncomeEntryStatus.Earned, decimal? ConvertedAmount = null, Guid? AccountId = null, DateOnly? ReceivedOn = null);

public record WithdrawalInput(DateOnly Date, decimal Amount, Guid? AccountId = null, decimal? ConvertedAmount = null);

public record WithdrawalResultDto(IReadOnlyList<IncomeEntryDto> Before, IReadOnlyList<IncomeEntryDto> Created);

public record PendingBalanceDto(decimal Amount, int Count);

public static class IncomeMappings
{
    public static IncomeSourceDto ToDto(this IncomeSource source) =>
        new(source.Id, source.Name, source.Emoji, source.Color, source.IsArchived, source.SortOrder, source.Currency, source.ExcludeFromReport, source.CustomColor, source.PartialWithdrawals, source.MinimumWithdrawal);

    public static IncomeEntryDto ToDto(this IncomeEntry entry) =>
        new(entry.Id, entry.SourceId, entry.Date, entry.Amount, entry.Platform, entry.Note, entry.Status, entry.ConvertedAmount, entry.AccountId, entry.ReceivedOn, entry.UpdatedAt);
}
