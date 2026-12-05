using SportClub.Core;
using SportClub.Core.Services;
using SportClub.Data.Entities;

namespace SportClub.WinForms.Forms;

// Форми довідникових сутностей: клієнт, тренер, зал, вид заняття, тип абонемента.

public sealed class MemberForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly Member _m;
    private readonly TextBox _last, _first, _middle, _phone, _email;
    private readonly DateTimePicker _birth, _reg;
    private readonly ComboBox _gender;

    public MemberForm(SportClubServices s, int? id) : base(id is null ? "Новий клієнт" : $"Клієнт №{id}",
        "Поля, позначені *, обов'язкові. Клієнт має бути не молодшим за 14 років.")
    {
        _s = s;
        _m = id is null ? new Member { BirthDate = new DateOnly(2000, 1, 1), RegistrationDate = s.Clock.Today, Gender = Gender.F } : s.Members.Get(id.Value)!;
        _last = TextField(nameof(Member.LastName), "Прізвище *", 50);
        _first = TextField(nameof(Member.FirstName), "Ім'я *", 50);
        _middle = TextField(nameof(Member.MiddleName), "По батькові", 50);
        _birth = DateField(nameof(Member.BirthDate), "Дата народження *");
        _gender = ComboField(nameof(Member.Gender), "Стать *", Labels.Options<Gender>(g => g.Ua()).ToList());
        _gender.Width = 200;
        _phone = TextField(nameof(Member.Phone), "Телефон *", 20, "+380XXXXXXXXX", "Можна вводити 0671234567 або з пробілами — номер буде приведено до формату +380…");
        _email = TextField(nameof(Member.Email), "E-mail", 100, "name@example.com");
        _reg = DateField(nameof(Member.RegistrationDate), "Дата реєстрації *");
    }

    protected override void LoadValues()
    {
        _last.Text = _m.LastName; _first.Text = _m.FirstName; _middle.Text = _m.MiddleName;
        _birth.Value = _m.BirthDate.ToDateTime(TimeOnly.MinValue); _gender.SelectedValue = _m.Gender;
        _phone.Text = _m.Phone; _email.Text = _m.Email; _reg.Value = _m.RegistrationDate.ToDateTime(TimeOnly.MinValue);
    }

    protected override void ValidateUi(Check c) => c
        .Name(nameof(Member.LastName), _last.Text.Trim(), "Прізвище")
        .Name(nameof(Member.FirstName), _first.Text.Trim(), "Ім'я")
        .Name(nameof(Member.MiddleName), _middle.Text.Trim(), "По батькові", required: false)
        .Phone(nameof(Member.Phone), Rules.NormalizePhone(_phone.Text))
        .Email(nameof(Member.Email), _email.Text.Trim())
        .That(_birth.Value.Date < DateTime.Today, nameof(Member.BirthDate), "Дата народження має бути в минулому.");

    protected override void SaveEntity()
    {
        _m.LastName = _last.Text; _m.FirstName = _first.Text; _m.MiddleName = _middle.Text;
        _m.BirthDate = DateOnly.FromDateTime(_birth.Value); _m.Gender = SelectedEnum<Gender>(_gender);
        _m.Phone = _phone.Text; _m.Email = _email.Text; _m.RegistrationDate = DateOnly.FromDateTime(_reg.Value);
        if (_m.MemberId == 0) _m.MemberId = _s.Members.Create(_m); else _s.Members.Update(_m);
    }

    public override void FillDemoInvalid()
    {
        _last.Text = ""; _first.Text = "Іван3"; _phone.Text = "067-12"; _email.Text = "ivan@pochta";
        _birth.Value = new DateTime(2015, 3, 1);
    }

    /// <summary>Коректні дані, які не пройдуть перевірку сервісу (вік менше 14 років).</summary>
    public void FillDemoTooYoung()
    {
        _last.Text = "Петренко"; _first.Text = "Іван"; _phone.Text = "0671112233"; _email.Text = "";
        _birth.Value = new DateTime(2015, 3, 1);
    }
}

public sealed class TrainerForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly Trainer _t;
    private readonly TextBox _last, _first, _middle, _phone, _email, _spec;
    private readonly DateTimePicker _hire;
    private readonly NumericUpDown _salary;
    private readonly CheckBox _active;

    public TrainerForm(SportClubServices s, int? id) : base(id is null ? "Новий тренер" : $"Тренер №{id}",
        "Зарплата — від 8 000 до 200 000 грн. Неактивного тренера не можна призначати на заняття.")
    {
        _s = s;
        _t = id is null ? new Trainer { HireDate = s.Clock.Today, Salary = 20000, IsActive = true } : s.Trainers.Get(id.Value)!;
        _last = TextField(nameof(Trainer.LastName), "Прізвище *", 50);
        _first = TextField(nameof(Trainer.FirstName), "Ім'я *", 50);
        _middle = TextField(nameof(Trainer.MiddleName), "По батькові", 50);
        _phone = TextField(nameof(Trainer.Phone), "Телефон *", 20, "+380XXXXXXXXX");
        _email = TextField(nameof(Trainer.Email), "E-mail", 100, "name@example.com");
        _spec = TextField(nameof(Trainer.Specialization), "Спеціалізація *", 60);
        _hire = DateField(nameof(Trainer.HireDate), "Дата прийому *");
        _salary = NumberField(nameof(Trainer.Salary), "Зарплата, грн *", 0, 1_000_000, 2);
        _active = CheckField(nameof(Trainer.IsActive), "Статус", "Працює в клубі");
    }

    protected override void LoadValues()
    {
        _last.Text = _t.LastName; _first.Text = _t.FirstName; _middle.Text = _t.MiddleName; _phone.Text = _t.Phone; _email.Text = _t.Email;
        _spec.Text = _t.Specialization; _hire.Value = _t.HireDate.ToDateTime(TimeOnly.MinValue); _salary.Value = _t.Salary; _active.Checked = _t.IsActive;
    }

    protected override void ValidateUi(Check c) => c
        .Name(nameof(Trainer.LastName), _last.Text.Trim(), "Прізвище")
        .Name(nameof(Trainer.FirstName), _first.Text.Trim(), "Ім'я")
        .Name(nameof(Trainer.MiddleName), _middle.Text.Trim(), "По батькові", required: false)
        .Phone(nameof(Trainer.Phone), Rules.NormalizePhone(_phone.Text))
        .Email(nameof(Trainer.Email), _email.Text.Trim())
        .Required(nameof(Trainer.Specialization), _spec.Text, "Спеціалізація")
        .Range(nameof(Trainer.Salary), _salary.Value, 8000, 200000, "Зарплата");

    protected override void SaveEntity()
    {
        _t.LastName = _last.Text; _t.FirstName = _first.Text; _t.MiddleName = _middle.Text; _t.Phone = _phone.Text; _t.Email = _email.Text;
        _t.Specialization = _spec.Text; _t.HireDate = DateOnly.FromDateTime(_hire.Value); _t.Salary = _salary.Value; _t.IsActive = _active.Checked;
        if (_t.TrainerId == 0) _t.TrainerId = _s.Trainers.Create(_t); else _s.Trainers.Update(_t);
    }

    public override void FillDemoInvalid()
    {
        _phone.Text = "38067"; _email.Text = "trainer@"; _salary.Value = 5000; _spec.Text = "";
    }

    public void SetInactive() => _active.Checked = false;
}

public sealed class HallForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly Hall _h;
    private readonly TextBox _name;
    private readonly NumericUpDown _capacity, _area;

    public HallForm(SportClubServices s, int? id) : base(id is null ? "Новий зал" : $"Зал №{id}",
        "Місткість — від 1 до 200 осіб; вона обмежує ліміт учасників занять у залі.")
    {
        _s = s;
        _h = id is null ? new Hall { Capacity = 20, AreaSqM = 100 } : s.Halls.Get(id.Value)!;
        _name = TextField(nameof(Hall.Name), "Назва *", 60);
        _capacity = NumberField(nameof(Hall.Capacity), "Місткість, осіб *", 0, 1000);
        _area = NumberField(nameof(Hall.AreaSqM), "Площа, м² *", 0, 10000, 2);
    }

    protected override void LoadValues()
    {
        _name.Text = _h.Name; _capacity.Value = _h.Capacity; _area.Value = _h.AreaSqM;
    }

    protected override void ValidateUi(Check c) => c
        .Required(nameof(Hall.Name), _name.Text, "Назва")
        .Range(nameof(Hall.Capacity), _capacity.Value, 1, 200, "Місткість")
        .That(_area.Value > 0, nameof(Hall.AreaSqM), "Площа має бути більшою за 0.");

    protected override void SaveEntity()
    {
        _h.Name = _name.Text; _h.Capacity = (int)_capacity.Value; _h.AreaSqM = _area.Value;
        if (_h.HallId == 0) _h.HallId = _s.Halls.Create(_h); else _s.Halls.Update(_h);
    }

    public override void FillDemoInvalid()
    {
        _name.Text = ""; _capacity.Value = 0; _area.Value = 0;
    }

    public void SetCapacity(int value) => _capacity.Value = value;
}

public sealed class ActivityForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly Activity _a;
    private readonly TextBox _name, _description;
    private readonly ComboBox _level;

    public ActivityForm(SportClubServices s, int? id) : base(id is null ? "Новий вид заняття" : $"Вид заняття №{id}")
    {
        _s = s;
        _a = id is null ? new Activity() : s.Activities.Get(id.Value)!;
        _name = TextField(nameof(Activity.Name), "Назва *", 60);
        _level = ComboField(nameof(Activity.Level), "Рівень складності *", Labels.Options<ActivityLevel>(l => l.Ua()).ToList());
        _level.Width = 200;
        _description = MultilineField(nameof(Activity.Description), "Опис", 300);
        _description.Width = 420;
    }

    protected override void LoadValues()
    {
        _name.Text = _a.Name; _level.SelectedValue = _a.Level; _description.Text = _a.Description;
    }

    protected override void ValidateUi(Check c) => c
        .Required(nameof(Activity.Name), _name.Text, "Назва")
        .MaxLength(nameof(Activity.Description), _description.Text, 300, "Опис");

    protected override void SaveEntity()
    {
        _a.Name = _name.Text; _a.Level = SelectedEnum<ActivityLevel>(_level); _a.Description = _description.Text;
        if (_a.ActivityId == 0) _a.ActivityId = _s.Activities.Create(_a); else _s.Activities.Update(_a);
    }

    public override void FillDemoInvalid() => _name.Text = "Зумба";   // дубль назви — помилка рівня сервісу
}

public sealed class MembershipTypeForm : EditForm
{
    private readonly SportClubServices _s;
    private readonly MembershipType _t;
    private readonly TextBox _name;
    private readonly NumericUpDown _days, _visits, _price;
    private readonly CheckBox _unlimited, _active;

    public MembershipTypeForm(SportClubServices s, int? id) : base(id is null ? "Новий тип абонемента" : $"Тип абонемента №{id}",
        "Зміна ціни не впливає на вже продані абонементи — у них зберігається ціна на момент продажу.")
    {
        _s = s;
        _t = id is null ? new MembershipType { DurationDays = 30, Price = 1000, IsActive = true } : s.Types.Get(id.Value)!;
        _name = TextField(nameof(MembershipType.Name), "Назва *", 60);
        _days = NumberField(nameof(MembershipType.DurationDays), "Тривалість, днів *", 0, 5000);
        _unlimited = CheckField("Unlimited", "Відвідування", "Без обмеження кількості");
        _visits = NumberField(nameof(MembershipType.VisitsLimit), "Ліміт відвідувань", 0, 10000);
        _price = NumberField(nameof(MembershipType.Price), "Ціна, грн *", -100000, 1_000_000, 2);
        _active = CheckField(nameof(MembershipType.IsActive), "Продаж", "У продажу");
        _unlimited.CheckedChanged += (_, _) => _visits.Enabled = !_unlimited.Checked;
    }

    protected override void LoadValues()
    {
        _name.Text = _t.Name; _days.Value = _t.DurationDays; _unlimited.Checked = _t.VisitsLimit is null;
        _visits.Value = _t.VisitsLimit ?? 8; _visits.Enabled = _t.VisitsLimit is not null; _price.Value = _t.Price; _active.Checked = _t.IsActive;
    }

    protected override void ValidateUi(Check c) => c
        .Required(nameof(MembershipType.Name), _name.Text, "Назва")
        .Range(nameof(MembershipType.DurationDays), _days.Value, 1, 730, "Тривалість, днів")
        .That(_unlimited.Checked || _visits.Value is >= 1 and <= 500, nameof(MembershipType.VisitsLimit), "Ліміт відвідувань — від 1 до 500.")
        .Range(nameof(MembershipType.Price), _price.Value, 0, 100000, "Ціна");

    protected override void SaveEntity()
    {
        _t.Name = _name.Text; _t.DurationDays = (int)_days.Value; _t.VisitsLimit = _unlimited.Checked ? null : (int)_visits.Value;
        _t.Price = _price.Value; _t.IsActive = _active.Checked;
        if (_t.TypeId == 0) _t.TypeId = _s.Types.Create(_t); else _s.Types.Update(_t);
    }

    public override void FillDemoInvalid()
    {
        _days.Value = 0; _unlimited.Checked = false; _visits.Value = 0; _price.Value = -50;
    }
}
