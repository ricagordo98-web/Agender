using System.Text.RegularExpressions;
using Agender.Infrastructure.Data;
using Agender.Shared.Contracts;
using Agender.Shared.Domain;
using Agender.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace Agender.Infrastructure.Services;

public partial class BankService(IUserDbContextFactory contextFactory, TimeProvider time) : IBankService
{
    private const int MaxBankSuggestions = 30;

    [GeneratedRegex("^[0-9]{4}$")]
    private static partial Regex Last4Pattern();

    [GeneratedRegex("^[A-Za-z0-9]+$")]
    private static partial Regex IbanPattern();

    public async Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        List<BankAccount> accounts = await context.BankAccounts.AsNoTracking().ToListAsync(cancellationToken);
        List<BankCard> cards = await context.BankCards.AsNoTracking().ToListAsync(cancellationToken);

        return [.. accounts.OrderBy(a => a.SortOrder).ThenBy(a => a.CreatedAt).Select(a => a.ToDto(cards))];
    }

    public async Task<BankAccountDto> CreateAccountAsync(BankAccountInput input, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        BankAccount account = new() { CreatedAt = time.GetUtcNow().UtcDateTime };
        Apply(account, input);
        int? lastOrder = await context.BankAccounts.Select(a => (int?)a.SortOrder).MaxAsync(cancellationToken);
        account.SortOrder = (lastOrder ?? -1) + 1;

        context.BankAccounts.Add(account);
        await context.SaveChangesAsync(cancellationToken);

        return account.ToDto([]);
    }

    public async Task<BankAccountDto> UpdateAccountAsync(Guid id, BankAccountInput input, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        BankAccount account = await FindAccountAsync(context, id, cancellationToken);

        Apply(account, input);
        await context.SaveChangesAsync(cancellationToken);

        List<BankCard> cards = await context.BankCards.AsNoTracking().Where(c => c.AccountId == id).ToListAsync(cancellationToken);
        return account.ToDto(cards);
    }

    public async Task DeleteAccountAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        BankAccount account = await FindAccountAsync(context, id, cancellationToken);

        await context.IncomeEntries.Where(e => e.AccountId == id).ExecuteUpdateAsync(u => u.SetProperty(e => e.AccountId, (Guid?)null), cancellationToken);
        await context.BankCards.Where(c => c.AccountId == id).ExecuteDeleteAsync(cancellationToken);
        await context.BalanceSnapshots.Where(s => s.AccountId == id).ExecuteDeleteAsync(cancellationToken);
        context.BankAccounts.Remove(account);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task ReorderAccountsAsync(IReadOnlyList<Guid> accountIds, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        List<BankAccount> accounts = await context.BankAccounts.ToListAsync(cancellationToken);
        List<BankAccount> ordered = [.. accountIds.Distinct().Select(id => accounts.FirstOrDefault(a => a.Id == id)).OfType<BankAccount>()];
        ordered.AddRange(accounts.Except(ordered).OrderBy(a => a.SortOrder).ThenBy(a => a.CreatedAt));

        for (int index = 0; index < ordered.Count; index++)
        {
            ordered[index].SortOrder = index;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetBankNamesAsync(CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        List<string> names = await context.BankAccounts.AsNoTracking().Where(a => a.Bank != string.Empty).Select(a => a.Bank).ToListAsync(cancellationToken);

        return [.. names.Distinct(StringComparer.CurrentCultureIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).Take(MaxBankSuggestions)];
    }

    public async Task<BankCardDto> CreateCardAsync(Guid accountId, BankCardInput input, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        await FindAccountAsync(context, accountId, cancellationToken);
        BankCard card = new() { AccountId = accountId, CreatedAt = time.GetUtcNow().UtcDateTime };
        Apply(card, input);

        context.BankCards.Add(card);
        await context.SaveChangesAsync(cancellationToken);

        return card.ToDto();
    }

    public async Task<BankCardDto> UpdateCardAsync(Guid id, BankCardInput input, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        BankCard card = await context.BankCards.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Card {id} was not found.");

        Apply(card, input);
        await context.SaveChangesAsync(cancellationToken);

        return card.ToDto();
    }

    public async Task DeleteCardAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        BankCard card = await context.BankCards.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Card {id} was not found.");

        context.BankCards.Remove(card);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BalanceSnapshotDto>> GetSnapshotsAsync(Guid? accountId = null, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        IQueryable<BalanceSnapshot> query = context.BalanceSnapshots.AsNoTracking();

        if (accountId is { } id)
        {
            query = query.Where(s => s.AccountId == id);
        }

        List<BalanceSnapshot> snapshots = await query.ToListAsync(cancellationToken);
        return [.. snapshots.OrderBy(s => s.Date).Select(s => s.ToDto())];
    }

    public async Task<BalanceSnapshotDto> RecordSnapshotAsync(Guid accountId, BalanceSnapshotInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        await FindAccountAsync(context, accountId, cancellationToken);

        BalanceSnapshot? snapshot = await context.BalanceSnapshots.FirstOrDefaultAsync(s => s.AccountId == accountId && s.Date == input.Date, cancellationToken);

        if (snapshot is null)
        {
            snapshot = new BalanceSnapshot { AccountId = accountId, CreatedAt = time.GetUtcNow().UtcDateTime };
            context.BalanceSnapshots.Add(snapshot);
        }

        Apply(snapshot, input);
        await context.SaveChangesAsync(cancellationToken);

        return snapshot.ToDto();
    }

    public async Task<BalanceSnapshotDto> UpdateSnapshotAsync(Guid id, BalanceSnapshotInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        BalanceSnapshot snapshot = await context.BalanceSnapshots.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Balance {id} was not found.");

        if (input.Date != snapshot.Date && await context.BalanceSnapshots.AnyAsync(s => s.AccountId == snapshot.AccountId && s.Date == input.Date && s.Id != id, cancellationToken))
        {
            throw new ArgumentException("There is already a balance on that date.");
        }

        Apply(snapshot, input);
        await context.SaveChangesAsync(cancellationToken);

        return snapshot.ToDto();
    }

    public async Task DeleteSnapshotAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        BalanceSnapshot snapshot = await context.BalanceSnapshots.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Balance {id} was not found.");

        context.BalanceSnapshots.Remove(snapshot);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<IncomeEntryDto>> GetLinkedEntriesAsync(Guid? accountId = null, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        IQueryable<IncomeEntry> query = context.IncomeEntries.AsNoTracking().Where(e => e.AccountId != null && e.Status == IncomeEntryStatus.Earned);

        if (accountId is { } id)
        {
            query = query.Where(e => e.AccountId == id);
        }

        List<IncomeEntry> entries = await query.ToListAsync(cancellationToken);
        return [.. entries.OrderByDescending(e => e.ReceivedOn ?? e.Date).ThenByDescending(e => e.CreatedAt).Select(e => e.ToDto())];
    }

    private static async Task<BankAccount> FindAccountAsync(AgenderDbContext context, Guid id, CancellationToken cancellationToken) =>
        await context.BankAccounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Bank account {id} was not found.");

    private static void Apply(BankAccount account, BankAccountInput input)
    {
        string name = input.Name?.Trim() ?? string.Empty;
        string bank = input.Bank?.Trim() ?? string.Empty;
        string emoji = input.Emoji?.Trim() ?? string.Empty;
        string note = input.Note?.Trim() ?? string.Empty;
        string? iban = string.IsNullOrWhiteSpace(input.Iban) ? null : input.Iban.Replace(" ", string.Empty).ToUpperInvariant();

        if (name.Length is 0 or > BankAccount.NameMaxLength)
        {
            throw new ArgumentException($"The account name must have 1 to {BankAccount.NameMaxLength} characters.");
        }

        if (bank.Length > BankAccount.BankMaxLength)
        {
            throw new ArgumentException($"The bank name exceeds {BankAccount.BankMaxLength} characters.");
        }

        if (emoji.Length > BankAccount.EmojiMaxLength)
        {
            throw new ArgumentException($"The emoji exceeds {BankAccount.EmojiMaxLength} characters.");
        }

        if (note.Length > BankAccount.NoteMaxLength)
        {
            throw new ArgumentException($"The note exceeds {BankAccount.NoteMaxLength} characters.");
        }

        if (!Enum.IsDefined(input.Type) || !Enum.IsDefined(input.Currency) || !Enum.IsDefined(input.Color))
        {
            throw new ArgumentException("The type, currency or color is not valid.");
        }

        if (!ColorHex.IsValid(input.CustomColor))
        {
            throw new ArgumentException("The color must be in the #RRGGBB format.");
        }

        if (iban is not null && (iban.Length > BankAccount.IbanMaxLength || !IbanPattern().IsMatch(iban)))
        {
            throw new ArgumentException("The IBAN is not valid.");
        }

        if (input.CreditLimit is { } limit && (!BankAccountTypes.IsCredit(input.Type) || limit < 0 || limit > BankAccount.MaxAmount))
        {
            throw new ArgumentException("The credit limit only applies to credit cards and must be positive.");
        }

        account.Name = name;
        account.Bank = bank;
        account.Type = input.Type;
        account.Currency = input.Currency;
        account.Emoji = emoji;
        account.Color = input.Color;
        account.CustomColor = input.CustomColor;
        account.Iban = iban;
        account.CreditLimit = input.CreditLimit is { } value ? Math.Round(value, 2) : null;
        account.Note = note;
        account.IsArchived = input.IsArchived;
    }

    private static void Apply(BankCard card, BankCardInput input)
    {
        string label = input.Label?.Trim() ?? string.Empty;
        string last4 = input.Last4?.Trim() ?? string.Empty;
        string note = input.Note?.Trim() ?? string.Empty;

        if (label.Length > BankCard.LabelMaxLength)
        {
            throw new ArgumentException($"The card name exceeds {BankCard.LabelMaxLength} characters.");
        }

        if (!Last4Pattern().IsMatch(last4))
        {
            throw new ArgumentException("Only the last 4 digits of the card are stored.");
        }

        if (note.Length > BankCard.NoteMaxLength)
        {
            throw new ArgumentException($"The note exceeds {BankCard.NoteMaxLength} characters.");
        }

        if ((input.ExpiryMonth is null) != (input.ExpiryYear is null)
            || input.ExpiryMonth is < 1 or > 12
            || input.ExpiryYear is < 2000 or > 2100)
        {
            throw new ArgumentException("The expiry date is not valid.");
        }

        card.Label = label;
        card.Last4 = last4;
        card.ExpiryMonth = input.ExpiryMonth;
        card.ExpiryYear = input.ExpiryYear;
        card.Note = note;
    }

    private static void Validate(BalanceSnapshotInput input)
    {
        if (Math.Abs(input.Amount) > BankAccount.MaxAmount)
        {
            throw new ArgumentException("The balance is out of limits.");
        }

        if ((input.Note?.Trim().Length ?? 0) > BalanceSnapshot.NoteMaxLength)
        {
            throw new ArgumentException($"The note exceeds {BalanceSnapshot.NoteMaxLength} characters.");
        }
    }

    private static void Apply(BalanceSnapshot snapshot, BalanceSnapshotInput input)
    {
        snapshot.Date = input.Date;
        snapshot.Amount = Math.Round(input.Amount, 2);
        snapshot.Note = input.Note?.Trim() ?? string.Empty;
    }
}
