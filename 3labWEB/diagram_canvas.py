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

    def line(self, pts, arrow=False, dashed=False, head='open', width=1.5, rounded=False):
        if any(x < -1 or y < -1 or x > self.w+1 or y > self.h+1 for x,y in pts):
            ISSUES.append(f'{self.key}: line outside source canvas: {pts}')
        shape = self.p.new_shape()
        if rounded and len(pts) > 2:
            current = fitz.Point(*pts[0])
            for i in range(1, len(pts)-1):
                a, b, c = (fitz.Point(*pts[j]) for j in (i-1, i, i+1))
                radius = min(9, abs(b-a)/3, abs(c-b)/3)
                before = b + (a-b) * (radius/abs(a-b))
                after = b + (c-b) * (radius/abs(c-b))
                shape.draw_line(current, before)
                shape.draw_bezier(before, before+(b-before)*.5523, after+(b-after)*.5523, after)
                current = after
            shape.draw_line(current, fitz.Point(*pts[-1]))
        else:
            shape.draw_polyline([fitz.Point(*p) for p in pts])
        shape.finish(color=INK, width=width, dashes='[7 5]' if dashed else None, closePath=False)
        shape.commit()
        if arrow:
            x,y = pts[-1]; a,b = pts[-2]
            theta = math.atan2(y-b,x-a)
            length = 11 if head!='triangle' else 16
            left = (x-length*math.cos(theta)+length*.43*math.sin(theta),y-length*math.sin(theta)-length*.43*math.cos(theta))
            right = (x-length*math.cos(theta)-length*.43*math.sin(theta),y-length*math.sin(theta)+length*.43*math.cos(theta))
            if head in ('triangle', 'filled'):
                s=self.p.new_shape();s.draw_polyline([fitz.Point(*left),fitz.Point(x,y),fitz.Point(*right),fitz.Point(*left)]);s.finish(color=INK,fill=WHITE if head=='triangle' else INK,width=width,closePath=True);s.commit()
            else:
                self.p.draw_polyline([fitz.Point(*left),fitz.Point(x,y),fitz.Point(*right)],color=INK,width=width,closePath=False)
        self.i+=1
        end = 'block' if head in ('triangle', 'filled') else 'open'
        c=ET.SubElement(self.mx,'mxCell',id=str(self.i),edge='1',parent='1',style=f'edgeStyle=none;html=0;rounded={int(rounded)};endArrow={end if arrow else "none"};endFill={int(head=="filled")};strokeWidth={width};'+('dashed=1;' if dashed else ''))
        g=ET.SubElement(c,'mxGeometry',relative='1',**{'as':'geometry'})
        ET.SubElement(g,'mxPoint',x=str(pts[0][0]),y=str(pts[0][1]),**{'as':'sourcePoint'})
        ET.SubElement(g,'mxPoint',x=str(pts[-1][0]),y=str(pts[-1][1]),**{'as':'targetPoint'})
        if len(pts)>2:
            arr=ET.SubElement(g,'Array',**{'as':'points'})
            for px,py in pts[1:-1]:ET.SubElement(arr,'mxPoint',x=str(px),y=str(py))

    def dot(self, x,y, hollow=False):
        # A small IDEF1X child-end symbol, never a connector junction.
        self.p.draw_circle((x,y),2.2,color=INK,fill=WHITE if hollow else INK)
        self.cell('',x-2.2,y-2.2,4.4,4.4,'ellipse;strokeWidth=.7;strokeColor=#141414;fillColor='+('#ffffff;' if hollow else '#141414;'))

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


