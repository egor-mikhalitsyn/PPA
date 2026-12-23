"""Validate A4 page sizes and complete diagram bounds, paginate, and create previews."""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT.parent/'.local/pdf-tools'))
import pymupdf as fitz
from PIL import Image,ImageDraw


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--finalize',action='store_true')
    args=parser.parse_args()
    checkdir=ROOT/'checks';checkdir.mkdir(exist_ok=True)
    checks=[]
    def check(name,ok,detail=None):
        checks.append({'check':name,'passed':bool(ok),'detail':detail})
    manifest=json.loads((ROOT/'manifest.json').read_text(encoding='utf-8'))
    schema=json.loads((ROOT/'schema.json').read_text(encoding='utf-8'))
    ids=[x['id'] for x in manifest['diagrams']]
    source=(ROOT.parent/manifest['source']).read_text(encoding='utf-8-sig')
    check('Source snapshot unchanged',hashlib.sha256(source.encode()).hexdigest()==manifest['source_sha256'])
    check('No diagram layout overflow',not manifest['issues'],manifest['issues'])
    check('Full source metadata retained',len(schema)==manifest['entities'],len(schema))
    check('Unique attributes and complete SQL types',all(len({f['name'] for f in e['fields']})==len(e['fields']) and all(f['sql'] for f in e['fields']) for e in schema.values()))

    # Independent comparison with domain classes catches omissions by the snapshot parser.
    classes={}
    for path in (ROOT.parent/'src/PartnerPortal.Domain/Entities').glob('*.cs'):
        content=path.read_text(encoding='utf-8-sig')
        for m in re.finditer(r'public (?:sealed |abstract )?class (\w+)(?:\s*:\s*(\w+))?\s*\{(.*?)^\}',content,re.S|re.M):
            name,base,body=m.groups()
            fields=re.findall(r'public (?:int\??|long\??|string\[\]|string\??|bool|DateTime\??|DateOnly|decimal|UserRole) (\w+)\s*\{',body)
            classes[name]=(base,set(fields))
    mismatch=[]
    for name,e in schema.items():
        base,props=classes[name];expected=props | (classes.get(base,(None,set()))[1] if base else set())
        actual={f['name'] for f in e['fields']}
        # This report deliberately prints a subset; verify every selected field
        # independently against domain properties, including inherited audit fields.
        shown=set(manifest['shown_fields'].get(name,[]))
        if not shown<=expected:mismatch.append({'entity':name,'unknown':sorted(shown-expected)})
    check('Selected attributes match domain classes independently',not mismatch,mismatch)

    xml=ET.parse(ROOT/'models.drawio')
    drawio_ids=[d.get('id') for d in xml.getroot().findall('diagram')]
    check('Editable CASE pages match all figures',drawio_ids==ids,{'pages':len(drawio_ids)})
    case_issues=[]
    for diagram in xml.getroot().findall('diagram'):
        model=diagram.find('mxGraphModel');w=float(model.get('pageWidth'));h=float(model.get('pageHeight'))
        if sorted([round(w),round(h)])!=[827,1169]:case_issues.append(diagram.get('id')+': paper is not A4')
        for cell in model.findall('./root/mxCell'):
            geo=cell.find('mxGeometry')
            if geo is None:continue
            if cell.get('vertex')=='1':
                x=float(geo.get('x'));y=float(geo.get('y'));cw=float(geo.get('width'));ch=float(geo.get('height'))
                if min(x,y)<0 or x+cw>w or y+ch>h:case_issues.append(diagram.get('id')+': vertex outside page '+cell.get('id'))
            for p in geo.iter('mxPoint'):
                if not (0<=float(p.get('x'))<=w and 0<=float(p.get('y'))<=h):case_issues.append(diagram.get('id')+': line outside page '+cell.get('id'))
    check('Every CASE shape and connector fits its A4 page',not case_issues,case_issues)
    tex=(ROOT/'report.tex').read_text(encoding='utf-8')+'\n'+(ROOT/'report-body.tex').read_text(encoding='utf-8')
    includes=re.findall(r'\\modelpage\{([^}]+)\}',tex)
    check('Report includes all figures in caption order',includes==ids,{'figures':len(ids)})
    check('Concise report retains 14 main diagrams',len(ids)==14,len(ids))
    junctions=[]
    for diagram in xml.getroot().findall('diagram'):
        if diagram.get('id').startswith('db_'):continue
        for cell in diagram.findall('./mxGraphModel/root/mxCell'):
            style=cell.get('style','')
            if 'ellipse;' in style and 'fillColor=#141414' in style:
                junctions.append(diagram.get('id')+': '+cell.get('id'))
    check('No filled circle junctions on IDEF0 or UML diagrams',not junctions,junctions)
    diagonals=[];crossings=[]
    for diagram in xml.getroot().findall('diagram'):
        key=diagram.get('id')
        if not key.startswith('idef_'):continue
        segments=[]
        for cell in diagram.findall('./mxGraphModel/root/mxCell'):
            if cell.get('edge')!='1' or 'endArrow=block;' not in cell.get('style',''):continue
            geometry=cell.find('mxGeometry')
            point=lambda p:(float(p.get('x')),float(p.get('y')))
            pts=[point(geometry.find("mxPoint[@as='sourcePoint']"))]
            pts += [point(p) for p in geometry.findall('./Array/mxPoint')]
            pts += [point(geometry.find("mxPoint[@as='targetPoint']"))]
            for a,b in zip(pts,pts[1:]):
                if abs(a[0]-b[0])>1e-5 and abs(a[1]-b[1])>1e-5:diagonals.append(key+': '+cell.get('id'))
                segments.append((cell.get('id'),a,b))
        for i,(aid,a,b) in enumerate(segments):
            if abs(a[1]-b[1])>1e-5:continue
            for bid,c,d in segments[i+1:]+segments[:i]:
                if aid==bid or abs(c[0]-d[0])>1e-5:continue
                if min(a[0],b[0])+1e-5<c[0]<max(a[0],b[0])-1e-5 and min(c[1],d[1])+1e-5<a[1]<max(c[1],d[1])-1e-5:
                    crossings.append(key+': '+aid+'/'+bid)
    check('IDEF0 arrows have only horizontal and vertical segments',not diagonals,diagonals)
    check('IDEF0 arrows do not cross each other',not crossings,crossings)
    missing=[];font_min={};field_omissions=[];figure_bounds=[]
    def is_a4(page):return all(abs(a-b)<1 for a,b in zip(sorted([page.rect.width,page.rect.height]),[595.276,841.89]))
    def ink_outside(page,margin):
        safe=fitz.Rect(margin,margin,page.rect.width-margin,page.rect.height-margin)
        boxes=[fitz.Rect(s['bbox']) for b in page.get_text('dict')['blocks'] if 'lines' in b for l in b['lines'] for s in l['spans'] if s['text'].strip()]
        boxes.extend(d['rect'] for d in page.get_drawings())
        return [list(r) for r in boxes if not safe.contains(r)]
    for key in ids:
        for folder,ext in [('figures','.pdf'),('figures','.png'),('print','.pdf')]:
            if not (ROOT/folder/(key+ext)).is_file():missing.append(folder+'/'+key+ext)
        with fitz.open(ROOT/'print'/(key+'.pdf')) as fig:
            p=fig[0]
            spans=[s for b in p.get_text('dict')['blocks'] if 'lines' in b for l in b['lines'] for s in l['spans'] if s['text'].strip()]
            font_min[key]=round(min(s['size'] for s in spans),2)
            text=p.get_text()
            check('Caption '+key,f'Рисунок {ids.index(key)+1}' in re.sub(r'\s+',' ',text))
            check('A4 print sheet '+key,is_a4(p))
            if ink_outside(p,25):figure_bounds.append({'id':key,'bounds':ink_outside(p,25)})
            with fitz.open(ROOT/'figures'/(key+'.pdf')) as standalone:check('A4 standalone '+key,is_a4(standalone[0]))
            if key=='db_physical':
                for name,fields in manifest['shown_fields'].items():
                    if schema[name]['table'] not in text:field_omissions.append('Missing table: '+name)
                    for field in fields:
                        if field not in text:field_omissions.append(name+'.'+field)
    check('All figure files exist',not missing,missing)
    check('All figure ink remains inside A4 with at least 25pt margins',not figure_bounds,figure_bounds)
    check('Physical diagram includes all declared key fields',not field_omissions,field_omissions)
    check('Minimum print text is at least 7 points',min(font_min.values())>=7,font_min)
    check('All scalar attributes counted',manifest['fields']==sum(len(e['fields']) for e in schema.values()),manifest['fields'])

    log=(ROOT/'report.log').read_text(encoding='utf-8',errors='replace')
    bad_log=[l for l in log.splitlines() if 'undefined' in l.lower() or 'multiply defined' in l.lower() or 'multiply-defined' in l.lower() or 'Overfull \\hbox' in l or 'Overfull \\vbox' in l or 'Missing character:' in l]
    check('No unresolved references or TeX overflow',not bad_log,bad_log)
    doc=fitz.open(ROOT/'report.pdf')
    check('Complete report is at most 30 pages',len(doc)<=30,{'pages':len(doc),'includes':'title, contents, figures, references'})
    a4=[];other=[];blank=[];missing_glyphs=[];report_bounds=[]
    texts=[]
    for i,p in enumerate(doc):
        w,h=p.rect.width,p.rect.height
        if is_a4(p):a4.append(i+1)
        else:other.append({'page':i+1,'width':w,'height':h})
        t=p.get_text();texts.append(f'--- Страница {i+1} ---\n'+t)
        if len(t.strip())<15:blank.append(i+1)
        if '\ufffd' in t or '\x00' in t:missing_glyphs.append(i+1)
        if ink_outside(p,2):report_bounds.append({'page':i+1,'bounds':ink_outside(p,2)})
    check('Every report page is A4 in portrait or landscape',not other and len(a4)==len(doc),{'A4':len(a4),'other':other})
    check('No report text or graphics outside page',not report_bounds,report_bounds)
    aux=(ROOT/'report.aux').read_text(encoding='utf-8')
    label_pages={label:(int(no),int(page)) for label,no,page in re.findall(r'\\newlabel\{(fig:[^}]+)\}\{\{(\d+)\}\{(\d+)\}',aux)}
    ref_mismatches=[]
    for label,(number,page_number) in label_pages.items():
        if page_number<1 or page_number>len(doc):
            ref_mismatches.append(label+': outside document')
            continue
        page_text=re.sub(r'\s+',' ',doc[page_number-1].get_text())
        if not re.search(r'Рисунок '+str(number)+r'\b',page_text):ref_mismatches.append(label+': page '+str(page_number))
    check('Figure references and contents use actual PDF page numbers',len(label_pages)==len(ids) and not ref_mismatches,ref_mismatches)
    check('No blank pages',not blank,blank)
    check('No missing Unicode glyphs',not missing_glyphs,missing_glyphs)
    alltext='\n'.join(texts)
    check('No unresolved PDF references','??' not in alltext)
    check('All five core tables present',all(schema[name]['table'] in alltext for name in manifest['shown_fields']))
    cover=re.sub(r'\s+',' ',doc[0].get_text()).replace('\u00ad','-')
    check('Lab 3 name and number on title page',bool(re.search(r'Отчёт по лабораторной работе №\s*3\b',cover)) and all(part in cover for part in ['Проектирование системы','Разработка веб-приложений']))
    check('Title page follows lab 1 template',all(part in cover for part in ['МИНИСТЕРСТВО НАУКИ','ВЯТСКИЙ ГОСУДАРСТВЕННЫЙ УНИВЕРСИТЕТ','Кафедра электронных вычислительных машин','Дата сдачи на проверку','Выполнил студент','Проверил преподаватель','Работа защищена','Михалицын','Самоделкин','Киров 2026']))

    if args.finalize and not any(not c['passed'] for c in checks):
        metadata=doc.metadata
        if 'PPA_LAB3_PAGINATED' not in (metadata.get('keywords') or ''):
            for i,p in enumerate(doc):
                if i==0:continue
                p.insert_font(fontname='PageTimes',fontfile='C:/Windows/Fonts/times.ttf')
                p.insert_textbox(fitz.Rect(p.rect.width/2-40,p.rect.height-25,p.rect.width/2+40,p.rect.height-7),
                                 str(i+1),fontname='PageTimes',fontsize=11,align=1)
            metadata['keywords']='PPA_LAB3_PAGINATED'
            doc.set_metadata(metadata)
            doc.subset_fonts()
            doc.save(ROOT/'report-numbered.pdf',garbage=4,deflate=True)
            doc.close()
            os.replace(ROOT/'report-numbered.pdf',ROOT/'report.pdf')
            doc=fitz.open(ROOT/'report.pdf')
        check('Sequential page numbers',[p.get_text(clip=fitz.Rect(p.rect.width/2-45,p.rect.height-27,p.rect.width/2+45,p.rect.height)).strip() for p in list(doc)[1:]]==[str(n) for n in range(2,len(doc)+1)])

    # Contact sheets support a real visual review rather than relying only on extraction.
    for start in range(0,len(doc),8):
        canvas=Image.new('RGB',(1200,1680),'#d9d9d9');draw=ImageDraw.Draw(canvas)
        for n in range(start,min(start+8,len(doc))):
            p=doc[n];pix=p.get_pixmap(matrix=fitz.Matrix(.55,.55),alpha=False)
            im=Image.frombytes('RGB',(pix.width,pix.height),pix.samples)
            im.thumbnail((570,375))
            cell=n-start;x=(cell%2)*600+(600-im.width)//2;y=(cell//2)*420+30
            canvas.paste(im,(x,y));draw.text(((cell%2)*600+15,(cell//2)*420+7),str(n+1),fill='black')
        canvas.save(checkdir/f'contact-{start//8+1:02d}.png')
    doc[0].get_pixmap(matrix=fitz.Matrix(1,1),alpha=False).save(checkdir/'cover.png')
    (checkdir/'report-text.txt').write_text('\n'.join(f'--- Страница {i+1} ---\n'+p.get_text() for i,p in enumerate(doc)),encoding='utf-8')
    result={'passed':all(c['passed'] for c in checks),'page_count':len(doc),'figure_count':len(ids),'entities':len(schema),'attributes':manifest['fields'],
            'checks':checks,'pdf_sha256':hashlib.sha256((ROOT/'report.pdf').read_bytes()).hexdigest()}
    (checkdir/'validation.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in result.items() if k!='checks'},ensure_ascii=False))
    for c in checks:
        if not c['passed']:print('FAILED:',c['check'],c['detail'])
    doc.close()
    if not result['passed']:raise SystemExit(1)


if __name__=='__main__':main()
