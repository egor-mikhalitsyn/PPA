"""Prepare A4 vector figure pages from the actual application rendering."""
from pathlib import Path
import hashlib
import json
import math
import sys

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / '.local' / 'pdf-tools'))
import pymupdf as fitz

capture = json.loads((ROOT / 'capture-manifest.json').read_text(encoding='utf-8'))
if capture['unknown'] or capture['errors']:
    raise RuntimeError('Application capture contains unknown API calls or browser errors.')
for source, expected in capture['sources'].items():
    if hashlib.sha256((ROOT.parent / source).read_bytes()).hexdigest() != expected:
        raise RuntimeError(f'Application changed after capture: {source}; rerun capture_app.cjs')
if any(s['blank']['unblankedInputs'] or s['blank']['remainingFixtureText'] for s in capture['screens']):
    raise RuntimeError('Capture contains unblanked fixture data.')

PRINT = ROOT / 'print'
PRINT.mkdir(exist_ok=True)
FONT = 'C:/Windows/Fonts/arial.ttf'
BOLD = 'C:/Windows/Fonts/arialbd.ttf'
font = fitz.Font(fontfile=FONT)
manifest = []
figure_no = 0


def esc(s):
    return s.replace('&', r'\&').replace('%', r'\%').replace('_', r'\_').replace('#', r'\#')


def wrap(text, width, size):
    lines, line = [], ''
    for word in text.split():
        test = (line + ' ' + word).strip()
        if line and font.text_length(test, fontsize=size) > width:
            lines.append(line)
            line = word
        else:
            line = test
    return lines + [line]


def safe_cuts(page, maximum=660):
    spans = [line['bbox'] for b in page.get_text('dict')['blocks']
             for line in b.get('lines', [])]
    if page.rect.height <= 780:
        return [(0, page.rect.height)]
    cuts, start = [], 0
    parts = math.ceil(page.rect.height/maximum)
    while start < page.rect.height - 1:
        remaining = parts-len(cuts)
        end = page.rect.height if remaining<=1 else start+(page.rect.height-start)/remaining
        if end < page.rect.height:
            for _ in range(25):
                crossed = [r for r in spans if r[1]-1 < end < r[3]+1]
                if not crossed:
                    break
                end = min(r[1] for r in crossed) - 2
        if end <= start:
            raise RuntimeError('Cannot find a safe page break.')
        cuts.append((start, end))
        start = end
    return cuts


groups = {g: [] for g in ['access', 'partner', 'admin', 'states']}
for screen in capture['screens']:
    source = ROOT / 'app-forms' / (screen['key']+'.pdf')
    doc = fitz.open(source)
    # Chromium can put only the footer on a trailing sheet after rounding CSS px.
    # Check its exact contents before ignoring that non-form overflow.
    footer_only = {'Партнёрский портал', 'Даты указаны в UTC', 'Партнёрски…',
                   'Главное меню', 'Администрирование', 'Обзор', 'Мои сделки',
                   'База знаний', 'Вознаграждение', 'Каталог', 'предложений',
                   'Для заказчика', 'Уведомления', 'Мой менеджер', 'Обзор канала',
                   'Партнёры', 'Статусы', 'Журнал действий', 'Условия и', 'менеджеры',
                   'Обращения', 'Компания и', 'сотрудники', 'Конструктор', 'программы',
                   'Интеграция', 'Связаться с', 'компанией'}
    for extra in list(doc)[1:]:
        if any(line.strip() not in footer_only for line in extra.get_text().splitlines() if line.strip()):
            raise RuntimeError(f'Unexpected native form overflow: {source}')
    crops = safe_cuts(doc[0])
    item = {k: screen[k] for k in ['key', 'title', 'role', 'route', 'group', 'description']}
    item['parts'] = []
    for part, (top, bottom) in enumerate(crops, 1):
        figure_no += 1
        key = f"{screen['key']}-{part:02}"
        result = fitz.open()
        page = result.new_page(width=841.89, height=595.276)
        page.insert_font(fontname='Arial', fontfile=FONT)
        page.insert_font(fontname='ArialBold', fontfile=BOLD)
        heading = screen['title'] + (f' (часть {part} из {len(crops)})' if len(crops)>1 else '')
        page.insert_text((42, 34), heading, fontname='ArialBold', fontsize=15)
        for i, line in enumerate(wrap(screen['description'], 758, 10.5)):
            page.insert_text((42, 53+i*13), line, fontname='Arial', fontsize=10.5)
        page.show_pdf_page(fitz.Rect(42, 88, 800, 539), doc, 0,
                           clip=fitz.Rect(0, top, doc[0].rect.width, bottom), keep_proportion=True)
        caption = f'Рисунок {figure_no} — {heading}'
        width = font.text_length(caption, fontsize=11)
        page.insert_text(((841.89-width)/2, 560), caption, fontname='Arial', fontsize=11)
        result.set_metadata({'title': heading, 'subject': 'Макет из компонентов приложения без заполненных данных'})
        result.save(PRINT/(key+'.pdf'), garbage=4, deflate=True)
        item['parts'].append({'key':key,'figure':figure_no,'clip':[0,top,doc[0].rect.width,bottom]})
    manifest.append(item)
    groups[screen['group']].append(item)

for group, screens in groups.items():
    content = []
    for screen in screens:
        for part in screen['parts']:
            content.append(r'\appformpage{'+part['key']+'}{'+esc(screen['title'])+'}{fig:'+part['key']+'}')
    (ROOT/f'{group}-screens.tex').write_text('\n'.join(content)+'\n', encoding='utf-8')
(ROOT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
print(f'Prepared {len(manifest)} actual application states, {figure_no} A4 vector figure pages.')
