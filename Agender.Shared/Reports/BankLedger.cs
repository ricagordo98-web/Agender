using Agender.Shared.Components;
using Agender.Shared.Contracts;
using Agender.Shared.Domain;

namespace Agender.Shared.Reports;

public sealed record ReceivedSince(decimal Amount, int Count, IReadOnlyList<IncomeEntryDto> Unconverted);

public sealed record NetWorthPoint(DateOnly Month, decimal Amount);

public static class BankLedger
{
    public const int ExpiryWarningMonths = 2;

    public static BalanceSnapshotDto? CurrentBalance(Guid accountId, IEnumerable<BalanceSnapshotDto> snapshots) =>
        snapshots.Where(s => s.AccountId == accountId).OrderByDescending(s => s.Date).FirstOrDefault();

    public static ReceivedSince Received(BankAccountDto account, BalanceSnapshotDto? since, IEnumerable<IncomeEntryDto> entries, IEnumerable<IncomeSourceDto> sources)
    {
        Dictionary<Guid, IncomeCurrency> currencies = sources.ToDictionary(s => s.Id, s => s.Currency);
        decimal amount = 0;
        int count = 0;
        List<IncomeEntryDto> unconverted = [];

        foreach (IncomeEntryDto entry in entries.Where(e => e.AccountId == account.Id && e.Status == IncomeEntryStatus.Earned && (since is null || ReceivedDate(e) > since.Date)))
        {
            if (ValueFor(account, entry, currencies.GetValueOrDefault(entry.SourceId, IncomeCurrency.Eur)) is { } value)
            {
                amount += value;
                count++;
            }
            else
            {
                unconverted.Add(entry);
            }
        }

        return new ReceivedSince(amount, count, unconverted);
    }

    public static DateOnly ReceivedDate(IncomeEntryDto entry) => entry.ReceivedOn ?? entry.Date;

    public static decimal? ValueFor(BankAccountDto account, IncomeEntryDto entry, IncomeCurrency sourceCurrency)
    {
        if (sourceCurrency == account.Currency)
        {
            return entry.Amount;
        }

        return account.Currency == IncomeCurrency.Eur ? entry.ConvertedAmount : null;
    }

    public static decimal Signed(BankAccountDto account, decimal amount) => BankAccountTypes.IsCredit(account.Type) ? -amount : amount;

    public static IReadOnlyList<(IncomeCurrency Currency, decimal Amount)> NetWorth(IEnumerable<BankAccountDto> accounts, IEnumerable<BalanceSnapshotDto> snapshots)
    {
        List<BalanceSnapshotDto> all = [.. snapshots];

        return [.. accounts
            .Where(a => !a.IsArchived)
            .Select(a => (Account: a, Balance: CurrentBalance(a.Id, all)))
            .Where(x => x.Balance is not null)
            .GroupBy(x => x.Account.Currency)
            .OrderBy(g => g.Key == IncomeCurrency.Eur ? 0 : 1)
            .ThenBy(g => g.Key)
            .Select(g => (g.Key, g.Sum(x => Signed(x.Account, x.Balance!.Amount))))];
    }

    public static IReadOnlyList<NetWorthPoint> NetWorthHistory(IEnumerable<BankAccountDto> accounts, IEnumerable<BalanceSnapshotDto> snapshots, DateOnly today, int months)
    {
        List<BankAccountDto> active = [.. accounts.Where(a => !a.IsArchived && a.Currency == IncomeCurrency.Eur)];
        ILookup<Guid, BalanceSnapshotDto> byAccount = snapshots.ToLookup(s => s.AccountId);
        DateOnly current = IncomeLedger.MonthStart(today);
        List<NetWorthPoint> points = [];

        for (int back = months - 1; back >= 0; back--)
        {
            DateOnly month = current.AddMonths(-back);
            DateOnly end = back == 0 ? today : IncomeLedger.MonthEnd(month);
            decimal total = 0;

            foreach (BankAccountDto account in active)
            {
                if (byAccount[account.Id].Where(s => s.Date <= end).OrderByDescending(s => s.Date).FirstOrDefault() is { } snapshot)
                {
                    total += Signed(account, snapshot.Amount);
                }
            }

            points.Add(new NetWorthPoint(month, total));
        }

        return points;
    }

    public static IReadOnlyList<BankAccountDto> EligibleAccounts(IEnumerable<BankAccountDto> accounts, IncomeCurrency sourceCurrency) =>
        [.. accounts.Where(a => IsEligible(a, sourceCurrency)).OrderBy(a => a.SortOrder)];

    public static bool IsEligible(BankAccountDto account, IncomeCurrency sourceCurrency) =>
        !account.IsArchived
        && !BankAccountTypes.IsCredit(account.Type)
        && (account.Currency == sourceCurrency || account.Currency == IncomeCurrency.Eur);

    public static bool IsExpiringSoon(BankCardDto card, DateOnly today)
    {
        if (card.ExpiryMonth is not { } month || card.ExpiryYear is not { } year)
        {
            return false;
        }

        DateOnly lastDay = new DateOnly(year, month, 1).AddMonths(1).AddDays(-1);
        return lastDay <= today.AddMonths(ExpiryWarningMonths);
    }

    public static bool IsExpired(BankCardDto card, DateOnly today) =>
        card.ExpiryMonth is { } month && card.ExpiryYear is { } year && new DateOnly(year, month, 1).AddMonths(1) <= today;

    public static string AccountColor(BankAccountDto account) => account.CustomColor ?? EntryColorStyle.Hex(account.Color);

    public static string AccountLabel(BankAccountDto account) =>
        string.IsNullOrWhiteSpace(account.Bank) ? $"{AccountEmoji(account)} {account.Name}" : $"{AccountEmoji(account)} {account.Bank} · {account.Name}";

    public static string AccountEmoji(BankAccountDto account) => string.IsNullOrEmpty(account.Emoji) ? BankAccountTypes.DefaultEmoji(account.Type) : account.Emoji;

    public static string MaskIban(string iban)
    {
        string compact = iban.Replace(" ", string.Empty);
        return compact.Length <= 8 ? compact : $"{compact[..4]} •••• {compact[^4..]}";
    }
}
