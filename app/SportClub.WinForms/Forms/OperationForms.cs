using SportClub.Core;
using SportClub.Core.Services;
using SportClub.Data.Entities;

namespace SportClub.WinForms.Forms;

// Форми операцій: продаж абонемента, заморожування, оплата, заняття в розкладі, запис на заняття.

public sealed class MembershipForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly Membership _m;
    private readonly List<MembershipType> _types;
    private readonly ComboBox _member, _type, _status;
    private readonly DateTimePicker _start, _end;
    private readonly NumericUpDown _price;
    private bool _loading;

    public MembershipForm(SportClubServices s, int? id, int? memberId = null) : base(id is null ? "Продаж абонемента" : $"Абонемент №{id}")
    {
        _s = s;
        _m = id is null ? new Membership { StartDate = s.Clock.Today, MemberId = memberId ?? 0 } : s.Memberships.Get(id.Value)!;
        _types = s.Types.All(onlyActive: false);
        var typeItems = _types.Where(t => t.IsActive || t.TypeId == _m.TypeId)
            .Select(t => new LookupItem(t.TypeId, $"{t.Name} — {t.Price:N2} грн, {t.DurationDays} дн." + (t.VisitsLimit is { } v ? $", {v} відвідувань" : ""))).ToList();
        _member = ComboField(nameof(Membership.MemberId), "Клієнт *", s.Members.Lookup());
        _type = ComboField(nameof(Membership.TypeId), "Тип абонемента *", typeItems);
        _start = DateField(nameof(Membership.StartDate), "Дата початку *");
        _end = DateField(nameof(Membership.EndDate), "Дата закінчення *", "dd.MM.yyyy");
        _price = NumberField(nameof(Membership.Price), "Ціна, грн *", -100000, 1_000_000, 2, "Підставляється з тарифу; можна змінити (знижка).");
        _status = ComboField(nameof(Membership.Status), "Статус", Labels.Options<MembershipStatus>(x => x.Ua()).ToList());
        _status.Width = 200;
        _type.SelectedIndexChanged += (_, _) => ApplyType(setPrice: true);
        _start.ValueChanged += (_, _) => ApplyType(setPrice: false);
    }

    private void ApplyType(bool setPrice)
    {
        if (_loading || _types.FirstOrDefault(t => t.TypeId == SelectedId(_type)) is not { } t) return;
        _end.Value = MembershipService.DefaultEnd(t, DateOnly.FromDateTime(_start.Value)).ToDateTime(TimeOnly.MinValue);
        if (setPrice) _price.Value = t.Price;
        Info = $"Тариф «{t.Name}»: {t.DurationDays} днів, " + (t.VisitsLimit is { } v ? $"ліміт {v} відвідувань." : "без обмеження відвідувань.");
    }

    protected override void LoadValues()
    {
        _loading = true;
        SelectId(_member, _m.MemberId);
        if (_m.MembershipId == 0) { _member.SelectedIndex = _m.MemberId == 0 ? -1 : _member.SelectedIndex; _type.SelectedIndex = -1; }
        else SelectId(_type, _m.TypeId);
        _start.Value = _m.StartDate.ToDateTime(TimeOnly.MinValue);
        _end.Value = (_m.EndDate == default ? _m.StartDate.AddDays(29) : _m.EndDate).ToDateTime(TimeOnly.MinValue);
        _price.Value = _m.Price;
        _status.SelectedValue = _m.Status;
        _loading = false;
        if (_m.MembershipId != 0) _member.Enabled = false;
    }

    protected override void ValidateUi(Check c) => c
        .That(_member.SelectedItem is not null, nameof(Membership.MemberId), "Оберіть клієнта.")
        .That(_type.SelectedItem is not null, nameof(Membership.TypeId), "Оберіть тип абонемента.")
        .That(_end.Value.Date > _start.Value.Date, nameof(Membership.EndDate), "Дата закінчення має бути пізнішою за дату початку.")
        .That(_price.Value >= 0, nameof(Membership.Price), "Ціна не може бути від'ємною.");

    protected override void SaveEntity()
    {
        _m.MemberId = SelectedId(_member); _m.TypeId = SelectedId(_type);
        _m.StartDate = DateOnly.FromDateTime(_start.Value); _m.EndDate = DateOnly.FromDateTime(_end.Value);
        _m.Price = _price.Value; _m.Status = SelectedEnum<MembershipStatus>(_status);
        if (_m.MembershipId == 0) _m.MembershipId = _s.Memberships.Create(_m); else _s.Memberships.Update(_m);
    }

    public void SelectMember(int memberId) => SelectId(_member, memberId);
    public void SelectType(int typeId) => SelectId(_type, typeId);
    public void SetStart(DateOnly d) => _start.Value = d.ToDateTime(TimeOnly.MinValue);

    public override void FillDemoInvalid()
    {
        _member.SelectedIndex = -1; _type.SelectedIndex = -1;
        _end.Value = _start.Value.AddDays(-5); _price.Value = -100;
    }
}

public sealed class FreezeForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly MembershipFreeze _f;
    private readonly ComboBox _membership;
    private readonly DateTimePicker _start, _end;
    private readonly TextBox _reason;

    public FreezeForm(SportClubServices s, int? id, int? membershipId = null) : base(id is null ? "Заморожування абонемента" : $"Заморожування №{id}",
        "Одне заморожування — до 30 днів, сумарно на абонемент — не більше 30 днів. Термін дії абонемента автоматично продовжується на кількість днів заморожування.")
    {
        _s = s;
        _f = id is null ? new MembershipFreeze { MembershipId = membershipId ?? 0, StartDate = s.Clock.Today, EndDate = s.Clock.Today.AddDays(6) } : s.Freezes.Get(id.Value)!;
        _membership = ComboField(nameof(MembershipFreeze.MembershipId), "Абонемент *", s.Memberships.Lookup(onlyNotFinished: true));
        _start = DateField(nameof(MembershipFreeze.StartDate), "Заморозити з *");
        _end = DateField(nameof(MembershipFreeze.EndDate), "по (включно) *");
        _reason = TextField(nameof(MembershipFreeze.Reason), "Причина", 200, "Наприклад: хвороба, відрядження");
        _start.ValueChanged += (_, _) => ShowDays();
        _end.ValueChanged += (_, _) => ShowDays();
    }

    private void ShowDays()
    {
        var days = (_end.Value.Date - _start.Value.Date).Days + 1;
        Info = days > 0 ? $"Тривалість заморожування: {days} дн. Абонемент буде продовжено на {days} дн." : "Дата закінчення раніша за дату початку.";
    }

    protected override void LoadValues()
    {
        SelectId(_membership, _f.MembershipId);
        if (_f.MembershipId == 0) _membership.SelectedIndex = -1;
        if (_f.FreezeId != 0) _membership.Enabled = false;
        _start.Value = _f.StartDate.ToDateTime(TimeOnly.MinValue); _end.Value = _f.EndDate.ToDateTime(TimeOnly.MinValue); _reason.Text = _f.Reason;
        ShowDays();
    }

    protected override void ValidateUi(Check c) => c
        .That(_membership.SelectedItem is not null, nameof(MembershipFreeze.MembershipId), "Оберіть абонемент.")
        .That(_end.Value.Date >= _start.Value.Date, nameof(MembershipFreeze.EndDate), "Дата закінчення не може бути раніше за дату початку.");

    protected override void SaveEntity()
    {
        _f.MembershipId = SelectedId(_membership); _f.StartDate = DateOnly.FromDateTime(_start.Value);
        _f.EndDate = DateOnly.FromDateTime(_end.Value); _f.Reason = _reason.Text;
        if (_f.FreezeId == 0) _f.FreezeId = _s.Freezes.Create(_f); else _s.Freezes.Update(_f);
    }

    public void SelectMembership(int id) => SelectId(_membership, id);
    public void SetPeriod(DateOnly from, DateOnly to)
    {
        _start.Value = from.ToDateTime(TimeOnly.MinValue); _end.Value = to.ToDateTime(TimeOnly.MinValue);
    }
}

public sealed class PaymentForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly Payment _p;
    private readonly ComboBox _membership, _method;
    private readonly NumericUpDown _amount;
    private readonly DateTimePicker _date;
    private bool _loading;

    public PaymentForm(SportClubServices s, int? id, int? membershipId = null) : base(id is null ? "Нова оплата" : $"Оплата №{id}")
    {
        _s = s;
        _p = id is null ? new Payment { MembershipId = membershipId ?? 0, PaymentDate = s.Clock.Now, Method = PaymentMethod.Card } : s.Payments.Get(id.Value)!;
        _membership = ComboField(nameof(Payment.MembershipId), "Абонемент *", s.Memberships.Lookup(onlyNotFinished: false));
        _amount = NumberField(nameof(Payment.Amount), "Сума, грн *", -100000, 1_000_000, 2, "Допускається оплата частинами; переплата не дозволяється.");
        _date = DateField(nameof(Payment.PaymentDate), "Дата і час оплати *", "dd.MM.yyyy HH:mm");
        _method = ComboField(nameof(Payment.Method), "Спосіб оплати *", Labels.Options<PaymentMethod>(m => m.Ua()).ToList());
        _method.Width = 200;
        _membership.SelectedIndexChanged += (_, _) => ShowRemaining(setAmount: true);
    }

    private void ShowRemaining(bool setAmount)
    {
        if (_loading || _membership.SelectedItem is null) return;
        var rest = _s.Payments.Remaining(SelectedId(_membership), _p.PaymentId);
        Info = rest > 0 ? $"Залишок до сплати за абонементом: {rest:N2} грн." : "Абонемент повністю оплачено.";
        if (setAmount && _p.PaymentId == 0 && rest > 0) _amount.Value = rest;
    }

    protected override void LoadValues()
    {
        _loading = true;
        SelectId(_membership, _p.MembershipId);
        if (_p.MembershipId == 0) _membership.SelectedIndex = -1;
        _amount.Value = _p.Amount; _date.Value = _p.PaymentDate; _method.SelectedValue = _p.Method;
        _loading = false;
        ShowRemaining(setAmount: _p.PaymentId == 0);
    }

    protected override void ValidateUi(Check c) => c
        .That(_membership.SelectedItem is not null, nameof(Payment.MembershipId), "Оберіть абонемент.")
        .That(_amount.Value > 0, nameof(Payment.Amount), "Сума оплати має бути більшою за 0.");

    protected override void SaveEntity()
    {
        _p.MembershipId = SelectedId(_membership); _p.Amount = _amount.Value;
        _p.PaymentDate = _date.Value.AddSeconds(-_date.Value.Second); _p.Method = SelectedEnum<PaymentMethod>(_method);
        if (_p.PaymentId == 0) _p.PaymentId = _s.Payments.Create(_p); else _s.Payments.Update(_p);
    }

    public void SelectMembership(int id) => SelectId(_membership, id);
    public void SetAmount(decimal a) => _amount.Value = a;
    public override void FillDemoInvalid() => _amount.Value = 0;
}

public sealed class ScheduleForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly ScheduleEntry _e;
    private readonly ComboBox _activity, _trainer, _hall;
    private readonly DateTimePicker _date, _time;
    private readonly NumericUpDown _duration, _max;

    public ScheduleForm(SportClubServices s, int? id) : base(id is null ? "Нове заняття в розкладі" : $"Заняття №{id}",
        "Клуб працює з 06:00 до 23:00. Зал і тренер не можуть бути зайняті іншим заняттям у той самий час.")
    {
        _s = s;
        var next = s.Clock.Now.Date.AddDays(1).AddHours(18);
        _e = id is null ? new ScheduleEntry { StartTime = next, DurationMin = 60, MaxParticipants = 12 } : s.Schedule.Get(id.Value)!;
        _activity = ComboField(nameof(ScheduleEntry.ActivityId), "Вид заняття *", s.Activities.Lookup());
        var trainers = s.Trainers.Lookup(onlyActive: true);
        if (id is not null && trainers.All(t => t.Id != _e.TrainerId)) trainers = s.Trainers.Lookup();
        _trainer = ComboField(nameof(ScheduleEntry.TrainerId), "Тренер *", trainers);
        _hall = ComboField(nameof(ScheduleEntry.HallId), "Зал *", s.Halls.Lookup());
        _date = DateField(nameof(ScheduleEntry.StartTime), "Дата *");
        _time = DateField("Time", "Час початку *", "HH:mm");
        _time.ShowUpDown = true;
        _duration = NumberField(nameof(ScheduleEntry.DurationMin), "Тривалість, хв *", 0, 600);
        _duration.Increment = 5;
        _max = NumberField(nameof(ScheduleEntry.MaxParticipants), "Ліміт учасників *", 0, 1000);
        if (id is not null) Info += $" Записано клієнтів: {s.Schedule.BookedCount(id.Value)}.";
    }

    protected override void LoadValues()
    {
        if (_e.ScheduleId == 0) { _activity.SelectedIndex = -1; _trainer.SelectedIndex = -1; _hall.SelectedIndex = -1; }
        else { SelectId(_activity, _e.ActivityId); SelectId(_trainer, _e.TrainerId); SelectId(_hall, _e.HallId); }
        _date.Value = _e.StartTime.Date; _time.Value = _e.StartTime; _duration.Value = _e.DurationMin; _max.Value = _e.MaxParticipants;
    }

    protected override void ValidateUi(Check c) => c
        .That(_activity.SelectedItem is not null, nameof(ScheduleEntry.ActivityId), "Оберіть вид заняття.")
        .That(_trainer.SelectedItem is not null, nameof(ScheduleEntry.TrainerId), "Оберіть тренера.")
        .That(_hall.SelectedItem is not null, nameof(ScheduleEntry.HallId), "Оберіть зал.")
        .Range(nameof(ScheduleEntry.DurationMin), _duration.Value, 30, 180, "Тривалість, хв")
        .That(_max.Value >= 1, nameof(ScheduleEntry.MaxParticipants), "Ліміт учасників — щонайменше 1.");

    protected override void SaveEntity()
    {
        _e.ActivityId = SelectedId(_activity); _e.TrainerId = SelectedId(_trainer); _e.HallId = SelectedId(_hall);
        _e.StartTime = _date.Value.Date.Add(new TimeSpan(_time.Value.Hour, _time.Value.Minute, 0));
        _e.DurationMin = (int)_duration.Value; _e.MaxParticipants = (int)_max.Value;
        if (_e.ScheduleId == 0) _e.ScheduleId = _s.Schedule.Create(_e); else _s.Schedule.Update(_e);
    }

    /// <summary>Заняття, що конфліктує з наявним (той самий зал і тренер зайняті).</summary>
    public void FillConflict(ScheduleEntry existing)
    {
        SelectId(_activity, 3); SelectId(_trainer, existing.TrainerId); SelectId(_hall, existing.HallId);
        _date.Value = existing.StartTime.Date; _time.Value = existing.StartTime.AddMinutes(30); _duration.Value = 60; _max.Value = 10;
    }
}

public sealed class BookingForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly Booking _b;
    private readonly ComboBox _member, _class, _status;

    public BookingForm(SportClubServices s, int? id, int? scheduleId = null) : base(id is null ? "Запис на заняття" : $"Запис №{id}",
        "Записатися можна за наявності чинного (незамороженого) абонемента та вільних місць.")
    {
        _s = s;
        _b = id is null ? new Booking { ScheduleId = scheduleId ?? 0 } : s.Bookings.Get(id.Value)!;
        _member = ComboField(nameof(Booking.MemberId), "Клієнт *", s.Members.Lookup());
        _class = ComboField(nameof(Booking.ScheduleId), "Заняття *", s.Schedule.LookupUpcoming(includeId: _b.ScheduleId == 0 ? null : _b.ScheduleId));
        _class.Width = 520;
        _status = ComboField(nameof(Booking.Status), "Статус", Labels.Options<BookingStatus>(x => x.Ua()).ToList());
        _status.Width = 200;
    }

    protected override void LoadValues()
    {
        if (_b.BookingId == 0) { _member.SelectedIndex = -1; _status.SelectedValue = BookingStatus.Booked; _status.Enabled = false; }
        else { SelectId(_member, _b.MemberId); _status.SelectedValue = _b.Status; }
        SelectId(_class, _b.ScheduleId);
        if (_b.ScheduleId == 0) _class.SelectedIndex = -1;
    }

    protected override void ValidateUi(Check c) => c
        .That(_member.SelectedItem is not null, nameof(Booking.MemberId), "Оберіть клієнта.")
        .That(_class.SelectedItem is not null, nameof(Booking.ScheduleId), "Оберіть заняття.");

    protected override void SaveEntity()
    {
        _b.MemberId = SelectedId(_member); _b.ScheduleId = SelectedId(_class); _b.Status = SelectedEnum<BookingStatus>(_status);
        if (_b.BookingId == 0) _b.BookingId = _s.Bookings.Create(_b); else _s.Bookings.Update(_b);
    }

    public void Select(int memberId, int scheduleId)
    {
        SelectId(_member, memberId); SelectId(_class, scheduleId);
    }
}
