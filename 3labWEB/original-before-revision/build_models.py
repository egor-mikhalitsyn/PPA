"""Rebuild editable diagrams.net models and vector PDF figures from project metadata.

Run with Python 3 and PyMuPDF; no network or running application is required.
"""
from __future__ import annotations

import hashlib
import json
import math
import re
import sys
import textwrap
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parent
sys.path.insert(0, str(PROJECT / '.local' / 'pdf-tools'))
import pymupdf as fitz

FIG = ROOT / 'figures'
FIG.mkdir(exist_ok=True)
FONT = Path('C:/Windows/Fonts/arial.ttf')
BOLD = Path('C:/Windows/Fonts/arialbd.ttf')
INK = (0.08, 0.08, 0.08)
WHITE = (1, 1, 1)
PALE = (0.96, 0.96, 0.96)
MX = ET.Element('mxfile', host='app.diagrams.net', agent='PPA lab 3', version='24.7.17')
MANIFEST = []
ISSUES = []


class Diagram:
    def __init__(self, key, title, width=1320, height=820):
        self.key, self.title, self.w, self.h = key, title, width, height
        self.doc = fitz.open()
        self.p = self.doc.new_page(width=width, height=height)
        self.p.insert_font(fontname='Arial', fontfile=str(FONT))
        self.p.insert_font(fontname='ArialBold', fontfile=str(BOLD))
        self.font = fitz.Font(fontfile=str(FONT))
        self.bold = fitz.Font(fontfile=str(BOLD))
        d = ET.SubElement(MX, 'diagram', name=key + ' — ' + title, id=key)
        graph = ET.SubElement(d, 'mxGraphModel', dx=str(width), dy=str(height), grid='1', gridSize='10', page='1', pageWidth=str(width), pageHeight=str(height), math='0', shadow='0')
        self.mx = ET.SubElement(graph, 'root')
        ET.SubElement(self.mx, 'mxCell', id='0')
        ET.SubElement(self.mx, 'mxCell', id='1', parent='0')
        self.i = 1
        self.text(25, 12, width - 50, 60, title, 23, True, 'left')

    def cell(self, value, x, y, w, h, style):
        self.i += 1
        if x < -1 or y < -1 or x+w > self.w+1 or y+h > self.h+1:
            ISSUES.append(f'{self.key}: vertex outside source canvas: {value!r} {(x,y,w,h)}')
        c = ET.SubElement(self.mx, 'mxCell', id=str(self.i), value=value, style=style, vertex='1', parent='1')
        ET.SubElement(c, 'mxGeometry', x=str(x), y=str(y), width=str(w), height=str(h), **{'as': 'geometry'})
        return str(self.i)

    def rect(self, x, y, w, h, fill=WHITE, rounded=False, ellipse=False, dashed=False):
        r = fitz.Rect(x, y, x+w, y+h)
        if ellipse:
            self.p.draw_oval(r, color=INK, fill=fill, width=1.5)
        else:
            self.p.draw_rect(r, color=INK, fill=fill, width=1.4, radius=0.035 if rounded else None, dashes='[7 5]' if dashed else None)
        self.cell('', x, y, w, h, ('ellipse;' if ellipse else '') + f'rounded={int(rounded)};whiteSpace=wrap;html=0;fillColor=' + ('#f5f5f5' if fill == PALE else '#ffffff') + ';strokeColor=#141414;strokeWidth=1.4;' + ('dashed=1;' if dashed else ''))

    def wrap(self, text, w, size, bold=False):
        font = self.bold if bold else self.font
        out = []
        for paragraph in str(text).split('\n'):
            line = ''
            words=[]
            for word in paragraph.split(' '):
                while font.text_length(word,fontsize=size)>w:
                    cut=1
                    while cut<len(word) and font.text_length(word[:cut+1],fontsize=size)<=w:cut+=1
                    preferred=[i for i in range(max(1,cut//2),cut+1) if word[i-1] in '/_-.' or (i<len(word) and word[i].isupper())]
                    if preferred:cut=preferred[-1]
                    words.append(word[:cut]);word=word[cut:]
                words.append(word)
            for word in words:
                test = (line + ' ' + word).strip()
                if font.text_length(test, fontsize=size) <= w or not line:
                    line = test
                else:
                    out.append(line)
                    line = word
            out.append(line)
        return out

    def text(self, x, y, w, h, value, size=18, bold=False, align='center', bg=False):
        if bg:
            self.p.draw_rect(fitz.Rect(x, y, x+w, y+h), color=None, fill=WHITE, overlay=True)
        lines = self.wrap(value, w-8, size, bold)
        lh = size * 1.21
        if len(lines)*lh > h+2:
            ISSUES.append(f'{self.key}: text overflow {value!r}: {len(lines)*lh:.1f}>{h}')
        top = y + max(1, (h-len(lines)*lh)/2)
        f = self.bold if bold else self.font
        for n, line in enumerate(lines):
            lw = f.text_length(line, fontsize=size)
            if lw > w-6:
                ISSUES.append(f'{self.key}: wide line: {line!r}')
            tx = x+4 if align=='left' else x+w-lw-4 if align=='right' else x+(w-lw)/2
            self.p.insert_text((tx, top+size+n*lh), line, fontname='ArialBold' if bold else 'Arial', fontsize=size, color=INK)
        self.cell(str(value), x, y, w, h, f'text;html=0;whiteSpace=wrap;align={align};verticalAlign=middle;fontFamily=Arial;fontSize={size};fontStyle={int(bold)};strokeColor=none;fillColor=' + ('#ffffff;' if bg else 'none;'))

    def line(self, pts, arrow=False, dashed=False, head='open', width=1.5):
        if any(x < -1 or y < -1 or x > self.w+1 or y > self.h+1 for x,y in pts):
            ISSUES.append(f'{self.key}: line outside source canvas: {pts}')
        shape = self.p.new_shape()
        shape.draw_polyline([fitz.Point(*p) for p in pts])
        shape.finish(color=INK, width=width, dashes='[7 5]' if dashed else None, closePath=False)
        shape.commit()
        if arrow:
            x,y = pts[-1]; a,b = pts[-2]
            theta = math.atan2(y-b,x-a)
            length = 11 if head!='triangle' else 16
            left = (x-length*math.cos(theta)+length*.43*math.sin(theta),y-length*math.sin(theta)-length*.43*math.cos(theta))
            right = (x-length*math.cos(theta)-length*.43*math.sin(theta),y-length*math.sin(theta)+length*.43*math.cos(theta))
            if head=='triangle':
                s=self.p.new_shape();s.draw_polyline([fitz.Point(*left),fitz.Point(x,y),fitz.Point(*right),fitz.Point(*left)]);s.finish(color=INK,fill=WHITE,width=width,closePath=True);s.commit()
            else:
                self.p.draw_polyline([fitz.Point(*left),fitz.Point(x,y),fitz.Point(*right)],color=INK,width=width,closePath=False)
        self.i+=1
        end = 'block' if head=='triangle' else 'open'
        c=ET.SubElement(self.mx,'mxCell',id=str(self.i),edge='1',parent='1',style=f'edgeStyle=none;html=0;rounded=0;endArrow={end if arrow else "none"};endFill=0;strokeWidth={width};'+('dashed=1;' if dashed else ''))
        g=ET.SubElement(c,'mxGeometry',relative='1',**{'as':'geometry'})
        ET.SubElement(g,'mxPoint',x=str(pts[0][0]),y=str(pts[0][1]),**{'as':'sourcePoint'})
        ET.SubElement(g,'mxPoint',x=str(pts[-1][0]),y=str(pts[-1][1]),**{'as':'targetPoint'})
        if len(pts)>2:
            arr=ET.SubElement(g,'Array',**{'as':'points'})
            for px,py in pts[1:-1]:ET.SubElement(arr,'mxPoint',x=str(px),y=str(py))

    def dot(self, x,y, hollow=False):
        self.p.draw_circle((x,y),4,color=INK,fill=WHITE if hollow else INK)
        self.cell('',x-4,y-4,8,8,'ellipse;strokeColor=#141414;fillColor='+('#ffffff;' if hollow else '#141414;'))

    def diamond(self,x,y):
        pts=[fitz.Point(x-7,y),fitz.Point(x,y-5),fitz.Point(x+7,y),fitz.Point(x,y+5)]
        self.p.draw_polyline(pts,color=INK,fill=WHITE,closePath=True,width=1.3)
        self.cell('',x-7,y-5,14,10,'rhombus;strokeColor=#141414;fillColor=#ffffff;')

    def box(self, x,y,w,h,label,kind='rect',size=18,bold=False):
        self.rect(x,y,w,h,ellipse=kind=='ellipse',rounded=kind=='round')
        self.text(x+6,y+6,w-12,h-12,label,size,bold)
        return x,y,w,h

    def note(self, value):
        self.text(25,self.h-55,self.w-50,40,value,16,align='left')

    def finish(self):
        self.doc.set_metadata({'title':self.title,'author':'Михалицын Е. В.','subject':'Разработка веб-интерфейса PRM-системы с интеграцией amocrm'})
        # Pick the A4 orientation with the largest scale. Every export uses the same
        # inset rectangle, including the editable CASE file and standalone figures.
        def target(w,h):
            rect=fitz.Rect(56.7,42.5,w-42.5,h-70)
            return min(rect.width/self.w,rect.height/self.h),rect
        candidates=[(595.276,841.89),(841.89,595.276)]
        pw,ph=max(candidates,key=lambda wh:target(*wh)[0])
        scale,area=target(pw,ph)
        ox=area.x0+(area.width-self.w*scale)/2
        oy=area.y0+(area.height-self.h*scale)/2
        print_dir=ROOT/'print';print_dir.mkdir(exist_ok=True)
        sheet=fitz.open();page=sheet.new_page(width=pw,height=ph)
        page.show_pdf_page(area,self.doc,0,keep_proportion=True)
        page.insert_font(fontname='CaptionTimes',fontfile='C:/Windows/Fonts/times.ttf')
        caption=f'Рисунок {len(MANIFEST)+1} — {self.title}'
        result=page.insert_textbox(fitz.Rect(56.7,ph-60,pw-42.5,ph-28),caption,fontname='CaptionTimes',fontsize=11,align=1)
        if result<0:ISSUES.append(self.key+': caption overflow')
        page.get_pixmap(matrix=fitz.Matrix(1.5,1.5),alpha=False).save(FIG/(self.key+'.png'))
        sheet.subset_fonts()
        sheet.save(print_dir/(self.key+'.pdf'),garbage=4,deflate=True)
        sheet.save(FIG/(self.key+'.pdf'),garbage=4,deflate=True)
        sheet.close()
        # Transform all shapes, text and polyline waypoints into real A4 coordinates.
        graph=MX[-1].find('mxGraphModel')
        case_factor=100/72
        case_w,case_h=(827,1169) if ph>pw else (1169,827)
        graph.set('pageWidth',str(case_w));graph.set('pageHeight',str(case_h))
        graph.set('dx',str(case_w));graph.set('dy',str(case_h))
        for cell in self.mx.findall('mxCell'):
            geo=cell.find('mxGeometry')
            if geo is not None:
                if cell.get('vertex')=='1':
                    for attr,offset in [('x',ox),('y',oy)]:geo.set(attr,str((float(geo.get(attr,'0'))*scale+offset)*case_factor))
                    for attr in ('width','height'):geo.set(attr,str(float(geo.get(attr,'0'))*scale*case_factor))
                for point in geo.iter('mxPoint'):
                    point.set('x',str((float(point.get('x','0'))*scale+ox)*case_factor))
                    point.set('y',str((float(point.get('y','0'))*scale+oy)*case_factor))
            style=cell.get('style','')
            for attr in ('fontSize','strokeWidth'):
                style=re.sub(r'('+attr+r'=)([\d.]+)',lambda m:m.group(1)+str(round(float(m.group(2))*scale*case_factor,3)),style)
            if cell.get('edge')=='1':style+=f'endSize={11*scale*case_factor:.3f};'
            cell.set('style',style)
        self.doc.close()
        MANIFEST.append({'id':self.key,'title':self.title,'width':pw,'height':ph,'source_width':self.w,'source_height':self.h,'scale':scale,'paper':'A4','orientation':'portrait' if ph>pw else 'landscape'})


NAMES={
    'Partner':'Партнёр','User':'Пользователь','StatusMapping':'Публичный статус',
    'AmoCrmToken':'Токены интеграции','AdminAudit':'Действие администратора',
    'KnowledgeCategory':'Категория знаний','KnowledgeMaterial':'Материал знаний',
    'KnowledgeFavorite':'Избранный материал','KnowledgeProgress':'Прочтение материала',
    'ClientResource':'Материал для заказчика','PartnerManager':'Контакты менеджера',
    'PartnerQuestion':'Обращение','RewardTerms':'Условия вознаграждения',
    'RewardEntry':'Начисление','LeadObservation':'Последнее наблюдение',
    'LeadHistoryEvent':'Событие истории','PartnerNotification':'Уведомление',
}


def read_schema():
    path=PROJECT/'src/PartnerPortal.Infrastructure/Persistence/Migrations/PortalDbContextModelSnapshot.cs'
    source=path.read_text(encoding='utf-8-sig')
    schema={}
    blocks=re.findall(r'modelBuilder.Entity\("PartnerPortal.Domain.Entities.(\w+)", b =>\s*\{(.*?)^                \}\);',source,re.S|re.M)
    for name,body in blocks:
        entity=schema.setdefault(name,{'name':name,'fields':[],'pk':[],'indexes':[],'relations':[]})
        for ctype,field,config in re.findall(r'^\s+b.Property<([^>]+)>\("(\w+)"\)(.*?);',body,re.S|re.M):
            sql=re.search(r'HasColumnType\("([^"]+)"\)',config)
            entity['fields'].append({'name':field,'clr':ctype,'sql':sql.group(1) if sql else '',
                'nullable':ctype.endswith('?') or (ctype in ('string','string[]') and '.IsRequired()' not in config),
                'identity':'.ValueGeneratedOnAdd()' in config})
        pk=re.search(r'b.HasKey\((.*?)\);',body,re.S)
        if pk:entity['pk']=re.findall(r'"(\w+)"',pk.group(1))
        table=re.search(r'b.ToTable\("(\w+)"',body)
        if table:entity['table']=table.group(1)
        for cols,config in re.findall(r'b.HasIndex\((.*?)\)(.*?);',body,re.S):
            entity['indexes'].append({'columns':re.findall(r'"(\w+)"',cols),'unique':'.IsUnique()' in config,'filtered':'HasFilter' in config})
        for parent,config in re.findall(r'b.HasOne\("PartnerPortal.Domain.Entities.(\w+)",.*?\)(.*?);',body,re.S):
            fk=re.search(r'HasForeignKey\((.*?)\)',config)
            delete=re.search(r'OnDelete\(DeleteBehavior.(\w+)\)',config)
            entity['relations'].append({'parent':parent,'fk':re.findall(r'"(\w+)"',fk.group(1)),'delete':delete.group(1) if delete else 'ClientSetNull'})
    assert len(schema)==17, f'Expected 17 entities, found {len(schema)}'
    for e in schema.values():
        assert e['fields'] and e['pk'] and e.get('table'),e['name']
        assert len({f['name'] for f in e['fields']})==len(e['fields']), 'Duplicate property '+e['name']
        assert all(f['sql'] for f in e['fields']), 'Missing PostgreSQL type '+e['name']
        for f in e['fields']:
            f['pk']=f['name'] in e['pk']
            f['fk']=any(f['name'] in r['fk'] for r in e['relations'])
        e['fields'].sort(key=lambda f:(not f['pk'],f['name']))
    (ROOT/'schema.json').write_text(json.dumps(schema,ensure_ascii=False,indent=2),encoding='utf-8')
    return schema,path,source


def idef_frame(d,node,title):
    d.line([(20,64),(1300,64),(1300,745),(20,745),(20,64)])
    d.line([(20,705),(1300,705)])
    for x in (170,1010,1160):d.line([(x,705),(x,745)])
    d.text(25,709,140,32,'Узел: '+node,17,True)
    d.text(175,709,830,32,title,16,align='left')
    d.text(1015,709,140,32,'PPA / TO-BE',16)
    d.text(1165,709,130,32,'16.11.2026',16)
    d.text(30,661,1250,33,'Автор: Михалицын Е. В.     Статус: учебная проектная модель     Точка зрения: аналитик системы',15,align='left')


FUNCTIONS=[
    ('A1','Управлять доступом и партнёрами'),
    ('A2','Предоставлять сделки и аналитику'),
    ('A3','Предоставлять знания и материалы'),
    ('A4','Сопровождать обращения и уведомления'),
    ('A5','Учитывать вознаграждения'),
    ('A6','Обеспечивать обмен с amoCRM'),
]

BOUND={
 'I1':'Учётные данные и запросы пользователя',
 'I2':'Данные администрирования и публикаций',
 'I3':'Сделки, статусы и оплаты amoCRM',
 'C1':'ТЗ и правила разграничения доступа',
 'C2':'Правила публикации и отображения статусов',
 'C3':'Правила расчёта и подтверждения выплат',
 'M1':'Партнёр, администратор, посетитель',
 'M2':'React и ASP.NET Core',
 'M3':'PostgreSQL и API amoCRM',
 'O1':'Результат входа и администрирования',
 'O2':'Сделки и аналитика',
 'O3':'Знания, рекомендации и материалы',
 'O4':'Обращения, ответы и уведомления',
 'O5':'Условия, начисления и состояния выплат',
}


def make_idef():
    d=Diagram('idef_a-0','IDEF0. Контекстная диаграмма A-0')
    idef_frame(d,'A-0','Обеспечивать партнёрское взаимодействие с агентством')
    d.box(440,260,430,190,'Обеспечивать партнёрское\nвзаимодействие с агентством',size=24)
    d.text(825,410,38,32,'0',19,True)
    d.text(826,451,50,26,'A0',16)
    for i,k in enumerate(['I1','I2','I3']):
        y=300+i*58; d.line([(32,y),(440,y)],True);d.text(40,y-46,380,43,k+' '+BOUND[k],18,align='left',bg=True)
    for i,k in enumerate(['C1','C2','C3']):
        x=505+i*145
        d.line([(x,190),(x,260)],True)
        d.text(x-69,76,138,108,k+' '+BOUND[k],16,bg=True)
    for i,k in enumerate(['O1','O2','O3','O4','O5']):
        y=279+i*36;d.line([(870,y),(1286,y)],True);d.text(889,y-33,390,32,k+' '+BOUND[k],16,align='left',bg=True)
    for i,k in enumerate(['M1','M2','M3']):
        x=495+i*160
        d.line([(x,554),(x,450)],True)
        d.text(x-75,560,150,90,k+' '+BOUND[k],16,bg=True)
    d.note('Цель: определить функции и границы PPA. Сделки ведутся в amoCRM; посетителю доступен только опубликованный материал.')
    d.finish()

    # Six concurrent functions, not a temporal flowchart. Boundary arrows use ICOM codes.
    d=Diagram('idef_a0','IDEF0. Декомпозиция A0')
    idef_frame(d,'A0','Обеспечивать партнёрское взаимодействие с агентством')
    boxes=[]
    for i,(code,title) in enumerate(FUNCTIONS):
        x=185+(i%3)*365;y=200+(i//3)*245
        boxes.append((x,y,250,100))
        d.box(x,y,250,100,title, size=19)
        d.text(x+213,y+68,30,26,str(i+1),17,True)
        d.text(x+197,y+102,55,23,code,15)
    # I1 is explicitly branched to all functions; crossings have no junction dot.
    d.text(29,120,145,52,'I1 Запросы\nпользователя',16,align='left')
    d.line([(32,180),(1240,180)])
    d.line([(32,157),(32,180)])
    for i,(x,y,w,h) in enumerate(boxes):
        sx=x-20
        d.line([(sx,180),(sx,y+32),(x,y+32)],True);d.dot(sx,180)
    # I2 input at a second, lower port of affected blocks.
    d.text(28,327,148,50,'I2 Данные\nадминистратора',16,align='left')
    d.line([(32,380),(1205,380)])
    d.line([(32,376),(32,380)])
    for idx in (0,1,2,3,4,5):
        x,y,w,h=boxes[idx];sx=x-43
        d.line([(sx,380),(sx,y+73),(x,y+73)],True);d.dot(sx,380)
    # I3 directly enters integration; its result returns to the deal and finance functions.
    d.text(30,592,460,36,'I3 Сделки, статусы и оплаты amoCRM',16,align='left')
    d.line([(35,632),(875,632),(875,530),(915,530)],True)
    # Controls are independent of inputs, entering the top of each block.
    for i,(x,y,w,h) in enumerate(boxes):
        control='C1' + (', C2' if i in (1,2,3,5) else '') + (', C3' if i==4 else '')
        d.text(x+40,y-60,170,34,control,17,True,bg=True)
        d.line([(x+125,y-24),(x+125,y)],True)
        d.text(x+30,y+h+42,200,30,'M1, M2, M3',16,bg=True)
        d.line([(x+125,y+h+42),(x+125,y+h)],True)
    # External outputs; numbers match context, not function numbers.
    for i,k in [(0,'O1'),(1,'O2'),(2,'O3'),(3,'O4'),(4,'O5')]:
        x,y,w,h=boxes[i]
        d.line([(x+w,y+48),(x+w+68,y+48)],True)
        d.text(x+w+4,y+9,65,33,k,17,True,bg=True)
    # L6 data is produced by A6; rail avoids the other functional blocks.
    d.line([(1165,510),(1265,510),(1265,127),(510,127),(510,290),(550,290)],True)
    d.text(1110,560,175,30,'L6 Данные CRM',15,bg=True)
    d.line([(1265,510),(1265,614),(510,614),(510,535),(550,535)],True)
    d.dot(1265,510)
    d.note('Граничные коды I/C/M/O раскрыты в таблице отчёта. L6 — проверенные данные CRM; контроль доступа встроен в каждую функцию.')
    d.finish()

    specs=[
      ('A1',['Проверить учётные данные','Установить права и сессию','Изменить партнёра и записать аудит'],
       'I1, I2','C1','M1, M2, M3','O1','Учётная запись','Разрешённое действие',
       'Вход и администрирование — отдельные сценарии: права проверяются при каждом запросе; изменения выполняет только Admin.'),
      ('A2',['Определить партнёра и параметры','Отобрать доступные сделки','Сформировать список, карточку и аналитику'],
       'I1, I2, L6','C1, C2','M1, M2, M3','O2','Область партнёра','Публичные сделки',
       'PartnerId определяется сервером. Невидимые статусы исключаются; отсутствие или чужая сделка дают одинаковый результат 404.'),
      ('A3',['Управлять публикацией материалов','Выдать знания и подобрать услугу','Сохранить избранное и прогресс'],
       'I1, I2','C1, C2','M1, M2, M3','O3','Доступные материалы','Материал и действие',
       'Администратор управляет публикациями. Посетитель читает только ClientResource; избранное и прогресс относятся к User.'),
      ('A4',['Принять обращение или событие','Сохранить ответ и уведомление','Выдать личную ленту и состояние прочтения'],
       'I1, I2','C1, C2','M1, M2, M3','O4','Обращение / событие','Личная запись',
       'Обращение связывается только со своей сделкой. Ответ администратора создаёт уведомление в одной транзакции.'),
      ('A5',['Проверить оплату и условия','Рассчитать и сохранить начисление','Подтвердить состояние и показать итог'],
       'I1, I2, L6','C1, C3','M1, M2, M3','O5','Оплата и версия условий','Начисление',
       'Основание — подтверждённая оплата; сумма сделки не является оплатой. Повтор receiptId не создаёт новое начисление.'),
      ('A6',['Подготовить авторизованный запрос','Получить и проверить данные amoCRM','Передать разрешённые данные системе'],
       'I1, I2, I3','C1, C2','M1, M2, M3','L6','Запрос интеграции','Ответ amoCRM',
       'Токены хранятся зашифрованными. В модели показано получение данных; редактирование сделок партнёром не предусмотрено.'),
    ]
    for code,titles,inputs,controls,mechanisms,outputs,l1,l2,note in specs:
        d=Diagram('idef_'+code.lower(),'IDEF0. Декомпозиция '+code)
        idef_frame(d,code,dict(FUNCTIONS)[code])
        xs=[195,555,915];ys=[205,322,440]
        for i,(x,y,title) in enumerate(zip(xs,ys,titles)):
            d.box(x,y,240,102,title,size=20)
            d.text(x+203,y+70,30,26,str(i+1),17,True)
            d.text(x+176,y+105,65,25,code+str(i+1),15)
            d.text(x+30,y-60,180,30,controls,17,bg=True)
            d.line([(x+120,y-28),(x+120,y)],True)
            d.line([(x+120,633),(x+120,y+102)],True)
            d.text(x+3,635,235,26,mechanisms,16,bg=True)
        d.text(28,240,157,85,inputs,19,True,bg=True)
        d.line([(34,300),(195,300)],True)
        # Additional data can enter later functions without artificially forcing a scenario order.
        d.line([(35,300),(35,570),(505,570),(505,395),(555,395)],True)
        d.line([(505,570),(865,570),(865,510),(915,510)],True)
        for i,label in enumerate((l1,l2)):
            x,y=xs[i],ys[i];nx,ny=xs[i+1],ys[i+1]
            d.line([(x+240,y+50),(x+285,y+50),(x+285,ny+40),(nx,ny+40)],True)
            d.text(x+295,y+52,118,60,label,16,bg=True)
        d.line([(1155,475),(1285,475)],True)
        d.text(1162,405,122,68,outputs,20,True,bg=True)
        # Every step can return a result or a refusal; no output is lost by treating them as a pipeline.
        d.line([(435,225),(475,225),(475,126),(1240,126),(1240,475)])
        d.line([(795,342),(835,342),(835,126)])
        d.text(700,83,445,37,'Результаты, отказы и подтверждения',16,bg=True)
        d.note(note)
        d.finish()


def actor(d,x,y,label):
    d.p.draw_circle((x,y+15),13,color=INK,width=1.5)
    d.cell('',x-13,y+2,26,26,'ellipse;fillColor=#ffffff;strokeColor=#141414;')
    d.line([(x,y+28),(x,y+70)])
    d.line([(x-26,y+45),(x+26,y+45)])
    d.line([(x-25,y+101),(x,y+70),(x+25,y+101)])
    d.text(x-94,y+103,188,75,label,17)


def make_usecases():
    d=Diagram('uc_partner','UML Use Case. Возможности партнёра и посетителя',1320,920)
    d.rect(250,68,1025,785)
    d.text(265,75,980,32,'PRM-система PPA',22,True)
    actor(d,115,195,'Партнёр')
    actor(d,115,425,'Администратор')
    actor(d,115,660,'Посетитель')
    labels=[('UC01','Войти / выйти'),('UC02','Просмотреть сделки и аналитику'),('UC03','Открыть карточку и историю сделки'),
            ('UC04','Читать базу знаний'),('UC05','Сохранить избранное и прогресс'),('UC06','Подобрать услугу'),
            ('UC07','Обратиться к менеджеру'),('UC08','Просмотреть уведомления'),('UC09','Проверить вознаграждение'),
            ('UC10','Открыть материал для заказчика')]
    for i,(code,label) in enumerate(labels):
        x=305 if i<5 else 755;y=133+(i%5)*140
        d.box(x,y,370,82,code+'\n'+label,kind='ellipse',size=18)
        if code!='UC10':
            rail=275 if i<5 else 720
            d.line([(148,241),(rail,241),(rail,y+41),(x,y+41)])
    d.line([(148,706),(280,706),(280,823),(725,823),(725,734),(755,734)])
    d.line([(148,241),(228,241),(228,823),(725,823)])
    d.line([(148,470),(216,470),(216,174),(305,174)])
    d.note('Предусловие UC02–UC09: активная сессия Partner. Публичный UC10 не предоставляет доступ к сделкам и личным данным.')
    d.finish()

    d=Diagram('uc_admin','UML Use Case. Администрирование и взаимодействие с amoCRM',1320,920)
    d.rect(220,68,875,785);d.text(240,73,830,32,'PRM-система PPA',22,True)
    actor(d,100,345,'Администратор');actor(d,1200,345,'amoCRM\n«внешняя система»')
    labels=[('UC11','Управлять партнёрами и доступом'),('UC12','Публиковать знания и материалы'),('UC13','Настроить публичные статусы'),
            ('UC14','Назначить контакты менеджера'),('UC15','Ответить на обращение'),('UC16','Задать условия вознаграждения'),
            ('UC17','Подтвердить / отметить выплату'),('UC18','Просмотреть журнал действий'),('UC19','Настроить интеграцию'),
            ('UC20','Получить данные amoCRM')]
    for i,(code,label) in enumerate(labels):
        x=275 if i<5 else 710;y=133+(i%5)*140
        d.box(x,y,325,82,code+'\n'+label,kind='ellipse',size=18)
        if code!='UC20':
            rail=240 if i<5 else 670
            d.line([(132,390),(rail,390),(rail,y+41),(x,y+41)])
    d.line([(1167,390),(1070,390),(1070,734),(1035,734)])
    d.note('UC20 используется сценариями UC02, UC03 и UC09 (см. диаграмму партнёра); отдельная роль менеджера не вводится.')
    d.finish()

    d=Diagram('uc_relations','UML Use Case. Включение и условное расширение')
    d.rect(225,75,1045,660)
    d.text(255,83,965,35,'Граница системы PPA',22,True)
    actor(d,100,235,'Партнёр')
    d.box(280,170,355,95,'UC03\nОткрыть карточку сделки',kind='ellipse',size=20)
    d.box(280,530,355,105,'UC07\nОтправить обращение',kind='ellipse',size=20)
    d.box(850,170,360,110,'UC21\nПроверить принадлежность и видимость сделки',kind='ellipse',size=19)
    d.box(850,520,360,110,'UC22\nПрикрепить сделку к обращению',kind='ellipse',size=19)
    d.line([(132,280),(250,280),(250,217),(280,217)])
    d.line([(132,280),(250,280),(250,580),(280,580)])
    d.line([(635,217),(850,217)],True,dashed=True)
    d.text(655,176,175,32,'«include»',18,bg=True)
    d.line([(850,573),(635,573)],True,dashed=True)
    d.text(663,532,175,32,'«extend»',18,bg=True)
    d.text(655,612,185,72,'[указана сделка]\nточка: контекст',16,bg=True)
    d.line([(1030,520),(1030,280)],True,dashed=True)
    d.text(1048,360,158,33,'«include»',18,bg=True)
    d.text(280,663,920,45,'Вход — предусловие защищённых сценариев; он не выполняется заново как включённый вариант.',18)
    d.note('Include направлен к обязательному общему действию. Extend направлен от дополнительного варианта к расширяемому.')
    d.finish()


DFD_FLOWS={
 'F1':('Пользователь','PPA','Учётные данные, запросы и действия партнёра'),
 'F2':('PPA','Пользователь','Результат входа, сделки, знания, ответы, уведомления, вознаграждение'),
 'F3':('Администратор','PPA','Данные партнёров, публикаций, настроек, ответов и выплат'),
 'F4':('PPA','Администратор','Подтверждения изменений, списки и журнал'),
 'F5':('Посетитель','PPA','Ключ публичного материала'),
 'F6':('PPA','Посетитель','Опубликованный материал или сообщение о недоступности'),
 'F7':('PPA','amoCRM','Авторизованный запрос сделок, статусов и обмена OAuth'),
 'F8':('amoCRM','PPA','Сделки, статусы, подтверждённые оплаты, токены или ошибка'),
}


def store(d,x,y,w,label):
    d.line([(x+w,y),(x,y),(x,y+54),(x+w,y+54)])
    d.line([(x+44,y),(x+44,y+54)])
    code,txt=label.split(' ',1)
    d.text(x+1,y+2,42,50,code,17,True)
    d.text(x+48,y+2,w-53,50,txt,17)


def make_dfd():
    d=Diagram('dfd_context','DFD. Контекстный уровень, процесс 0')
    d.box(495,315,330,170,'0\nPRM-система PPA',kind='round',size=25)
    entities=[(45,195,'Партнёр','F1','F2'),(45,545,'Администратор','F3','F4'),(1020,195,'Посетитель','F5','F6'),(1020,545,'amoCRM','F8','F7')]
    for x,y,name,incoming,outgoing in entities:
        d.box(x,y,235,85,name,size=21)
        left=x<400;sy=y+30;ry=y+65;px=495 if left else 825;edge=x+235 if left else x
        mid=365 if left else 925
        dy=352 if y<400 else 445
        d.line([(edge,sy),(mid,sy),(mid,dy),(px,dy)],True)
        d.line([(px,dy+25),(mid+25,dy+25),(mid+25,ry),(edge,ry)],True)
        d.text(x if left else 900,y-78,365,70,incoming+' '+DFD_FLOWS[incoming][2],17,bg=True)
        d.text(x if left else 900,y+89,365,83,outgoing+' '+DFD_FLOWS[outgoing][2],17,bg=True)
    d.note('Нотация Гейна—Сарсона: процесс — скруглённый блок; сущность — прямоугольник; каждая стрелка обозначает данные.')
    d.finish()

    d=Diagram('dfd_logical','DFD. Логический уровень: процессы и хранилища',1320,1020)
    positions=[(230,175),(680,175),(230,430),(680,430),(230,695),(680,695)]
    process_names=['1.0\nУправлять доступом и партнёрами','2.0\nПредоставлять сделки и аналитику','3.0\nПредоставлять знания и материалы',
                   '4.0\nСопровождать обращения и уведомления','5.0\nУчитывать вознаграждения','6.0\nОбмениваться данными с amoCRM']
    for i,((x,y),label) in enumerate(zip(positions,process_names)):
        d.box(x,y,275,95,label,kind='round',size=19)
        store(d,x,y+130,275,['D1 Доступ и аудит','D2 Публичные статусы','D3 Знания и материалы','D4 Обращения и события','D5 Условия и начисления','D6 Токены интеграции'][i])
        d.line([(x+100,y+95),(x+100,y+130)],True)
        d.line([(x+175,y+130),(x+175,y+95)],True)
        d.text(x+10,y+97,78,28,'Запись',15)
        d.text(x+183,y+97,90,28,'Данные',15)
    for y,label in [(70,'Партнёр'),(360,'Администратор'),(610,'Посетитель')]:d.box(25,y,160,66,label,size=18)
    d.box(1100,695,180,90,'amoCRM',size=21)
    # Named aggregated boundary flows keep the diagram readable; process distribution is in the balance table.
    d.line([(185,95),(205,95),(205,190),(230,190)],True);d.text(227,105,280,50,'F1 Учётные данные и запросы',16,bg=True)
    d.line([(230,239),(195,239),(195,120),(185,120)],True);d.text(27,142,162,69,'F2 Сессия и результаты',16,bg=True)
    d.line([(185,380),(205,380),(205,215),(230,215)],True);d.text(28,274,168,80,'F3 Данные администрирования',16,bg=True)
    d.line([(230,253),(194,253),(194,407),(185,407)],True);d.text(28,440,162,80,'F4 Подтверждения и журнал',16,bg=True)
    d.line([(185,629),(215,629),(215,475),(230,475)],True);d.text(28,684,163,65,'F5 Ключ материала',16,bg=True)
    d.line([(230,510),(210,510),(210,658),(185,658)],True);d.text(28,760,165,80,'F6 Публичный материал / отказ',16,bg=True)
    d.line([(955,716),(1100,716)],True);d.text(1100,627,185,63,'F7 Запрос API / OAuth',16,bg=True)
    d.line([(1100,765),(955,765)],True);d.text(1090,800,200,85,'F8 Сделки, статусы, оплаты, токены / ошибка',16,bg=True)
    # Session context flows to the other five processes; unique route keys L1/L6 are expanded in the report.
    d.line([(505,205),(550,205),(550,90),(1030,90),(1030,725)])
    for x,y in positions[1:]:
        if x==680:d.line([(1030,y+30),(1000,y+30),(1000,y-25),(660,y-25),(660,y+30),(680,y+30)],True)
        else:d.line([(550,205),(550,y+30),(505,y+30)],True)
    d.text(680,50,600,35,'L1 Контекст пользователя, запрос и данные действия',16,bg=True)
    d.line([(955,740),(1060,740),(1060,390),(660,390),(660,230),(680,230)],True)
    d.line([(1060,740),(1060,925),(610,925),(610,750),(505,750)],True)
    d.text(1070,300,215,60,'L6 Данные CRM',16,bg=True)
    d.line([(955,245),(985,245),(985,485),(955,485)],True)
    d.text(1100,430,185,70,'L4 События наблюдения',16,bg=True)
    d.line([(505,480),(625,480),(625,507),(680,507)],True)
    d.text(600,512,45,22,'L4',15,bg=True)
    d.line([(400,695),(400,650),(1020,650),(1020,510),(955,510)],True)
    d.text(1090,550,200,40,'L4 События выплат',16,bg=True)
    # Partner outputs to a response rail, then back to F2; administrative outputs are F4 through process 1.0.
    for x,y in positions[1:5]:
        d.line([(x+275,y+75),(x+290,y+75),(x+290,y+105),(580,y+105)])
    d.line([(580,800),(580,255),(505,255)],True)
    d.text(590,283,60,60,'L2\nОтвет',15,bg=True)
    d.note('D1–D6 — логические группы таблиц PostgreSQL. F1–F8 сбалансированы с контекстом; детализация распределения — в отчёте.')
    d.finish()


VIEWS=[
 ('core','Доступ, аудит и интеграция',['Partner','User','AdminAudit','StatusMapping','AmoCrmToken'],
  {'Partner':(35,100,430),'User':(575,100,430),'AdminAudit':(575,550,430),'StatusMapping':(35,550,430),'AmoCrmToken':(35,1000,430)}),
 ('knowledge','Знания и публичные материалы',['User','KnowledgeCategory','KnowledgeMaterial','KnowledgeFavorite','KnowledgeProgress','ClientResource'],
  {'User':(35,100,430),'KnowledgeFavorite':(35,500,430),'KnowledgeProgress':(35,760,430),'KnowledgeMaterial':(575,100,430),'KnowledgeCategory':(575,820,430),'ClientResource':(35,1060,430)}),
 ('rewards','Обращения и вознаграждения',['Partner','PartnerManager','PartnerQuestion','RewardTerms','RewardEntry'],
  {'Partner':(35,100,430),'PartnerManager':(35,530,430),'PartnerQuestion':(35,910,430),'RewardTerms':(575,100,430),'RewardEntry':(575,530,430)}),
 ('events','Наблюдения, история и уведомления',['Partner','LeadObservation','LeadHistoryEvent','PartnerNotification'],
  {'Partner':(35,100,430),'LeadObservation':(575,100,430),'LeadHistoryEvent':(575,550,430),'PartnerNotification':(35,650,430)}),
]


def sql_short(t):
    return t.replace('character varying','varchar').replace('timestamp with time zone','timestamptz').replace('integer','int4').replace('bigint','int8').replace('boolean','bool')


def er_entity(d,e,x,y,w,physical=False,concept=False):
    fields=e['fields'];size=18;lh=24
    h=160 if concept else 64+len(fields)*lh
    dependent=any(set(r['fk']) & set(e['pk']) for r in e['relations'])
    d.rect(x,y,w,h,rounded=dependent)
    d.text(x+5,y+5,w-10,24,e['table'] if physical else e['name'],19,True)
    d.text(x+5,y+29,w-10,25,NAMES[e['name']],15)
    if concept:
        d.text(x+5,y+58,w-10,35,'Идентифицируемый объект',15)
        return x,y,w,h
    d.line([(x,y+59),(x+w,y+59)])
    for i,f in enumerate(fields):
        lab=('PK ' if f['pk'] else '')+('FK ' if f['fk'] else '')+f['name']
        if physical:lab+=': '+sql_short(f['sql'])+(' ?' if f['nullable'] else '')
        elif f['nullable']:lab+=' [NULL]'
        d.text(x+5,y+63+i*lh,w-10,lh,lab,size,align='left')
        if f['pk'] and (i+1==len(fields) or not fields[i+1]['pk']):d.line([(x,y+63+(i+1)*lh),(x+w,y+63+(i+1)*lh)])
    return x,y,w,h


def make_erd(schema):
    for level,ru in [('concept','Концептуальная'),('logical','Логическая'),('physical','Физическая')]:
        physical=level=='physical';concept=level=='concept'
        for view,title,names,pos in VIEWS:
            d=Diagram('db_'+level+'_'+view,'IDEF1X. '+ru+' модель: '+title,1040,1500)
            boxes={n:er_entity(d,schema[n],*pos[n],physical,concept) for n in names}
            # Relationship lines use dedicated corridors between columns / below boxes.
            track=0
            out_ports={n:0 for n in names}
            in_ports={n:0 for n in names}
            for child in names:
                e=schema[child]
                for r in e['relations']:
                    if r['parent'] not in names:continue
                    p=boxes[r['parent']];c=boxes[child];px,py,pw,ph=p;cx,cy,cw,ch=c
                    identifying=set(r['fk'])<=set(e['pk'])
                    nullable=any(f['nullable'] for f in e['fields'] if f['name'] in r['fk'])
                    # Slots along right/left sides keep multiple connections distinct.
                    offset=67+out_ports[r['parent']]*22
                    out_ports[r['parent']]+=1
                    target_offset=(67+in_ports[child]*25) if concept else (75+next(i for i,f in enumerate(e['fields']) if f['name']==r['fk'][0])*24)
                    in_ports[child]+=1
                    if px < cx:
                        # Long connections use the clear strip above all entity boxes.
                        if cx-px>600:
                            pts=[(px+pw,py+offset),(px+pw+22,py+offset),(px+pw+22,55),(cx-22,55),(cx-22,cy+target_offset),(cx,cy+target_offset)]
                        else:
                            pts=[(px+pw,py+offset),(cx-25-(track%2)*15,py+offset),(cx-25-(track%2)*15,cy+target_offset),(cx,cy+target_offset)]
                    elif px > cx:
                        pts=[(px,py+offset),(px-30-(track%2)*15,py+offset),(px-30-(track%2)*15,cy+target_offset),(cx+cw,cy+target_offset)]
                    else:
                        rail=px-24-(track%2)*15 if px>50 else 12+(track%3)*6
                        pts=[(px,py+offset),(rail,py+offset),(rail,cy+target_offset),(cx,cy+target_offset)]
                    d.line(pts,dashed=not identifying)
                    d.dot(*pts[-1])
                    if nullable:d.diamond(*pts[0])
                    # IDEF1X default dot at child is zero-to-many; Z marks zero-to-one.
                    one=any(ix['unique'] and ix['columns']==r['fk'] for ix in e['indexes'])
                    ex,ey=pts[-1]
                    d.text(ex-29 if ex==cx else ex+5,ey-30,25,24,'Z' if one else '',15)
                    track+=1
            d.note('PK — первичный ключ; FK — внешний ключ; ? / [NULL] — NULL. Точка у потомка: 0..N; Z: 0..1. Родитель: 1; пустой ромб у родителя: 0..1.')
            d.finish()


def classbox(d,x,y,w,title,attrs,methods,interface=False):
    ah=26*len(attrs);mh=26*len(methods);h=55+ah+mh
    d.rect(x,y,w,h)
    d.text(x+5,y+5,w-10,43,('«interface»\n' if interface else '')+title,17,True)
    d.line([(x,y+51),(x+w,y+51)])
    for i,a in enumerate(attrs):d.text(x+6,y+53+i*26,w-12,26,a,18,align='left')
    d.line([(x,y+53+ah),(x+w,y+53+ah)])
    for i,m in enumerate(methods):d.text(x+6,y+55+ah+i*26,w-12,26,m,18,align='left')
    return x,y,w,h


def make_classes():
    d=Diagram('class_domain','UML. Классы предметной области',1040,1500)
    classbox(d,35,100,430,'AuditableEntity {abstract}',['+ Id: int','+ CreatedAt: DateTime','+ UpdatedAt: DateTime'],[])
    classbox(d,575,100,430,'Partner',['+ Name: string','+ AmoPartnerIdentifier: string','+ AmoTag: string?','+ IsActive: bool'],[])
    classbox(d,575,500,430,'User',['+ Login: string','+ PasswordHash: string','+ Role: UserRole','+ PartnerId: int?','+ SessionVersion: int'],[])
    classbox(d,35,500,430,'RewardTerms',['+ PartnerId: int','+ EffectiveFrom: DateOnly','+ Model: string','+ Percent: decimal'],[])
    classbox(d,575,950,430,'RewardEntry',['+ PartnerId: int','+ TermsId: int','+ LeadId: long','+ ReceiptId: string','+ CustomerPayment: decimal','+ Amount: decimal','+ Status: string'],[])
    classbox(d,35,950,430,'PartnerQuestion',['+ PartnerId: int','+ LeadId: long?','+ Subject: string','+ Answer: string?','+ Status: string'],[])
    d.line([(575,140),(465,140)],True,head='triangle')
    # Inheritance travels along outer corridors, away from class contents.
    for sy in (500,950):
        d.line([(35,sy+40),(12,sy+40),(12,170),(35,170)],True,head='triangle')
        d.line([(1005,sy+40),(1025,sy+40),(1025,80),(250,80),(250,100)],True,head='triangle')
    d.line([(790,259),(790,500)])
    d.text(800,270,70,30,'0..1',18);d.text(800,459,70,30,'0..*',18)
    d.line([(465,580),(525,580),(525,1030),(575,1030)])
    d.text(473,545,35,30,'1',18);d.text(520,1035,55,30,'0..*',18)
    d.line([(575,200),(495,200),(495,900),(790,900),(790,950)])
    d.text(520,165,40,30,'1',18);d.text(805,912,70,30,'0..*',18)
    d.line([(575,230),(475,230),(475,875),(250,875),(250,950)])
    d.text(520,235,40,30,'1',18);d.text(265,910,70,30,'0..*',18)
    d.text(35,1250,970,125,'Сущности хранят состояние и наследуют аудит. Методы бизнес-операций находятся в сервисах. Полный состав сущностей и атрибутов раскрыт в IDEF1X; здесь показано ядро предметной области.',20,align='left')
    d.note('Пустой треугольник указывает на базовый класс. Ассоциации: у каждого начисления одна версия условий и один партнёр.')
    d.finish()

    d=Diagram('class_services','UML. Сервисы доступа и сохранения данных',1040,1350)
    classbox(d,35,100,430,'AuthenticationService',[],['+ AuthenticateAsync(request, ct)','+ GetActiveAccountAsync(id, ct)'])
    classbox(d,575,100,430,'PartnerAdminService',[],['+ CreateAsync(request, ct)','+ DeactivateAsync(id, ct)'])
    classbox(d,35,500,430,'IUserAuthenticationStore',[],['+ FindByLoginAsync(login, ct)','+ FindByIdAsync(id, ct)','+ SaveChangesAsync(ct)'],True)
    classbox(d,575,500,430,'PortalDbContext',['+ Users: DbSet<User>','+ Partners: DbSet<Partner>','+ RewardEntries: DbSet<...>'],['+ SaveChangesAsync(ct)'])
    d.line([(250,207),(250,500)],True,dashed=True)
    d.line([(790,207),(790,500)],True,dashed=True)
    d.text(35,850,970,160,'AuthenticationService использует контракт хранилища и службу паролей. PartnerAdminService сохраняет партнёра, учётную запись и аудит в транзакции. Реализация хранилища аутентификации обращается к PortalDbContext.',20,align='left')
    d.note('Пунктир со стрелкой — зависимость. ct — CancellationToken; операции асинхронные. Сущности показаны на предыдущем листе.')
    d.finish()

    d=Diagram('class_integration','UML. Сделки, кабинет и интеграция с amoCRM',1040,1500)
    classbox(d,35,100,430,'PartnerLeadService',[],['+ ListAsync(partnerId, query, ct)','+ GetAsync(partnerId, leadId, ct)','+ DashboardAsync(id, query, ct)'])
    classbox(d,575,100,430,'WorkspaceService',[],['+ FinanceAsync(partnerId, ct)','+ QuestionAsync(id, request, ct)','+ AnswerAsync(id, request, ct)','+ ObserveAsync(id, leads, ct)','+ TransitionRewardAsync(...)'])
    classbox(d,35,550,430,'IAmoCrmService',[],['+ GetPartnerLeadsAsync(...)','+ GetPartnerLeadByIdAsync(...)','+ GetStatusesAsync(ct)'],True)
    classbox(d,575,550,430,'PortalDbContext',['+ Users: DbSet<User>','+ Partners: DbSet<Partner>','+ RewardEntries: DbSet<...>'],['+ SaveChangesAsync(ct)'])
    classbox(d,35,1050,430,'RealAmoCrmService',[],['+ GetPartnerLeadsAsync(...)','+ GetPartnerLeadByIdAsync(...)'])
    classbox(d,575,1050,430,'MockAmoCrmService',[],['+ GetPartnerLeadsAsync(...)','+ GetPartnerLeadByIdAsync(...)'])
    d.line([(465,170),(575,170)],True,dashed=True)
    d.line([(250,233),(250,550)],True,dashed=True)
    d.line([(790,285),(790,550)],True,dashed=True)
    d.line([(575,230),(510,230),(510,610),(465,610)],True,dashed=True)
    d.line([(250,1050),(250,683)],True,dashed=True,head='triangle')
    d.line([(790,1050),(790,850),(350,850),(350,683)],True,dashed=True,head='triangle')
    d.note('Пунктир со стрелкой — зависимость; с пустым треугольником — реализация интерфейса. ct — CancellationToken; операции асинхронные.')
    d.finish()


def sequence(key,title,participants,events,notes,frames=()):
    step=78
    width=1040;height=max(1100,200+len(events)*step+100)
    d=Diagram(key,title,width,height)
    xs=[95+i*((width-190)/(len(participants)-1)) for i in range(len(participants))]
    for x,name in zip(xs,participants):
        d.box(x-85,80,170,70,name,size=18)
        d.line([(x,150),(x,height-80)],dashed=True)
    y=180
    for i,event in enumerate(events,1):
        sender,receiver,label,*style=event
        kind=style[0] if style else ''
        if kind=='else':
            d.line([(24,y),(width-24,y)],dashed=True)
            d.text(35,y+4,width-70,48,label,18,True,align='left',bg=True)
        elif kind=='note':
            d.rect(32,y-6,width-64,64,fill=PALE)
            d.text(40,y+12,width-80,44,label,18,True,align='left')
        else:
            x1,x2=xs[sender],xs[receiver]
            if sender==receiver:
                d.line([(x1,y+43),(x1+52,y+43),(x1+52,y+65),(x1,y+65)],True,dashed=kind=='return')
                d.text(x1+60,y-8,min(380,width-x1-75),68,f'{i}. '+label,18,align='left',bg=True)
            else:
                d.line([(x1,y+63),(x2,y+63)],True,dashed=kind=='return')
                d.text(min(x1,x2)+5,y-9,abs(x2-x1)-10,68,f'{i}. '+label,18,bg=True)
        y+=step
    # Draw combined-fragment borders after messages so the guard backgrounds cannot erase the frame.
    for frame in frames:
        start,end,operator,*extra=frame
        inset=extra[0] if extra else 0
        left,right=23+inset,width-23-inset
        fy=168+start*step;bottom=175+(end+1)*step
        d.line([(left,fy),(right,fy),(right,bottom),(left,bottom),(left,fy)])
        d.text(left+1,fy,115,25,operator,16,True,bg=True)
    d.note(notes)
    d.finish()


def make_sequences():
    sequence('seq_login','UML Sequence. UC01 — вход в портал',
      ['Пользователь','React','Auth API','Authentication\nService','User store /\nPostgreSQL'],[
      (0,1,'Логин и пароль'),(1,2,'GET /auth/csrf'),(2,1,'CSRF-token + cookie','return'),
      (1,2,'POST /auth/login + CSRF'),(2,3,'AuthenticateAsync(request)'),(3,4,'FindByLoginAsync(login)'),
      (4,3,'User + Partner','return'),(3,3,'Проверка пароля, активности и роли'),
      (3,2,'Аккаунт / null','return'),(0,0,'[аккаунт действителен]','note'),
      (2,1,'200 + HttpOnly cookie','return'),(1,0,'Открыть кабинет','return'),
      (0,0,'[неверные данные или аккаунт неактивен]','else'),(2,1,'401 Unauthorized','return'),(1,0,'Ошибка входа','return')],
      'До проверки пароля выполняются валидация, CSRF и ограничение частоты. После входа React получает новый CSRF-token.',[(9,14,'alt')])
    sequence('seq_partner','UML Sequence. UC11 — создание партнёра',
      ['Администратор','Admin API','PartnerAdmin\nService','Password\nService','PostgreSQL'],[
      (0,1,'POST partner + данные + CSRF'),(1,1,'Проверить сессию и роль Admin'),
      (1,2,'CreateAsync(request)'),(2,4,'Проверить уникальные значения'),(4,2,'Конфликт отсутствует','return'),
      (2,3,'Hash(user, password)'),(3,2,'PasswordHash','return'),
      (0,0,'critical [одна транзакция: партнёр + пользователь + аудит]','note'),
      (2,4,'INSERT Partner, User'),(2,4,'INSERT AdminAudit; COMMIT'),(4,2,'Сохранено','return'),
      (2,1,'PartnerAdminDto','return'),(1,0,'201 Created + Location','return')],
      'Конфликт уникальности возвращает 409; транзакция откатывает все записи. PartnerId локальной БД и amoCRM identifier различаются.',[(7,9,'critical')])
    sequence('seq_lead','UML Sequence. UC03 — просмотр своей сделки',
      ['Партнёр / React','Leads API','PartnerLead\nService','IAmoCrmService','Workspace /\nPostgreSQL'],[
      (0,1,'GET /api/leads/{leadId}'),(1,1,'Проверить сессию; взять PartnerId'),(1,2,'GetAsync(partnerId, leadId)'),
      (2,4,'Прочитать Partner'),(4,2,'Identifier + Tag','return'),(2,3,'GetPartnerLeadByIdAsync(...)'),
      (3,3,'GET amoCRM; проверить принадлежность'),(3,2,'AmoLeadDto / null','return'),
      (2,4,'Прочитать StatusMappings'),(4,2,'Правила видимости','return'),
      (0,0,'[своя видимая сделка]','note'),
      (2,4,'ObserveAsync: наблюдение и события'),(2,1,'Публичный DTO','return'),
      (1,0,'200 без внутренних полей','return'),
      (0,0,'[сделка отсутствует, чужая или скрытая]','else'),(2,1,'PortalNotFoundException','return'),(1,0,'404 Not Found','return')],
      'Чужая сделка не возвращается пользователю и не попадает в историю. Ошибка источника обрабатывается отдельно от 404.',[(10,16,'alt')])
    sequence('seq_question','UML Sequence. UC07 / UC15 — обращение и ответ',
      ['Партнёр','Workspace API','Workspace\nService','PostgreSQL','Администратор'],[
      (0,1,'POST question + CSRF'),(1,2,'QuestionAsync(PartnerId, request)'),(2,2,'Проверить LeadId, если указан'),
      (2,3,'INSERT PartnerQuestion'),(3,2,'Обращение Open','return'),(2,1,'QuestionDto','return'),(1,0,'Обращение создано','return'),
      (4,1,'PUT answer + CSRF, роль Admin'),(1,2,'AnswerAsync(questionId, request)'),
      (0,0,'critical [транзакция и блокировка обращения]','note'),
      (2,3,'UPDATE question; INSERT notification, audit'),(3,2,'COMMIT','return'),
      (0,1,'GET notifications / questions'),(1,0,'Ответ и личное уведомление','return')],
      'Уведомление не отправляется во внешний мессенджер. Контакты Telegram/MAX — ссылки; ответы доступны внутри кабинета.',[(9,11,'critical')])
    sequence('seq_reward','UML Sequence. UC09 — расчёт вознаграждения',
      ['Партнёр / Admin','Workspace API','Workspace\nService','IAmoCrmService','PostgreSQL'],[
      (0,1,'GET rewards'),(1,2,'FinanceAsync(PartnerId)'),(2,3,'Получить свои сделки и оплаты'),
      (3,2,'Подтверждённые оплаты','return'),(2,4,'Прочитать версии RewardTerms'),
      (0,0,'[настроены оплаты; используется real mode]','note'),
      (2,4,'BEGIN; блокировка партнёра'),(0,0,'[для каждой подтверждённой оплаты]','note'),
      (2,4,'Проверить receiptId и прошлые начисления'),
      (2,2,'Выбрать условия на дату; рассчитать сумму'),(2,4,'INSERT RewardEntry [новая оплата]'),(2,4,'COMMIT'),
      (2,1,'Начисления и итоги','return'),(1,0,'Accrued / Approved / Paid','return')],
      'Mock не создаёт начисления; ранее учтённый receiptId пропускается. Оплата без подходящих условий не начисляется.',[(5,11,'opt'),(7,10,'loop',23)])
    sequence('seq_payout','UML Sequence. UC17 — подтверждение и отметка выплаты',
      ['Администратор','Admin API','Workspace\nService','IAmoCrmService','PostgreSQL'],[
      (0,1,'PUT reward transition + CSRF'),(1,1,'Проверить роль Admin'),(1,2,'TransitionRewardAsync(...)'),
      (2,4,'BEGIN; заблокировать партнёра'),(4,2,'RewardEntry','return'),
      (2,3,'Проверить доступность сделки'),(3,2,'Своя видимая сделка','return'),
      (0,0,'[Accrued → Approved или Approved → Paid; для Paid задана ссылка]','note'),
      (2,4,'UPDATE reward; INSERT notification + audit'),(4,2,'COMMIT','return'),(1,0,'204 No Content','return'),
      (0,0,'[переход запрещён или отсутствует подтверждение]','else'),(1,0,'409 Conflict; транзакция отменена','return')],
      'Повтор уже установленного состояния идемпотентен. Отметка Paid фиксирует факт выплаты; портал не выполняет банковский перевод.',[(7,12,'alt')])


def generate_schema_appendix(schema):
    def tex(s):
        s=str(s)
        return ''.join({'\\':r'\textbackslash{}','_':r'\_','%':r'\%','&':r'\&','#':r'\#','{':r'\{','}':r'\}'}.get(c,c) for c in s)
    out=[]
    rels=[]
    n=0
    for name,e in schema.items():
        out.append(r'\reserveheading')
        out.append(r'\subsection{'+tex(e['table'])+' --- '+NAMES[name]+'}')
        out.append(r'\begingroup\fontsize{10}{12}\selectfont\setlength{\tabcolsep}{3pt}\renewcommand{\arraystretch}{1.12}')
        out.append(r'\begin{longtable}{|p{42mm}|p{42mm}|p{19mm}|p{40mm}|}\hline Атрибут & Тип PostgreSQL & NULL & Ограничение\\\hline\endhead')
        for f in e['fields']:
            flags=[]
            if f['pk']:flags.append('PK')
            if f['fk']:flags.append('FK')
            if f['identity']:flags.append('IDENTITY')
            for ix in e['indexes']:
                if ix['unique'] and ix['columns']==[f['name']]:flags.append('UNIQUE')
            out.append(tex(f['name'])+' & '+tex(f['sql'])+' & '+('да' if f['nullable'] else 'нет')+' & '+tex(', '.join(flags)) + r'\\\hline')
        out.append(r'\end{longtable}\endgroup')
        for ix in e['indexes']:
            if ix['unique'] and len(ix['columns'])>1:out.append('Уникальное сочетание: '+tex(', '.join(ix['columns']))+r'.\par')
        for r in e['relations']:
            n+=1
            nullable=any(f['nullable'] for f in e['fields'] if f['name'] in r['fk'])
            identifying=set(r['fk'])<=set(e['pk'])
            child_card='0..1' if any(ix['unique'] and ix['columns']==r['fk'] for ix in e['indexes']) else '0..N'
            rels.append([f'R{n}',r['parent'],name,', '.join(r['fk']),'идентифицирующая' if identifying else 'неидентифицирующая', '0..1' if nullable else '1',child_card,r['delete']])
    (ROOT/'schema-appendix.tex').write_text('\n'.join(out),encoding='utf-8')
    (ROOT/'relationships.json').write_text(json.dumps(rels,ensure_ascii=False,indent=2),encoding='utf-8')
    lines=[r'\begingroup\fontsize{9}{11}\selectfont\setlength{\tabcolsep}{2pt}\renewcommand{\arraystretch}{1.15}',
           r'\begin{longtable}{|p{8mm}|p{29mm}|p{32mm}|p{26mm}|p{17mm}|p{17mm}|p{14mm}|}\caption{Каталог отношений IDEF1X}\label{tab:relations}\\\hline Код & Родитель & Потомок & FK & Родитель для потомка & Потомки для родителя & Удаление\\\hline\endfirsthead\hline Код & Родитель & Потомок & FK & Родитель для потомка & Потомки для родителя & Удаление\\\hline\endhead']
    for code,parent,child,fk,kind,pc,cc,delete in rels:
        lines.append(' & '.join(tex(v) for v in (code,parent,child,fk,pc,cc,delete))+r'\\\hline')
    lines.append(r'\end{longtable}\endgroup')
    (ROOT/'relationship-table.tex').write_text('\n'.join(lines),encoding='utf-8')


def main():
    schema,path,source=read_schema()
    make_idef();make_usecases();make_dfd();make_erd(schema);make_classes();make_sequences()
    generate_schema_appendix(schema)
    ET.indent(MX)
    ET.ElementTree(MX).write(ROOT/'models.drawio',encoding='utf-8',xml_declaration=True)
    manifest={'diagrams':MANIFEST,'entities':len(schema),'fields':sum(len(e['fields']) for e in schema.values()),
      'source':str(path.relative_to(PROJECT)).replace('\\','/'),'source_sha256':hashlib.sha256(source.encode()).hexdigest(),
      'issues':ISSUES}
    (ROOT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in manifest.items() if k!='diagrams'},ensure_ascii=False))
    print(f'Generated {len(MANIFEST)} vector figures and editable models.drawio')
    if ISSUES:raise SystemExit('Diagram layout issues: '+str(len(ISSUES)))


if __name__=='__main__':main()
