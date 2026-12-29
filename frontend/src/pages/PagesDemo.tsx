import { useState } from 'react';
import { ArrowDownLeft, ArrowUpRight, BookOpen, Check, ChevronRight, CircleHelp, Handshake, LayoutDashboard, Search, TrendingUp, Users, Wallet } from 'lucide-react';
import './pages-demo.css';

const deals = [
  { name: 'Студия «Горизонт»', service: 'Разработка сайта', status: 'В работе', amount: 180000, reward: 18000, date: '24 декабря' },
  { name: 'Мастерская «Форма»', service: 'Продвижение', status: 'Оплачено', amount: 95000, reward: 9500, date: '21 декабря' },
  { name: 'Магазин «Лист»', service: 'Аудит проекта', status: 'Новая', amount: 45000, reward: 4500, date: '18 декабря' },
  { name: 'Бюро «Контур»', service: 'Разработка сайта', status: 'Оплачено', amount: 240000, reward: 24000, date: '12 декабря' },
  { name: 'Студия «Север»', service: 'Продвижение', status: 'В работе', amount: 120000, reward: 12000, date: '8 декабря' },
];
const money = (value: number) => new Intl.NumberFormat('ru-RU', { style: 'currency', currency: 'RUB', maximumFractionDigits: 0 }).format(value);
const tabs = [ { label: 'Обзор', icon: LayoutDashboard }, { label: 'Сделки', icon: Users }, { label: 'Вознаграждения', icon: Wallet }, { label: 'База знаний', icon: BookOpen } ];

export function PagesDemo() {
  const [tab, setTab] = useState('Обзор');
  const [query, setQuery] = useState('');
  const [filter, setFilter] = useState('Все статусы');
  const [article, setArticle] = useState<number | null>(null);
  const filtered = deals.filter(d => `${d.name} ${d.service}`.toLowerCase().includes(query.toLowerCase()) && (filter === 'Все статусы' || filter === d.status));
  const articles = [
    { title: 'Как работает партнёрская программа', text: 'Познакомьтесь с предложениями компании, согласуйте передачу клиента с менеджером и отслеживайте результат в кабинете. В рабочей версии сделки поступают из amoCRM.', category: 'Начало работы' },
    { title: 'Из чего складывается вознаграждение', text: 'В рабочей версии администратор задаёт процент или фиксированную сумму для предложения. Начисление связано с подтверждённой оплатой. В этом демо используется условная ставка 10%.', category: 'Финансы' },
    { title: 'Как безопасно передать информацию', text: 'Передавайте только необходимые сведения и убедитесь в наличии основания для обработки данных. Не размещайте персональные данные в публичных материалах. Для вопросов используйте контакты администратора своей организации.', category: 'Безопасность' },
  ];
  return <div className="pd-app">
    <aside className="pd-sidebar"><a className="pd-brand" href="#"><span><Handshake size={23} /></span>Partner Portal</a><p className="pd-section-label">ПАРТНЁРСКИЙ КАБИНЕТ</p><nav aria-label="Разделы кабинета">{tabs.map(({label, icon: Icon}) => <button key={label} aria-current={tab === label ? 'page' : undefined} onClick={() => {setTab(label);setArticle(null);}} className={tab === label ? 'pd-active' : ''}><Icon size={19} />{label}{label === 'Сделки' && <small>5</small>}</button>)}</nav><div className="pd-support"><CircleHelp size={23} /><strong>Всё начинается с партнёрства</strong><p>Знакомьтесь с программой и находите новые возможности.</p><button onClick={() => setTab('База знаний')}>Открыть материалы <ChevronRight size={15} /></button></div><div className="pd-profile"><span>ДП</span><div><strong>Демо-партнёр</strong><small>Демонстрационный кабинет</small></div></div></aside>
    <div className="pd-workspace"><header className="pd-topbar"><span>Кабинет партнёра <ChevronRight size={14} /> <strong>{tab}</strong></span><a href="https://github.com/egor-mikhalitsyn/PPA" target="_blank" rel="noreferrer">Исходный код <ArrowUpRight size={15} /></a></header>
    <main className="pd-main"><div className="pd-demo-label"><span />ДЕМО ВЕРСИЯ · ВЫМЫШЛЕННЫЕ ДАННЫЕ</div><div className="pd-heading"><div><h1>{tab === 'Обзор' ? 'Партнёрство в цифрах' : tab}</h1><p>{tab === 'Обзор' ? 'Все результаты сотрудничества — в одном месте.' : tab === 'Сделки' ? 'Следите за движением ваших рекомендаций.' : tab === 'Вознаграждения' ? 'Прозрачные начисления по каждой оплаченной сделке.' : 'Материалы для уверенного старта и роста.'}</p></div><span className="pd-period">Декабрь 2026</span></div>
    {(tab === 'Обзор' || tab === 'Вознаграждения') && <div className="pd-stats">{[
      {label:'Передано сделок', value:'5', detail:'За демонстрационный период', icon:Users},
      {label:'Сумма сделок', value:money(680000), detail:'Все переданные рекомендации', icon:TrendingUp},
      {label:'Начислено', value:money(33500), detail:'По двум оплаченным сделкам', icon:Wallet},
      {label:'В работе', value:money(300000), detail:'Потенциал активных сделок', icon:ArrowUpRight},
    ].map(({label,value,detail,icon:Icon}) => <section key={label} className="pd-stat"><div>{label}<Icon size={19} /></div><strong>{value}</strong><small>{detail}</small></section>)}</div>}
    {tab === 'Обзор' && <section className="pd-welcome"><div><span>РАСТЁМ ВМЕСТЕ</span><h2>Ваши рекомендации.<br />Общие возможности.</h2><p>Изучайте предложения, помогайте клиентам находить решения<br />и отслеживайте свой вклад в развитие бизнеса.</p><button onClick={() => setTab('База знаний')}>Изучить программу <ArrowUpRight size={17}/></button></div><div className="pd-orbit" aria-hidden="true"><div><Handshake size={65} strokeWidth={1.2}/></div><span className="pd-orbit-check"><Check size={23}/></span></div></section>}
    {(tab === 'Обзор' || tab === 'Сделки') && <section className="pd-panel"><div className="pd-panel-title"><div><h2>{tab === 'Обзор' ? 'Последние сделки' : 'Все сделки'}</h2><p>Статусы и результаты ваших рекомендаций</p></div>{tab === 'Обзор' && <button onClick={() => setTab('Сделки')}>Все сделки <ChevronRight size={16}/></button>}</div>{tab === 'Сделки' && <div className="pd-filters"><label><Search size={17}/><input aria-label="Поиск сделки" placeholder="Поиск по названию или услуге" value={query} onChange={e => setQuery(e.target.value)}/></label><select aria-label="Статус сделки" value={filter} onChange={e => setFilter(e.target.value)}>{['Все статусы','Новая','В работе','Оплачено'].map(s => <option key={s}>{s}</option>)}</select></div>}<div className="pd-table-scroll"><table><thead><tr><th>Клиент / услуга</th><th>Статус</th><th>Сумма сделки</th><th>Дата</th></tr></thead><tbody>{filtered.map(d => <tr key={d.name}><td><strong>{d.name}</strong><small>{d.service}</small></td><td><span className={`pd-status ${d.status === 'Оплачено' ? 'pd-paid' : d.status === 'Новая' ? 'pd-new' : ''}`}>{d.status}</span></td><td>{money(d.amount)}</td><td>{d.date}</td></tr>)}</tbody></table>{filtered.length === 0 && <p className="pd-empty">Сделки по вашему запросу не найдены.</p>}</div></section>}
    {tab === 'Вознаграждения' && <section className="pd-panel"><div className="pd-panel-title"><div><h2>История начислений</h2><p>Демонстрационный расчёт: 10% от оплаченной сделки</p></div></div>{deals.filter(d => d.status === 'Оплачено').map(d => <div className="pd-reward" key={d.name}><span><ArrowDownLeft size={22}/></span><div><strong>{d.name}</strong><small>{d.service} · {d.date}</small></div><strong>+{money(d.reward)}</strong></div>)}<p className="pd-footnote">Это пример отображения начислений. Выплаты и реальные финансовые операции в демоверсии недоступны.</p></section>}
    {tab === 'База знаний' && <div className="pd-articles">{articles.map((a,i) => <section className="pd-panel pd-article" key={a.title}><BookOpen size={25}/><small>{a.category}</small><h2>{a.title}</h2><button aria-expanded={article === i} onClick={() => setArticle(article === i ? null : i)}>{article === i ? 'Свернуть' : 'Читать материал'}<ChevronRight size={16}/></button>{article === i && <p>{a.text}</p>}</section>)}</div>}
    <footer className="pd-footer">Partner Portal · Демонстрация интерфейса. Сервер, авторизация и подключение к amoCRM доступны при отдельном развёртывании приложения.</footer></main></div>
  </div>;
}
