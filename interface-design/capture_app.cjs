/* Render the real React application. All API calls are intercepted locally.
 * Blank only data, never rebuild controls or change application CSS/layout.
 */
const { chromium } = require('../frontend/node_modules/playwright');
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const root = __dirname;
const out = path.join(root, 'app-forms');
fs.mkdirSync(out, { recursive: true });
const E = '__EMPTY__', D = '2040-04-04T12:34:56Z', N = 73147;
const lead = { id: N, customerName: E, service: E, status: E, price: N, createdAt: D, updatedAt: D };
const partner = { id: N, name: E, login: E, amoPartnerIdentifier: E, amoTag: E, isActive: true, userIsActive: true };
const category = { id: N, name: E, description: E, sortOrder: N, isPublished: true };
const material = { id: N, categoryId: N, categoryName: E, title: E, summary: E, body: `${E}\n\n${E}`, kind: 'Article', service: E, scenario: E, tags: [E], shortScript: null, longScript: null, sourceUrl: null, sortOrder: N, isPublished: true, isStartHere: true, isFavorite: false, updatedAt: D, updatedBy: E };
const resource = { id: N, shareKey: 'a'.repeat(32), title: E, summary: E, body: `${E}\n\n${E}`, service: E, sourceUrl: null, isPublished: true, updatedAt: D };
const offering = { id: N, code: E, name: E, description: E, audience: E, questions: [E,E], sortOrder: N, isActive: true };
const terms = { id: N, effectiveFrom: '2040-04-04', model: 'Recurring', percent: 73.1, description: E, service: E, calculation: 'Percent', fixedAmount: N, isDefault: true };
const reward = { id: N, leadId: N, receiptId: E, customerPayment: N, customerPaidAt: D, percent: 73.1, amount: N, status: 'Accrued', approvedAt: null, paidAt: null, payoutReference: null, calculation: 'Percent' };
const dashboard = { partnerName: E, totalLeads: N, activeLeads: N, wonDeals: N, lostDeals: N, conversionRate: 73.1, recentLeads: [lead, {...lead,id:N+1}], leadDynamics: [{month:'2040-04-01',leads:N},{month:'2040-05-01',leads:N}], statusCounts: [{status:E,count:N,category:'Active'}], fetchedAt:D, lastLeadUpdatedAt:D, periodFrom:null, periodTo:null };
const program = { name:'Партнёрский портал', companyName:E, description:'Приводите клиентов и отслеживайте результаты сотрудничества.', websiteUrl:null, supportUrl:'https://example.invalid' ,primaryColor:'#1261ff' };
const finance = { terms:[terms], entries:[reward], accrued:N, approved:N, paid:N, paymentsConfigured:true, syncMessage:null, syncedAt:D };
const pages = items => ({items,totalCount:items.length,page:1,pageSize:20});
const questions = [{id:N,partnerId:N,leadId:N,subject:E,body:E,answer:null,status:'Open',createdAt:D,answeredAt:null}];
let current;
const requests = [], unknown = [], errors = [];

function response(url) {
  const u = new URL(url), p = u.pathname;
  if(p==='/api/auth/me') return current.role==='Guest' ? {status:401,body:{}} : {id:N,login:E,role:current.role,partnerId:current.role==='Partner'?N:null};
  if(p==='/api/auth/csrf') return {token:'wireframe',headerName:'X-CSRF-TOKEN'};
  if(p==='/api/public/program'||p==='/api/admin/program') return program;
  if(p==='/api/organizations/current') return {id:N,slug:E,name:E,isOwner:true};
  if(p==='/api/organizations/members') return [{id:N,login:E,isActive:true,isOwner:false}];
  if(p==='/api/organizations/invitations') return {token:E,expiresAt:D};
  if(p==='/api/admin/dashboard') return {...dashboard,totalPartners:1,activePartners:1,loadedPartners:1,partnersWithLeads:1,isMock:false,partners:[{...partner,available:true,totalLeads:N,activeLeads:N,wonDeals:N,lostDeals:N,conversionRate:73.1,lastLeadUpdatedAt:D}]};
  if(p==='/api/dashboard'||p.endsWith('/dashboard')) return dashboard;
  if(p==='/api/admin/partners') return pages([partner,{...partner,id:N+1}]);
  if(new RegExp('^/api/admin/partners/\\d+$').test(p)) return partner;
  if(p.endsWith('/leads/filters')) return {statuses:[E],services:[E],stages:[E]};
  if(p.endsWith('/leads')) return pages([lead,{...lead,id:N+1}]);
  if(/\/leads\/\d+$/.test(p)) return lead;
  if(p.endsWith('/manager')) return {name:E,telegramUrl:'https://example.invalid',maxUrl:'https://example.invalid'};
  if(p.endsWith('/questions')) return questions;
  if(p.endsWith('/rewards')) return current.key==='payout' ? {...finance,entries:[{...reward,status:'Approved',approvedAt:D}]} : finance;
  if(p.endsWith('/notifications')) return {items:[{id:N,title:E,href:'/leads/'+N,createdAt:D,readAt:null},{id:N+1,title:E,href:'/rewards',createdAt:D,readAt:D}],unreadCount:1};
  if(p.endsWith('/progress')) return [];
  if(/\/history\/\d+$/.test(p)) return [{id:N,kind:'Observed',status:E,observedAt:D,sourceUpdatedAt:D}];
  if(p.endsWith('/reward-rules')) return [terms];
  if(p.endsWith('/offerings')) return [offering];
  if(p.endsWith('/resources')) return [resource];
  if(p.startsWith('/api/public/materials/')) return resource;
  if(p.endsWith('/knowledge/categories')) return [category];
  if(p.endsWith('/knowledge/filters')) return {services:[E],scenarios:[E]};
  if(p.endsWith('/knowledge')) return pages([material]);
  if(/\/knowledge\/\d+$/.test(p)) return current.key==='script' ? {...material,kind:'Script',shortScript:'[Имя] [Сайт] [Задача]',longScript:'[Имя] [Сайт] [Задача]'} : material;
  if(p==='/api/admin/statuses') return [{id:N,amoPipelineId:N,amoStatusId:N,publicName:E,isVisible:true,sortOrder:N,category:'Active'}];
  if(p==='/api/admin/audit') return pages([{id:N,actor:E,action:E,targetType:'Partner',targetId:N,occurredAt:D}]);
  if(p==='/api/admin/integration') return {useMock:false,configured:true,connected:true,accountUrl:E,tokenExpiresAt:D,lastSuccessAt:D,lastError:null,paymentsConfigured:true,partnerFieldId:N,serviceFieldId:N};
  if(p==='/api/admin/integration/configuration') return {useMock:false,identificationMode:'CustomField',baseUrl:'',clientId:'',hasClientSecret:false,redirectUri:'',partnerFieldId:0,serviceFieldId:0,customerNameFieldId:0,paymentRecordsFieldId:0,paymentAmountFieldId:0,paymentDateFieldId:0,paymentReferenceFieldId:0,pollIntervalSeconds:60};
  if(p==='/api/admin/integration/fields') return [{id:N,name:E,type:E}];
  unknown.push({key:current.key,path:p});
  return {status:500,body:{title:'Unmapped wireframe endpoint'}};
}

const screens = [];
function add(key,title,role,route,group,description,prepare) { screens.push({key,title,role,route,group,description,prepare}); }
add('login','Вход в кабинет','Guest','/login','access','Форма входа, выбор компании и ссылка регистрации расположены последовательно в одном столбце.');
add('registration','Регистрация компании','Guest','/register','access','Настоящая форма регистрации: название, код компании, логин и пароль владельца, кнопка «Создать компанию».');
add('invitation','Принятие приглашения','Guest','/join#invite=wireframe','access','Форма принятия приглашения с полями «Ваш логин» и «Ваш пароль».');
add('dashboard','Обзор партнёра','Partner','/dashboard','partner','Сохранены четыре показателя, диаграммы, последние сделки и блок помощи в рекомендациях.');
add('leads','Список сделок','Partner','/leads?filters=open','partner','Показаны раскрытые фильтры дат, настоящие столбцы таблицы, сортировка и выбор количества строк.');
add('lead','Карточка сделки','Partner','/leads/'+N,'partner','Сохранены пять карточек реквизитов, этап сделки и история; вопрос задаётся из блока истории.');
add('rewards','Вознаграждение','Partner','/rewards','partner','Сводные показатели и условия дополнены карточкой начисления, как в приложении.');
add('knowledge','База знаний партнёра','Partner','/knowledge','partner','Сохранены «Начать здесь», боковая панель тем, избранное и фильтры услуги, формата и ситуации.');
add('material','Просмотр материала','Partner','/knowledge/'+N,'partner','Кнопка избранного находится в заголовке, отметка прочтения — после содержимого.');
add('script','Материал в формате скрипта','Partner','/knowledge/'+N,'partner','Отдельное реальное состояние материала: короткий и развёрнутый скрипт, подстановки и копирование сообщения.');
add('catalog','Каталог предложений','Partner','/advisor','partner','Карточка предложения и раскрытые подробности с обучающими материалами и переходами.', async p=>p.getByRole('button',{name:'Подробнее о предложении',exact:true}).click());
add('resources','Материалы для заказчика','Partner','/resources','partner','В карточке сохранены действия «Открыть», «Ссылка» и «Скачать текст»; фильтра предложения на этом экране нет.');
add('public','Публичный материал','Guest','/materials/'+'a'.repeat(32),'partner','Публичная форма без меню кабинета: печать, содержимое, дата обновления и ссылка связи с компанией.');
add('manager','Мой менеджер','Partner','/manager','partner','Контакты, форма вопроса и история обращений расположены друг под другом, как в приложении.');
add('notifications','Уведомления','Partner','/notifications','partner','Сохранены обновление списка и отдельная отметка прочтения у уведомления; массового действия нет.');
add('admin-dashboard','Обзор канала','Admin','/admin/dashboard','admin','Сохранены реальные показатели, аналитика и таблица результатов партнёров с фильтрами и экспортом CSV.');
add('partners','Партнёры','Admin','/admin/partners','admin','Таблица содержит Partner ID, логин, количество сделок, успешные сделки, статус и активность сделок.');
add('partner-new','Создание партнёра','Admin','/admin/partners/new','admin','Форма создания с паролем и кнопкой «Создать партнёра». Действия управления существующим аккаунтом отсутствуют.');
add('partner-edit','Управление партнёром','Admin','/admin/partners/'+N,'admin','Отдельное состояние существующего партнёра: сделки, условия, изменение данных, сброс пароля и управление доступом.');
add('terms','Условия и менеджеры','Admin','/admin/workspace?partnerId='+N,'admin','Поиск и выбор партнёра, контакты менеджера, карточки начислений и форма индивидуальных условий находятся на одной странице.');
add('payout','Подтверждение выплаты','Admin','/admin/workspace?partnerId='+N,'admin','Состояние подтверждённого начисления с полем основания выплаты и кнопкой «Отметить выплату».');
add('questions','Обращения партнёров','Admin','/admin/questions','admin','Ответ и выбор «Ответить» либо «Ответить и закрыть» встроены в карточку обращения.');
add('program','Конструктор: компания','Admin','/admin/program?tab=company','admin','Реальная вкладка компании: названия, ссылки, основной цвет и описание программы.');
add('offering-editor','Конструктор: предложения','Admin','/admin/program?tab=offerings','admin','Список предложений и форма нового предложения: код CRM, описание, аудитория, вопросы, порядок и видимость.');
add('reward-rule','Конструктор: вознаграждения','Admin','/admin/program?tab=rewards','admin','Реальная форма процентного правила с датой действия, предложением, периодичностью и описанием.');
add('reward-fixed','Правило с фиксированной суммой','Admin','/admin/program?tab=rewards','admin','Альтернативное состояние той же формы: поле суммы вознаграждения вместо процента.', async p=>p.getByLabel('Способ расчёта',{exact:true}).selectOption('Fixed'));
add('admin-knowledge','База знаний администратора','Admin','/admin/knowledge','admin','Сохранены создание материала, категории и импорт примера; партнёрские действия показаны отдельно.');
add('knowledge-editor','Редактор материала','Admin','/admin/knowledge/new','admin','Сохранены все реальные поля, включая ситуацию клиента, порядок отображения и оба признака публикации.');
add('knowledge-script-editor','Редактор скрипта','Admin','/admin/knowledge/new','admin','Реальный редактор в состоянии «Скрипт»: дополнительно показаны короткая и развёрнутая версии.',async p=>p.getByLabel('Формат',{exact:true}).selectOption('Script'));
add('categories','Категории базы знаний','Admin','/admin/knowledge/categories','admin','Список категорий и редактор расположены в настоящей двухколоночной структуре.');
add('resource-editor','Редактор материала для заказчика','Admin','/admin/resources','admin','Показана открытая форма нового материала с полем источника и кнопкой отмены.',async p=>p.getByRole('button',{name:'Создать материал для клиента',exact:true}).click());
add('organization','Компания и сотрудники','Admin','/admin/organization','admin','Сотрудники представлены карточками, приглашение создаётся владельцем компании.');
add('integration','Интеграция amoCRM','Admin','/admin/integration','admin','Раскрыты настоящие настройки подключения и сопоставления полей; ниже находятся состояние аккаунта и код авторизации.',async p=>p.getByText('Настройки подключения этой компании',{exact:true}).click());
add('statuses','Публичные статусы','Admin','/admin/statuses','admin','Таблица сопоставлений и редактор статуса с категорией, порядком и видимостью.');
add('audit','Журнал действий','Admin','/admin/audit','admin','Сохранены столбцы журнала и штатные элементы постраничного просмотра.');
add('mobile','Мобильный список сделок','Partner','/leads?filters=open','states','Реальное представление при ширине 390 пикселей: кнопка меню, фильтры и горизонтальная прокрутка таблицы.');

async function blankData(page) {
  return page.evaluate(({E,N})=>{
    // Hide data graphics, retain native axes, panels, labels and controls.
    const style=document.createElement('style');
    style.textContent=`.chart-area svg path:not(.chart-grid), .chart-area svg polyline, .chart-area svg circle, .gauge svg path, .gauge svg circle, .distribution-bar i {visibility:hidden!important} .chart-area svg text,.gauge svg text {visibility:hidden!important}`;
    document.head.append(style);
    document.querySelectorAll('input,textarea').forEach(el=>{if(!['checkbox','radio','color'].includes(el.type)) {el.value='';el.setAttribute('value','');if(el.tagName==='TEXTAREA')el.textContent='';}});
    document.querySelectorAll('.avatar,.company-mark,.notification-count').forEach(el=>el.style.visibility='hidden');
    const walker=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT);
    const nodes=[]; while(walker.nextNode())nodes.push(walker.currentNode);
    for(const node of nodes){
      if(node.parentElement.closest('script,style'))continue;
      let t=node.textContent;
      t=t.replaceAll(E,'\u00a0\u00a0\u00a0\u00a0\u00a0\u00a0');
      t=t.replace(/73[\s\u00a0\u202f]?147(?:[.,]0+)?(?:\s*₽)?|73148|73[.,]1\s*%?/g,'\u00a0\u00a0\u00a0');
      t=t.replace(/04\.04\.2040(?:[,\s]+12:34(?::56)?)?|2040-04-04|04\/04\/2040/g,'\u00a0\u00a0\u00a0');
      t=t.replace(/https?:\/\/127\.0\.0\.1:[0-9]+\S*/g,'\u00a0\u00a0\u00a0');
      // Row counts and pagination are data, their labels and controls are retained.
      if(node.parentElement.closest('.pager,.table-footer,.channel-summary,.channel-network,.table-heading > .muted,.stat-bottom,.stat-label,.distribution-row,.pipeline,.learning-actions,.start-here,.channel-caption') || /^\d+ аккаунтов$/.test(t))
        t=t.replace(/\d+(?:[.,]\d+)?%?/g,'\u00a0');
      if(node.parentElement.closest('tbody .badge,.question-answer strong,.panel-heading .badge,.organization-member p,.terms-version strong'))t=t.replace(/Активен|Отключён|В работе|Начислено|Подтверждено|Выплачено|Ожидает ответа|Есть ответ|Закрыто|Прочитано|Администратор|Владелец/g,'\u00a0\u00a0');
      if(node.parentElement.closest('.article-meta,.chart-panel .panel-heading small'))t=t.replace(/\d+/g,'\u00a0');
      node.textContent=t;
    }
    // Data in table cells must remain blank, while actual row action buttons stay.
    document.querySelectorAll('tbody td').forEach(td=>{
      if(td.querySelector('button')||td.classList.contains('row-menu-cell'))return;
      td.querySelectorAll('*').forEach(el=>{if(!el.querySelector('*'))el.textContent='\u00a0';});
      [...td.childNodes].filter(n=>n.nodeType===Node.TEXT_NODE).forEach(n=>n.textContent='\u00a0');
    });
    document.activeElement?.blur();
    const check=[...document.querySelectorAll('input,textarea')].filter(el=>!['checkbox','radio','color'].includes(el.type)&&el.value);
    const remaining=document.body.innerText.includes(E)||/73147|73\s147|04\.04\.2040/.test(document.body.innerText);
    const counters=[...document.querySelectorAll('.channel-network strong,.table-heading > .muted,.notification-count')].filter(el=>getComputedStyle(el).visibility!=='hidden'&&/\d/.test(el.textContent));
    return {unblankedInputs:check.length,remainingFixtureText:remaining,visibleDataCounters:counters.length};
  },{E,N});
}

(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 const results=[];
 const wanted=new Set((process.argv[2]||'').split(',').filter(Boolean));
 const previous=wanted.size?JSON.parse(fs.readFileSync(path.join(root,'capture-manifest.json'),'utf8')):null;
 try{
  for(const screen of screens){
   if(wanted.size&&!wanted.has(screen.key))continue;
   current=screen;
   const mobile=screen.key==='mobile';
   const context=await browser.newContext({viewport:{width:mobile?390:1100,height:800},deviceScaleFactor:1});
   const page=await context.newPage();
   const before=unknown.length;
   page.on('pageerror',e=>errors.push({key:screen.key,message:e.message}));
   await page.route('**/api/**',async route=>{
    requests.push({key:screen.key,path:new URL(route.request().url()).pathname});
    const result=response(route.request().url());
    const wrapped=typeof result?.status==='number';
    await route.fulfill({status:wrapped?result.status:200,contentType:'application/json',body:JSON.stringify(wrapped?result.body:result)});
   });
   await page.goto('http://127.0.0.1:5187'+screen.route,{waitUntil:'networkidle'});
   await page.locator('h1').first().waitFor();
   if(screen.prepare){await screen.prepare(page);await page.waitForLoadState('networkidle');}
   await page.evaluate(()=>document.fonts.ready);
   const controls=await page.evaluate(()=>({
    headings:[...document.querySelectorAll('h1,h2')].map(e=>e.textContent),
    buttons:[...document.querySelectorAll('button,a.button')].map(e=>e.textContent.trim()).filter(Boolean),
    fields:[...document.querySelectorAll('input,select,textarea')].map(e=>({tag:e.tagName,type:e.type,name:e.name,label:e.getAttribute('aria-label')||e.closest('label')?.textContent.trim(),required:e.required})),
    columns:[...document.querySelectorAll('thead th')].map(e=>e.textContent),
   }));
   const blank=await blankData(page);
   const height=await page.evaluate(()=>Math.max(document.documentElement.scrollHeight,document.body.scrollHeight));
   await page.screenshot({path:path.join(out,screen.key+'.png'),fullPage:true,animations:'disabled'});
   const textRects=await page.evaluate(()=>{
    const result=[],walk=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT);
    while(walk.nextNode()){const n=walk.currentNode;if(!n.textContent.trim()||n.parentElement.closest('script,style,svg'))continue;
      const range=document.createRange();range.selectNodeContents(n);
      for(const r of range.getClientRects())if(r.height>0)result.push([r.top+scrollY,r.bottom+scrollY]);
    }return result;
   });
   await page.emulateMedia({media:'screen'});
   await page.pdf({path:path.join(out,screen.key+'.pdf'),width:(mobile?390:1100)+'px',height:height+'px',printBackground:true,margin:{top:0,bottom:0,left:0,right:0},preferCSSPageSize:false});
   results.push({...screen,prepare:undefined,width:mobile?390:1100,height,textRects,controls,blank,unmappedRequests:unknown.length-before});
   console.log(`Captured ${screen.key}: ${height}px`);
   await context.close();
  }
 }finally{await browser.close();}
 const sourceDir=path.join(root,'..','frontend','src');
 const sources={};
 function record(dir){for(const e of fs.readdirSync(dir,{withFileTypes:true})){const p=path.join(dir,e.name);if(e.isDirectory())record(p);else if(/\.(tsx?|css)$/.test(e.name))sources[path.relative(path.join(root,'..'),p).replaceAll('\\','/')]=crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');}}
 record(sourceDir);
 const combined=previous?previous.screens.map(s=>results.find(r=>r.key===s.key)||s):results;
 fs.writeFileSync(path.join(root,'capture-manifest.json'),JSON.stringify({screens:combined,sources,unknown,errors},null,2));
 if(unknown.length||errors.length||results.some(r=>r.blank.unblankedInputs||r.blank.remainingFixtureText||r.blank.visibleDataCounters))process.exitCode=1;
})();
