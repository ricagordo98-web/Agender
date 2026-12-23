using Agender.Shared.Contracts;
using Agender.Shared.Domain;
using Agender.Shared.Reports;
using FluentAssertions;

namespace Agender.Tests.Reports;

public sealed class BankLedgerTests
{
    private static readonly IncomeSourceDto Surveys = new(Guid.NewGuid(), "Surveys", "📝", EntryColor.Teal, false, 0);
    private static readonly IncomeSourceDto DataAnnotation = new(Guid.NewGuid(), "DataAnnotation", "💻", EntryColor.Amber, false, 1, IncomeCurrency.Usd);

    private static BankAccountDto Account(BankAccountType type = BankAccountType.Checking, IncomeCurrency currency = IncomeCurrency.Eur, bool archived = false) =>
        new(Guid.NewGuid(), "Conta", "Banco", type, currency, string.Empty, EntryColor.Indigo, null, null, null, string.Empty, archived, 0, []);

    private static BalanceSnapshotDto Snapshot(BankAccountDto account, DateOnly date, decimal amount) =>
        new(Guid.NewGuid(), account.Id, date, amount, string.Empty);

    private static IncomeEntryDto Entry(IncomeSourceDto source, BankAccountDto account, DateOnly date, decimal amount, decimal? converted = null, IncomeEntryStatus status = IncomeEntryStatus.Earned) =>
        new(Guid.NewGuid(), source.Id, date, amount, string.Empty, string.Empty, status, converted, account.Id);

    [Fact]
    public void Received_CountsOnlyEarnedEntriesAfterTheSnapshotDate()
    {
        BankAccountDto account = Account();
        BalanceSnapshotDto snapshot = Snapshot(account, new DateOnly(2026, 12, 10), 500);
        IncomeEntryDto[] entries =
        [
            Entry(Surveys, account, new DateOnly(2026, 12, 9), 5),
            Entry(Surveys, account, new DateOnly(2026, 12, 10), 7),
            Entry(Surveys, account, new DateOnly(2026, 12, 11), 3),
            Entry(Surveys, account, new DateOnly(2026, 12, 12), 2, status: IncomeEntryStatus.Pending)
        ];

        ReceivedSince received = BankLedger.Received(account, snapshot, entries, [Surveys]);

        received.Amount.Should().Be(3);
        received.Count.Should().Be(1);
    }

    [Fact]
    public void Received_SameDayAsTheSnapshot_CountsOnlyWhatArrivedAfterIt()
    {
        BankAccountDto account = Account();
        DateTime recordedAt = new(2026, 12, 15, 11, 8, 0, DateTimeKind.Utc);
        BalanceSnapshotDto snapshot = Snapshot(account, new DateOnly(2026, 12, 15), 18) with { CreatedAt = recordedAt };
        IncomeEntryDto before = Entry(Surveys, account, new DateOnly(2026, 12, 15), 10) with { UpdatedAt = recordedAt.AddMinutes(-7) };
        IncomeEntryDto after = Entry(Surveys, account, new DateOnly(2026, 12, 15), 3) with { UpdatedAt = recordedAt.AddHours(3) };

        ReceivedSince received = BankLedger.Received(account, snapshot, [before, after], [Surveys]);

        received.Amount.Should().Be(3);
    }

    [Fact]
    public void Balance_AddsWhatArrivedAfterTheSnapshot()
    {
        BankAccountDto account = Account();
        BalanceSnapshotDto snapshot = Snapshot(account, new DateOnly(2026, 12, 10), 500);

        decimal? balance = BankLedger.Balance(account, [snapshot], [Entry(Surveys, account, new DateOnly(2026, 12, 9), 5), Entry(Surveys, account, new DateOnly(2026, 12, 11), 3)], [Surveys]);

        balance.Should().Be(503);
    }

    [Fact]
    public void Balance_WithoutSnapshot_IsWhatWasReceived()
    {
        BankAccountDto account = Account();

        BankLedger.Balance(account, [], [Entry(Surveys, account, new DateOnly(2026, 12, 9), 5)], [Surveys]).Should().Be(5);
        BankLedger.Balance(account, [], [], [Surveys]).Should().BeNull();
    }

    [Fact]
    public void Received_WithoutSnapshot_CountsEverything()
    {
        BankAccountDto account = Account();

        ReceivedSince received = BankLedger.Received(account, null, [Entry(Surveys, account, new DateOnly(2026, 1, 1), 4), Entry(Surveys, account, new DateOnly(2026, 12, 1), 6)], [Surveys]);

        received.Amount.Should().Be(10);
    }

    [Fact]
    public void Received_ForeignSourceIntoEuroAccount_UsesConvertedAmountAndFlagsUnconverted()
    {
        BankAccountDto paypal = Account();
        IncomeEntryDto converted = Entry(DataAnnotation, paypal, new DateOnly(2026, 12, 1), 20, converted: 18.5m);
        IncomeEntryDto pending = Entry(DataAnnotation, paypal, new DateOnly(2026, 12, 2), 10);

        ReceivedSince received = BankLedger.Received(paypal, null, [converted, pending], [DataAnnotation]);

        received.Amount.Should().Be(18.5m);
        received.Unconverted.Should().ContainSingle().Which.Id.Should().Be(pending.Id);
    }

    [Fact]
    public void Received_SameCurrencyAccount_UsesOriginalAmount()
    {
        BankAccountDto usd = Account(currency: IncomeCurrency.Usd);

        ReceivedSince received = BankLedger.Received(usd, null, [Entry(DataAnnotation, usd, new DateOnly(2026, 12, 1), 20, converted: 18.5m)], [DataAnnotation]);

        received.Amount.Should().Be(20);
    }

    [Fact]
    public void NetWorth_CreditSubtractsAndArchivedIsExcluded()
    {
        BankAccountDto checking = Account();
        BankAccountDto credit = Account(BankAccountType.CreditCard);
        BankAccountDto archived = Account(archived: true);
        BankAccountDto usd = Account(currency: IncomeCurrency.Usd);
        BalanceSnapshotDto[] snapshots =
        [
            Snapshot(checking, new DateOnly(2026, 11, 1), 900),
            Snapshot(checking, new DateOnly(2026, 12, 1), 1000),
            Snapshot(credit, new DateOnly(2026, 12, 1), 250),
            Snapshot(archived, new DateOnly(2026, 12, 1), 5000),
            Snapshot(usd, new DateOnly(2026, 12, 1), 40)
        ];

        IReadOnlyList<(IncomeCurrency Currency, decimal Amount)> netWorth = BankLedger.NetWorth([checking, credit, archived, usd], snapshots, [], []);

        netWorth.Should().Equal((IncomeCurrency.Eur, 750m), (IncomeCurrency.Usd, 40m));
    }

    [Fact]
    public void NetWorthHistory_CarriesTheLastSnapshotForward()
    {
        BankAccountDto checking = Account();
        BalanceSnapshotDto[] snapshots = [Snapshot(checking, new DateOnly(2026, 10, 15), 100), Snapshot(checking, new DateOnly(2026, 12, 5), 300)];

        IReadOnlyList<NetWorthPoint> history = BankLedger.NetWorthHistory([checking], snapshots, [], [], new DateOnly(2026, 12, 14), 4);

        history.Select(p => p.Month).Should().Equal(new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1));
        history.Select(p => p.Amount).Should().Equal(0m, 100m, 100m, 300m);
    }

    [Fact]
    public void EligibleAccounts_ExcludesCreditArchivedAndOtherCurrencies()
    {
        BankAccountDto eur = Account();
        BankAccountDto usd = Account(currency: IncomeCurrency.Usd);
        BankAccountDto gbp = Account(currency: IncomeCurrency.Gbp);
        BankAccountDto credit = Account(BankAccountType.CreditCard);
        BankAccountDto archived = Account(archived: true);

        BankLedger.EligibleAccounts([eur, usd, gbp, credit, archived], IncomeCurrency.Usd).Should().BeEquivalentTo([eur, usd]);
        BankLedger.EligibleAccounts([eur, usd, gbp, credit, archived], IncomeCurrency.Eur).Should().BeEquivalentTo([eur]);
    }

    [Fact]
    public void IsExpiringSoon_FlagsCardsWithinTwoMonths()
    {
        DateOnly today = new(2026, 12, 14);

        BankLedger.IsExpiringSoon(new BankCardDto(Guid.NewGuid(), Guid.NewGuid(), "Débito", "1234", 1, 2027, string.Empty), today).Should().BeTrue();
        BankLedger.IsExpiringSoon(new BankCardDto(Guid.NewGuid(), Guid.NewGuid(), "Débito", "1234", 6, 2027, string.Empty), today).Should().BeFalse();
        BankLedger.IsExpired(new BankCardDto(Guid.NewGuid(), Guid.NewGuid(), "Débito", "1234", 11, 2026, string.Empty), today).Should().BeTrue();
    }

    [Fact]
    public void MaskIban_KeepsOnlyTheEnds()
    {
        BankLedger.MaskIban("PT50 0002 0123 1234 5678 9015 4").Should().Be("PT50 •••• 0154");
    }
}
