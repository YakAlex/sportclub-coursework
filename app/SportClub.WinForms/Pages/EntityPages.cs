using SportClub.Core;
using SportClub.Core.Services;
using SportClub.Data.Entities;
using SportClub.WinForms.Forms;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms.Pages;

// Сторінки CRUD для кожної сутності.

public sealed class MembersPage : EntityPage<MemberRow>
{
    private readonly TextBox _name, _phone;
    private readonly ComboBox _gender, _state;
    private readonly NumericUpDown _ageFrom, _ageTo;

    public MembersPage(SportClubServices s) : base(s, "Клієнти", "клієнта")
    {
        _name = FilterText("ПІБ (частково)", 200, "прізвище, ім'я…");
        _phone = FilterText("Телефон", 130, "цифри номера");
        _gender = FilterCombo("Стать", Labels.Options<Gender>(g => g.Ua()).Select(x => new KeyValuePair<Gender?, string>(x.Key, x.Value)), 110);
        _ageFrom = FilterNumber("Вік від", 100);
        _ageTo = FilterNumber("до", 100);
        _state = FilterCombo("Абонемент", new[]
        {
            new KeyValuePair<MemberMembershipFilter?, string>(MemberMembershipFilter.WithActive, "з чинним абонементом"),
            new(MemberMembershipFilter.WithoutActive, "без чинного абонемента"),
            new(MemberMembershipFilter.WithDebt, "мають борг"),
        }, 190);
        FilterButtons();
        AddToolSeparator();
        AddTool("Продати абонемент", null, (_, _) => SellMembership());
    }

    protected override string? FillColumn => "Email";

    protected override List<MemberRow> LoadRows() => S.Members.Search(new MemberFilter
    {
        Name = _name.Text, Phone = _phone.Text, Gender = ComboValue<Gender>(_gender), AgeFrom = NumberValue(_ageFrom), AgeTo = NumberValue(_ageTo),
        Membership = ComboValue<MemberMembershipFilter>(_state) ?? MemberMembershipFilter.All,
    });

    protected override int RowId(MemberRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new MemberForm(S, id);
    protected override void DeleteEntity(int id) => S.Members.Delete(id);
    protected override string DeleteQuestion(MemberRow r) => $"Видалити клієнта «{r.FullName}»?";
    protected override string? Summary(IReadOnlyList<MemberRow> rows) => $"з боргом: {rows.Count(r => r.Debt > 0)}, сума боргів: {rows.Sum(r => r.Debt):N2} грн";

    protected override void StyleRow(DataGridViewRow g, MemberRow r)
    {
        if (r.Debt > 0) g.Cells["Debt"].Style.ForeColor = Theme.ErrorText;
        if (r.ActiveMembership == "—") g.Cells["ActiveMembership"].Style.ForeColor = Theme.Muted;
    }

    public override void ApplyDemoSearch()
    {
        _gender.SelectedValue = Gender.F; _ageFrom.Value = 18; _ageTo.Value = 35;
        _state.SelectedValue = MemberMembershipFilter.WithActive;
    }

    private void SellMembership()
    {
        if (SelectedId() is not { } id) { Dialogs.Info(FindForm(), "Оберіть клієнта в таблиці."); return; }
        Safe(() =>
        {
            using var f = new MembershipForm(S, null, id);
            if (f.ShowDialog(FindForm()) == DialogResult.OK) RefreshData();
        });
    }
}

public sealed class TrainersPage : EntityPage<TrainerRow>
{
    private readonly TextBox _name, _spec;
    private readonly CheckBox _active;

    public TrainersPage(SportClubServices s) : base(s, "Тренери", "тренера")
    {
        _name = FilterText("ПІБ (частково)", 200);
        _spec = FilterText("Спеціалізація", 180, "йога, бокс…");
        _active = FilterCheck("Лише ті, що працюють");
        FilterButtons();
    }

    protected override string? FillColumn => "Specialization";
    protected override string[] HiddenColumns => ["Email"];
    protected override List<TrainerRow> LoadRows() => S.Trainers.Search(new TrainerFilter { Name = _name.Text, Specialization = _spec.Text, OnlyActive = _active.Checked });
    protected override int RowId(TrainerRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new TrainerForm(S, id);
    protected override void DeleteEntity(int id) => S.Trainers.Delete(id);
    protected override string DeleteQuestion(TrainerRow r) => $"Видалити тренера «{r.FullName}»?";
    protected override void StyleRow(DataGridViewRow g, TrainerRow r)
    {
        if (r.Active == "ні") g.DefaultCellStyle.ForeColor = Theme.Muted;
    }
}

public sealed class HallsPage : EntityPage<HallRow>
{
    private readonly TextBox _name;
    private readonly NumericUpDown _min;

    public HallsPage(SportClubServices s) : base(s, "Зали", "зал")
    {
        _name = FilterText("Назва (частково)", 220);
        _min = FilterNumber("Місткість від", 200, 80);
        FilterButtons();
    }

    protected override string? FillColumn => "Name";
    protected override List<HallRow> LoadRows() => S.Halls.Search(new HallFilter { Name = _name.Text, MinCapacity = NumberValue(_min) });
    protected override int RowId(HallRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new HallForm(S, id);
    protected override void DeleteEntity(int id) => S.Halls.Delete(id);
    protected override string DeleteQuestion(HallRow r) => $"Видалити зал «{r.Name}»?";
    protected override string? Summary(IReadOnlyList<HallRow> rows) => $"загальна місткість: {rows.Sum(r => r.Capacity)} осіб, площа: {rows.Sum(r => r.Area):N1} м²";
}

public sealed class ActivitiesPage : EntityPage<ActivityRow>
{
    private readonly TextBox _name;
    private readonly ComboBox _level;

    public ActivitiesPage(SportClubServices s) : base(s, "Види занять", "вид заняття")
    {
        _name = FilterText("Назва або опис", 220);
        _level = FilterCombo("Рівень", Labels.Options<ActivityLevel>(l => l.Ua()).Select(x => new KeyValuePair<ActivityLevel?, string>(x.Key, x.Value)), 150);
        FilterButtons();
    }

    protected override string? FillColumn => "Description";
    protected override List<ActivityRow> LoadRows() => S.Activities.Search(new ActivityFilter { Name = _name.Text, Level = ComboValue<ActivityLevel>(_level) });
    protected override int RowId(ActivityRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new ActivityForm(S, id);
    protected override void DeleteEntity(int id) => S.Activities.Delete(id);
    protected override string DeleteQuestion(ActivityRow r) => $"Видалити вид заняття «{r.Name}»?";
}

public sealed class MembershipTypesPage : EntityPage<MembershipTypeRow>
{
    private readonly TextBox _name;
    private readonly CheckBox _active;

    public MembershipTypesPage(SportClubServices s) : base(s, "Типи абонементів", "тип абонемента")
    {
        _name = FilterText("Назва (частково)", 220);
        _active = FilterCheck("Лише в продажу");
        FilterButtons();
    }

    protected override string? FillColumn => "Name";
    protected override List<MembershipTypeRow> LoadRows() => S.Types.Search(new MembershipTypeFilter { Name = _name.Text, OnlyActive = _active.Checked });
    protected override int RowId(MembershipTypeRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new MembershipTypeForm(S, id);
    protected override void DeleteEntity(int id) => S.Types.Delete(id);
    protected override string DeleteQuestion(MembershipTypeRow r) => $"Видалити тип абонемента «{r.Name}»?";
    protected override void StyleRow(DataGridViewRow g, MembershipTypeRow r)
    {
        if (r.Active == "ні") g.DefaultCellStyle.ForeColor = Theme.Muted;
    }
}

public sealed class MembershipsPage : EntityPage<MembershipRow>
{
    private readonly TextBox _member;
    private readonly ComboBox _type, _state;
    private readonly CheckBox _debt;

    public MembershipsPage(SportClubServices s) : base(s, "Абонементи", "абонемент")
    {
        _member = FilterText("Клієнт (ПІБ або телефон)", 220);
        _type = FilterLookup("Тип абонемента", s.Types.Lookup(), 210);
        _state = FilterCombo("Стан на сьогодні", Labels.Options<MembershipState>(x => x.Ua()).Select(x => new KeyValuePair<MembershipState?, string>(x.Key, x.Value)), 160);
        _debt = FilterCheck("Лише з боргом");
        FilterButtons();
        AddToolSeparator();
        AddTool("₴ Прийняти оплату", null, (_, _) => Pay());
        AddTool("❄ Заморозити", null, (_, _) => Freeze());
    }

    protected override string? FillColumn => "Type";
    protected override string[] HiddenColumns => ["Phone"];
    protected override List<MembershipRow> LoadRows() => S.Memberships.Search(new MembershipFilter
    { Member = _member.Text, TypeId = ComboValue<int>(_type), State = ComboValue<MembershipState>(_state), OnlyWithDebt = _debt.Checked });
    protected override int RowId(MembershipRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new MembershipForm(S, id);
    protected override void DeleteEntity(int id) => S.Memberships.Delete(id);
    protected override string DeleteQuestion(MembershipRow r) => $"Видалити абонемент «{r.Type}» клієнта {r.Member}?";
    protected override string? Summary(IReadOnlyList<MembershipRow> rows) =>
        $"сума продажів: {rows.Sum(r => r.Price):N2} грн, сплачено: {rows.Sum(r => r.Paid):N2} грн, борг: {rows.Sum(r => r.Debt):N2} грн";

    protected override void StyleRow(DataGridViewRow g, MembershipRow r)
    {
        if (r.Debt > 0) g.Cells["Debt"].Style.ForeColor = Theme.ErrorText;
        g.Cells["State"].Style.ForeColor = r.State switch
        {
            "Активний" => Theme.Ok, "Заморожений" => Theme.Accent, "Скасований" or "Завершений" => Theme.Muted, _ => Color.DarkOrange,
        };
    }

    public override void ApplyDemoSearch()
    {
        _state.SelectedValue = MembershipState.Active; _debt.Checked = true;
    }

    private void Pay()
    {
        if (SelectedId() is not { } id) { Dialogs.Info(FindForm(), "Оберіть абонемент у таблиці."); return; }
        Safe(() => { using var f = new PaymentForm(S, null, id); if (f.ShowDialog(FindForm()) == DialogResult.OK) RefreshData(); });
    }

    private void Freeze()
    {
        if (SelectedId() is not { } id) { Dialogs.Info(FindForm(), "Оберіть абонемент у таблиці."); return; }
        Safe(() => { using var f = new FreezeForm(S, null, id); if (f.ShowDialog(FindForm()) == DialogResult.OK) RefreshData(); });
    }
}

public sealed class FreezesPage : EntityPage<FreezeRow>
{
    private readonly TextBox _member;
    private readonly CheckBox _current;

    public FreezesPage(SportClubServices s) : base(s, "Заморожування абонементів", "заморожування")
    {
        _member = FilterText("Клієнт (ПІБ)", 220);
        _current = FilterCheck("Лише поточні та майбутні");
        FilterButtons();
    }

    protected override string? FillColumn => "Reason";
    protected override List<FreezeRow> LoadRows() => S.Freezes.Search(new FreezeFilter { Member = _member.Text, OnlyCurrentAndFuture = _current.Checked });
    protected override int RowId(FreezeRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new FreezeForm(S, id);
    protected override void DeleteEntity(int id) => S.Freezes.Delete(id);
    protected override string DeleteQuestion(FreezeRow r) =>
        $"Скасувати заморожування {r.StartDate:dd.MM.yyyy}–{r.EndDate:dd.MM.yyyy} ({r.Member})? Термін дії абонемента буде скорочено на {r.Days} дн.";
}

public sealed class PaymentsPage : EntityPage<PaymentRow>
{
    private readonly DateTimePicker _from, _to;
    private readonly ComboBox _method;
    private readonly TextBox _member;

    public PaymentsPage(SportClubServices s) : base(s, "Оплати", "оплату")
    {
        var today = s.Clock.Today;
        _from = FilterDate("Дата з", new DateOnly(today.Year, today.Month, 1).AddMonths(-1));
        _to = FilterDate("по", today);
        _method = FilterCombo("Спосіб оплати", Labels.Options<PaymentMethod>(m => m.Ua()).Select(x => new KeyValuePair<PaymentMethod?, string>(x.Key, x.Value)), 130);
        _member = FilterText("Клієнт (ПІБ)", 200);
        FilterButtons();
    }

    protected override string? FillColumn => "Membership";
    protected override List<PaymentRow> LoadRows() => S.Payments.Search(new PaymentFilter
    { From = DateValue(_from), To = DateValue(_to), Method = ComboValue<PaymentMethod>(_method), Member = _member.Text });
    protected override int RowId(PaymentRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new PaymentForm(S, id);
    protected override void DeleteEntity(int id) => S.Payments.Delete(id);
    protected override string DeleteQuestion(PaymentRow r) => $"Видалити оплату {r.Amount:N2} грн від {r.PaymentDate:dd.MM.yyyy} ({r.Member})?";
    protected override string? Summary(IReadOnlyList<PaymentRow> rows) =>
        $"сума: {rows.Sum(r => r.Amount):N2} грн (" + string.Join(", ", rows.GroupBy(r => r.Method).Select(g => $"{g.Key.ToLowerInvariant()} {g.Sum(r => r.Amount):N0}")) + ")";
}

public sealed class SchedulePage : EntityPage<ScheduleRow>
{
    private readonly DateTimePicker _from, _to;
    private readonly ComboBox _trainer, _hall, _activity, _level;
    private readonly CheckBox _free;

    public SchedulePage(SportClubServices s) : base(s, "Розклад занять", "заняття")
    {
        var today = s.Clock.Today;
        _from = FilterDate("Дата з", today);
        _to = FilterDate("по", today.AddDays(6));
        _activity = FilterLookup("Вид заняття", s.Activities.Lookup(), 180);
        _trainer = FilterLookup("Тренер", s.Trainers.Lookup(), 170);
        _hall = FilterLookup("Зал", s.Halls.Lookup(), 200);
        _level = FilterCombo("Рівень", Labels.Options<ActivityLevel>(l => l.Ua()).Select(x => new KeyValuePair<ActivityLevel?, string>(x.Key, x.Value)), 120);
        _free = FilterCheck("Лише з вільними місцями");
        FilterButtons();
        AddToolSeparator();
        AddTool("Записати клієнта", null, (_, _) => Book());
    }

    protected override string? FillColumn => "Hall";
    protected override List<ScheduleRow> LoadRows() => S.Schedule.Search(new ScheduleFilter
    {
        From = DateValue(_from), To = DateValue(_to), TrainerId = ComboValue<int>(_trainer), HallId = ComboValue<int>(_hall),
        ActivityId = ComboValue<int>(_activity), Level = ComboValue<ActivityLevel>(_level), OnlyWithFreePlaces = _free.Checked,
    });
    protected override int RowId(ScheduleRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new ScheduleForm(S, id);
    protected override void DeleteEntity(int id) => S.Schedule.Delete(id);
    protected override string DeleteQuestion(ScheduleRow r) =>
        $"Видалити заняття «{r.Activity}» {r.Date:dd.MM.yyyy} {r.Time}?" + (r.Booked > 0 ? $" Разом із ним буде видалено {r.Booked} запис(ів) клієнтів (ON DELETE CASCADE)." : "");
    protected override string? Summary(IReadOnlyList<ScheduleRow> rows) =>
        rows.Count == 0 ? null : $"місць: {rows.Sum(r => r.MaxParticipants)}, записано: {rows.Sum(r => r.Booked)}, заповненість: {100.0 * rows.Sum(r => r.Booked) / Math.Max(1, rows.Sum(r => r.MaxParticipants)):0.0} %";

    protected override void StyleRow(DataGridViewRow g, ScheduleRow r)
    {
        g.Cells["Free"].Style.ForeColor = r.Free == 0 ? Theme.ErrorText : Theme.Ok;
        g.Cells["Free"].Style.Font = Theme.Bold;
    }

    public override void ApplyDemoSearch()
    {
        _to.Value = _from.Value.AddDays(13);
        _level.SelectedValue = ActivityLevel.All;
        _free.Checked = true;
    }

    private void Book()
    {
        if (SelectedId() is not { } id) { Dialogs.Info(FindForm(), "Оберіть заняття в таблиці."); return; }
        Safe(() => { using var f = new BookingForm(S, null, id); if (f.ShowDialog(FindForm()) == DialogResult.OK) RefreshData(); });
    }
}

public sealed class BookingsPage : EntityPage<BookingRow>
{
    private readonly DateTimePicker _from, _to;
    private readonly TextBox _member;
    private readonly ComboBox _activity, _status;

    public BookingsPage(SportClubServices s) : base(s, "Бронювання та відвідування", "запис")
    {
        var today = s.Clock.Today;
        _from = FilterDate("Заняття з", today.AddDays(-1));
        _to = FilterDate("по", today.AddDays(3));
        _member = FilterText("Клієнт (ПІБ або телефон)", 200);
        _activity = FilterLookup("Вид заняття", s.Activities.Lookup(), 180);
        _status = FilterCombo("Статус", Labels.Options<BookingStatus>(x => x.Ua()).Select(x => new KeyValuePair<BookingStatus?, string>(x.Key, x.Value)), 130);
        FilterButtons();
        AddToolSeparator();
        AddTool("✔ Відвідав", null, (_, _) => ChangeStatus(BookingStatus.Attended));
        AddTool("✘ Не прийшов", null, (_, _) => ChangeStatus(BookingStatus.NoShow));
        AddTool("Скасувати запис", null, (_, _) => ChangeStatus(BookingStatus.Cancelled));
    }

    protected override string? FillColumn => "Member";
    protected override List<BookingRow> LoadRows() => S.Bookings.Search(new BookingFilter
    { From = DateValue(_from), To = DateValue(_to), Member = _member.Text, ActivityId = ComboValue<int>(_activity), Status = ComboValue<BookingStatus>(_status) });
    protected override int RowId(BookingRow r) => r.Id;
    public override EditForm CreateForm(int? id) => new BookingForm(S, id);
    protected override void DeleteEntity(int id) => S.Bookings.Delete(id);
    protected override string DeleteQuestion(BookingRow r) => $"Видалити запис клієнта {r.Member} на «{r.Activity}» {r.ClassTime:dd.MM.yyyy HH:mm}?";
    protected override string? Summary(IReadOnlyList<BookingRow> rows) =>
        string.Join(", ", rows.GroupBy(r => r.Status).OrderByDescending(g => g.Count()).Select(g => $"{g.Key.ToLowerInvariant()}: {g.Count()}"));

    protected override void StyleRow(DataGridViewRow g, BookingRow r)
    {
        g.Cells["Status"].Style.ForeColor = r.Status switch
        {
            "Відвідав" => Theme.Ok, "Не прийшов" => Theme.ErrorText, "Скасовано" => Theme.Muted, _ => Theme.Accent,
        };
    }

    public void ChangeStatus(BookingStatus status)
    {
        if (SelectedId() is not { } id) { Dialogs.Info(FindForm(), "Оберіть запис у таблиці."); return; }
        Safe(() => { S.Bookings.SetStatus(id, status); RefreshData(); SetStatus($"Статус запису №{id}: {status.Ua()}."); });
    }
}
