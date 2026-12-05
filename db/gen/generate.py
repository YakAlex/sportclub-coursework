"""Генератор тестових даних БД SportClubKR.

Створює два SQL-скрипти з літеральними INSERT-ами (детерміновано, seed = 2026):
  ../03_fill_db.sql          — заповнення всіх таблиць правдоподібними даними;
  ../04_check_constraints.sql — по одній інструкції на кожне обмеження (кожна має впасти).

Генератор сам дотримується бізнес-правил (чинний абонемент, вільні місця,
ліміт відвідувань, заморожування), тому вставка проходить крізь тригери БД.
Запуск: python generate.py
"""
import os
import random
from datetime import date, datetime, timedelta

R = random.Random(2026)
HERE = os.path.dirname(os.path.abspath(__file__))
NOW = datetime(2026, 12, 5, 8, 0)          # «поточний момент» тестових даних
TODAY = NOW.date()
SCHED_FROM, SCHED_TO = date(2026, 11, 2), date(2027, 1, 31)
HOLIDAYS = {date(2027, 1, 1), date(2027, 1, 7)}


def q(s):
    """Рядковий літерал SQL (NVARCHAR) або NULL."""
    if s is None:
        return 'NULL'
    return "N'" + str(s).replace("'", "''") + "'"


def qa(s):
    return 'NULL' if s is None else "'" + str(s).replace("'", "''") + "'"


def d(x):
    return f"'{x.isoformat()}'"


def dt(x):
    return f"'{x.strftime('%Y-%m-%d %H:%M:%S')}'"


# ---------------------------------------------------------------- довідники
HALLS = [  # name, capacity, area
    ('Тренажерний зал', 40, 320.00),
    ('Зал групових програм «Енергія»', 25, 180.50),
    ('Зал йоги «Лотос»', 18, 110.00),
    ('Зал єдиноборств', 20, 150.00),
    ('Сайкл-студія', 16, 75.80),
    ('Басейн (25 м)', 24, 412.00),
    ('Ігровий зал', 30, 540.00),
]

TRAINERS = [  # last, first, middle, specialization, hire, salary, active
    ('Коваленко', 'Андрій', 'Петрович', 'Функціональний тренінг, кросфіт', date(2019, 3, 1), 28500, 1),
    ('Мельник', 'Олена', 'Ігорівна', 'Йога, стретчинг', date(2020, 9, 15), 26000, 1),
    ('Шевчук', 'Ірина', 'Василівна', 'Пілатес', date(2021, 2, 1), 24500, 1),
    ('Бондаренко', 'Максим', 'Олегович', 'Бокс, кікбоксинг', date(2018, 6, 11), 31000, 1),
    ('Ткаченко', 'Наталія', 'Сергіївна', 'Плавання, аквафітнес', date(2017, 9, 1), 29500, 1),
    ('Кравчук', 'Дмитро', 'Миколайович', 'Сайклінг', date(2022, 1, 10), 23000, 1),
    ('Олійник', 'Вікторія', 'Андріївна', 'Танцювальний фітнес', date(2023, 4, 3), 22000, 1),
    ('Лисенко', 'Тарас', 'Богданович', 'Силовий тренінг', date(2020, 11, 20), 27500, 1),
    ('Гончаренко', 'Юлія', 'Олександрівна', 'Хатха-йога, медитація', date(2024, 2, 5), 21000, 1),
    ('Савчук', 'Роман', 'Ігорович', 'Ігрові види спорту', date(2021, 8, 30), 20000, 0),
]

ACTIVITIES = [  # name, level, description
    ('Хатха-йога', 'All', 'Класична йога: асани, дихальні практики, розслаблення. Підходить для будь-якого рівня.'),
    ('Йога для початківців', 'Beginner', 'Базові асани та правильне дихання для тих, хто тільки починає.'),
    ('Стретчинг', 'All', 'Розтяжка всіх груп м\'язів, покращення гнучкості та рухливості суглобів.'),
    ('Пілатес', 'Intermediate', 'Зміцнення м\'язів кору, постава, контроль рухів.'),
    ('Функціональний тренінг', 'Intermediate', 'Вправи з власною вагою, гирями та петлями TRX.'),
    ('Кросфіт', 'Advanced', 'Високоінтенсивні комплекси: важка атлетика, гімнастика, кардіо.'),
    ('Бокс', 'Intermediate', 'Техніка ударів, робота на лапах і мішках, спаринги.'),
    ('Кікбоксинг для початківців', 'Beginner', 'Основи стійки, ударів руками й ногами, загальна фізична підготовка.'),
    ('Сайкл', 'All', 'Інтервальне тренування на велотренажерах під музику.'),
    ('Аквааеробіка', 'All', 'Аеробні вправи у воді з мінімальним навантаженням на суглоби.'),
    ('Плавання для дорослих', 'Beginner', 'Навчання стилям кроль і брас з нуля.'),
    ('Зумба', 'All', 'Танцювальне кардіотренування під латиноамериканські ритми.'),
    ('Силова аеробіка', 'Intermediate', 'Тренування зі штангою малої ваги у швидкому темпі (body pump).'),
    ('Табата', 'Advanced', 'Інтервали 20/10 секунд: максимальна інтенсивність за мінімальний час.'),
    ('Волейбол', 'All', 'Аматорська гра в команді, відпрацювання подачі та прийому.'),
]

TYPES = [  # name, days, visits, price, active
    ('Пробний тиждень', 7, 3, 350.00, 1),
    ('Місячний «8 занять»', 30, 8, 950.00, 1),
    ('Місячний безлімітний', 30, None, 1400.00, 1),
    ('Студентський місячний', 30, 12, 800.00, 1),
    ('Квартальний безлімітний', 90, None, 3600.00, 1),
    ('Піврічний безлімітний', 180, None, 6500.00, 1),
    ('Річний безлімітний', 365, None, 11900.00, 1),
    ('Ранковий місячний (до 12:00)', 30, None, 1000.00, 0),
]

# Тижневий шаблон розкладу: день тижня (0=Пн), час, вид заняття, тренер, зал, тривалість, ліміт
TEMPLATE = [
    (0, '08:00', 5, 1, 2, 60, 20), (0, '18:00', 4, 3, 3, 55, 14), (0, '19:00', 7, 4, 4, 90, 16), (0, '19:30', 9, 6, 5, 45, 16),
    (1, '07:30', 1, 9, 3, 60, 15), (1, '10:00', 10, 5, 6, 45, 20), (1, '19:00', 12, 7, 2, 60, 25), (1, '20:00', 14, 8, 1, 45, 12),
    (2, '08:00', 9, 6, 5, 45, 16), (2, '18:00', 2, 2, 3, 60, 12), (2, '19:00', 6, 1, 1, 60, 12), (2, '19:00', 8, 4, 4, 60, 16),
    (3, '10:00', 11, 5, 6, 45, 10), (3, '18:30', 13, 8, 2, 60, 20), (3, '19:30', 3, 2, 3, 50, 15), (3, '20:00', 15, 10, 7, 90, 24),
    (4, '08:00', 5, 1, 2, 60, 20), (4, '18:00', 1, 9, 3, 60, 15), (4, '19:00', 9, 6, 5, 45, 16),
    (5, '10:00', 12, 7, 2, 60, 25), (5, '11:00', 10, 5, 6, 45, 20), (5, '12:00', 4, 3, 3, 55, 14),
    (6, '10:00', 2, 2, 3, 60, 12), (6, '11:00', 6, 1, 1, 60, 12),
]
INACTIVE_TRAINER_LAST_DAY = date(2026, 11, 30)

MALE_FIRST = ['Олександр', 'Дмитро', 'Максим', 'Артем', 'Владислав', 'Іван', 'Богдан', 'Назар', 'Остап', 'Сергій',
              'Микола', 'Віталій', 'Юрій', 'Ярослав', 'Тарас', 'Олег', 'Денис', 'Євген', 'Андрій', 'Павло', 'В\'ячеслав',
              'Ростислав', 'Григорій', 'Захар']
FEMALE_FIRST = ['Анна', 'Марія', 'Олена', 'Катерина', 'Софія', 'Дарина', 'Вікторія', 'Юлія', 'Ірина', 'Тетяна',
                'Оксана', 'Наталія', 'Христина', 'Аліна', 'Злата', 'Ольга', 'Людмила', 'Яна', 'Соломія', 'Мар\'яна',
                'Валентина', 'Діана', 'Леся', 'Ганна']
FATHERS = ['Олександр', 'Петр', 'Іван', 'Михайл', 'Василь', 'Сергі', 'Андрі', 'Володимир', 'Юрі', 'Богдан', 'Степан',
           'Миколай', 'Віктор', 'Олег', 'Ігор', 'Роман']
LAST_NAMES = [  # прізвища з однаковою формою для обох статей або (ч, ж)
    'Шевченко', 'Бойко', 'Кравченко', 'Ковальчук', 'Поліщук', 'Марченко', 'Руденко', 'Мороз', 'Мазур', 'Павленко',
    'Литвиненко', 'Ковтун', 'Петренко', 'Онищенко', 'Клименко', 'Гаврилюк', 'Мартинюк', 'Романюк', 'Захарчук',
    'Тимошенко', 'Карпенко', 'Іваненко', 'Дорошенко', 'Левченко', 'Остапчук', 'Нестеренко', 'Юрченко', 'Федоренко',
    'Сидоренко', 'Голуб', 'Кузьменко', 'Приходько', 'Ярошенко', 'Хоменко', 'Пономаренко', 'Гнатюк', 'Білик',
    'Савенко', 'Вовк', 'Зінченко', 'Гуменюк', 'Лук\'яненко', 'Демченко', 'Костенко', 'Яковенко', 'Дячук', 'Стасюк',
    ('Ковальський', 'Ковальська'), ('Вишневський', 'Вишневська'), ('Соколовський', 'Соколовська')]

TR = dict(zip('абвгґдеєжзиіїйклмнопрстуфхцчшщьюя\'’',
              ['a', 'b', 'v', 'h', 'g', 'd', 'e', 'ie', 'zh', 'z', 'y', 'i', 'i', 'i', 'k', 'l', 'm', 'n', 'o', 'p',
               'r', 's', 't', 'u', 'f', 'kh', 'ts', 'ch', 'sh', 'shch', '', 'iu', 'ia', '', '']))


def translit(s):
    return ''.join(TR.get(c, c) for c in s.lower())


def patronymic(father, gender):
    base = father
    if base.endswith('й'):
        base = base[:-1]
    if father in ('Миколай',):
        return 'Миколайович' if gender == 'M' else 'Миколаївна'
    if father.endswith('і'):          # Сергі(й), Андрі(й), Юрі(й)
        return base + ('йович' if gender == 'M' else 'ївна')
    if father == 'Петр':
        return 'Петрович' if gender == 'M' else 'Петрівна'
    if father == 'Михайл':
        return 'Михайлович' if gender == 'M' else 'Михайлівна'
    return base + ('ович' if gender == 'M' else 'івна')


used_phones = set()


def phone():
    while True:
        p = '+380' + R.choice(['50', '63', '66', '67', '68', '73', '93', '95', '96', '97', '98', '99']) + \
            ''.join(R.choice('0123456789') for _ in range(7))
        if p not in used_phones:
            used_phones.add(p)
            return p


used_emails = set()


def email(first, last):
    for k in range(10):
        e = f"{translit(first)[0]}.{translit(last)}{'' if k == 0 else R.randint(1, 99)}@" + \
            R.choice(['example.com', 'example.net', 'example.org'])
        if e not in used_emails:
            used_emails.add(e)
            return e


# ------------------------------------------------------------------ тренери
trainer_rows = []
for i, (ln, fn, mn, spec, hire, sal, act) in enumerate(TRAINERS, 1):
    trainer_rows.append((i, ln, fn, mn, phone(), email(fn, ln), spec, hire, sal, act))

# ------------------------------------------------------------------ клієнти
N_MEMBERS = 48
members = []
names_used = set()
for i in range(1, N_MEMBERS + 1):
    g = 'F' if i % 2 == 0 else 'M'
    while True:
        ln = R.choice(LAST_NAMES)
        if isinstance(ln, tuple):
            ln = ln[0] if g == 'M' else ln[1]
        fn = R.choice(MALE_FIRST if g == 'M' else FEMALE_FIRST)
        if (ln, fn) not in names_used:
            names_used.add((ln, fn))
            break
    mn = patronymic(R.choice(FATHERS), g) if R.random() < 0.85 else None
    members.append({'id': i, 'last': ln, 'first': fn, 'middle': mn, 'g': g})

# Групи клієнтів (формують цікаві результати звітів)
ids = list(range(1, N_MEMBERS + 1))
R.shuffle(ids)
grp = {}
for k, mid in enumerate(ids):
    if k < 3:
        grp[mid] = 'none'        # зареєструвалися, але абонемента не купили
    elif k < 7:
        grp[mid] = 'expired'     # абонемент закінчився в листопаді
    elif k < 10:
        grp[mid] = 'future'      # абонемент починається в майбутньому
    elif k < 17:
        grp[mid] = 'expiring'    # абонемент спливає протягом 1–14 днів
    else:
        grp[mid] = 'current'
passive = set(ids[17:21])        # мають абонемент, але майже не ходять на групові заняття

TYPE_BY_ID = {i: t for i, t in enumerate(TYPES, 1)}

memberships = []   # dict(id, member, type, start, end, price, status, created, freezes=[])


def add_ms(mid, tid, start, status='Active', discount=0.0):
    name, days, visits, price, active = TYPE_BY_ID[tid]
    ms = {'id': len(memberships) + 1, 'member': mid, 'type': tid, 'start': start,
          'end': start + timedelta(days=days - 1), 'price': round(price * (1 - discount), 2),
          'status': status, 'freezes': [], 'visits': visits, 'used': 0}
    memberships.append(ms)
    return ms


def pick_type(member, for_current=True):
    age = 2026 - member['birth'].year
    if 17 <= age <= 23 and R.random() < 0.6:
        return 4
    return R.choices([2, 3, 5, 6, 7], weights=[22, 30, 25, 13, 10])[0]


for m in members:
    # дата народження: 14–62 роки
    age = R.choices([R.randint(15, 17), R.randint(18, 23), R.randint(24, 40), R.randint(41, 62)], weights=[6, 22, 50, 22])[0]
    m['birth'] = date(2026 - age, R.randint(1, 12), R.randint(1, 28))

for m in members:
    g = grp[m['id']]
    mid = m['id']
    hist_start = None
    if g == 'none':
        m['reg'] = date(2026, 11, R.randint(10, 30))
        continue
    if g == 'expired':
        s = date(2026, 10, R.randint(1, 25))
        tid = R.choice([2, 3, 4])
        ms = add_ms(mid, tid, s)
        hist_start = s
    elif g == 'future':
        if R.random() < 0.5:   # колишній клієнт, що повертається
            add_ms(mid, R.choice([2, 3]), date(2026, 9, R.randint(1, 20)))
        add_ms(mid, R.choice([3, 5, 2]), date(2026, 12, R.randint(8, 20)) if mid % 3 else date(2027, 1, 4))
    elif g == 'expiring':
        tid = R.choice([2, 3, 4, 3])
        end_target = TODAY + timedelta(days=R.randint(1, 14))
        s = end_target - timedelta(days=TYPE_BY_ID[tid][1] - 1)
        if R.random() < 0.6:   # попередній абонемент
            prev_t = R.choice([2, 3, 8])
            ps = s - timedelta(days=TYPE_BY_ID[prev_t][1] + R.randint(3, 20))
            add_ms(mid, prev_t, ps)
        add_ms(mid, tid, s)
    else:  # current
        tid = pick_type(m)
        days = TYPE_BY_ID[tid][1]
        # початок так, щоб абонемент діяв і на 05.12 і (для коротких) ще хоча б 15 днів
        latest = TODAY
        earliest = TODAY - timedelta(days=max(0, days - 16))
        span = (latest - earliest).days
        s = earliest + timedelta(days=R.randint(0, max(span, 0)))
        if s > date(2026, 12, 3):
            s = date(2026, 12, R.randint(1, 3))
        # історія: попередній абонемент
        if days <= 90 and R.random() < 0.65:
            prev_t = R.choices([1, 2, 3, 8, 4], weights=[3, 4, 4, 3, 2])[0]
            ps = s - timedelta(days=TYPE_BY_ID[prev_t][1] + R.randint(1, 25))
            if ps >= date(2026, 6, 1):
                add_ms(mid, prev_t, ps, discount=0.0)
        add_ms(mid, tid, s, discount=0.1 if R.random() < 0.12 else 0.0)

# дати реєстрації: до першого абонемента
for m in members:
    if 'reg' in m:
        continue
    first = min(ms['start'] for ms in memberships if ms['member'] == m['id'])
    m['reg'] = first - timedelta(days=R.choice([0, 0, 1, 2, 5, 14, 30, 60, 120, 200]))
    if m['reg'] < date(2025, 1, 10):
        m['reg'] = date(2025, 1, 10)
for m in members:  # вік ≥ 14 на дату реєстрації
    if date(m['birth'].year + 14, m['birth'].month, m['birth'].day) > m['reg']:
        m['birth'] = date(m['reg'].year - 15, m['birth'].month, m['birth'].day)
    m['phone'] = phone()
    m['email'] = email(m['first'], m['last']) if R.random() < 0.8 else None

# Скасовані абонементи (клієнт розірвав договір)
cur_ms = [ms for ms in memberships if grp[ms['member']] == 'current']
cancelled = R.sample([ms for ms in memberships if grp[ms['member']] == 'current' and ms['type'] in (2, 3)], 0)
extra_cancel_members = [mid for mid in ids[17:]][-2:]
for mid in extra_cancel_members:
    first = min(ms['start'] for ms in memberships if ms['member'] == mid)
    s = first - timedelta(days=40)
    if s > date(2025, 2, 1):
        ms = add_ms(mid, 3, s, status='Cancelled')
        m = members[mid - 1]
        if m['reg'] > s:
            m['reg'] = s
            if date(m['birth'].year + 14, m['birth'].month, m['birth'].day) > m['reg']:
                m['birth'] = date(m['reg'].year - 16, m['birth'].month, m['birth'].day)

memberships.sort(key=lambda x: (x['start'], x['member']))
for i, ms in enumerate(memberships, 1):
    ms['id'] = i
MS_BY_ID = {ms['id']: ms for ms in memberships}

# ---------------------------------------------------------- заморожування
freezes = []


def add_freeze(ms, s, e, reason):
    freezes.append({'id': len(freezes) + 1, 'ms': ms['id'], 'start': s, 'end': e, 'reason': reason})
    ms['freezes'].append((s, e))
    ms['end'] += timedelta(days=(e - s).days + 1)   # як у процедурі usp_FreezeMembership


long_current = [ms for ms in memberships if ms['status'] == 'Active' and ms['type'] in (5, 6, 7)
                and ms['start'] <= date(2026, 11, 1) and ms['end'] >= date(2026, 12, 31)]
long_current.sort(key=lambda x: x['id'])
FREEZE_TODAY_MS = long_current[0]
add_freeze(long_current[0], date(2026, 12, 1), date(2026, 12, 14), 'Відрядження')
add_freeze(long_current[1], date(2026, 11, 9), date(2026, 11, 18), 'Хвороба (лікарняний)')
add_freeze(long_current[2], date(2026, 11, 16), date(2026, 11, 22), 'Відпустка')
FREEZE_MULTI_MS = long_current[2]
add_freeze(long_current[3], date(2026, 12, 21), date(2027, 1, 3), 'Новорічні канікули')
monthly = [ms for ms in memberships if ms['type'] == 3 and ms['status'] == 'Active'
           and ms['start'] <= date(2026, 11, 10) and ms['end'] >= date(2026, 11, 25)]
if monthly:
    add_freeze(monthly[0], date(2026, 11, 20), date(2026, 11, 24), 'Травма коліна')


def is_frozen(ms, day):
    return any(s <= day <= e for s, e in ms['freezes'])


def active_ms(mid, day):
    best = None
    for ms in memberships:
        if ms['member'] == mid and ms['status'] == 'Active' and ms['start'] <= day <= ms['end'] and not is_frozen(ms, day):
            if best is None or ms['start'] > best['start']:
                best = ms
    return best


# ------------------------------------------------------------------- розклад
schedule = []
day = SCHED_FROM
while day <= SCHED_TO:
    if day not in HOLIDAYS:
        for (wd, tm, act, tr, hall, dur, mx) in TEMPLATE:
            if wd != day.weekday():
                continue
            if tr == 10 and day > INACTIVE_TRAINER_LAST_DAY:
                continue
            hh, mm = map(int, tm.split(':'))
            schedule.append({'id': len(schedule) + 1, 'act': act, 'tr': tr, 'hall': hall,
                             'start': datetime(day.year, day.month, day.day, hh, mm), 'dur': dur, 'max': mx})
    day += timedelta(days=1)

# Особливі випадки для звіту: заміна тренера у святковий тиждень
for s in schedule:
    if s['start'].date() == date(2026, 12, 30) and s['tr'] == 1:
        s['tr'] = 8   # Лисенко замінює Коваленка

# --------------------------------------------------------------- бронювання
favorites = {m['id']: set(R.sample(range(1, 16), R.randint(2, 4))) for m in members}
popularity = {a: R.uniform(0.45, 1.0) for a in range(1, 16)}
popularity[12] = 1.0   # зумба — найпопулярніша
popularity[11] = 0.5
bookings = []
booked_pairs = set()
FULL_CLASS = None
for s in sorted(schedule, key=lambda x: x['start']):
    cday = s['start'].date()
    past = s['start'] < NOW
    days_ahead = (cday - TODAY).days
    if past:
        ratio = popularity[s['act']] * R.uniform(0.55, 1.05)
    elif days_ahead <= 3:
        ratio = popularity[s['act']] * R.uniform(0.45, 0.95)
    elif days_ahead <= 14:
        ratio = popularity[s['act']] * R.uniform(0.15, 0.6)
    elif days_ahead <= 30:
        ratio = R.uniform(0.0, 0.15)
    else:
        ratio = 0.0
    target = min(s['max'], round(s['max'] * ratio))
    # заняття, яке точно буде повністю заповнене (для демонстрації правила «немає місць»)
    if FULL_CLASS is None and not past and days_ahead >= 2 and s['max'] <= 12:
        target = s['max']
        FULL_CLASS = s
    cands = []
    for m in members:
        mid = m['id']
        if mid in passive and R.random() < 0.97:
            continue
        ms = active_ms(mid, cday)
        if ms is None:
            continue
        if ms['visits'] is not None and ms['used'] >= ms['visits']:
            continue
        if ms['type'] == 8 and s['start'].hour >= 12:      # ранковий абонемент — лише до 12:00
            continue
        w = 6 if s['act'] in favorites[mid] else 1
        cands.append((mid, ms, w))
    chosen = []
    while cands and len(chosen) < target:
        tot = sum(w for _, _, w in cands)
        r = R.uniform(0, tot)
        acc = 0
        for k, (mid, ms, w) in enumerate(cands):
            acc += w
            if acc >= r:
                chosen.append((mid, ms))
                cands.pop(k)
                break
    if s is FULL_CLASS and len(chosen) < s['max']:
        FULL_CLASS = None          # не вистачило кандидатів — спробуємо інше заняття
    for mid, ms in chosen:
        if past:
            st = R.choices(['Attended', 'NoShow', 'Cancelled'], weights=[82, 12, 6])[0]
        else:
            st = R.choices(['Booked', 'Cancelled'], weights=[93, 7])[0]
        if s is FULL_CLASS:
            st = 'Booked'
        if past:
            booked_at = s['start'] - timedelta(hours=R.randint(2, 120), minutes=R.choice([0, 7, 15, 23, 38, 41, 52]))
        else:
            lo = max(s['start'] - timedelta(days=10), datetime(2026, 11, 25, 9, 0))
            span = int((min(NOW, s['start']) - lo).total_seconds() // 60)
            booked_at = lo + timedelta(minutes=R.randint(0, max(span, 1)))
        booked_at = booked_at.replace(second=0)
        if st != 'Cancelled':
            ms['used'] += 1
        bookings.append({'id': len(bookings) + 1, 'sched': s['id'], 'member': mid, 'at': booked_at, 'status': st})
        booked_pairs.add((s['id'], mid))

# -------------------------------------------------------------------- оплати
payments = []


def pay_time(day):
    t = datetime(day.year, day.month, day.day, R.randint(8, 20), R.choice([0, 5, 12, 18, 25, 33, 40, 47, 55]))
    return min(t, NOW - timedelta(minutes=R.randint(30, 600)))


debt_ms = set()
for ms in memberships:
    price = ms['price']
    method = R.choices(['Card', 'Cash', 'Online'], weights=[50, 25, 25])[0]
    first_day = ms['start'] - timedelta(days=R.choice([0, 0, 0, 1, 2, 3]))
    if first_day > TODAY:
        first_day = TODAY - timedelta(days=R.randint(0, 4))
    if ms['status'] == 'Cancelled':
        payments.append((ms['id'], round(price * 0.5, 2), pay_time(first_day), method))
        continue
    r = R.random()
    if ms['start'] > TODAY and r < 0.35:
        continue                                        # майбутній абонемент ще не оплачено
    if r < 0.72:
        payments.append((ms['id'], price, pay_time(first_day), method))
    elif r < 0.86:                                       # оплата двома частинами
        a1 = round(price * R.choice([0.4, 0.5, 0.6]), 2)
        second = first_day + timedelta(days=R.randint(7, 20))
        payments.append((ms['id'], a1, pay_time(first_day), method))
        if second <= TODAY:
            payments.append((ms['id'], round(price - a1, 2), pay_time(second), R.choice(['Card', 'Online', 'Cash'])))
        else:
            debt_ms.add(ms['id'])
    else:                                                # частково оплачено — борг
        a1 = round(price * R.choice([0.3, 0.5, 0.6, 0.7]), 2)
        payments.append((ms['id'], a1, pay_time(first_day), method))
        debt_ms.add(ms['id'])
payments.sort(key=lambda p: p[2])

# =================================================================== вихід
L = []
w = L.append
w('-- =====================================================================')
w('-- 03_fill_db.sql — тестові дані БД SportClubKR (згенеровано db/gen/generate.py, seed 2026).')
w('-- Усі дані вигадані: збіги з реальними особами випадкові. Телефони у форматі +380XXXXXXXXX,')
w('-- e-mail — на зарезервованих доменах example.com / example.net / example.org.')
w('-- «Поточний момент» тестових даних: 05.12.2026 08:00.')
w('-- =====================================================================')
w("SET QUOTED_IDENTIFIER ON;")
w("GO")
w("USE SportClubKR;")
w('GO')
w('SET NOCOUNT ON;')
w('SET XACT_ABORT ON;')
w('GO')
w('')
w('-- Очищення (у порядку, зворотному до залежностей) — скрипт можна запускати повторно')
for t in ['Bookings', 'Payments', 'MembershipFreezes', 'Schedule', 'Memberships', 'Activities', 'MembershipTypes',
          'Members', 'Trainers', 'Halls']:
    w(f'DELETE FROM dbo.{t};')
for t in ['Bookings', 'Payments', 'MembershipFreezes', 'Schedule', 'Memberships', 'Activities', 'MembershipTypes',
          'Members', 'Trainers', 'Halls']:
    w(f"DBCC CHECKIDENT ('dbo.{t}', RESEED, 0) WITH NO_INFOMSGS;")
w('GO')


def insert(table, cols, rows, chunk=500):
    for k in range(0, len(rows), chunk):
        part = rows[k:k + chunk]
        w(f'SET IDENTITY_INSERT dbo.{table} ON;')
        w(f'INSERT INTO dbo.{table} ({", ".join(cols)}) VALUES')
        w(',\n'.join('    (' + ', '.join(r) + ')' for r in part) + ';')
        w(f'SET IDENTITY_INSERT dbo.{table} OFF;')
        w('GO')
    w('')


w('\n-- 1. Зали')
insert('Halls', ['HallId', 'Name', 'Capacity', 'AreaSqM'],
       [[str(i), q(n), str(c), f'{a:.2f}'] for i, (n, c, a) in enumerate(HALLS, 1)])
w('-- 2. Тренери (Савчук Р. І. звільнився 30.11.2026 — IsActive = 0)')
insert('Trainers', ['TrainerId', 'LastName', 'FirstName', 'MiddleName', 'Phone', 'Email', 'Specialization', 'HireDate', 'Salary', 'IsActive'],
       [[str(i), q(ln), q(fn), q(mn), qa(ph), qa(em), q(sp), d(h), f'{s:.2f}', str(a)]
        for (i, ln, fn, mn, ph, em, sp, h, s, a) in trainer_rows])
w('-- 3. Клієнти')
insert('Members', ['MemberId', 'LastName', 'FirstName', 'MiddleName', 'BirthDate', 'Gender', 'Phone', 'Email', 'RegistrationDate'],
       [[str(m['id']), q(m['last']), q(m['first']), q(m['middle']), d(m['birth']), qa(m['g']), qa(m['phone']), qa(m['email']), d(m['reg'])]
        for m in members])
w('-- 4. Типи абонементів («Ранковий місячний» знято з продажу — IsActive = 0)')
insert('MembershipTypes', ['TypeId', 'Name', 'DurationDays', 'VisitsLimit', 'Price', 'IsActive'],
       [[str(i), q(n), str(dd), 'NULL' if v is None else str(v), f'{p:.2f}', str(a)] for i, (n, dd, v, p, a) in enumerate(TYPES, 1)])
w('-- 5. Абонементи (EndDate уже враховує продовження на дні заморожування)')
insert('Memberships', ['MembershipId', 'MemberId', 'TypeId', 'StartDate', 'EndDate', 'Price', 'Status', 'CreatedAt'],
       [[str(ms['id']), str(ms['member']), str(ms['type']), d(ms['start']), d(ms['end']), f"{ms['price']:.2f}", qa(ms['status']),
         dt(min(NOW - timedelta(hours=1), datetime.combine(ms['start'] - timedelta(days=R.choice([0, 1, 2])), datetime.min.time()) + timedelta(hours=R.randint(9, 19))))]
        for ms in memberships])
w('-- 6. Заморожування абонементів')
insert('MembershipFreezes', ['FreezeId', 'MembershipId', 'StartDate', 'EndDate', 'Reason'],
       [[str(f['id']), str(f['ms']), d(f['start']), d(f['end']), q(f['reason'])] for f in freezes])
w('-- 7. Оплати (частина абонементів оплачена частково — є борги)')
insert('Payments', ['PaymentId', 'MembershipId', 'Amount', 'PaymentDate', 'Method'],
       [[str(i), str(msid), f'{a:.2f}', dt(t), qa(mt)] for i, (msid, a, t, mt) in enumerate(payments, 1)])
w('-- 8. Види занять')
insert('Activities', ['ActivityId', 'Name', 'Level', 'Description'],
       [[str(i), q(n), qa(l), q(ds)] for i, (n, l, ds) in enumerate(ACTIVITIES, 1)])
w(f'-- 9. Розклад занять: {SCHED_FROM:%d.%m.%Y} – {SCHED_TO:%d.%m.%Y} (без 01.01 та 07.01)')
insert('Schedule', ['ScheduleId', 'ActivityId', 'TrainerId', 'HallId', 'StartTime', 'DurationMin', 'MaxParticipants'],
       [[str(s['id']), str(s['act']), str(s['tr']), str(s['hall']), dt(s['start']), str(s['dur']), str(s['max'])] for s in schedule])
w('-- 10. Бронювання та відвідування (вставка проходить через тригер TR_Bookings_Validate)')
insert('Bookings', ['BookingId', 'ScheduleId', 'MemberId', 'BookedAt', 'Status'],
       [[str(b['id']), str(b['sched']), str(b['member']), dt(b['at']), qa(b['status'])] for b in bookings])
w('-- Підсумок')
w("SELECT N'Halls' AS [Таблиця], COUNT(*) AS [Рядків] FROM dbo.Halls UNION ALL")
w("SELECT N'Trainers', COUNT(*) FROM dbo.Trainers UNION ALL")
w("SELECT N'Members', COUNT(*) FROM dbo.Members UNION ALL")
w("SELECT N'MembershipTypes', COUNT(*) FROM dbo.MembershipTypes UNION ALL")
w("SELECT N'Memberships', COUNT(*) FROM dbo.Memberships UNION ALL")
w("SELECT N'MembershipFreezes', COUNT(*) FROM dbo.MembershipFreezes UNION ALL")
w("SELECT N'Payments', COUNT(*) FROM dbo.Payments UNION ALL")
w("SELECT N'Activities', COUNT(*) FROM dbo.Activities UNION ALL")
w("SELECT N'Schedule', COUNT(*) FROM dbo.Schedule UNION ALL")
w("SELECT N'Bookings', COUNT(*) FROM dbo.Bookings;")
w('GO')
open(os.path.join(HERE, '..', '03_fill_db.sql'), 'w', encoding='utf-8').write('\n'.join(L) + '\n')

# ============================================== 04: перевірка обмежень
sched_by_id = {s['id']: s for s in schedule}
future = [s for s in schedule if s['start'] > NOW + timedelta(days=1)]


def bookings_of(sid):
    return [b for b in bookings if b['sched'] == sid and b['status'] != 'Cancelled']


# клієнт без абонемента
no_ms_member = next(m['id'] for m in members if grp[m['id']] == 'none')
# заняття з вільними місцями найближчим часом
free_class = next(s for s in future if len(bookings_of(s['id'])) < s['max'] - 2)
# повне заняття і клієнт з чинним абонементом, що на нього не записаний
full = FULL_CLASS
full_cand = next(m['id'] for m in members
                 if active_ms(m['id'], full['start'].date()) and (full['id'], m['id']) not in booked_pairs
                 and (active_ms(m['id'], full['start'].date())['visits'] is None))
# заморожений клієнт: заняття в період заморожування
fz = FREEZE_TODAY_MS
frozen_member = fz['member']
frozen_class = next(s for s in schedule if date(2026, 12, 6) <= s['start'].date() <= date(2026, 12, 14)
                    and (s['id'], frozen_member) not in booked_pairs and len(bookings_of(s['id'])) < s['max'])
# вичерпаний ліміт відвідувань
limit_case = None
for ms in memberships:
    if ms['visits'] is not None and ms['status'] == 'Active' and ms['used'] >= ms['visits']:
        cls = next((s for s in schedule if ms['start'] <= s['start'].date() <= ms['end'] and not is_frozen(ms, s['start'].date())
                    and (s['id'], ms['member']) not in booked_pairs and len(bookings_of(s['id'])) < s['max']
                    and active_ms(ms['member'], s['start'].date()) is ms), None)
        if cls:
            limit_case = (ms, cls)
            break
if limit_case is None:
    raise SystemExit('Не знайдено абонемента з вичерпаним лімітом — змініть seed')
# заняття з кількома записами (для 50004)
busy = next(s for s in schedule if len(bookings_of(s['id'])) >= 3)
# два заняття для перетину: беремо будь-яке майбутнє
ov = future[5]
# абонемент для перевірок заморожування
cancelled_ms = next(ms for ms in memberships if ms['status'] == 'Cancelled')
multi = FREEZE_MULTI_MS        # вже має заморожування 7 днів
# абонемент з бронюваннями для usp_FreezeMembership
bk = next(b for b in bookings if b['status'] == 'Booked')
bk_ms = active_ms(bk['member'], sched_by_id[bk['sched']]['start'].date())
bk_day = sched_by_id[bk['sched']]['start'].date()
some_member = members[0]
used_type = memberships[0]['type']
some_ms = next(ms for ms in memberships if ms['status'] == 'Active' and ms['start'] <= TODAY <= ms['end'])
dup_ms = memberships[0]

C = []
c = C.append
c('-- =====================================================================')
c('-- 04_check_constraints.sql — перевірка обмежень цілісності та тригерів SportClubKR.')
c('-- Кожна інструкція навмисно порушує одне обмеження й ОЧІКУВАНО завершується помилкою.')
c('-- Кожна спроба виконується у власній транзакції з відкатом, тож дані БД не змінюються.')
c('-- Результат: одна таблиця «обмеження — код помилки — повідомлення SQL Server».')
c('-- (згенеровано db/gen/generate.py — ідентифікатори підібрано під тестові дані)')
c('-- =====================================================================')
c('SET QUOTED_IDENTIFIER ON;')
c('GO')
c('USE SportClubKR;')
c('GO')
c('SET NOCOUNT ON;')
c('DECLARE @r TABLE (No INT IDENTITY(1,1), [Constraint] NVARCHAR(60), [Check] NVARCHAR(200), Result NVARCHAR(20), ErrNo INT, Message NVARCHAR(400));')
c('DECLARE @x INT;')
checks = [
    ('PK_Halls', 'Повторне значення первинного ключа HallId = 1',
     "SET IDENTITY_INSERT dbo.Halls ON; INSERT INTO dbo.Halls (HallId, Name, Capacity, AreaSqM) VALUES (1, N'Дубль', 10, 50);"),
    ('UQ_Halls_Name', 'Зал з назвою, що вже існує',
     f"INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES ({q(HALLS[0][0])}, 10, 50);"),
    ('CK_Halls_Capacity', 'Місткість залу 0',
     "INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES (N'Новий зал', 0, 50);"),
    ('CK_Halls_Area', 'Від\'ємна площа залу',
     "INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES (N'Новий зал', 10, -5);"),
    ('NOT NULL (Halls.Name)', 'Зал без назви',
     "INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES (NULL, 10, 50);"),
    ('UQ_Trainers_Phone', 'Тренер з телефоном, що вже є в БД',
     f"INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary) VALUES (N'Тест', N'Тест', '{trainer_rows[0][4]}', N'Йога', 20000);"),
    ('CK_Trainers_Phone', 'Телефон не у форматі +380XXXXXXXXX',
     "INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary) VALUES (N'Тест', N'Тест', '0671234567', N'Йога', 20000);"),
    ('CK_Trainers_Email', 'E-mail без символу @',
     "INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Email, Specialization, Salary) VALUES (N'Тест', N'Тест', '+380670000001', 'trainer.example.com', N'Йога', 20000);"),
    ('UQ_Trainers_Email', 'Повторний e-mail тренера (фільтрований унікальний індекс)',
     f"INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Email, Specialization, Salary) VALUES (N'Тест', N'Тест', '+380670000001', '{trainer_rows[0][5]}', N'Йога', 20000);"),
    ('CK_Trainers_Salary', 'Зарплата нижче мінімальної (5000)',
     "INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary) VALUES (N'Тест', N'Тест', '+380670000001', N'Йога', 5000);"),
    ('CK_Trainers_HireDate', 'Дата прийому до 1990 року',
     "INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary, HireDate) VALUES (N'Тест', N'Тест', '+380670000001', N'Йога', 20000, '1985-05-05');"),
    ('NOT NULL (Members.LastName)', 'Клієнт без прізвища',
     "INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (NULL, N'Іван', '1990-01-01', 'M', '+380670000002');"),
    ('CK_Members_Gender', 'Стать «X»',
     "INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1990-01-01', 'X', '+380670000002');"),
    ('CK_Members_Age', 'Клієнтові 10 років на дату реєстрації',
     "INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone, RegistrationDate) VALUES (N'Тест', N'Малюк', '2016-03-01', 'M', '+380670000002', '2026-12-01');"),
    ('CK_Members_BirthDate', 'Дата народження 1900 рік',
     "INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1900-01-01', 'M', '+380670000002');"),
    ('UQ_Members_Phone', 'Клієнт з телефоном, що вже є в БД',
     f"INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1990-01-01', 'M', '{members[0]['phone']}');"),
    ('UQ_Members_Email', 'Повторний e-mail клієнта',
     f"INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone, Email) VALUES (N'Тест', N'Іван', '1990-01-01', 'M', '+380670000002', '{next(m['email'] for m in members if m['email'])}');"),
    ('CK_Members_Phone', 'Телефон з літерами',
     "INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1990-01-01', 'M', '+38067ABC1234');"),
    ('UQ_MembershipTypes_Name', 'Тип абонемента з наявною назвою',
     f"INSERT INTO dbo.MembershipTypes (Name, DurationDays, Price) VALUES ({q(TYPES[2][0])}, 30, 1000);"),
    ('CK_MembershipTypes_Duration', 'Тривалість 0 днів',
     "INSERT INTO dbo.MembershipTypes (Name, DurationDays, Price) VALUES (N'Тест', 0, 1000);"),
    ('CK_MembershipTypes_Visits', 'Ліміт відвідувань 0',
     "INSERT INTO dbo.MembershipTypes (Name, DurationDays, VisitsLimit, Price) VALUES (N'Тест', 30, 0, 1000);"),
    ('CK_MembershipTypes_Price', 'Від\'ємна ціна',
     "INSERT INTO dbo.MembershipTypes (Name, DurationDays, Price) VALUES (N'Тест', 30, -1);"),
    ('FK_Memberships_Members', 'Абонемент для неіснуючого клієнта 9999',
     "INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES (9999, 3, '2026-12-10', '2027-01-08', 1400);"),
    ('FK_Memberships_MembershipTypes', 'Абонемент неіснуючого типу 99',
     f"INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES ({no_ms_member}, 99, '2026-12-10', '2027-01-08', 1400);"),
    ('CK_Memberships_Dates', 'Дата закінчення раніше за дату початку',
     f"INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES ({no_ms_member}, 3, '2026-12-10', '2026-12-01', 1400);"),
    ('CK_Memberships_Status', 'Недопустимий статус «Frozen»',
     f"INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price, Status) VALUES ({no_ms_member}, 3, '2026-12-10', '2027-01-08', 1400, 'Frozen');"),
    ('CK_Memberships_Price', 'Від\'ємна ціна продажу',
     f"INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES ({no_ms_member}, 3, '2026-12-10', '2027-01-08', -100);"),
    ('UQ_Memberships_Member_Start', 'Другий абонемент клієнта з тією самою датою початку',
     f"INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES ({dup_ms['member']}, 3, {d(dup_ms['start'])}, {d(dup_ms['start'] + timedelta(days=29))}, 1400);"),
    ('CK_Payments_Amount', 'Оплата на суму 0',
     f"INSERT INTO dbo.Payments (MembershipId, Amount, Method) VALUES ({some_ms['id']}, 0, 'Cash');"),
    ('CK_Payments_Method', 'Невідомий спосіб оплати «Bitcoin»',
     f"INSERT INTO dbo.Payments (MembershipId, Amount, Method) VALUES ({some_ms['id']}, 100, 'Bitcoin');"),
    ('FK_Payments_Memberships', 'Оплата неіснуючого абонемента 9999',
     "INSERT INTO dbo.Payments (MembershipId, Amount, Method) VALUES (9999, 100, 'Cash');"),
    ('CK_MembershipFreezes_Dates', 'Заморожування: кінець раніше за початок',
     f"INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES ({some_ms['id']}, '2026-12-20', '2026-12-10');"),
    ('CK_MembershipFreezes_Length', 'Заморожування на 45 днів',
     f"INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES ({some_ms['id']}, '2026-12-10', '2027-01-23');"),
    ('FK_MembershipFreezes_Memberships', 'Заморожування неіснуючого абонемента',
     "INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (9999, '2026-12-10', '2026-12-12');"),
    ('UQ_Activities_Name', 'Вид заняття з наявною назвою',
     f"INSERT INTO dbo.Activities (Name, Level) VALUES ({q(ACTIVITIES[0][0])}, 'All');"),
    ('CK_Activities_Level', 'Недопустимий рівень «Expert»',
     "INSERT INTO dbo.Activities (Name, Level) VALUES (N'Тест', 'Expert');"),
    ('CK_Schedule_Duration', 'Заняття тривалістю 15 хв',
     "INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 3, '2026-12-08 15:00', 15, 10);"),
    ('CK_Schedule_MaxParticipants', 'Ліміт учасників 0',
     "INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 3, '2026-12-08 15:00', 60, 0);"),
    ('CK_Schedule_StartTime', 'Заняття о 23:30 (клуб зачинено)',
     "INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 3, '2026-12-08 23:30', 60, 10);"),
    ('UQ_Schedule_Hall_Time', 'Два заняття в одному залі в той самий час',
     f"INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, {9 if ov['tr'] != 9 else 2}, {ov['hall']}, {dt(ov['start'])}, 60, 10);"),
    ('UQ_Schedule_Trainer_Time', 'Тренер веде два заняття в той самий час',
     f"INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, {ov['tr']}, 7, {dt(ov['start'])}, 60, 10);"),
    ('FK_Schedule_Halls', 'Заняття в неіснуючому залі 99',
     "INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 99, '2026-12-08 15:00', 60, 10);"),
    ('FK_Schedule_Trainers', 'Заняття з неіснуючим тренером 99',
     "INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 99, 3, '2026-12-08 15:00', 60, 10);"),
    ('FK_Schedule_Activities', 'Заняття неіснуючого виду 99',
     "INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (99, 9, 3, '2026-12-08 15:00', 60, 10);"),
    ('CK_Bookings_Status', 'Недопустимий статус бронювання «Maybe»',
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId, Status) VALUES ({free_class['id']}, {some_ms['member']}, 'Maybe');"),
    ('UQ_Bookings_Schedule_Member', 'Повторний запис клієнта на те саме заняття',
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES ({bookings[0]['sched']}, {bookings[0]['member']});"),
    ('FK_Bookings_Schedule', 'Запис на неіснуюче заняття',
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (99999, {some_ms['member']});"),
    ('FK_Bookings_Members', 'Запис неіснуючого клієнта',
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES ({free_class['id']}, 9999);"),
    ('FK_Schedule_Halls (DELETE)', 'Видалення залу, у якому є заняття',
     "DELETE FROM dbo.Halls WHERE HallId = 1;"),
    ('FK_Memberships_Members (DELETE)', 'Видалення клієнта, що має абонементи',
     f"DELETE FROM dbo.Members WHERE MemberId = {some_ms['member']};"),
    ('FK_Memberships_MembershipTypes (DELETE)', 'Видалення типу абонемента, який продавався',
     f"DELETE FROM dbo.MembershipTypes WHERE TypeId = {used_type};"),
    ('FK_Payments_Memberships (DELETE)', 'Видалення оплаченого абонемента',
     f"DELETE FROM dbo.Memberships WHERE MembershipId = {payments[0][0]};"),
    ('TR_Schedule_Validate (50001)', 'Ліміт учасників більший за місткість залу',
     f"UPDATE dbo.Schedule SET MaxParticipants = 100 WHERE ScheduleId = {free_class['id']};"),
    ('TR_Schedule_Validate (50002)', 'Заняття в залі перетинається з іншим (зсув на 30 хв)',
     f"INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (3, {9 if ov['tr'] != 9 else 2}, {ov['hall']}, {dt(ov['start'] + timedelta(minutes=30))}, 60, 10);"),
    ('TR_Schedule_Validate (50003)', 'Тренер має заняття, що перетинається (зсув на 20 хв)',
     f"INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (3, {ov['tr']}, 7, {dt(ov['start'] + timedelta(minutes=20))}, 60, 10);"),
    ('TR_Schedule_Validate (50004)', f"Зменшення ліміту нижче кількості записаних ({len(bookings_of(busy['id']))})",
     f"UPDATE dbo.Schedule SET MaxParticipants = 1 WHERE ScheduleId = {busy['id']};"),
    ('TR_Bookings_Validate (50011)', f"Запис на повністю заповнене заняття №{full['id']}",
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES ({full['id']}, {full_cand});"),
    ('TR_Bookings_Validate (50012)', 'Запис клієнта без абонемента',
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES ({free_class['id']}, {no_ms_member});"),
    ('TR_Bookings_Validate (50012)', 'Запис клієнта із замороженим абонементом',
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES ({frozen_class['id']}, {frozen_member});"),
    ('TR_Bookings_Validate (50013)', f"Запис понад ліміт відвідувань ({limit_case[0]['visits']}) абонемента",
     f"INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES ({limit_case[1]['id']}, {limit_case[0]['member']});"),
    ('TR_MembershipFreezes_Validate (50021)', 'Заморожування поза терміном дії абонемента',
     f"INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES ({multi['id']}, {d(multi['end'] + timedelta(days=5))}, {d(multi['end'] + timedelta(days=10))});"),
    ('TR_MembershipFreezes_Validate (50022)', 'Заморожування перетинається з наявним',
     f"INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES ({multi['id']}, {d(multi['freezes'][0][0] + timedelta(days=2))}, {d(multi['freezes'][0][1] + timedelta(days=3))});"),
    ('TR_MembershipFreezes_Validate (50023)', 'Сумарне заморожування понад 30 днів (7 + 28)',
     f"INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES ({multi['id']}, '2026-12-08', '2027-01-04');"),
    ('TR_MembershipFreezes_Validate (50024)', 'Заморожування скасованого абонемента',
     f"INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES ({cancelled_ms['id']}, {d(cancelled_ms['start'] + timedelta(days=2))}, {d(cancelled_ms['start'] + timedelta(days=4))});"),
    ('usp_FreezeMembership (50032)', 'Заморожування на період, коли клієнт записаний на заняття',
     f"EXEC dbo.usp_FreezeMembership @MembershipId = {bk_ms['id']}, @StartDate = {d(bk_day)}, @EndDate = {d(bk_day + timedelta(days=2))};"),
]
assert multi['end'] >= date(2027, 1, 4), 'абонемент для перевірки 50023 закороткий'
for name, descr, stmt in checks:
    c('')
    c(f'-- {name}: {descr}')
    c('BEGIN TRY')
    c('    BEGIN TRANSACTION;')
    c(f'    {stmt}')
    c('    ROLLBACK TRANSACTION;')
    c(f"    INSERT INTO @r ([Constraint], [Check], Result) VALUES ({q(name)}, {q(descr)}, N'НЕ СПРАЦЮВАЛО');")
    c('END TRY')
    c('BEGIN CATCH')
    c('    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;')
    c(f"    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES ({q(name)}, {q(descr)}, N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());")
    c('END CATCH;')
    if 'IDENTITY_INSERT dbo.Halls ON' in stmt:
        c('SET IDENTITY_INSERT dbo.Halls OFF;')
c('')
c('SELECT No AS [№], [Constraint] AS [Обмеження], [Check] AS [Перевірка], Result AS [Результат], ErrNo AS [Код], Message AS [Повідомлення SQL Server] FROM @r ORDER BY No;')
c("SELECT COUNT(*) AS [Усього перевірок], SUM(CASE WHEN Result = N'Відхилено' THEN 1 ELSE 0 END) AS [Відхилено], SUM(CASE WHEN Result <> N'Відхилено' THEN 1 ELSE 0 END) AS [Не спрацювало] FROM @r;")
c('GO')
open(os.path.join(HERE, '..', '04_check_constraints.sql'), 'w', encoding='utf-8').write('\n'.join(C) + '\n')

print(f'members={len(members)} memberships={len(memberships)} freezes={len(freezes)} payments={len(payments)} '
      f'schedule={len(schedule)} bookings={len(bookings)} debts={len(debt_ms)} checks={len(checks)}')
print('groups:', {g: sum(1 for v in grp.values() if v == g) for g in set(grp.values())})
print('full class', full['id'], full['start'], 'limit case ms', limit_case[0]['id'], 'type', limit_case[0]['type'])
