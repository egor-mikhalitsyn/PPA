from __future__ import annotations
import hashlib
import json
import xml.etree.ElementTree as ET
import re
from diagram_canvas import Diagram, ROOT, PROJECT, MX, MANIFEST, ISSUES

# Only key fields are printed; schema.json still records the complete source.
CORE = {
 'Partner': ('Партнёр', ['Id','OrganizationId','Name','AmoPartnerIdentifier','IsActive']),
 'User': ('Пользователь', ['Id','OrganizationId','PartnerId','Login','PasswordHash','Role']),
 'RewardTerms': ('Условия вознаграждения', ['Id','OrganizationId','PartnerId','EffectiveFrom','Percent','Calculation','FixedAmount']),
 'PartnerQuestion': ('Обращение', ['Id','OrganizationId','PartnerId','LeadId','Subject','Status']),
 'RewardEntry': ('Начисление', ['Id','OrganizationId','PartnerId','TermsId','LeadId','ReceiptId','Amount','Status']),
}
POSITIONS = {'Partner':(350,110,340),'User':(30,510,430),'RewardTerms':(580,510,430),
 'PartnerQuestion':(30,1040,430),'RewardEntry':(580,1040,430)}


def ia(d, points):
    d.line(points, True, head='filled', rounded=True)


def idef_frame(d,node,title):
    d.line([(20,64),(1300,64),(1300,745),(20,745),(20,64)])
    d.line([(20,705),(1300,705)])
    d.line([(170,705),(170,745)])
    d.text(25,709,140,32,'Узел: '+node,17,True)
    d.text(175,709,1120,32,title,17,align='left')


def function(d,x,y,name,number,child=None):
    d.box(x,y,260,100,name,size=19)
    d.text(x+224,y+72,30,25,str(number),17,True)
    if child: d.text(x+203,y+102,60,25,child,16)


def local_interfaces(d,x,y,control='C1, C2'):
    d.text(x+25,y-65,210,32,control,18,bg=True)
    ia(d,[(x+130,y-30),(x+130,y)])
    ia(d,[(x+130,y+149),(x+130,y+100)])
    d.text(x+55,y+150,150,29,'M1',18,bg=True)


def make_idef():
    d=Diagram('idef_a-0','IDEF0. Контекстная диаграмма A-0')
    idef_frame(d,'A-0','Обеспечивать работу партнёрского портала')
    function(d,465,280,'Обеспечивать работу\nпартнёрского портала',0,'A0')
    for y,label in [(310,'I1 Запросы и данные пользователей'),(355,'I2 Данные amoCRM')]:
        ia(d,[(35,y),(465,y)]);d.text(40,y-43,405,39,label,19,align='left')
    for x,label in [(510,'C1 Доступ\nи публикация'),(690,'C2 Условия\nвознаграждения')]:
        d.text(x-95,105,190,85,label,18);ia(d,[(x,200),(x,280)])
    for y,label in [(305,'O1 Доступ и настройки'),(335,'O2 Сделки и начисления'),(365,'O3 Материалы и сообщения')]:
        ia(d,[(725,y),(1285,y)]);d.text(775,y-30,490,28,label,18,align='left')
    ia(d,[(595,525),(595,380)])
    d.text(345,535,500,94,'M1 Пользователи, React, ASP.NET Core,\nPostgreSQL и API amoCRM',20)
    d.note('Сотрудники ведут сделки в amoCRM. Портал получает сведения и предоставляет партнёру разрешённые данные.')
    d.finish()

    d=Diagram('idef_a0','IDEF0. Основные функции A0')
    idef_frame(d,'A0','Обеспечивать работу партнёрского портала')
    blocks=[(220,185,'Управлять доступом\nи настройками'),(590,350,'Предоставлять сделки\nи учитывать вознаграждения'),(940,510,'Предоставлять материалы\nи обрабатывать обращения')]
    for i,(x,y,name) in enumerate(blocks,1):
        function(d,x,y,name,i,'A2' if i==2 else None)
        local_interfaces(d,x,y,'C1, C2' if i==2 else 'C1')
    for x,y in [(220,225),(590,388),(940,580)]:
        ia(d,[(35,y),(x,y)]);d.text(40,y-33,170,30,'I1 Запросы',17,align='left',bg=True)
    ia(d,[(35,428),(590,428)]);d.text(40,435,330,32,'I2 Данные amoCRM',18,align='left')
    ia(d,[(480,260),(520,260),(520,327),(650,327),(650,350)])
    d.text(530,285,155,35,'Права доступа',17,bg=True)
    for x,y,label in [(480,225,'O1 Доступ и настройки'),(850,388,'O2 Сделки и начисления'),(1200,580,'O3')]:
        ia(d,[(x,y),(1285,y)]);d.text(x+10,y-33,1280-x,30,label,17,align='left')
    d.note('C1 — доступ и публикация; C2 — условия вознаграждения; M1 — пользователи и средства портала (см. A-0).')
    d.finish()

    d=Diagram('idef_a2','IDEF0. Сделки и вознаграждения A2')
    idef_frame(d,'A2','Предоставлять сделки и учитывать вознаграждения')
    blocks=[(220,185,'Получать и проверять\nданные amoCRM'),(590,350,'Отбирать сделки\nи формировать аналитику'),(940,510,'Рассчитывать и сохранять\nвознаграждения')]
    for i,(x,y,name) in enumerate(blocks,1):
        function(d,x,y,name,i);local_interfaces(d,x,y,'C1, C2')
    ia(d,[(35,220),(220,220)]);d.text(40,180,170,39,'I1 Запрос',18,align='left')
    ia(d,[(35,270),(220,270)]);d.text(40,274,170,60,'I2 Данные\namoCRM',18,align='left')
    ia(d,[(480,235),(535,235),(535,400),(590,400)])
    d.text(370,340,155,60,'Проверенные\nданные CRM',17,align='right')
    ia(d,[(850,425),(895,425),(895,560),(940,560)])
    d.text(755,473,135,40,'Оплаты',18,align='left',bg=True)
    ia(d,[(850,380),(1250,380),(1250,560),(1285,560)])
    d.text(860,345,355,32,'Сделки и аналитика',17,align='left')
    d.line([(1200,560),(1250,560)])
    d.text(1220,570,70,30,'O1',18)
    d.note('ICOM A2: C1 — права; C2 — общие правила и условия; I1/I2 — входы; M1 — средства; O1 — результат.')
    d.finish()


def actor(d,x,y,label):
    d.p.draw_circle((x,y+15),13,color=(.08,.08,.08),width=1.5)
    d.cell('',x-13,y+2,26,26,'ellipse;fillColor=#ffffff;strokeColor=#141414;')
    d.line([(x,y+28),(x,y+70)]);d.line([(x-26,y+45),(x+26,y+45)])
    d.line([(x-25,y+101),(x,y+70),(x+25,y+101)])
    d.text(x-90,y+105,180,60,label,18)


def make_usecases():
    d=Diagram('uc_partner','UML. Варианты использования партнёра')
    d.rect(230,75,1050,640);d.text(250,80,980,35,'Партнёрский портал PPA',23,True,align='left')
    actor(d,115,245,'Партнёр')
    cases=[(290,145,'Просмотреть сделки\nи вознаграждение'),(290,305,'Открыть карточку сделки'),(290,505,'Отправить обращение'),
           (835,145,'Читать материалы'),(835,305,'Проверить доступ к сделке'),(835,505,'Прикрепить сделку')]
    for x,y,label in cases: d.box(x,y,360,95,label,kind='ellipse',size=21)
    for y in (192,352,552): d.line([(145,290),(290,y)])
    d.line([(140,277),(200,125),(1015,125),(1015,145)])
    d.line([(650,352),(835,352)],True,dashed=True);d.text(665,310,160,33,'«include»',18)
    d.line([(835,552),(650,552)],True,dashed=True);d.text(665,510,160,33,'«extend»',18)
    d.line([(1015,505),(1015,400)],True,dashed=True);d.text(1030,435,170,32,'«include»',18)
    d.line([(745,552),(745,625)],dashed=True)
    d.line([(280,625),(1140,625),(1160,645),(1160,700),(280,700),(280,625)])
    d.line([(1140,625),(1140,645),(1160,645)])
    d.text(292,630,835,62,'Точка расширения обращения: контекст сделки.\nУсловие расширения: партнёр указал сделку.',19,align='left')
    d.note('Активная сессия — предусловие защищённых действий. Уведомления и выход из кабинета описаны в тексте.')
    d.finish()
    d=Diagram('uc_admin','UML. Администратор и публичный доступ')
    d.rect(245,75,800,640);d.text(265,80,760,35,'Партнёрский портал PPA',22,True,align='left')
    actor(d,110,230,'Администратор');actor(d,1160,165,'Посетитель');actor(d,1160,455,'amoCRM')
    for y,label in [(155,'Управлять партнёрами\nи настройками'),(330,'Публиковать материалы\nи отвечать на обращения'),(505,'Настраивать условия\nи учитывать выплаты')]:
        d.box(300,y,370,100,label,kind='ellipse',size=21);d.line([(140,275),(300,y+50)])
    d.box(730,165,270,100,'Открыть публичный\nматериал',kind='ellipse',size=20)
    d.box(730,490,270,100,'Получить сведения\nо сделках и оплатах',kind='ellipse',size=20)
    d.line([(1128,210),(1000,215)]);d.line([(1128,500),(1000,540)])
    d.note('amoCRM участвует в обмене данными; сделки изменяют сотрудники в CRM. Выплата в портале — учёт её факта.')
    d.finish()


def store(d,x,y,w,code,label):
    d.line([(x+w,y),(x,y),(x,y+85),(x+w,y+85)]);d.line([(x+45,y),(x+45,y+85)])
    d.text(x+1,y+2,42,80,code,18,True);d.text(x+50,y+2,w-55,80,label,18)


def make_dfd():
    d=Diagram('dfd_context','DFD. Контекстная диаграмма')
    d.box(40,310,245,130,'Пользователь',size=23)
    d.box(485,290,355,180,'0\nПартнёрский портал',kind='round',size=24)
    d.box(1040,310,245,130,'amoCRM',size=23)
    for a,b,y,label in [(285,485,335,'F1 Запросы и данные'),(485,285,420,'F2 Результаты'),(840,1040,335,'F3 Запрос API'),(1040,840,420,'F4 Данные CRM')]:
        d.line([(a,y),(b,y)],True);d.text(min(a,b)-5,y-80 if y==335 else y+10,abs(a-b)+10,70,label,19)
    d.text(65,525,1190,95,'Пользователь — партнёр, администратор или посетитель.\nF1: учётные данные, параметры просмотра, публикации, обращения и команды учёта.\nF2: сессия, доступные сведения и подтверждения; F4: сделки, статусы, оплаты или ошибка.',20,align='left')
    d.note('Нотация Гейна—Сарсона: внешняя сущность — прямоугольник; процесс — скруглённый блок; стрелка — данные.')
    d.finish()
    d=Diagram('dfd_logical','DFD. Логическая модель потоков данных',1320,1080)
    rows=[(140,'1.0\nУправлять доступом\nи настройками','D1','Доступ и настройки'),(460,'2.0\nВыдавать сделки\nи учитывать начисления','D2','Условия, начисления\nи история'),(780,'3.0\nВыдавать материалы\nи обрабатывать обращения','D3','Материалы\nи обращения')]
    for i,(y,label,code,storage) in enumerate(rows):
        d.box(30,y+10,245,110,'Пользователь\n(повтор)',size=21)
        d.box(480,y,355,140,label,kind='round',size=22);store(d,1045,y+30,250,code,storage)
        d.line([(275,y+40),(480,y+40)],True);d.text(285,y-20,185,55,f'F1{chr(97+i)} Запрос и данные',18)
        d.line([(480,y+105),(275,y+105)],True);d.text(285,y+110,185,55,f'F2{chr(97+i)} Результат',18)
        d.line([(835,y+50),(1045,y+50)],True);d.text(850,y-10,180,55,'Изменения',18)
        d.line([(1045,y+95),(835,y+95)],True);d.text(850,y+100,180,55,'Сохранённые данные',18)
    d.box(550,330,210,65,'amoCRM',size=23)
    d.line([(595,460),(595,395)],True);d.text(395,398,190,55,'F3 Запрос API',18)
    d.line([(715,395),(715,460)],True);d.text(730,398,235,55,'F4 Данные CRM',18)
    d.note('F1 = F1a + F1b + F1c; F2 = F2a + F2b + F2c. Повтор сущности означает того же пользователя.')
    d.finish()


def entity(d,schema,name,level):
    label,fields=CORE[name];e=schema[name];x,y,w=POSITIONS[name]
    h=150 if level=='concept' else 78+len(fields)*31
    d.rect(x,y,w,h)
    d.text(x+5,y+5,w-10,38,e['table'] if level=='physical' else name,22,True)
    d.text(x+5,y+41,w-10,30,label,19)
    if level!='concept':
        d.line([(x,y+75),(x+w,y+75)])
        for i,field_name in enumerate(fields):
            f=next(f for f in e['fields'] if f['name']==field_name)
            text=('PK ' if f['pk'] else '')+('FK ' if f['fk'] else '')+field_name
            if level=='physical': text+=': '+f['sql'].replace('character varying','varchar').replace('integer','int').replace('boolean','bool')
            if f['nullable']: text+=' ?'
            d.text(x+5,y+77+i*31,w-10,31,text,19,align='left')
            if i==0: d.line([(x,y+108),(x+w,y+108)])
    return x,y,w,h


def make_data(schema):
    for level,title in [('concept','Концептуальная модель'),('logical','Логическая модель'),('physical','Физическая модель PostgreSQL')]:
        d=Diagram('db_'+level,'IDEF1X. '+title,1040,1500)
        b={name:entity(d,schema,name,level) for name in CORE};ph=b['Partner'][3]
        relations=[('Partner','User',[(410,110+ph),(410,450),(250,450),(250,510)]),
          ('Partner','RewardTerms',[(635,110+ph),(635,470),(800,470),(800,510)]),
          ('Partner','PartnerQuestion',[(350,235),(15,235),(15,1130),(30,1130)]),
          ('Partner','RewardEntry',[(690,235),(1025,235),(1025,1130),(1010,1130)]),
          ('RewardTerms','RewardEntry',[(800,510+b['RewardTerms'][3]),(800,1040)])]
        for parent,child,pts in relations:
            rel=next(r for r in schema[child]['relations'] if r['parent']==parent)
            nullable=any(f['nullable'] for f in schema[child]['fields'] if f['name'] in rel['fk'])
            d.line(pts,dashed=True);d.dot(*pts[-1])
            if nullable: d.diamond(*pts[0])
        d.note('Ключевые поля пяти сущностей. Пунктир — неидентифицирующая связь; малая точка у потомка — 0..N; пустой ромб — необязательный родитель; ? — NULL.')
        d.finish()


def classbox(d,x,y,w,title,methods,interface=False):
    h=85+len(methods)*35;d.rect(x,y,w,h)
    d.text(x+5,y+5,w-10,70,('«interface»\n' if interface else '')+title,21,True)
    d.line([(x,y+80),(x+w,y+80)])
    for i,method in enumerate(methods): d.text(x+5,y+83+i*35,w-10,35,'+ '+method,18,align='left')
    return h


def make_classes():
    d=Diagram('class_services','UML. Основные сервисы портала',1320,1000)
    classbox(d,40,120,400,'PartnerLeadService',['ListAsync(...)','GetAsync(...)'])
    classbox(d,860,120,420,'WorkspaceService',['FinanceAsync(...)','QuestionAsync(...)','TransitionRewardAsync(...)'])
    hi=classbox(d,40,420,400,'IAmoCrmService',['GetPartnerLeadsAsync(...)','GetPartnerLeadByIdAsync(...)'],True)
    classbox(d,860,420,420,'PortalDbContext',['SaveChangesAsync(...)'])
    classbox(d,40,770,400,'RealAmoCrmService',['GetPartnerLeadsAsync(...)'])
    classbox(d,480,770,400,'MockAmoCrmService',['GetPartnerLeadsAsync(...)'])
    d.line([(440,165),(860,165)],True,dashed=True);d.text(465,120,365,35,'Обработка наблюдений',18)
    d.line([(240,275),(240,420)],True,dashed=True);d.line([(1070,310),(1070,420)],True,dashed=True)
    d.line([(860,250),(600,250),(600,465),(440,465)],True,dashed=True)
    d.line([(240,770),(240,420+hi)],True,dashed=True,head='triangle')
    d.line([(680,770),(680,680),(350,680),(350,420+hi)],True,dashed=True,head='triangle')
    d.note('Пунктир с открытым наконечником — зависимость; с пустым треугольником — реализация интерфейса. Параметры методов сокращены.')
    d.finish()


def sequence(key,title,participants,messages,frames=()):
    step=86;height=250+step*len(messages);d=Diagram(key,title,1040,height);xs=[100,380,660,940]
    for x,name in zip(xs,participants):
        d.box(x-94,85,188,80,name,size=20);d.line([(x,165),(x,height-75)],dashed=True)
    for i,(a,b,label,kind) in enumerate(messages):
        y=195+i*step
        if kind=='guard': d.text(145,y-7,730,38,label,20,align='left',bg=True)
        elif kind=='else':
            d.line([(25,y-10),(1015,y-10)],dashed=True);d.text(145,y-5,730,38,label,20,align='left',bg=True)
        elif a==b:
            d.line([(xs[a],y+34),(xs[a]+65,y+34),(xs[a]+65,y+64),(xs[a],y+64)],True,head='filled')
            d.text(xs[a]+72,y-4,min(440,1030-xs[a]-75),76,label,19,align='left',bg=True)
        else:
            d.line([(xs[a],y+64),(xs[b],y+64)],True,dashed=kind=='reply',head='open' if kind=='reply' else 'filled')
            d.text(min(xs[a],xs[b])+8,y-10,abs(xs[b]-xs[a])-16,68,label,20,bg=True)
    for start,end,op in frames:
        top,bottom=180+start*step,190+(end+1)*step
        d.line([(25,top),(1015,top),(1015,bottom),(25,bottom),(25,top)])
        d.line([(25,top+30),(110,top+30),(125,top+15),(125,top)])
        d.text(29,top+1,78,26,op,18,True,bg=True)
    d.note('Сплошная стрелка с заполненным наконечником — вызов с ожиданием; пунктирная — ответ. Время направлено вниз.')
    d.finish()


def make_sequences():
    sequence('seq_login','UML. Вход пользователя',['Браузер','Auth API','Authentication\nService','PostgreSQL'],[
      (0,1,'Логин, пароль\nи CSRF-токен','call'),(1,2,'Проверить учётные данные','call'),(2,3,'Найти учётную запись','call'),
      (3,2,'Пользователь и права','reply'),(2,2,'Проверить пароль\nи активность','call'),(2,1,'Результат проверки','reply'),
      (0,0,'[данные верны, доступ разрешён]','guard'),(1,0,'Сессия и кабинет','reply'),(0,0,'[иначе]','else'),(1,0,'Ошибка входа','reply')],[(6,9,'alt')])
    sequence('seq_lead','UML. Просмотр своей сделки',['Браузер','Leads API /\nсервис','amoCRM','PostgreSQL'],[
      (0,1,'Запрос карточки сделки','call'),(1,3,'Получить привязку партнёра\nи правила статусов','call'),
      (3,1,'Идентификатор CRM\nи правила','reply'),(1,2,'Получить сделку партнёра','call'),(2,1,'Сделка или отсутствие','reply'),
      (0,0,'[сделка принадлежит партнёру и видима]','guard'),(1,0,'Разрешённые поля сделки','reply'),
      (0,0,'[сделка чужая, скрыта или отсутствует]','else'),(1,0,'404: сделка недоступна','reply')],[(5,8,'alt')])
    sequence('seq_reward','UML. Учёт подтверждённой оплаты',['Инициатор','Workspace\nService','amoCRM','PostgreSQL'],[
      (0,1,'Обновить сведения\nо вознаграждении','call'),(1,2,'Получить оплаты партнёра','call'),(2,1,'Подтверждённые оплаты','reply'),
      (1,3,'Получить версии условий','call'),(3,1,'Версии условий','reply'),(0,0,'[для каждой подтверждённой оплаты]','guard'),
      (1,3,'Проверить ReceiptId','call'),(3,1,'Начисление отсутствует','reply'),(1,1,'Выбрать условия\nна дату оплаты;\nрассчитать сумму','call'),
      (1,3,'Сохранить новое начисление','call'),(1,0,'Начисления и итог','reply')],[(5,9,'loop')])


def main():
    schema,path,source=read_schema()
    make_idef();make_usecases();make_dfd();make_data(schema);make_classes();make_sequences()
    ET.indent(MX);ET.ElementTree(MX).write(ROOT/'models.drawio',encoding='utf-8',xml_declaration=True)
    manifest={'diagrams':MANIFEST,'entities':len(schema),'fields':sum(len(e['fields']) for e in schema.values()),
      'source':str(path.relative_to(PROJECT)).replace('\\','/'),'source_sha256':hashlib.sha256(source.encode()).hexdigest(),
      'shown_fields':{name:data[1] for name,data in CORE.items()},'issues':ISSUES}
    (ROOT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'diagrams':len(MANIFEST),'entities_in_source':len(schema),'issues':ISSUES},ensure_ascii=False))
    if ISSUES: raise SystemExit(1)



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


if __name__=='__main__': main()


