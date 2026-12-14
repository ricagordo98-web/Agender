using Agender.Infrastructure.Services;
using Agender.Shared.Contracts;
using Agender.Shared.Domain;
using Agender.Shared.Services;
using FluentAssertions;

namespace Agender.Tests.Services;

public sealed class BankServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly BankService _sut;
    private readonly IncomeService _income;

    public BankServiceTests()
    {
        _sut = new BankService(_db, TimeProvider.System);
        _income = new IncomeService(_db, TimeProvider.System);
    }

    public void Dispose() => _db.Dispose();

    private static BankAccountInput Input(string name = "Ordenado", BankAccountType type = BankAccountType.Checking, IncomeCurrency currency = IncomeCurrency.Eur, bool archived = false, decimal? creditLimit = null, string? iban = null) =>
        new(name, "CGD", type, currency, string.Empty, EntryColor.Indigo, null, iban, creditLimit, string.Empty, archived);

    private Task<IncomeSourceDto> SurveysAsync(IncomeCurrency currency = IncomeCurrency.Eur) =>
        _income.CreateSourceAsync(new IncomeSourceInput("Surveys", "📝", EntryColor.Teal, false, currency));

    [Fact]
    public async Task CreateAccountAsync_Valid_IsListedWithNormalizedIban()
    {
        await _sut.CreateAccountAsync(Input(iban: "pt50 0002 0123 1234"));
        await _sut.CreateAccountAsync(Input("PayPal"));

        IReadOnlyList<BankAccountDto> accounts = await _sut.GetAccountsAsync();

        accounts.Select(a => a.Name).Should().Equal("Ordenado", "PayPal");
        accounts[0].Iban.Should().Be("PT50000201231234");
        (await _sut.GetBankNamesAsync()).Should().Equal("CGD");
    }

    [Fact]
    public async Task CreateAccountAsync_CreditLimitOnCheckingAccount_Throws()
    {
        Func<Task> act = () => _sut.CreateAccountAsync(Input(creditLimit: 1000));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateCardAsync_FullCardNumber_Throws()
    {
        BankAccountDto account = await _sut.CreateAccountAsync(Input());

        Func<Task> act = () => _sut.CreateCardAsync(account.Id, new BankCardInput("Débito", "4111111111111111", 1, 2028, string.Empty));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateCardAsync_Valid_IsReturnedWithTheAccount()
    {
        BankAccountDto account = await _sut.CreateAccountAsync(Input());
        await _sut.CreateCardAsync(account.Id, new BankCardInput("Débito", "1234", 5, 2028, string.Empty));

        (await _sut.GetAccountsAsync()).Single().Cards.Should().ContainSingle().Which.Last4.Should().Be("1234");
    }

    [Fact]
    public async Task RecordSnapshotAsync_SameDay_ReplacesTheBalance()
    {
        BankAccountDto account = await _sut.CreateAccountAsync(Input());
        DateOnly day = new(2026, 12, 14);

        await _sut.RecordSnapshotAsync(account.Id, new BalanceSnapshotInput(day, 100, string.Empty));
        await _sut.RecordSnapshotAsync(account.Id, new BalanceSnapshotInput(day, 150.555m, "corrigido"));

        BalanceSnapshotDto snapshot = (await _sut.GetSnapshotsAsync(account.Id)).Should().ContainSingle().Subject;
        snapshot.Amount.Should().Be(150.56m);
        snapshot.Note.Should().Be("corrigido");
    }

    [Fact]
    public async Task DeleteAccountAsync_RemovesCardsAndSnapshotsAndUnlinksIncome()
    {
        IncomeSourceDto source = await SurveysAsync();
        BankAccountDto account = await _sut.CreateAccountAsync(Input());
        await _sut.CreateCardAsync(account.Id, new BankCardInput("Débito", "1234", null, null, string.Empty));
        await _sut.RecordSnapshotAsync(account.Id, new BalanceSnapshotInput(new DateOnly(2026, 12, 1), 100, string.Empty));
        IncomeEntryDto entry = await _income.CreateEntryAsync(new IncomeEntryInput(source.Id, new DateOnly(2026, 12, 2), 5, "Prolific", string.Empty, AccountId: account.Id));

        await _sut.DeleteAccountAsync(account.Id);

        (await _sut.GetAccountsAsync()).Should().BeEmpty();
        (await _sut.GetSnapshotsAsync()).Should().BeEmpty();
        (await _income.GetEntriesAsync(entry.Date, entry.Date)).Single().AccountId.Should().BeNull();
    }

    [Fact]
    public async Task Accounts_AreIsolatedPerUser()
    {
        await _sut.CreateAccountAsync(Input());
        BankService other = new(new UserFactory(_db, "user-b"), TimeProvider.System);

        (await other.GetAccountsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task ReorderAccountsAsync_SetsTheGivenOrder()
    {
        BankAccountDto first = await _sut.CreateAccountAsync(Input("A"));
        BankAccountDto second = await _sut.CreateAccountAsync(Input("B"));

        await _sut.ReorderAccountsAsync([second.Id, first.Id]);

        (await _sut.GetAccountsAsync()).Select(a => a.Name).Should().Equal("B", "A");
    }

    [Fact]
    public async Task CreateEntryAsync_EarnedWithAccount_IsLinkedAndRemembered()
    {
        IncomeSourceDto source = await SurveysAsync();
        BankAccountDto account = await _sut.CreateAccountAsync(Input());

        IncomeEntryDto entry = await _income.CreateEntryAsync(new IncomeEntryInput(source.Id, new DateOnly(2026, 12, 2), 5, "Prolific", string.Empty, AccountId: account.Id));

        entry.AccountId.Should().Be(account.Id);
        (await _income.GetLastAccountAsync(source.Id)).Should().Be(account.Id);
        (await _sut.GetLinkedEntriesAsync(account.Id)).Should().ContainSingle();
    }

    [Fact]
    public async Task UpdateEntryAsync_LeavingEarned_ClearsTheAccount()
    {
        IncomeSourceDto source = await SurveysAsync();
        BankAccountDto account = await _sut.CreateAccountAsync(Input());
        IncomeEntryDto entry = await _income.CreateEntryAsync(new IncomeEntryInput(source.Id, new DateOnly(2026, 12, 2), 5, "Prolific", string.Empty, AccountId: account.Id));

        IncomeEntryDto updated = await _income.UpdateEntryAsync(entry.Id, entry.ToInput() with { Status = IncomeEntryStatus.Pending });

        updated.AccountId.Should().BeNull();
    }

    [Theory]
    [InlineData(BankAccountType.CreditCard, IncomeCurrency.Eur, false)]
    [InlineData(BankAccountType.Checking, IncomeCurrency.Gbp, false)]
    [InlineData(BankAccountType.Checking, IncomeCurrency.Eur, true)]
    public async Task CreateEntryAsync_AccountThatCannotReceive_Throws(BankAccountType type, IncomeCurrency currency, bool archived)
    {
        IncomeSourceDto source = await SurveysAsync(IncomeCurrency.Usd);
        BankAccountDto account = await _sut.CreateAccountAsync(Input(type: type, currency: currency, archived: archived));

        Func<Task> act = () => _income.CreateEntryAsync(new IncomeEntryInput(source.Id, new DateOnly(2026, 12, 2), 5, string.Empty, string.Empty, AccountId: account.Id));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateEntryAsync_AccountOfAnotherUser_Throws()
    {
        IncomeSourceDto source = await SurveysAsync();
        BankService other = new(new UserFactory(_db, "user-b"), TimeProvider.System);
        BankAccountDto foreign = await other.CreateAccountAsync(Input());

        Func<Task> act = () => _income.CreateEntryAsync(new IncomeEntryInput(source.Id, new DateOnly(2026, 12, 2), 5, string.Empty, string.Empty, AccountId: foreign.Id));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private sealed class UserFactory(TestDb db, string userId) : Agender.Infrastructure.Data.IUserDbContextFactory
    {
        public Task<Agender.Infrastructure.Data.AgenderDbContext> CreateAsync(CancellationToken cancellationToken = default) => Task.FromResult(db.Create(userId));
    }
}

internal static class IncomeEntryDtoExtensions
{
    public static IncomeEntryInput ToInput(this IncomeEntryDto entry) =>
        new(entry.SourceId, entry.Date, entry.Amount, entry.Platform, entry.Note, entry.Status, entry.ConvertedAmount, entry.AccountId);
}
