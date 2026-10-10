from pathlib import Path
import re
import zipfile
import xml.etree.ElementTree as ET

base = Path(__file__).resolve().parent
ns = {'text': 'urn:oasis:names:tc:opendocument:xmlns:text:1.0',
      'table': 'urn:oasis:names:tc:opendocument:xmlns:table:1.0'}
with zipfile.ZipFile(base / 'Михалицын_ЕВ Бриф.odt') as archive:
    root = ET.fromstring(archive.read('content.xml'))

def escape(text):
    replacements = {'\\': r'\textbackslash{}', '&': r'\&', '%': r'\%',
                    '$': r'\$', '#': r'\#', '_': r'\_', '{': r'\{',
                    '}': r'\}', '~': r'\textasciitilde{}', '^': r'\textasciicircum{}'}
    return ''.join(replacements.get(c, c) for c in text)

def inline(element):
    result = element.text or ''
    for child in element:
        if child.tag == '{%s}s' % ns['text']:
            result += ' ' * int(child.get('{%s}c' % ns['text'], '1'))
        elif child.tag in ('{%s}tab' % ns['text'], '{%s}line-break' % ns['text']):
            result += ' '
        else:
            result += inline(child)
        result += child.tail or ''
    return result

def paragraphs(cell):
    result = []
    def walk(element, listed=False):
        for child in element:
            tag = child.tag.split('}')[-1]
            if tag in ('p', 'h'):
                value = inline(child).strip()
                if value:
                    result.append((value, listed))
            else:
                walk(child, listed or tag == 'list-item')
    walk(cell)
    return result

def cell_text(cell):
    return r'\par '.join((r'\textemdash\ ' if bullet else '') + escape(value)
                         for value, bullet in paragraphs(cell))

lines = [r'\clearpage', r'\pagestyle{empty}', r'\begin{center}', r'ПРИЛОЖЕНИЕ А\\',
         r'(обязательное)\\[3mm]',
         r'Бриф на разработку партнерского веб-портала\\для маркетингового агентства',
         r'\end{center}', r'\begingroup',
         r'\renewcommand{\baselinestretch}{1}\fontsize{12}{14}\selectfont',
         r'\setlength{\parindent}{0pt}', r'\setlength{\parskip}{2pt}',
         r'\setlength{\tabcolsep}{4pt}', r'\renewcommand{\arraystretch}{1.15}',
         r'\begin{longtable}{|>{\raggedright\arraybackslash}p{0.32\textwidth-2\tabcolsep-1.5\arrayrulewidth}|>{\raggedright\arraybackslash}p{0.68\textwidth-2\tabcolsep-1.5\arrayrulewidth}|}',
         r'\hline', r'\textbf{Вопрос} & \textbf{Ответ} \\ \hline',
         r'\endfirsthead', r'\hline',
         r'\textbf{Вопрос} & \textbf{Ответ} \\ \hline', r'\endhead',
         r'\endfoot', r'\endlastfoot']
rows = root.findall('.//table:table-row', ns)
for row in rows[1:]:
    cells = list(row)
    if not any(paragraphs(cell) for cell in cells):
        continue
    if cells[0].get('{%s}number-columns-spanned' % ns['table']) == '2':
        # Start these large sections on a new page to keep their heading
        # with the first content row (longtable rules permit page breaks).
        if inline(cells[0]).strip() in ('3. Целевая аудитория', '6. Референсы',
                                       '8. Функционал (MVP)', '16. Этапы разработки',
                                       '18. Документация'):
            lines.append(r'\pagebreak')
        lines.append(r'\multicolumn{2}{|p{\textwidth-2\tabcolsep-2\arrayrulewidth}|}{\textbf{' + cell_text(cells[0]) + r'}} \\* \cline{1-2}')
    else:
        answer = 'PPA' if inline(cells[0]).strip() == 'Название проекта' else cell_text(cells[1])
        lines.append(cell_text(cells[0]) + ' & ' + answer + r' \\ \hline')
lines += [r'\end{longtable}', r'\endgroup', '']
(base / 'brief-appendix.tex').write_text('\n'.join(lines), encoding='utf-8')
report = base / 'report.tex'
source = report.read_text(encoding='utf-8')
if r'\usepackage{longtable}' not in source:
    source = source.replace(r'\usepackage{array}', '\\usepackage{array}\n\\usepackage{longtable}\n\\usepackage{calc}')
if r'\input{brief-appendix.tex}' not in source:
    source = source.replace(r'\end{document}', '\\input{brief-appendix.tex}\n\n\\end{document}')
report.write_text(source, encoding='utf-8')
print('Appendix created from', len(rows), 'source rows.')
