# Banks (Accounts and Cards) – Design

Approved by the user on 2026-12-14.

## Goal
A new "Bancos" area where the user keeps every bank account and card organised in one place, records balances by hand, and sees which Work income went to which account. Per user, not shared with the household. Separate from Casa > Finanças (no link to `SavingsAccount`, no import).

## Decisions
- Scope: inventory of accounts and cards + manually recorded balances. No statements, no outflows, no automatic exchange rates, no PDF.
- Everything is an account with a type (checking, savings, credit card, meal card, prepaid, brokerage, cash, other). Cards are "card records" inside an account.
- Each account has its own currency (reuses `IncomeCurrency`).
- The balance is never computed: an account shows its last recorded balance and, below it, "+X received from Work since then".
- Every Work entry that becomes Earned asks which account the money went to.

## Data model (per user, `ConfigureOwnership`)
- `BankAccount`: `Id`, `Name` (≤ 80), `Bank` (≤ 60), `Type` (`BankAccountType`, stored as string), `Currency` (`IncomeCurrency`, string), `Emoji` (≤ 16), `Color` (`EntryColor`), `CustomColor` (`#RRGGBB`), `Iban` (≤ 34, optional), `CreditLimit` (credit type only), `Note` (≤ 500), `IsArchived`, `SortOrder`, `CreatedAt`.
- `BankCard`: `Id`, `AccountId` (FK, cascade), `Label` (≤ 60), `Last4` (exactly 4 digits), `ExpiryMonth`, `ExpiryYear` (optional, both or none), `Note` (≤ 300), `CreatedAt`. Never store the full number, CVV or PIN.
- `BalanceSnapshot`: `Id`, `AccountId` (FK, cascade), `Date`, `Amount`, `Note` (≤ 300), `CreatedAt`. Unique `(UserId, AccountId, Date)`: recording again on the same day replaces it. For credit cards the amount is the debt, entered as a positive number.
- `IncomeEntry.AccountId` (nullable FK to `BankAccount`, `SetNull`). Existing entries stay null.
- Migration `AddBanks`.

## Rules
- Shown balance = last snapshot; "+X since then" = sum of Earned entries linked to the account with `Date > snapshot.Date` (same day is considered already in the balance). With no snapshot: "Sem saldo registado" and the total ever received.
- Value counted for X: source currency = account currency → `Amount`; account in EUR and foreign source → `ConvertedAmount`; not converted yet → not summed, listed as a warning.
- Eligible destination accounts for an entry: not archived, not credit card, currency equal to the source currency or EUR.
- Net worth: sum of last snapshots per currency, credit cards subtract, archived accounts excluded.
- Net worth history: monthly (last 12 months), EUR only; each account carries its last snapshot up to each month end.
- Deleting an account: confirmation says how many Work entries lose the link and suggests archiving; its cards and snapshots are deleted; linked entries get `AccountId = null`.
- A card expiring within 2 months is flagged.

## Work integration
- The account is asked whenever an entry becomes Earned: quick-add with status Ganho (an "Conta" select), "Aprovar" on a pending entry (small popover "Para que conta foi?"), and the edit form when the status is Ganho.
- Pre-selection: the last account used in that source.
- Required when at least one eligible account exists; with none, the UI says "Ainda não tens contas", links to Bancos and allows saving without an account.
- When an entry leaves Earned, the link is cleared (service rule).
- `AccountId` travels with the entry everywhere the page rebuilds `IncomeEntryInput`: create, edit, restore after delete, approve/reject, week conversion and its undo, revert status.
- The service validates: account exists and belongs to the user, not archived (unless unchanged), not credit, currency valid for the source. Requiring the account is a UI rule only.
- Earned entries with an account show a small chip with the account emoji and name.

## Services
- `IBankService` (Shared) with DTOs in `Contracts/BankDtos.cs`: accounts (get, create, update, delete, reorder, bank name suggestions), cards (create, update, delete), snapshots (get by account or all, record with same-day upsert, update, delete), linked income per account. All take `CancellationToken`.
- `BankService` (Infrastructure, EF), validation via `ArgumentException`, `NotFoundException` for missing rows.
- `ApiBankService` (MAUI) over HTTP.
- `IIncomeService.GetLastAccountAsync(sourceId)`.
- `BankLedger` (Shared/Reports, pure): current balance, received since, net worth, net worth history, eligible accounts, card expiry.

## API (`/api/banks`, authorized)
- `GET/POST /accounts`, `PUT/DELETE /accounts/{id}`, `PUT /accounts/order`, `GET /accounts/names`.
- `POST /accounts/{id}/cards`, `PUT/DELETE /cards/{id}`.
- `GET /snapshots?accountId`, `POST /accounts/{id}/snapshots`, `PUT/DELETE /snapshots/{id}`.
- `GET /accounts/{id}/income`.
- `GET /api/income/sources/{id}/last-account`.
- FluentValidation on inputs; errors as ProblemDetails via the existing handler.

## UI
- Nav: "Bancos" (`/bancos`) between Trabalho and Relatórios, new `Bank` icon.
- `/bancos`: KPIs (net worth EUR, received from Work since the last balances, credit card debt, oldest balance update), other-currency subtotals, 12-month net worth line, accounts grouped by bank (emoji, name, type, last balance and date, "+X desde então", expiring card chip), reorder with up/down buttons, archived accounts in a collapsed section, "+ Nova conta".
- `/bancos/conta/{id}`: header with ⋯ actions (edit, delete), balance block with "Registar saldo" (date, amount prefilled with last balance + X, note), details (masked IBAN with show/copy, credit limit, note), cards list with inline add/edit/delete, balance history (line chart + table with difference, edit/delete with undo), income received from Work (entries after the last balance highlighted, unconverted flagged).
- Account editor modal: name, bank (suggestions), type, currency, emoji, color, IBAN, credit limit (credit only), note, archive.

## Testing
Tests are written; they are run only when the user asks.
- `BankLedger`: strictly-after "since", currency rule, credit subtracts, monthly carry-forward, archived excluded, eligible accounts.
- `BankService` against SQLite: CRUD, same-day snapshot upsert, user isolation, cascades, `SetNull` on income entries.
- `IncomeService`: invalid/archived/credit/foreign-user account rejected, link cleared when leaving Earned, last account.
- API tests for `/api/banks`.
