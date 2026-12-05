// Генерує презентацію до захисту курсової роботи (16:9, 18 слайдів).
// Потрібен пакет pptxgenjs (npm i pptxgenjs). Скріншоти беруться з docs/build/img (python prepare_images.py).
// Запуск: node build_presentation.js  ->  docs/КР_Презентація_Якименко_ТЦР-31.pptx
const path = require('path');
const pptxgen = require('pptxgenjs');

const ROOT = path.join(__dirname, '..');
const IMG = (n) => path.join(__dirname, 'build', 'img', n + '.png');
const OUT = path.join(__dirname, 'КР_Презентація_Якименко_ТЦР-31.pptx');

const THEME = {
  name: 'SportClub',
  headFontFace: 'Arial',
  bodyFontFace: 'Calibri',
  colors: {
    dk1: '1A2238', lt1: 'FFFFFF', dk2: '1F3A5F', lt2: 'EEF2F7',
    accent1: 'F2652E', accent2: '2E8B57', accent3: '2B6CB0', accent4: 'C0392B', accent5: 'F2A93B', accent6: '6B7A90',
    hlink: '2B6CB0', folHlink: '6B7A90',
  },
};

const pres = new pptxgen();
pres.layout = 'LAYOUT_WIDE'; // 13.333 x 7.5 in
pres.author = 'Якименко Олександр Олегович';
pres.title = 'Курсова робота «Спортивний клуб»';
pres.subject = 'Інформаційна система обліку клієнтів, абонементів і занять спортивного клубу';
pres.theme = { headFontFace: THEME.headFontFace, bodyFontFace: THEME.bodyFontFace };
const T = THEME.colors;
const C = { text1: T.dk1, text2: T.dk2, background1: T.lt1, background2: T.lt2,
  accent1: T.accent1, accent2: T.accent2, accent3: T.accent3, accent4: T.accent4, accent5: T.accent5, accent6: T.accent6 };

// ---------- макети ----------
pres.defineSlideMaster({
  title: 'DARK',
  background: { color: C.text2 },
  objects: [
    { placeholder: { options: { name: 'title', type: 'title', x: 0.8, y: 1.6, w: 8.6, h: 2.4, fontSize: 32, bold: true, color: C.background1, valign: 'top', align: 'left', margin: 0 }, text: '' } },
  ],
});
pres.defineSlideMaster({
  title: 'CONTENT',
  background: { color: C.background1 },
  margin: [0.4, 0.6, 0.6, 0.6],
  objects: [
    { placeholder: { options: { name: 'title', type: 'title', x: 0.6, y: 0.35, w: 12.1, h: 0.85, fontSize: 32, bold: true, color: C.text2, valign: 'middle', align: 'left', margin: 0 }, text: '' } },
    { text: { text: 'Курсова робота · ІС «Спортивний клуб» · Якименко О. О., ТЦР-31', options: { x: 0.6, y: 6.95, w: 9, h: 0.3, fontSize: 10, color: C.accent6, margin: 0 } } },
  ],
  slideNumber: { x: 12.1, y: 6.95, w: 0.6, h: 0.3, fontSize: 10, color: C.accent6, align: 'right' },
});

// ---------- допоміжні елементи ----------
const shadow = () => ({ type: 'outer', color: '1A2238', opacity: 0.12, blur: 6, offset: 2, angle: 90 });
function card(s, x, y, w, h, fill = C.background2, name = 'card') {
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h, rectRadius: 0.12, fill: { color: fill }, line: { type: 'none' }, shadow: shadow(), objectName: name });
}
function circle(s, x, y, d, label, fill = C.accent1, size = 16) {
  s.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color: fill }, line: { type: 'none' }, objectName: 'motif' });
  s.addText(String(label), { x, y, w: d, h: d, align: 'center', valign: 'middle', fontSize: size, bold: true, color: C.background1, margin: 0, isTextBox: true });
}
function text(s, t, o) { s.addText(t, { isTextBox: true, margin: 0, color: C.text1, fontSize: 16, valign: 'top', ...o }); }
function bullets(s, items, o) {
  s.addText(items.map((t, i) => ({ text: t, options: { bullet: { indent: 18 }, breakLine: i < items.length - 1 } })),
    { isTextBox: true, margin: 0, color: C.text1, fontSize: 16, valign: 'top', paraSpaceAfter: 8, ...o });
}
function image(s, file, x, y, w, h, frame = true, alt = '') {
  if (frame) s.addShape(pres.shapes.RECTANGLE, { x: x - 0.04, y: y - 0.04, w: w + 0.08, h: h + 0.08, fill: { color: C.background1 }, line: { color: 'C9D3E0', width: 0.75 }, shadow: shadow(), objectName: 'frame' });
  s.addImage({ path: file, x, y, w, h, altText: alt || path.basename(file, '.png') });
}
// Розміщує зображення з природними пропорціями у прямокутнику (центроване).
function fit(s, file, px, x, y, w, h, frame = true, alt = '') {
  const k = Math.min(w / px[0], h / px[1]);
  const iw = px[0] * k, ih = px[1] * k;
  image(s, file, x + (w - iw) / 2, y + (h - ih) / 2, iw, ih, frame, alt);
}
const slide = (section) => pres.addSlide({ masterName: 'CONTENT', sectionTitle: section });

// ===================== 1. Титул =====================
pres.addSection({ title: 'Вступ' });
let s = pres.addSlide({ masterName: 'DARK', sectionTitle: 'Вступ' });
text(s, 'КУРСОВА РОБОТА · ВАРІАНТ 7', { x: 0.8, y: 0.8, w: 8, h: 0.4, fontSize: 14, bold: true, color: C.accent1, charSpacing: 2 });
s.addText('Розробка стратегії, аналіз, концептуальне моделювання та проектування БД та ІС «Спортивний клуб»', { placeholder: 'title' });
text(s, 'Дисципліна «Технології проектування та адміністрування баз даних та сховищ даних»', { x: 0.8, y: 4.1, w: 8.4, h: 0.7, fontSize: 16, color: 'CADCFC' });
text(s, [
  { text: 'Виконав: ', options: { color: 'CADCFC' } }, { text: 'студент групи ТЦР-31 Якименко Олександр Олегович', options: { color: C.background1, breakLine: true } },
  { text: 'Керівник: ', options: { color: 'CADCFC' } }, { text: 'ст. викладач кафедри ТЦР Гордієнко К. О.', options: { color: C.background1 } },
], { x: 0.8, y: 5.2, w: 8.6, h: 0.9, fontSize: 16, paraSpaceAfter: 6 });
text(s, 'Київ – 2026', { x: 0.8, y: 6.6, w: 4, h: 0.4, fontSize: 14, color: 'CADCFC' });
[['10', 'таблиць у 3НФ'], ['3', 'тригери бізнес-правил'], ['10', 'аналітичних запитів'], ['62', 'автотестів пройдено']].forEach(([n, l], i) => {
  const y = 1.0 + i * 1.35;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 10.0, y, w: 2.6, h: 1.1, rectRadius: 0.12, fill: { color: '2B4A73' }, line: { type: 'none' }, objectName: 'stat' });
  text(s, n, { x: 10.2, y: y + 0.12, w: 2.3, h: 0.55, fontSize: 30, bold: true, color: C.accent1 });
  text(s, l, { x: 10.2, y: y + 0.68, w: 2.3, h: 0.35, fontSize: 13, color: C.background1 });
});

// ===================== 2. Предметна область =====================
s = slide('Вступ');
s.addText('Предметна область і проблема', { placeholder: 'title' });
text(s, 'Міський спортивний клуб: 7 залів, 10 тренерів, 15 видів групових занять, абонементи 8 типів. Облік ведеться в Excel і паперовому журналі.', { x: 0.6, y: 1.45, w: 5.2, h: 1.3, fontSize: 18 });
card(s, 0.6, 3.0, 5.2, 3.2);
text(s, 'Хто працює з системою', { x: 0.9, y: 3.2, w: 4.6, h: 0.4, fontSize: 18, bold: true, color: C.text2 });
bullets(s, ['Адміністратор рецепції — клієнти, продажі, оплати, записи', 'Менеджер — довідники, розклад, звіти', 'Тренер — розклад і списки записаних'], { x: 0.9, y: 3.75, w: 4.6, h: 2.7 });
[['Переповнені заняття', 'записують більше людей, ніж вміщує зал'],
 ['Накладки в розкладі', 'один зал або тренер на двох заняттях одночасно'],
 ['Прострочені абонементи', 'клієнт відвідує клуб без чинного абонемента'],
 ['Невидимі борги', 'часткові оплати губляться, борг ніхто не бачить']].forEach(([h, d], i) => {
  const y = 1.45 + i * 1.3;
  circle(s, 6.4, y + 0.15, 0.7, '!', C.accent4, 22);
  text(s, h, { x: 7.3, y: y + 0.05, w: 5.4, h: 0.45, fontSize: 18, bold: true, color: C.text2 });
  text(s, d, { x: 7.3, y: y + 0.5, w: 5.4, h: 0.45, fontSize: 15, color: C.accent6 });
});

// ===================== 3. Мета й задачі =====================
s = slide('Вступ');
s.addText('Мета й задачі роботи', { placeholder: 'title' });
card(s, 0.6, 1.45, 12.1, 1.35, C.text2);
text(s, [{ text: 'Мета: ', options: { bold: true, color: C.accent1 } },
  { text: 'спроектувати й реалізувати базу даних та інформаційну систему, що автоматизує основні бізнес-процеси клубу та гарантує цілісність даних.', options: { color: C.background1 } }],
  { x: 0.95, y: 1.6, w: 11.4, h: 1.05, fontSize: 19, valign: 'middle' });
[['Стратегія', 'межі системи, ролі, вимоги до інформаційного забезпечення'],
 ['Аналіз ПО', 'бізнес-процеси, 10 сутностей, атрибути, бізнес-правила'],
 ['Концептуальна модель', 'ER-діаграма в нотації «воронячої лапки»'],
 ['Логічна і фізична модель', 'реляційна схема в 3НФ, MS SQL Server 2022, тригери'],
 ['Інформаційна система', 'C# / WinForms / EF Core: CRUD, пошук, валідація'],
 ['Запити й тести', '10 аналітичних запитів, 62 автоматичних тестів']].forEach(([h, d], i) => {
  const col = i % 2, row = Math.floor(i / 2);
  const x = 0.6 + col * 6.2, y = 3.15 + row * 1.2;
  circle(s, x, y + 0.1, 0.7, i + 1);
  text(s, h, { x: x + 0.9, y: y + 0.02, w: 5.0, h: 0.42, fontSize: 18, bold: true, color: C.text2 });
  text(s, d, { x: x + 0.9, y: y + 0.45, w: 5.0, h: 0.45, fontSize: 15, color: C.accent6 });
});

// ===================== 4. Бізнес-процеси =====================
pres.addSection({ title: 'Аналіз і моделювання' });
s = slide('Аналіз і моделювання');
s.addText('Бізнес-процеси клубу', { placeholder: 'title' });
const steps = ['Реєстрація клієнта', 'Продаж абонемента', 'Оплата (частинами)', 'Заморожування', 'Розклад занять', 'Запис на заняття', 'Відмітка відвідування'];
steps.forEach((t, i) => {
  s.addShape(i === 0 ? pres.shapes.PENTAGON : pres.shapes.CHEVRON, { x: 0.6 + i * 1.74, y: 1.55, w: 1.84, h: 1.05, fill: { color: i % 2 ? C.text2 : '2B4A73' }, line: { type: 'none' }, objectName: 'step' });
});
// Підписи — після всіх фігур, щоб наступний шеврон не перекривав текст попереднього.
steps.forEach((t, i) => text(s, t, { x: 0.6 + i * 1.74 + (i ? 0.4 : 0.1), y: 1.55, w: i ? 1.34 : 1.5, h: 1.05, fontSize: 12, bold: true, color: C.background1, align: 'center', valign: 'middle' }));
text(s, 'Підсумок усіх процесів — звітність: дохід, борги, заповненість занять, рейтинг тренерів, відвідуваність', { x: 0.6, y: 2.8, w: 12.1, h: 0.4, fontSize: 15, italic: true, color: C.accent6 });
[['Адміністратор рецепції', ['реєструє клієнтів', 'продає абонементи й приймає оплату', 'записує на заняття, відмічає відвідування']],
 ['Менеджер клубу', ['веде довідники: зали, тренери, тарифи', 'складає розклад без накладок', 'аналізує звіти й зведені таблиці']],
 ['Тренер', ['переглядає свій розклад', 'бачить список записаних', 'контролює заповненість занять']]].forEach(([h, items], i) => {
  const x = 0.6 + i * 4.1;
  card(s, x, 3.45, 3.9, 3.2);
  circle(s, x + 0.3, 3.7, 0.65, ['А', 'М', 'Т'][i], C.accent1, 18);
  text(s, h, { x: x + 1.1, y: 3.72, w: 2.7, h: 0.6, fontSize: 18, bold: true, color: C.text2, valign: 'middle' });
  bullets(s, items, { x: x + 0.3, y: 4.55, w: 3.4, h: 2.0, fontSize: 15 });
});

// ===================== 5. Бізнес-правила =====================
s = slide('Аналіз і моделювання');
s.addText('Ключові бізнес-правила', { placeholder: 'title' });
[['Місткість', 'Ліміт учасників ≤ місткості залу; активних записів ≤ ліміту заняття', 'тригер'],
 ['Без накладок', 'Зал і тренер не можуть бути зайняті двома заняттями одночасно', 'тригер'],
 ['Чинний абонемент', 'Запис лише з діючим незамороженим абонементом і невичерпаним лімітом', 'тригер + сервіс'],
 ['Заморожування', 'Період ≤ 30 днів, сумарно ≤ 30, у межах дії; продовжує абонемент', 'процедура'],
 ['Оплата', 'Частинами, без переплати; борг = ціна − сума оплат (обчислюється)', 'сервіс + view'],
 ['Клієнт', 'Від 14 років; телефон +380XXXXXXXXX унікальний; e-mail унікальний', 'CHECK + UNIQUE']].forEach(([h, d, where], i) => {
  const col = i % 3, row = Math.floor(i / 3);
  const x = 0.6 + col * 4.1, y = 1.5 + row * 2.65;
  card(s, x, y, 3.9, 2.4);
  circle(s, x + 0.25, y + 0.25, 0.6, i + 1, C.accent1, 16);
  text(s, h, { x: x + 1.0, y: y + 0.3, w: 2.75, h: 0.5, fontSize: 18, bold: true, color: C.text2, valign: 'middle' });
  text(s, d, { x: x + 0.25, y: y + 1.0, w: 3.4, h: 0.95, fontSize: 14 });
  text(s, where, { x: x + 0.25, y: y + 1.95, w: 3.4, h: 0.3, fontSize: 12, bold: true, color: C.accent3 });
});

// ===================== 6. Сутності =====================
s = slide('Аналіз і моделювання');
s.addText('Сутності та зв\'язки', { placeholder: 'title' });
[['10', 'сутностей'], ['63', 'атрибути'], ['9', 'зв\'язків 1:N']].forEach(([n, l], i) => {
  const y = 1.5 + i * 1.7;
  card(s, 0.6, y, 3.0, 1.45);
  text(s, n, { x: 0.85, y: y + 0.1, w: 2.5, h: 0.8, fontSize: 44, bold: true, color: C.accent1 });
  text(s, l, { x: 0.85, y: y + 0.9, w: 2.5, h: 0.4, fontSize: 16, color: C.text2 });
});
[['Довідники', ['Зал', 'Тренер', 'Вид заняття', 'Тип абонемента'], C.accent3],
 ['Продажі', ['Клієнт', 'Абонемент', 'Оплата', 'Заморожування'], C.accent1],
 ['Заняття', ['Заняття (розклад)', 'Бронювання'], C.accent2]].forEach(([h, items, color], r) => {
  const y = 1.5 + r * 1.7;
  text(s, h, { x: 4.0, y: y, w: 3, h: 0.4, fontSize: 16, bold: true, color: C.accent6 });
  items.forEach((t, i) => {
    const x = 4.0 + i * 2.2;
    s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: y + 0.45, w: 2.05, h: 0.85, rectRadius: 0.1, fill: { color }, line: { type: 'none' }, objectName: 'entity' });
    text(s, t, { x, y: y + 0.45, w: 2.05, h: 0.85, fontSize: 15, bold: true, color: C.background1, align: 'center', valign: 'middle' });
  });
});
card(s, 8.4, 5.35, 4.3, 0.85, C.background2);
text(s, [{ text: 'M:N  ', options: { bold: true, color: C.accent1 } }, { text: 'Клієнт ↔ Заняття — через Бронювання (час запису, статус)' }],
  { x: 8.6, y: 5.35, w: 4.0, h: 0.85, fontSize: 14, valign: 'middle' });

// ===================== 7. ER =====================
s = slide('Аналіз і моделювання');
s.addText('Даталогічна модель (ER-діаграма)', { placeholder: 'title' });
fit(s, path.join(ROOT, 'db', 'er', 'er_diagram.png'), [2060, 2156], 0.6, 1.4, 6.6, 5.35, true, 'ER-діаграма бази даних SportClubKR');
text(s, 'Нотація «воронячої лапки»', { x: 7.7, y: 1.5, w: 5.0, h: 0.45, fontSize: 18, bold: true, color: C.text2 });
bullets(s, ['Риска — «один», лапка — «багато»', 'Риска біля лінії — обов\'язкова участь, коло — необов\'язкова', 'PK / FK / UQ позначено біля стовпців', 'Діаграму згенеровано з метаданих БД (sys.tables, sys.foreign_keys) — вона точно відповідає фізичній схемі'],
  { x: 7.7, y: 2.1, w: 5.0, h: 3.0, fontSize: 16 });
card(s, 7.7, 5.35, 5.0, 1.35, C.background2);
text(s, [{ text: 'Центр моделі — Абонемент: ', options: { bold: true, color: C.text2 } }, { text: 'від нього залежать оплати, заморожування й право на запис' }],
  { x: 7.95, y: 5.45, w: 4.5, h: 1.15, fontSize: 15, valign: 'middle' });

// ===================== 8. Фізична модель =====================
pres.addSection({ title: 'База даних' });
s = slide('База даних');
s.addText('Фізична модель у MS SQL Server 2022', { placeholder: 'title' });
[['10', 'PRIMARY KEY'], ['9', 'FOREIGN KEY'], ['9 + 2', 'UNIQUE + фільтровані'], ['26', 'CHECK'], ['11', 'DEFAULT'], ['9', 'індексів IX_']].forEach(([n, l], i) => {
  const col = i % 3, row = Math.floor(i / 3);
  const x = 0.6 + col * 2.35, y = 1.5 + row * 1.6;
  card(s, x, y, 2.15, 1.4);
  text(s, n, { x: x + 0.2, y: y + 0.12, w: 1.8, h: 0.7, fontSize: 32, bold: true, color: C.accent1 });
  text(s, l, { x: x + 0.2, y: y + 0.85, w: 1.85, h: 0.4, fontSize: 14, color: C.text2 });
});
text(s, 'Об\'єкти для правил, які не виразити декларативно', { x: 0.6, y: 4.85, w: 6.9, h: 0.4, fontSize: 16, bold: true, color: C.text2 });
bullets(s, ['3 тригери: TR_Bookings_Validate, TR_Schedule_Validate, TR_MembershipFreezes_Validate', 'процедура usp_FreezeMembership (транзакція), функція fn_ActiveMembership', '3 представлення для звітів: борг, розклад, статистика тренерів'], { x: 0.6, y: 5.3, w: 6.9, h: 1.5, fontSize: 14, paraSpaceAfter: 4 });
s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 7.8, y: 1.5, w: 4.9, h: 5.25, rectRadius: 0.1, fill: { color: C.text1 }, line: { type: 'none' }, objectName: 'code' });
text(s, 'TR_Bookings_Validate (фрагмент)', { x: 8.05, y: 1.65, w: 4.5, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
text(s, [
  'CREATE TRIGGER dbo.TR_Bookings_Validate',
  'ON dbo.Bookings AFTER INSERT, UPDATE AS',
  'BEGIN',
  '  -- 1. Вільні місця',
  '  IF EXISTS (SELECT 1 FROM ... x',
  '    JOIN dbo.Schedule s ON ...',
  '    WHERE (SELECT COUNT(*)',
  '      FROM dbo.Bookings b',
  '      WHERE b.ScheduleId = x.ScheduleId',
  '      AND b.Status <> \'Cancelled\')',
  '      > s.MaxParticipants)',
  '    THROW 50011,',
  '      N\'На занятті немає вільних місць.\', 1;',
  '  -- 2. Чинний абонемент  -> 50012',
  '  -- 3. Ліміт відвідувань  -> 50013',
  'END',
].join('\n'), { x: 8.05, y: 2.1, w: 4.5, h: 4.5, fontSize: 12, fontFace: 'Courier New', color: 'E6EDF7' });

// ===================== 9. 3НФ =====================
s = slide('База даних');
s.addText('Нормалізація до 3НФ', { placeholder: 'title' });
[['1НФ', 'Атрибути атомарні', 'ПІБ розділено на прізвище, ім\'я, по батькові; немає списків у полях'],
 ['2НФ', 'Немає часткових залежностей', 'Сурогатні прості первинні ключі (IDENTITY), природні ключі — UNIQUE'],
 ['3НФ', 'Немає транзитивних залежностей', 'Назва тарифу — лише в MembershipTypes; похідні величини не зберігаються']].forEach(([n, h, d], i) => {
  const x = 0.6 + i * 4.1;
  card(s, x, 1.5, 3.9, 3.0);
  circle(s, x + 0.3, 1.75, 1.0, n, i === 2 ? C.accent1 : C.text2, 18);
  text(s, h, { x: x + 1.5, y: 1.8, w: 2.25, h: 0.9, fontSize: 17, bold: true, color: C.text2, valign: 'middle' });
  text(s, d, { x: x + 0.3, y: 3.0, w: 3.3, h: 1.35, fontSize: 15 });
});
card(s, 0.6, 4.85, 5.9, 1.85, C.background2);
text(s, 'Обчислюється, а не зберігається', { x: 0.85, y: 5.0, w: 5.4, h: 0.4, fontSize: 16, bold: true, color: C.text2 });
text(s, 'борг, сума оплат, стан абонемента, кількість вільних місць — у представленнях vw_MembershipBalance і vw_ScheduleDetails', { x: 0.85, y: 5.45, w: 5.4, h: 1.15, fontSize: 15 });
card(s, 6.8, 4.85, 5.9, 1.85, C.background2);
text(s, 'Свідоме уточнення', { x: 7.05, y: 5.0, w: 5.4, h: 0.4, fontSize: 16, bold: true, color: C.accent1 });
text(s, 'Memberships.Price — не дублікат ціни тарифу: це ціна на момент продажу. Тариф може подорожчати, а сума угоди з клієнтом — ні', { x: 7.05, y: 5.45, w: 5.4, h: 1.15, fontSize: 15 });

// ===================== 10. Архітектура =====================
pres.addSection({ title: 'Інформаційна система' });
s = slide('Інформаційна система');
s.addText('Архітектура інформаційної системи', { placeholder: 'title' });
fit(s, path.join(__dirname, 'arch', 'architecture.png'), [2000, 1200], 0.6, 1.45, 8.4, 5.3, true, 'Схема архітектури: WinForms, Core, Data, SQL Server');
[['WinForms', 'сторінки, форми, рівень 1 валідації'], ['Core', 'сервіси, бізнес-правила, 10 запитів'], ['Data', 'EF Core 10, Fluent API, 10 сутностей'], ['SQL Server', 'обмеження, тригери, представлення']].forEach(([h, d], i) => {
  const y = 1.5 + i * 1.32;
  circle(s, 9.4, y + 0.1, 0.6, i + 1);
  text(s, h, { x: 10.2, y: y, w: 2.6, h: 0.4, fontSize: 17, bold: true, color: C.text2 });
  text(s, d, { x: 10.2, y: y + 0.42, w: 2.6, h: 0.7, fontSize: 14, color: C.accent6 });
});

// ===================== 11. Технології =====================
s = slide('Інформаційна система');
s.addText('Обрані технології', { placeholder: 'title' });
const H = (t) => ({ text: t, options: { bold: true, color: C.background1, fill: { color: C.text2 } } });
s.addTable([
  [H('Складова'), H('Вибір'), H('Чому')],
  ['СУБД', 'MS SQL Server 2022 Express', 'безкоштовна, тригери, процедури, фільтровані індекси, Ukrainian_100_CI_AS'],
  ['Мова й платформа', 'C# / .NET 10', 'статична типізація, nullable-аналіз, швидкий запуск'],
  ['Інтерфейс', 'Windows Forms', 'таблиці й форми «з коробки», робота на рецепції без сервера'],
  ['ORM', 'Entity Framework Core 10', 'LINQ → SQL, ToQueryString() для показу SQL, database-first'],
  ['Тести', 'xUnit', '62 інтеграційних тестів на окремій БД SportClubKR_Test'],
  ['Версії', 'Git', 'історія змін; скрипти БД і код в одному репозиторії'],
], { x: 0.6, y: 1.5, w: 12.1, colW: [2.4, 3.3, 6.4], fontSize: 15, color: C.text1, rowH: 0.62, valign: 'middle',
  border: { type: 'solid', pt: 0.75, color: 'C9D3E0' }, fill: { color: C.background1 }, margin: [0.05, 0.12, 0.05, 0.12] });

// ===================== 12. CRUD =====================
s = slide('Інформаційна система');
s.addText('CRUD-операції для 10 сутностей', { placeholder: 'title' });
fit(s, IMG('memberships'), [1357, 704], 0.6, 1.45, 8.6, 4.5, true, 'Сторінка «Абонементи»');
bullets(s, ['Однакова будова сторінок: пошук, дії, таблиця', 'Назви пов\'язаних записів замість ідентифікаторів', 'Модальні форми: ComboBox для FK, DateTimePicker, NumericUpDown', 'Видалення лише з підтвердженням'], { x: 9.55, y: 1.5, w: 3.2, h: 4.5, fontSize: 15 });
card(s, 0.6, 6.15, 12.1, 0.6, C.background2);
text(s, [{ text: 'Бізнес-операції: ', options: { bold: true, color: C.accent1 } }, { text: 'продаж абонемента · прийняття оплати · заморожування · запис на заняття · відмітка відвідування' }],
  { x: 0.85, y: 6.15, w: 11.6, h: 0.6, fontSize: 15, valign: 'middle' });

// ===================== 13. Валідація =====================
s = slide('Інформаційна система');
s.addText('Валідація та обробка помилок', { placeholder: 'title' });
fit(s, IMG('member_validation_ui'), [574, 557], 0.6, 1.45, 5.3, 5.3, true, 'Форма клієнта з помилками валідації');
[['Інтерфейс', 'обов\'язкові поля, формати, діапазони — ErrorProvider і текст під полем', C.accent3],
 ['Сервіс', 'бізнес-правила (вік, накладки, абонемент, переплата) — ValidationException з прив\'язкою до поля', C.accent1],
 ['СУБД', 'PK/FK/UNIQUE/CHECK і тригери; коди 2627, 547, 515, 50001–50032 → зрозуміле повідомлення', C.accent2]].forEach(([h, d, color], i) => {
  const y = 1.5 + i * 1.55;
  card(s, 6.3, y, 6.4, 1.35);
  circle(s, 6.55, y + 0.33, 0.7, i + 1, color);
  text(s, h, { x: 7.5, y: y + 0.12, w: 5.0, h: 0.4, fontSize: 17, bold: true, color: C.text2 });
  text(s, d, { x: 7.5, y: y + 0.52, w: 5.0, h: 0.75, fontSize: 14 });
});
text(s, 'Глобальний обробник: застосунок не падає за жодного введення, подробиці — у журнал errors.log', { x: 6.3, y: 6.25, w: 6.4, h: 0.5, fontSize: 14, italic: true, color: C.accent6 });

// ===================== 14. Пошук і запити =====================
s = slide('Інформаційна система');
s.addText('Розширений пошук і 10 запитів', { placeholder: 'title' });
fit(s, IMG('members_search'), [1357, 609], 0.6, 1.45, 6.6, 2.96, true, 'Розширений пошук клієнтів');
text(s, 'Пошук за кількома критеріями одночасно: частина ПІБ, телефон, стать, вік, стан абонемента', { x: 0.6, y: 4.6, w: 6.6, h: 0.7, fontSize: 15 });
card(s, 0.6, 5.45, 6.6, 1.3, C.background2);
text(s, [{ text: 'Кожен запит: ', options: { bold: true, color: C.text2 } }, { text: 'параметри → «Виконати» (F5) → таблиця з підсумком; «Показати SQL» і експорт у CSV' }],
  { x: 0.85, y: 5.5, w: 6.1, h: 1.2, fontSize: 15, valign: 'middle' });
['Розклад занять з деталями', 'Заповненість занять (топ-N)', 'Дохід: місяці × тарифи (pivot)', 'Абонементи, що спливають', 'Боржники (GROUP BY + HAVING)', 'Рейтинг тренерів',
 'Відвідуваність за видами', 'Клієнти без записів (NOT EXISTS)', 'Завантаженість залів (pivot)', 'Вікові групи й стать'].forEach((t, i) => {
  const y = 1.5 + i * 0.53;
  circle(s, 7.6, y, 0.42, i + 1, i === 2 || i === 8 ? C.accent1 : C.text2, 12);
  text(s, t, { x: 8.2, y, w: 4.5, h: 0.42, fontSize: 15, valign: 'middle' });
});

// ===================== 15. Звіти =====================
s = slide('Інформаційна система');
s.addText('Зведені таблиці та звіти', { placeholder: 'title' });
fit(s, IMG('report_revenue'), [1073, 665], 0.6, 1.45, 7.4, 4.59, true, 'Зведена таблиця доходу за місяцями і типами абонементів');
s.addChart(pres.charts.BAR, [{ name: 'Надходження', labels: ['Сер', 'Вер', 'Жов', 'Лис', 'Гру'], values: [700, 13150, 21865, 60988, 1465] }], {
  x: 8.4, y: 1.45, w: 4.3, h: 3.5, barDir: 'col', chartColors: [C.accent1], showLegend: false,
  showTitle: true, title: 'Надходження оплат за місяцями, грн', titleFontSize: 13, titleColor: C.text2, titleFontFace: 'Calibri',
  showValue: true, dataLabelPosition: 'outEnd', dataLabelFontSize: 11, dataLabelColor: C.text1, dataLabelFormatCode: '#,##0', dataLabelFontFace: 'Calibri',
  catAxisLabelFontSize: 12, catAxisLabelColor: C.accent6, catAxisLabelFontFace: 'Calibri', valAxisHidden: true,
  valGridLine: { style: 'none' }, catGridLine: { style: 'none' }, barGapWidthPct: 60,
});
[['98 168 грн', 'дохід за 07–12.2026'], ['15 277 грн', 'сума боргів на 05.12']].forEach(([n, l], i) => {
  const x = 8.4 + i * 2.2;
  card(s, x, 5.2, 2.05, 1.5);
  text(s, n, { x: x + 0.15, y: 5.3, w: 1.85, h: 0.6, fontSize: 20, bold: true, color: C.accent1 });
  text(s, l, { x: x + 0.15, y: 5.9, w: 1.85, h: 0.65, fontSize: 13, color: C.text2 });
});
text(s, 'Рядки — місяці, стовпці — типи абонементів, підсумки по рядках і стовпцях (рядок «УСЬОГО»)', { x: 0.6, y: 6.2, w: 7.4, h: 0.5, fontSize: 14, italic: true, color: C.accent6 });

// ===================== 16. Тестування =====================
pres.addSection({ title: 'Результати' });
s = slide('Результати');
s.addText('Тестування', { placeholder: 'title' });
[['62 / 62', 'автотестів xUnit пройдено', C.accent2], ['65 / 65', 'спроб порушити обмеження відхилено СУБД', C.accent2], ['8', 'запитів звірено з незалежним SQL', C.accent1]].forEach(([n, l, color], i) => {
  const x = 0.6 + i * 4.1;
  card(s, x, 1.5, 3.9, 1.9);
  text(s, n, { x: x + 0.3, y: 1.65, w: 3.3, h: 0.95, fontSize: 44, bold: true, color });
  text(s, l, { x: x + 0.3, y: 2.6, w: 3.3, h: 0.7, fontSize: 15, color: C.text2 });
});
text(s, 'Що перевіряють тести', { x: 0.6, y: 3.75, w: 6, h: 0.4, fontSize: 18, bold: true, color: C.text2 });
bullets(s, ['CRUD кожної сутності на окремій тестовій БД SportClubKR_Test', 'бізнес-правила сервісного шару й тригерів (місця, накладки, абонемент, заморожування)', 'переклад помилок SQL Server на зрозумілі повідомлення', 'результати звітів: збіг з SQL, сортування, підсумки', 'відповідність моделі EF Core схемі БД'], { x: 0.6, y: 4.25, w: 7.2, h: 2.5, fontSize: 15, paraSpaceAfter: 6 });
card(s, 8.2, 3.75, 4.5, 2.3, C.background2);
text(s, 'Скрипт 04_check_constraints.sql', { x: 8.45, y: 3.9, w: 4.0, h: 0.4, fontSize: 16, bold: true, color: C.text2 });
text(s, 'кожна некоректна операція — у власній транзакції з відкатом; очікуваний код помилки порівнюється з фактичним (2627, 547, 515, 50002, 50011…)', { x: 8.45, y: 4.4, w: 4.0, h: 2.2, fontSize: 14 });

// ===================== 17. Висновки =====================
s = slide('Результати');
s.addText('Висновки та розвиток', { placeholder: 'title' });
text(s, 'Зроблено', { x: 0.6, y: 1.5, w: 6, h: 0.45, fontSize: 20, bold: true, color: C.accent2 });
['Стратегія й аналіз: 10 сутностей, бізнес-правила, ролі', 'ER-модель і реляційна схема в 3НФ', 'БД SportClubKR: 10 таблиць, 26 CHECK, 3 тригери, процедура, 3 view', 'ІС на C# / WinForms / EF Core: CRUD, пошук, 3 рівні валідації', '10 аналітичних запитів з показом SQL; 62 тести'].forEach((t, i) => {
  const y = 2.1 + i * 0.9;
  circle(s, 0.6, y + 0.05, 0.5, '✓', C.accent2, 14);
  text(s, t, { x: 1.3, y, w: 5.3, h: 0.7, fontSize: 15, valign: 'middle' });
});
card(s, 7.0, 1.5, 5.7, 4.75, C.background2);
text(s, 'Напрями розвитку', { x: 7.3, y: 1.7, w: 5.1, h: 0.45, fontSize: 20, bold: true, color: C.accent1 });
bullets(s, ['Ролі БД і автентифікація для адміністратора, менеджера, тренера', 'Журнал змін: хто й коли змінив запис', 'Модель відновлення FULL і щоденне резервне копіювання', 'Оплата карткою через POS-термінал, SMS-нагадування', 'Індивідуальні тренування, лист очікування на заняття', 'Веб-API для кількох філій на основі шарів Data і Core'],
  { x: 7.3, y: 2.3, w: 5.1, h: 4.3, fontSize: 15, paraSpaceAfter: 6 });

// ===================== 18. Дякую =====================
s = pres.addSlide({ masterName: 'DARK', sectionTitle: 'Результати' });
s.addText('Дякую за увагу!', { placeholder: 'title' });
text(s, 'Готовий відповісти на запитання', { x: 0.8, y: 3.1, w: 8, h: 0.6, fontSize: 22, color: 'CADCFC' });
text(s, 'Якименко Олександр Олегович · група ТЦР-31', { x: 0.8, y: 5.6, w: 9, h: 0.45, fontSize: 16, color: C.background1 });
text(s, 'ІС «Спортивний клуб» · MS SQL Server 2022 · C# / .NET 10 · EF Core 10', { x: 0.8, y: 6.1, w: 9, h: 0.45, fontSize: 14, color: 'CADCFC' });
circle(s, 10.2, 2.0, 2.2, '7', C.accent1, 72);
text(s, 'варіант', { x: 10.2, y: 4.35, w: 2.2, h: 0.4, fontSize: 16, color: 'CADCFC', align: 'center' });

(async () => {
  await pres.writeFile({ fileName: OUT });
  // Прибрати записи-теки з ZIP (через них файл погано відкривається з хмарних сховищ).
  const fs = require('fs');
  const JSZip = require(require.resolve('jszip', { paths: [require.resolve('pptxgenjs')] }));
  const src = await JSZip.loadAsync(fs.readFileSync(OUT));
  const out = new JSZip();
  for (const f of Object.values(src.files)) if (!f.dir) out.file(f.name, await f.async('nodebuffer'), { createFolders: false });
  fs.writeFileSync(OUT, await out.generateAsync({ type: 'nodebuffer', compression: 'DEFLATE' }));
  console.log('written', OUT);
})();
