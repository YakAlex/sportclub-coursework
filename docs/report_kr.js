// Генератор пояснювальної записки курсової роботи (.docx), створений на основі tools/report.js.
// Оформлення за методичкою: Times New Roman 12 пт, інтервал 1,5; поля: ліве 20, праве 10,
// верхнє й нижнє 20 мм; номер сторінки вгорі праворуч. Титульний аркуш і завдання входять у
// нумерацію, але номера на них немає. Таблиці, рисунки й лістинги нумеруються в межах розділу.
const fs = require('fs');
const path = require('path');
const docxPath = require.resolve('docx', { paths: [__dirname, path.join(__dirname, '../../tools')] });
const {
  Document, Packer, Paragraph, TextRun, ImageRun, Table, TableRow, TableCell, TableOfContents,
  AlignmentType, HeadingLevel, WidthType, BorderStyle, ShadingType, PageNumber,
  Header, VerticalAlign, TableLayoutType, SectionType, TabStopType,
} = require(docxPath);

const MM = 56.7; // 1 мм у DXA
const FONT = 'Times New Roman';
const PAGE_W = 11906, PAGE_H = 16838; // A4
const MARGIN_L = Math.round(20 * MM), MARGIN_R = Math.round(10 * MM);
const CONTENT_W = PAGE_W - MARGIN_L - MARGIN_R;
const LINE_15 = 360;
const INDENT = Math.round(12.5 * MM);
const PX_W = 640; // ширина області тексту в пікселях зображення (96 dpi ≈ 170 мм)

// Текст з простою розміткою: **жирний**, _курсив_ (лише в межах одного рядка).
function runs(text, base = {}) {
  const out = [];
  // _курсив_ лише між пробілами/розділовими знаками, щоб не чіпати Ukrainian_100_CI_AS, usp_FreezeMembership тощо
  const re = /(\*\*[^*]+\*\*|(?<![0-9A-Za-zА-Яа-яІіЇїЄєҐґ'])_[^_\s][^_]*_(?![0-9A-Za-zА-Яа-яІіЇїЄєҐґ]))/g;
  let last = 0, m;
  while ((m = re.exec(text))) {
    if (m.index > last) out.push(new TextRun({ text: text.slice(last, m.index), font: FONT, size: base.size || 24, bold: base.bold, italics: base.italics }));
    const t = m[0];
    if (t.startsWith('**')) out.push(new TextRun({ text: t.slice(2, -2), font: FONT, size: base.size || 24, bold: true, italics: base.italics }));
    else out.push(new TextRun({ text: t.slice(1, -1), font: FONT, size: base.size || 24, bold: base.bold, italics: true }));
    last = m.index + t.length;
  }
  if (last < text.length) out.push(new TextRun({ text: text.slice(last), font: FONT, size: base.size || 24, bold: base.bold, italics: base.italics }));
  return out;
}

const p = (text, o = {}) => new Paragraph({
  alignment: o.align ?? AlignmentType.JUSTIFIED,
  indent: o.noIndent ? undefined : { firstLine: INDENT },
  spacing: { line: o.line ?? LINE_15, before: o.before ?? 0, after: o.after ?? 0 },
  keepNext: o.keepNext, keepLines: o.keepLines, pageBreakBefore: o.pageBreakBefore,
  children: runs(text, o),
});
const center = (text, o = {}) => p(text, { ...o, align: AlignmentType.CENTER, noIndent: true });

function pngSize(file) {
  const b = fs.readFileSync(file);
  if (b.readUInt32BE(0) !== 0x89504e47) throw new Error('Очікується PNG: ' + file);
  return { w: b.readUInt32BE(16), h: b.readUInt32BE(20) };
}

function imageRun(file, widthPx, maxHeightPx) {
  const { w, h } = pngSize(file);
  const k = Math.min(widthPx / w, maxHeightPx / h);
  return new ImageRun({ type: 'png', data: fs.readFileSync(file), transformation: { width: Math.round(w * k), height: Math.round(h * k) } });
}

const line = { style: BorderStyle.SINGLE, size: 4, color: '000000' };
const borders = { top: line, bottom: line, left: line, right: line };
const none = { style: BorderStyle.NONE, size: 0, color: 'FFFFFF' };
const noBorders = { top: none, bottom: none, left: none, right: none, insideHorizontal: none, insideVertical: none };

function table(spec) {
  const totalMM = spec.widths.reduce((a, b) => a + b, 0);
  const widths = spec.widths.map(w => Math.round(w / totalMM * CONTENT_W));
  widths[widths.length - 1] += CONTENT_W - widths.reduce((a, b) => a + b, 0);
  const size = spec.fontSize || 20;
  const cell = (c, col, header) => {
    const o = typeof c === 'string' ? { text: c } : c;
    const span = o.colSpan || 1;
    return new TableCell({
      width: { size: widths.slice(col, col + span).reduce((a, b) => a + b, 0), type: WidthType.DXA },
      borders, columnSpan: o.colSpan, verticalAlign: VerticalAlign.CENTER,
      shading: header ? { type: ShadingType.CLEAR, color: 'auto', fill: 'D9E2F3' } : undefined,
      margins: { top: 20, bottom: 20, left: 70, right: 70 },
      children: String(o.text).split('\n').map(t => new Paragraph({
        alignment: o.align ?? (header ? AlignmentType.CENTER : AlignmentType.LEFT),
        spacing: { line: 240 },
        children: runs(t, { size, bold: header || o.bold }),
      })),
    });
  };
  const rows = [];
  if (spec.header) rows.push(new TableRow({ tableHeader: true, cantSplit: true, children: spec.header.map((c, i) => cell(c, i, true)) }));
  for (const r of spec.rows) {
    let col = 0;
    rows.push(new TableRow({ cantSplit: true, children: r.map(c => { const x = cell(c, col, false); col += (c.colSpan || 1); return x; }) }));
  }
  return new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: widths, layout: TableLayoutType.FIXED, rows });
}

function code(text, size = 20) {
  const lines = text.replace(/\r/g, '').replace(/^﻿/, '').replace(/\s+$/, '').split('\n');
  return lines.map((l, i) => new Paragraph({
    spacing: { line: 240, before: 0, after: i === lines.length - 1 ? 160 : 0 },
    keepNext: lines.length <= 30 && i < lines.length - 1,
    shading: { type: ShadingType.CLEAR, color: 'auto', fill: 'F2F2F2' },
    children: [new TextRun({ text: l.replace(/\t/g, '    ') || ' ', font: 'Courier New', size })],
  }));
}

// ------------------------------------------------------------------ нумерація й посилання
// Перший прохід: номери розділів, таблиць, рисунків і лістингів; посилання {fig:id}, {tab:id}, {lst:id}.
function numberBlocks(body) {
  const refs = {};
  let chapter = null, fig = 0, tab = 0, lst = 0;
  for (const b of body) {
    if (b.h1 !== undefined) { chapter = b.num ?? b.letter ?? null; fig = tab = lst = 0; }
    const key = (n) => `${chapter}.${n}`;
    if (b.img || b.imgs) { b._no = key(++fig); if (b.id) refs['fig:' + b.id] = b._no; }
    if (b.table) { b._no = key(++tab); if (b.id) refs['tab:' + b.id] = b._no; }
    if (b.code !== undefined) { b._no = key(++lst); if (b.id) refs['lst:' + b.id] = b._no; }
  }
  const fix = (s) => s.replace(/\{(fig|tab|lst):([\w-]+)\}/g, (_, k, id) => {
    const v = refs[k + ':' + id];
    if (!v) throw new Error('Невідоме посилання ' + k + ':' + id);
    return v;
  });
  for (const b of body) {
    for (const f of ['p', 'caption', 'title']) if (typeof b[f] === 'string') b[f] = fix(b[f]);
    if (typeof b === 'object' && Array.isArray(b.list)) b.list = b.list.map(fix);
  }
  return body.map(b => (typeof b === 'string' ? fix(b) : b));
}

function render(b) {
  if (typeof b === 'string') return [p(b)];
  if (b.h1 !== undefined) {
    const text = (b.num ? `${b.num}. ` : '') + b.h1.toUpperCase();
    return [new Paragraph({ heading: HeadingLevel.HEADING_1, pageBreakBefore: true, alignment: AlignmentType.CENTER, children: runs(text, { size: 28, bold: true }) }),
      ...(b.sub ? [center(b.sub, { bold: true, after: 200, keepNext: true })] : [])];
  }
  if (b.h2) return [new Paragraph({ heading: HeadingLevel.HEADING_2, children: runs(b.h2, { bold: true }) })];
  if (b.h3) return [new Paragraph({ heading: HeadingLevel.HEADING_3, children: runs(b.h3, { bold: true }) })];
  if (b.p !== undefined) return [p(b.p, b)];
  if (b.list) return b.list.map((item, i) => p(`${b.numbered ? (i + 1) + '.' : b.ordered ? (i + 1) + ')' : '–'} ${item}`, { keepNext: b.keepNext, align: b.numbered ? AlignmentType.LEFT : undefined }));
  if (b.code !== undefined) {
    return [p(`Лістинг ${b._no} – ${b.title}`, { noIndent: true, keepNext: true, italics: true, before: 60 }), ...code(b.code, b.size)];
  }
  if (b.img) {
    return [
      new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120, after: 60 },
        children: [imageRun(b.img, b.w || PX_W, b.h || 820)] }),
      center(`Рисунок ${b._no} – ${b.caption}`, { after: 160, line: 276 }),
    ];
  }
  if (b.imgs) { // кілька зображень в один ряд з літерами а), б)
    const n = b.imgs.length;
    const colW = Math.floor(CONTENT_W / n);
    const letters = ['а', 'б', 'в', 'г'];
    const cells = b.imgs.map((im, i) => new TableCell({
      width: { size: colW, type: WidthType.DXA }, borders: noBorders, verticalAlign: VerticalAlign.BOTTOM,
      children: [
        new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, children: [imageRun(im.img, Math.floor(PX_W / n) - 8, b.h || 400)] }),
        new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, spacing: { line: 240 }, children: runs(`${letters[i]}) ${im.label}`, { size: 22 }) }),
      ],
    }));
    return [
      new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: Array(n).fill(colW), layout: TableLayoutType.FIXED, borders: noBorders,
        rows: [new TableRow({ cantSplit: true, children: cells })] }),
      center(`Рисунок ${b._no} – ${b.caption}`, { after: 160, before: 60, line: 276 }),
    ];
  }
  if (b.table) {
    return [
      new Paragraph({ alignment: AlignmentType.RIGHT, keepNext: true, spacing: { line: LINE_15, before: 120 }, children: runs(`Таблиця ${b._no}`) }),
      center(b.caption, { keepNext: true, line: 276, after: 60 }),
      table(b.table),
      p('', { line: 240 }),
    ];
  }
  if (b.toc) {
    return [
      center('ЗМІСТ', { bold: true, size: 28, after: 200 }),
      new TableOfContents('Зміст', { hyperlink: true, headingStyleRange: '1-3' }),
    ];
  }
  throw new Error('Невідомий блок: ' + JSON.stringify(b).slice(0, 100));
}

// ------------------------------------------------------------------ титулка і завдання
function titlePage(t) {
  const right = (text, o = {}) => new Paragraph({ indent: { left: Math.round(95 * MM) }, spacing: { line: LINE_15 }, children: runs(text, o) });
  const blank = () => center('');
  return [
    center('МІНІСТЕРСТВО ОСВІТИ І НАУКИ УКРАЇНИ', { bold: true }),
    center('ДЕРЖАВНИЙ УНІВЕРСИТЕТ ІНФОРМАЦІЙНО-КОМУНІКАЦІЙНИХ ТЕХНОЛОГІЙ', { bold: true }),
    center('Навчально-науковий інститут інформаційних технологій'),
    center('Кафедра технологій цифрового розвитку'),
    blank(), blank(), blank(), blank(),
    center('КУРСОВА РОБОТА', { bold: true, size: 32 }),
    center('з дисципліни'),
    center('«Технології проектування та адміністрування баз даних та сховищ даних»', { bold: true }),
    center('на тему:'),
    center(`«${t.topic}»`, { bold: true }),
    center(t.variant),
    blank(), blank(), blank(), blank(),
    right('**Виконав:**'),
    right('студент групи ТЦР-31'),
    right('Якименко Олександр Олегович'),
    blank(),
    right('**Керівник курсової роботи:**'),
    right('ст. викладач кафедри ТЦР'),
    right('Гордієнко К. О.'),
    blank(),
    right('Оцінка: ____________________'),
    blank(), blank(), blank(), blank(), blank(),
    center(`Київ – ${t.year}`),
  ];
}

function taskPage(t) {
  const fieldRow = (label, value) => new TableRow({ cantSplit: true, children: [
    new TableCell({ width: { size: Math.round(CONTENT_W * 0.3), type: WidthType.DXA }, borders: noBorders, children: [p(label, { noIndent: true, bold: true, align: AlignmentType.LEFT })] }),
    new TableCell({ width: { size: CONTENT_W - Math.round(CONTENT_W * 0.3), type: WidthType.DXA }, borders: noBorders, children: [p(value, { noIndent: true, align: AlignmentType.LEFT })] }),
  ] });
  return [
    center('ДЕРЖАВНИЙ УНІВЕРСИТЕТ ІНФОРМАЦІЙНО-КОМУНІКАЦІЙНИХ ТЕХНОЛОГІЙ', { bold: true, pageBreakBefore: true }),
    center('Навчально-науковий інститут інформаційних технологій'),
    center('Кафедра технологій цифрового розвитку'),
    center(''),
    center('ЗАВДАННЯ', { bold: true, size: 28 }),
    center('на курсову роботу студента', { bold: true }),
    center('Якименка Олександра Олеговича, група ТЦР-31', { after: 120 }),
    new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: [Math.round(CONTENT_W * 0.3), CONTENT_W - Math.round(CONTENT_W * 0.3)], layout: TableLayoutType.FIXED, borders: noBorders,
      rows: t.task.fields.map(([a, b]) => fieldRow(a, b)) }),
    p('**Зміст пояснювальної записки (перелік питань, які потрібно розробити):**', { noIndent: true, before: 120 }),
    ...t.task.contents.map((c, i) => p(`${i + 1}) ${c}`, { line: 300 })),
    p('', { line: 240 }),
    new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: [Math.round(CONTENT_W * 0.5), CONTENT_W - Math.round(CONTENT_W * 0.5)], layout: TableLayoutType.FIXED, borders: noBorders,
      rows: t.task.signs.map(([a, b]) => new TableRow({ children: [
        new TableCell({ width: { size: Math.round(CONTENT_W * 0.5), type: WidthType.DXA }, borders: noBorders, children: [p(a, { noIndent: true, align: AlignmentType.LEFT })] }),
        new TableCell({ width: { size: CONTENT_W - Math.round(CONTENT_W * 0.5), type: WidthType.DXA }, borders: noBorders, children: [p(b, { noIndent: true, align: AlignmentType.RIGHT })] }),
      ] })) }),
  ];
}

// ------------------------------------------------------------------ збірка
async function build(spec, outFile) {
  const body = numberBlocks(spec.body);
  const page = { size: { width: PAGE_W, height: PAGE_H }, margin: { top: Math.round(20 * MM), bottom: Math.round(20 * MM), left: MARGIN_L, right: MARGIN_R, header: 567 } };
  const doc = new Document({
    creator: 'Якименко Олександр Олегович',
    title: 'Курсова робота — ' + spec.title.topic,
    styles: {
      default: { document: { run: { font: FONT, size: 24 }, paragraph: { spacing: { line: LINE_15 } } } },
      paragraphStyles: [
        { id: 'Heading1', name: 'Heading 1', basedOn: 'Normal', next: 'Normal', quickFormat: true,
          run: { font: FONT, size: 28, bold: true, color: '000000' }, paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 0, after: 240, line: LINE_15 }, keepNext: true, outlineLevel: 0 } },
        { id: 'Heading2', name: 'Heading 2', basedOn: 'Normal', next: 'Normal', quickFormat: true,
          run: { font: FONT, size: 24, bold: true, color: '000000' }, paragraph: { spacing: { before: 200, after: 100, line: LINE_15 }, keepNext: true, indent: { firstLine: INDENT }, outlineLevel: 1 } },
        { id: 'Heading3', name: 'Heading 3', basedOn: 'Normal', next: 'Normal', quickFormat: true,
          run: { font: FONT, size: 24, bold: true, italics: false, color: '000000' }, paragraph: { spacing: { before: 140, after: 60, line: LINE_15 }, keepNext: true, indent: { firstLine: INDENT }, outlineLevel: 2 } },
        // стилі рядків змісту
        ...[1, 2, 3].map(l => ({ id: `TOC${l}`, name: `toc ${l}`, basedOn: 'Normal', next: 'Normal',
          run: { font: FONT, size: 24 }, paragraph: { spacing: { line: 300, after: 0 }, indent: { left: (l - 1) * 280 },
            tabStops: [{ type: TabStopType.RIGHT, position: CONTENT_W, leader: 'dot' }] } })),
      ],
    },
    sections: [
      { // титулка і завдання: номер сторінки не друкується
        properties: { page },
        headers: { default: new Header({ children: [new Paragraph('')] }) },
        children: [...titlePage(spec.title), ...taskPage(spec.title)],
      },
      { // основна частина: нумерація продовжується (3, 4, …)
        properties: { type: SectionType.NEXT_PAGE, page },
        headers: { default: new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT, children: [new TextRun({ children: [PageNumber.CURRENT], font: FONT, size: 24 })] })] }) },
        children: body.flatMap(render),
      },
    ],
  });
  fs.mkdirSync(path.dirname(outFile), { recursive: true });
  fs.writeFileSync(outFile, await Packer.toBuffer(doc));
  console.log('written', outFile);
}

module.exports = { build };
