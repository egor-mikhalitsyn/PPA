"""Validate app fidelity, source freshness and finished PDF; make review sheets."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import sys

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / '.local' / 'pdf-tools'))
import pymupdf as fitz
from PIL import Image, ImageOps, ImageDraw

args = argparse.ArgumentParser()
args.add_argument('--finalize', action='store_true')
options = args.parse_args()
checks = ROOT/'checks'
checks.mkdir(exist_ok=True)
manifest = json.loads((ROOT/'manifest.json').read_text(encoding='utf-8'))
capture = json.loads((ROOT/'capture-manifest.json').read_text(encoding='utf-8'))
doc = fitz.open(ROOT/'report.pdf')
if options.finalize and 'app-forms-paginated' not in doc.metadata.get('keywords', ''):
    for i, p in enumerate(doc):
        if i:
            value = str(i+1)
            w = fitz.get_text_length(value, fontname='tiro', fontsize=12)
            p.insert_text(((p.rect.width-w)/2, p.rect.height-22), value, fontname='tiro', fontsize=12)
    metadata = doc.metadata
    metadata['keywords'] = 'app-forms-paginated'
    doc.set_metadata(metadata)
    numbered = ROOT/'report-numbered.pdf'
    doc.save(numbered, garbage=4, deflate=True)
    doc.close()
    numbered.replace(ROOT/'report.pdf')
    doc = fitz.open(ROOT/'report.pdf')

texts = [p.get_text() for p in doc]
all_text = '\n'.join(texts)
captions = [i for i,t in enumerate(texts) if re.search(r'Рисунок\s+\d+\s*[—–-]',t)]
expected_figures = sum(len(s['parts']) for s in manifest)
screens = {s['key']:s for s in capture['screens']}
native_text = {}
for key in screens:
    with fitz.open(ROOT/'app-forms'/f'{key}.pdf') as native:
        native_text[key] = '\n'.join(p.get_text() for p in native)

overflow = []
for i,p in enumerate(doc):
    for b in p.get_text('dict')['blocks']:
        for line in b.get('lines',[]):
            for span in line['spans']:
                x0,y0,x1,y1 = span['bbox']
                if x0 < -.2 or y0 < -.2 or x1 > p.rect.width+.2 or y1 > p.rect.height+.2:
                    overflow.append({'page':i+1,'text':span['text'],'bbox':span['bbox']})
log = (ROOT/'report.log').read_text(encoding='utf-8',errors='replace')
fresh = all(hashlib.sha256((ROOT.parent/f).read_bytes()).hexdigest()==v for f,v in capture['sources'].items())
results = {
    'pages':len(doc),
    'application_states':len(manifest),
    'figure_pages':len(captions),
    'all_pages_a4':all(all(abs(a-b)<1 for a,b in zip(sorted(p.rect[2:]),[595.276,841.89])) for p in doc),
    'all_application_states_included':{s['key'] for s in manifest}==set(screens) and len(manifest)==36,
    'all_figures_included':len(captions)==expected_figures,
    'native_rendering_vector':all(not doc[i].get_images() and len(doc[i].get_drawings())>0 for i in captions),
    'application_source_unchanged_since_capture':fresh,
    'no_browser_errors':not capture['errors'],
    'all_api_calls_intercepted':not capture['unknown'],
    'all_input_values_empty':all(s['blank']['unblankedInputs']==0 for s in screens.values()),
    'no_fixture_data_in_capture':all(not s['blank']['remainingFixtureText'] for s in screens.values()),
    'no_filled_data_counters':all(not s['blank'].get('visibleDataCounters',0) for s in screens.values()),
    'no_fixture_data_in_pdf':not re.search(r'__EMPTY__|73147|73\s147|04\.04\.2040',all_text),
    'dashboard_matches_actual_blocks':all(t in native_text['dashboard'] for t in ['Конверсия','Мои сделки','Помощь в рекомендациях клиентам']),
    'rewards_are_cards':not screens['rewards']['controls']['columns'],
    'notifications_have_only_actual_actions':'Отметить все прочитанными' not in native_text['notifications'] and all(t in native_text['notifications'] for t in ['Обновить','Отметить прочитанным']),
    'knowledge_has_no_invented_filter':'Только непрочитанные' not in native_text['knowledge'] and 'Ситуация клиента' in str(screens['knowledge']['controls']),
    'leads_have_actual_columns':screens['leads']['controls']['columns']==['Клиент','Услуга','Статус','Дата создания','Обновлена','Сумма сделки',''],
    'integration_has_all_mapping_fields':all(t in native_text['integration'] for t in ['ID поля партнёра','ID поля предложения','ID поля заказчика','ID поля списка подтверждённых оплат','ID поля суммы оплаты','ID поля даты оплаты','ID поля номера оплаты']),
    'separate_create_and_edit_forms':'Создать партнёра' in native_text['partner-new'] and 'Сброс пароля' in native_text['partner-edit'],
    'payout_has_actual_reference_field':'Основание выплаты' in native_text['payout'] and 'Отметить выплату' in native_text['payout'],
    'no_lab_number':not re.search(r'лабораторн',all_text,re.I),
    'no_missing_glyphs':'Missing character:' not in log,
    'no_overfull_boxes':'Overfull' not in log,
    'no_unresolved_references':'undefined' not in log.lower(),
    'no_text_outside_paper':not overflow,
    'overflow':overflow,
}
(checks/'validation.json').write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding='utf-8')
(checks/'report-text.txt').write_text(all_text,encoding='utf-8')
doc[0].get_pixmap(matrix=fitz.Matrix(1.25,1.25)).save(checks/'cover.png')
for start in range(0,len(doc),8):
    sheet=Image.new('RGB',(4*380,2*302),'#d4d7da')
    pen=ImageDraw.Draw(sheet)
    for j in range(start,min(start+8,len(doc))):
        pix=doc[j].get_pixmap(matrix=fitz.Matrix(.65,.65),alpha=False)
        thumb=ImageOps.contain(Image.frombytes('RGB',(pix.width,pix.height),pix.samples),(368,272))
        x=(j-start)%4*380+6
        y=(j-start)//4*302+6
        sheet.paste(thumb,(x,y))
        pen.text((x+4,y+278),f'Page {j+1}',fill='#111111')
    sheet.save(checks/f'contact-{start//8+1:02}.png')
for key in ['dashboard','leads','integration','mobile']:
    title=next(s['title'] for s in manifest if s['key']==key)
    i=next(i for i in captions if ' '.join(title.split()) in ' '.join(texts[i].split()))
    doc[i].get_pixmap(matrix=fitz.Matrix(1.6,1.6)).save(checks/f'{key}.png')
print(json.dumps(results,ensure_ascii=False,indent=2))
if any(v is False for v in results.values()):
    raise SystemExit(1)
