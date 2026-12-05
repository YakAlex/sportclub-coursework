"""Будує model.json для ER-діаграми з метаданих БД (results/meta.json, отриманого sql_json.ps1 з meta.sql)
і звіряє його з БД. Розташування таблиць на полотні задано вручну (LAYOUT).
Використання: python build_model.py <meta.json> <model.json>"""
import json
import sys

LAYOUT = {  # таблиця: (стовпчик, рядок)
    'MembershipTypes': (0, 0), 'Memberships': (1, 0), 'Payments': (2, 0),
    'Members': (0, 1), 'MembershipFreezes': (2, 1),
    'Bookings': (0, 2), 'Schedule': (1, 2), 'Activities': (2, 2),
    'Trainers': (0, 3), 'Halls': (1, 3),
}
meta = json.load(open(sys.argv[1], encoding='utf-8-sig'))
sets = [s for s in meta if s.get('columns')]
cols, fks = sets[0], sets[1]
ci = {c: i for i, c in enumerate(cols['columns'])}
tables = {}
for r in cols['rows']:
    t = r[ci['TableName']]
    flags = [f for f, k in (('PK', 'IsPK'), ('FK', 'IsFK'), ('UQ', 'IsUQ')) if r[ci[k]] in ('1', 'True')]
    typ = r[ci['TypeName']] + (' NULL' if r[ci['IsNullable']] in ('1', 'True') else '')
    tables.setdefault(t, []).append([r[ci['ColumnName']], typ, ','.join(flags)])
fi = {c: i for i, c in enumerate(fks['columns'])}
relations = [{'one': r[fi['OneTable']], 'many': r[fi['ManyTable']], 'fk': r[fi['FkName']],
              'optional_one': r[fi['IsNullable']] in ('1', 'True')} for r in fks['rows']]

# --- звірка: кожна таблиця БД розміщена, кожна розміщена таблиця існує в БД
missing = set(tables) - set(LAYOUT)
extra = set(LAYOUT) - set(tables)
assert not missing and not extra, f'розбіжність таблиць: немає в макеті {missing}, зайві {extra}'
model = {'tables': [{'name': t, 'col': LAYOUT[t][0], 'row': LAYOUT[t][1], 'fields': tables[t]} for t in LAYOUT],
         'relations': relations}
json.dump(model, open(sys.argv[2], 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
n_cols = sum(len(v) for v in tables.values())
print(f'OK: {len(tables)} таблиць, {n_cols} стовпців, {len(relations)} зв\'язків (FK) — модель відповідає БД')
for r in relations:
    print(f"  {r['one']} 1 ── ∞ {r['many']}  ({r['fk']})")
