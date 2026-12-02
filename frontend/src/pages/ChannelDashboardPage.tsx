import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router';
import { Download, RefreshCw, Search, Users } from 'lucide-react';
import type { LeadMonth } from '../api';
import { date, percent, useLoad } from '../shared';
import { DashboardChart } from '../components/DashboardAnalytics';
import { Loading, Notice, PageHeader, Pager, StatCard } from '../components/ui';
import './channel-dashboard.css';

type ChannelPartner = {
  id: number; name: string; isActive: boolean; available: boolean;
  totalLeads: number | null; activeLeads: number | null; wonDeals: number | null;
  lostDeals: number | null; conversionRate: number | null; lastLeadUpdatedAt: string | null;
};
type ChannelDashboard = {
  totalPartners: number; activePartners: number; loadedPartners: number; partnersWithLeads: number;
  totalLeads: number; activeLeads: number; wonDeals: number; lostDeals: number; conversionRate: number;
  partners: ChannelPartner[]; leadDynamics: LeadMonth[];
  statusCounts: { status: string; count: number; category: string }[];
  fetchedAt: string; periodFrom: string | null; periodTo: string | null; isMock: boolean;
};

export function ChannelDashboardPage() {
  const [params, setParams] = useSearchParams();
  const { data, error, reload } = useLoad<ChannelDashboard>('/api/admin/dashboard' + (params.size ? '?' + params : ''));
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('all');
  const [sort, setSort] = useState('won');
  const [page, setPage] = useState(1);
  const period = params.get('period') ?? 'all';
  const partial = data !== undefined && data.loadedPartners < data.totalPartners;

  function changePeriod(value: string) {
    if (value === 'custom') {
      const today = new Date().toISOString().slice(0, 10);
      setParams({ period: value, dateFrom: today.slice(0, 8) + '01', dateTo: today });
    } else setParams(value === 'all' ? {} : { period: value });
    setPage(1);
  }
  function customPeriod(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    setParams({ period: 'custom', dateFrom: String(form.get('dateFrom')), dateTo: String(form.get('dateTo')) });
    setPage(1);
  }
  function deals(partner: ChannelPartner, category?: string) {
    const query = new URLSearchParams();
    if (data?.periodFrom) query.set('dateFrom', data.periodFrom);
    if (data?.periodTo) query.set('dateTo', data.periodTo);
    if (category) query.set('category', category);
    return `/admin/partners/${partner.id}/leads` + (query.size ? '?' + query : '');
  }
  const term = search.trim().toLocaleLowerCase('ru-RU');
  const rows = (data?.partners ?? []).filter(p => p.name.toLocaleLowerCase('ru-RU').includes(term))
    .filter(p => status === 'all' || (status === 'active' ? p.isActive : status === 'inactive' ? !p.isActive
      : status === 'empty' ? p.available && p.isActive && p.totalLeads === 0 : !p.available))
    .sort((a, b) => {
      if (sort === 'name') return a.name.localeCompare(b.name, 'ru');
      if (a.available !== b.available) return a.available ? -1 : 1;
      const key = sort === 'total' ? 'totalLeads' : sort === 'conversion' ? 'conversionRate' : 'wonDeals';
      return (b[key] ?? -1) - (a[key] ?? -1) || (b.totalLeads ?? -1) - (a.totalLeads ?? -1) || a.name.localeCompare(b.name, 'ru');
    });
  const currentPage = Math.min(page, Math.max(1, Math.ceil(rows.length / 10)));

  function download() {
    if (!data) return;
    // Quoting alone does not stop spreadsheet formulas in user-provided names.
    const cell = (value: string | number) => '"' + String(value).replace(/^[=+@\-\t\r\n]/, "'$&").replaceAll('"', '""') + '"';
    const lines: (string | number)[][] = [
      ['Период с (UTC)', data.periodFrom ?? 'За всё время', 'Период по (UTC)', data.periodTo ?? '', 'Данные получены (UTC)', data.fetchedAt],
      ['Партнёр', 'Доступ', 'Данные CRM', 'Всего сделок', 'В работе', 'Успешные', 'Закрытые без продажи', 'Конверсия, %'],
      ...rows.map(p => [p.name, p.isActive ? 'Активен' : 'Отключён', p.available ? 'Получены' : 'Недоступны',
        p.totalLeads ?? '', p.activeLeads ?? '', p.wonDeals ?? '', p.lostDeals ?? '', p.conversionRate ?? '']),
    ];
    const url = URL.createObjectURL(new Blob(['\uFEFF' + lines.map(line => line.map(cell).join(';')).join('\r\n')], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a'); link.href = url; link.download = 'partner-channel.csv'; link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  return <div className="channel-dashboard">
    <PageHeader eyebrow="Партнёрские продажи" title="Обзор канала">
      <Link className="button secondary" to="/admin/partners"><Users size={16} />Управление партнёрами</Link>
    </PageHeader>
    <p className="intro">Результаты всей сети и вклад каждого партнёра в продажи.</p>
    <div className="channel-beta"><span className="badge blue">Бета</span><span>Менеджер заносит заявки и ведёт сделки в amoCRM. Партнёр отслеживает свои результаты в кабинете.</span></div>
    <form className="period-controls" onSubmit={customPeriod}>
      <select aria-label="Период обзора канала" value={period} onChange={e => changePeriod(e.target.value)}>
        <option value="all">За всё время</option><option value="month">Текущий месяц</option>
        <option value="3">Последние 3 месяца</option><option value="6">Последние 6 месяцев</option><option value="custom">Произвольный период</option>
      </select>
      {period === 'custom' && <>
        <label>С<input name="dateFrom" aria-label="Начало периода" type="date" required defaultValue={params.get('dateFrom') ?? ''} key={'from' + params.get('dateFrom')} /></label>
        <label>По<input name="dateTo" aria-label="Конец периода" type="date" required defaultValue={params.get('dateTo') ?? ''} key={'to' + params.get('dateTo')} /></label>
        <button>Применить</button>
      </>}
      <button type="button" className="secondary" onClick={reload}><RefreshCw size={15} />Обновить данные</button>
    </form>
    {error && <Notice>{error}<button onClick={reload}>Повторить</button><button className="secondary" onClick={() => setParams({})}>Сбросить период</button></Notice>}
    {!data && !error && <Loading />}
    {data && <>
      {data.isMock && <p className="channel-demo" role="status">Демонстрационные сделки. Для работы с реальными данными подключите amoCRM в разделе «Интеграция».</p>}
      {partial && <Notice>Сводка неполная: данные получены для {data.loadedPartners} из {data.totalPartners} партнёров. Показатели учитывают только доступные данные.<button onClick={reload}>Повторить загрузку</button></Notice>}
      <p className="channel-caption">Сделки, созданные в выбранном периоде, с их текущими статусами. Конверсия = успешные сделки / все сделки.</p>
      <div className="stats">
        <StatCard title="Всего сделок" value={data.totalLeads} caption={partial ? 'По доступным данным' : 'По всей сети'} primary />
        <StatCard title="В работе" value={data.activeLeads} caption="Открытые сделки" />
        <StatCard title="Успешные сделки" value={data.wonDeals} caption="Завершены продажей" />
        <StatCard title="Конверсия" value={percent(data.conversionRate)} caption="По всем сделкам сети" />
      </div>
      <div className="channel-network" aria-label="Партнёрская сеть">
        <div><strong>{data.totalPartners}</strong><span>Всего партнёров</span></div>
        <div><strong>{data.activePartners}</strong><span>С активным доступом</span></div>
        <div><strong>{data.partnersWithLeads}</strong><span>Со сделками за период</span></div>
        <div><strong>{data.lostDeals}</strong><span>Сделок без продажи</span></div>
      </div>
      <div className="analytics-grid">
        <DashboardChart key={params.toString()} months={data.leadDynamics} />
        <section className="panel channel-distribution"><div className="panel-heading"><h2>Сделки по статусам</h2></div>
          <div className="distribution">{data.statusCounts.map(s => <div className={`distribution-row stage-${s.category.toLowerCase()}`} key={s.status + s.category}>
            <span>{s.status}</span><span className="distribution-bar"><i style={{ width: `${data.totalLeads ? 100 * s.count / data.totalLeads : 0}%` }} /></span><strong>{s.count}</strong>
          </div>)}{!data.totalLeads && <p className="muted">{partial ? 'Данные о сделках пока не получены.' : 'В выбранном периоде сделок нет.'}</p>}
          <p className="channel-caption">Учитываются публичные статусы, доступные в партнёрском кабинете.</p></div>
        </section>
      </div>
      <section className="panel">
        <div className="panel-heading"><h2>Результаты партнёров</h2><button className="secondary" onClick={download} disabled={!rows.length}><Download size={15} />Экспорт CSV</button></div>
        <div className="channel-filters">
          <label className="channel-search"><span className="sr-only">Поиск партнёра</span><Search size={17} /><input value={search} maxLength={200} placeholder="Найти партнёра…" onChange={e => { setSearch(e.target.value); setPage(1); }} /></label>
          <select aria-label="Фильтр партнёров" value={status} onChange={e => { setStatus(e.target.value); setPage(1); }}>
            <option value="all">Все партнёры</option><option value="active">Активный доступ</option><option value="inactive">Отключённый доступ</option>
            <option value="empty">Активные без сделок</option><option value="unavailable">Данные недоступны</option>
          </select>
          <select aria-label="Сортировка результатов" value={sort} onChange={e => { setSort(e.target.value); setPage(1); }}>
            <option value="won">По успешным сделкам</option><option value="total">По числу сделок</option><option value="conversion">По конверсии</option><option value="name">По названию</option>
          </select>
        </div>
        <div className="table-wrap"><table className="channel-table"><caption className="sr-only">Показатели партнёров за выбранный период</caption>
          <thead><tr><th scope="col">Партнёр</th><th scope="col">Доступ</th><th scope="col" className="numeric">Всего</th><th scope="col" className="numeric">В работе</th>
            <th scope="col" className="numeric">Успешные</th><th scope="col" className="numeric">Конверсия</th><th scope="col">Обновление сделки</th></tr></thead>
          <tbody>{rows.slice((currentPage - 1) * 10, currentPage * 10).map(p => <tr key={p.id}>
            <th scope="row"><Link to={`/admin/partners/${p.id}`}>{p.name}</Link>{!p.available && <small>Данные CRM недоступны</small>}</th>
            <td><span className={`badge ${p.isActive ? 'success' : 'neutral'}`}>{p.isActive ? 'Активен' : 'Отключён'}</span></td>
            <td className="numeric">{p.totalLeads === null ? '—' : <Link aria-label={`Все сделки: ${p.name}`} to={deals(p)}>{p.totalLeads}</Link>}</td>
            <td className="numeric">{p.activeLeads === null ? '—' : <Link aria-label={`В работе: ${p.name}`} to={deals(p, 'active')}>{p.activeLeads}</Link>}</td>
            <td className="numeric">{p.wonDeals === null ? '—' : <Link aria-label={`Успешные сделки: ${p.name}`} to={deals(p, 'won')}>{p.wonDeals}</Link>}</td>
            <td className="numeric">{p.conversionRate === null ? '—' : percent(p.conversionRate)}</td><td>{p.lastLeadUpdatedAt ? date(p.lastLeadUpdatedAt) : '—'}</td>
          </tr>)}</tbody>
        </table></div>
        {!rows.length && <div className="empty"><Users size={26} /><h3>{data.totalPartners ? 'Партнёры не найдены' : 'Подключите первого партнёра'}</h3>
          <p>{data.totalPartners ? 'Измените поиск или фильтр.' : 'Создайте доступ в кабинет и свяжите партнёра со сделками amoCRM.'}</p>
          {data.totalPartners ? <button className="secondary" onClick={() => { setSearch(''); setStatus('all'); setPage(1); }}>Сбросить фильтры</button> : <Link className="button" to="/admin/partners/new">Создать партнёра</Link>}
        </div>}
        <Pager page={currentPage} total={rows.length} size={10} change={setPage} />
      </section>
      <p className="channel-caption">Данные получены {new Intl.DateTimeFormat('ru-RU', { dateStyle: 'short', timeStyle: 'short', timeZone: 'UTC' }).format(new Date(data.fetchedAt))} UTC. Для графика за всё время показывается не более 120 месяцев.</p>
    </>}
  </div>;
}
