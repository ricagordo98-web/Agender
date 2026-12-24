using Agender.Infrastructure.Google;
using Agender.Shared.Contracts;
using Agender.Shared.Domain;
using FluentValidation;

namespace Agender.Web.Api;

public class TimeEntryDtoValidator : AbstractValidator<TimeEntryDto>
{
    public TimeEntryDtoValidator()
    {
        RuleFor(e => e.StartMinute).InclusiveBetween(0, TimeSlot.MinutesPerDay - 1);
        RuleFor(e => e.EndMinute).InclusiveBetween(1, TimeSlot.MinutesPerDay);
        RuleFor(e => e.EndMinute).GreaterThan(e => e.StartMinute).WithMessage("The end must be after the start.");
        RuleFor(e => e.Description).NotNull().MaximumLength(TimeEntry.DescriptionMaxLength);
        RuleFor(e => e.GordianKey).MaximumLength(TimeEntry.GordianKeyMaxLength);
        RuleFor(e => e.Color).IsInEnum();
        RuleFor(e => e.CustomColor).Must(ColorHex.IsValid).WithMessage("The color must be in the #RRGGBB format.");
        RuleFor(e => e.Tags).NotNull().Must(tags => tags.Count <= Tag.MaxPerEntry).WithMessage($"An entry can have at most {Tag.MaxPerEntry} tags.");
        RuleForEach(e => e.Tags).MaximumLength(Tag.NameMaxLength);
    }
}

public class GordianEntryRequestValidator : AbstractValidator<GordianEntryRequest>
{
    public GordianEntryRequestValidator()
    {
        RuleFor(e => e.Key).NotEmpty().MaximumLength(TimeEntry.GordianKeyMaxLength);
        RuleFor(e => e.Title).NotEmpty().MaximumLength(TimeEntry.DescriptionMaxLength);
        RuleFor(e => e.StartedAt).NotEmpty();
        RuleFor(e => e.EndedAt).NotEmpty();
    }
}

public class ProjectDtoValidator : AbstractValidator<ProjectDto>
{
    public ProjectDtoValidator()
    {
        RuleFor(p => p.Name).NotEmpty().MaximumLength(Project.NameMaxLength);
        RuleFor(p => p.ClientName).MaximumLength(Project.ClientNameMaxLength);
        RuleFor(p => p.Color).IsInEnum();
        RuleFor(p => p.CustomColor).Must(ColorHex.IsValid).WithMessage("The color must be in the #RRGGBB format.");
    }
}

public class TaskDtoValidator : AbstractValidator<TaskDto>
{
    public TaskDtoValidator()
    {
        RuleFor(t => t.Title).NotEmpty().MaximumLength(TaskItem.TitleMaxLength);
        RuleFor(t => t.Color).IsInEnum();
        RuleFor(t => t.CustomColor).Must(ColorHex.IsValid).WithMessage("The color must be in the #RRGGBB format.");
    }
}

public class ActiveTimerDtoValidator : AbstractValidator<ActiveTimerDto>
{
    public ActiveTimerDtoValidator()
    {
        RuleFor(t => t.Description).NotNull().MaximumLength(TimeEntry.DescriptionMaxLength);
    }
}

public class GoogleConnectRequestValidator : AbstractValidator<GoogleConnectRequest>
{
    public GoogleConnectRequestValidator()
    {
        RuleFor(r => r.ServiceAccountJson).NotEmpty().MaximumLength(ServiceAccountKey.MaxJsonLength);
        RuleFor(r => r.CalendarId).NotEmpty().MaximumLength(GoogleConnection.CalendarIdMaxLength);
        RuleFor(r => r.WriteCalendarId).MaximumLength(GoogleConnection.CalendarIdMaxLength);
    }
}

public class SaveNoteRequestValidator : AbstractValidator<SaveNoteRequest>
{
    public SaveNoteRequestValidator()
    {
        RuleFor(n => n.Text).NotNull().MaximumLength(DayNote.TextMaxLength);
    }
}

public class ShareRequestValidator : AbstractValidator<ShareRequest>
{
    public ShareRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().MaximumLength(256);
    }
}

public class UserSettingsDtoValidator : AbstractValidator<UserSettingsDto>
{
    public UserSettingsDtoValidator()
    {
        RuleFor(s => s.SnapMinutes).Must(UserSettings.SnapOptions.Contains);
        RuleFor(s => s.DefaultEntryMinutes).Must(UserSettings.EntryDurationOptions.Contains);
        RuleFor(s => s.StartScrollMinute).Must(UserSettings.StartScrollOptions.Contains);
        RuleFor(s => s.TimerRoundingMinutes).Must(UserSettings.TimerRoundingOptions.Contains);
        RuleFor(s => s.CasaTabs).MaximumLength(UserSettings.CasaTabsMaxLength);
        RuleFor(s => s.TradesName).MaximumLength(UserSettings.TradesNameMaxLength);
        RuleFor(s => s.TradesColor).Must(ColorHex.IsValid).WithMessage("The color must be in the #RRGGBB format.");
        RuleFor(s => s.WorkTabs).MaximumLength(UserSettings.WorkTabsMaxLength);
    }
}

public class AgendaDtoValidator : AbstractValidator<AgendaDto>
{
    public AgendaDtoValidator()
    {
        RuleFor(a => a.Name).NotEmpty().MaximumLength(Agenda.NameMaxLength);
        RuleFor(a => a.Color).IsInEnum();
        RuleFor(a => a.CustomColor).Must(ColorHex.IsValid).WithMessage("The color must be in the #RRGGBB format.");
    }
}

public class IncomeSourceInputValidator : AbstractValidator<IncomeSourceInput>
{
    public IncomeSourceInputValidator()
    {
        RuleFor(s => s.Name).NotEmpty().MaximumLength(IncomeSource.NameMaxLength);
        RuleFor(s => s.Emoji).NotNull().MaximumLength(IncomeSource.EmojiMaxLength);
        RuleFor(s => s.Color).IsInEnum();
        RuleFor(s => s.CustomColor).Must(ColorHex.IsValid).WithMessage("The color must be in the #RRGGBB format.");
        RuleFor(s => s.Currency).IsInEnum();
        RuleFor(s => s.MinimumWithdrawal).GreaterThan(0).LessThanOrEqualTo(IncomeEntry.MaxAmount).When(s => s.MinimumWithdrawal is not null);
    }
}

public class WithdrawalInputValidator : AbstractValidator<WithdrawalInput>
{
    public WithdrawalInputValidator()
    {
        RuleFor(w => w.Amount).GreaterThan(0).LessThanOrEqualTo(IncomeEntry.MaxAmount);
        RuleFor(w => w.ConvertedAmount).GreaterThan(0).LessThanOrEqualTo(IncomeEntry.MaxAmount).When(w => w.ConvertedAmount is not null);
    }
}

public class IncomeEntryInputValidator : AbstractValidator<IncomeEntryInput>
{
    public IncomeEntryInputValidator()
    {
        RuleFor(e => e.SourceId).NotEmpty();
        RuleFor(e => e.Amount).NotEqual(0).InclusiveBetween(-IncomeEntry.MaxAmount, IncomeEntry.MaxAmount);
        RuleFor(e => e.ConvertedAmount).NotEqual(0).InclusiveBetween(-IncomeEntry.MaxAmount, IncomeEntry.MaxAmount).When(e => e.ConvertedAmount is not null);
        RuleFor(e => e.Platform).NotNull().MaximumLength(IncomeEntry.PlatformMaxLength);
        RuleFor(e => e.Note).NotNull().MaximumLength(IncomeEntry.NoteMaxLength);
        RuleFor(e => e.Status).IsInEnum();
    }
}

public class BankAccountInputValidator : AbstractValidator<BankAccountInput>
{
    public BankAccountInputValidator()
    {
        RuleFor(a => a.Name).NotEmpty().MaximumLength(BankAccount.NameMaxLength);
        RuleFor(a => a.Bank).NotNull().MaximumLength(BankAccount.BankMaxLength);
        RuleFor(a => a.Emoji).NotNull().MaximumLength(BankAccount.EmojiMaxLength);
        RuleFor(a => a.Note).NotNull().MaximumLength(BankAccount.NoteMaxLength);
        RuleFor(a => a.Iban).MaximumLength(BankAccount.IbanMaxLength + 10);
        RuleFor(a => a.Type).IsInEnum();
        RuleFor(a => a.Currency).IsInEnum();
        RuleFor(a => a.Color).IsInEnum();
        RuleFor(a => a.CustomColor).Must(ColorHex.IsValid).WithMessage("The color must be in the #RRGGBB format.");
        RuleFor(a => a.CreditLimit).InclusiveBetween(0, BankAccount.MaxAmount).When(a => a.CreditLimit is not null);
        RuleFor(a => a.CreditLimit).Null().When(a => !BankAccountTypes.IsCredit(a.Type)).WithMessage("The credit limit only applies to credit cards.");
    }
}

public class BankCardInputValidator : AbstractValidator<BankCardInput>
{
    public BankCardInputValidator()
    {
        RuleFor(c => c.Label).NotNull().MaximumLength(BankCard.LabelMaxLength);
        RuleFor(c => c.Last4).NotNull().Matches("^[0-9]{4}$").WithMessage("Only the last 4 digits of the card are stored.");
        RuleFor(c => c.ExpiryMonth).InclusiveBetween(1, 12).When(c => c.ExpiryMonth is not null);
        RuleFor(c => c.ExpiryYear).InclusiveBetween(2000, 2100).When(c => c.ExpiryYear is not null);
        RuleFor(c => c.Note).NotNull().MaximumLength(BankCard.NoteMaxLength);
    }
}

public class BalanceSnapshotInputValidator : AbstractValidator<BalanceSnapshotInput>
{
    public BalanceSnapshotInputValidator()
    {
        RuleFor(s => s.Amount).InclusiveBetween(-BankAccount.MaxAmount, BankAccount.MaxAmount);
        RuleFor(s => s.Note).NotNull().MaximumLength(BalanceSnapshot.NoteMaxLength);
    }
}
