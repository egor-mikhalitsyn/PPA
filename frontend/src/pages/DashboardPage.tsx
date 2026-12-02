import { Link, useOutletContext, useSearchParams } from 'react-router';
import type { Dashboard } from '../api';
import { percent, useLoad } from '../shared';
import { Notice, Loading, PageHeader, StatCard } from '../components/ui';
import { DashboardChart, StatusDistribution } from '../components/DashboardAnalytics';
import { LeadsTable, LeadsTableHeader } from '../components/LeadsTable';

export function DashboardPage() {
  const original = useOutletContext<ReturnType<typeof useLoad<Dashboard>>>(); const [params, setParams] = useSearchParams();
  const selection = useLoad<Dashboard>(params.size ? '/api/dashboard?' + params : null); const { data, error, reload } = params.size ? selection : original;
  if (error) return <Notice>{error} <button onClick={reload}>Повторить</button><button className="secondary" onClick={() => setParams({})}>Сбросить период</button></Notice>;
  if (!data) return <Loading />;
  const leadParams = new URLSearchParams(); if (data.periodFrom) leadParams.set('dateFrom', data.periodFrom); if (data.periodTo) leadParams.set('dateTo', data.periodTo);
  const target = (category?: string) => { const next = new URLSearchParams(leadParams); if (category) next.set('category', category); return '/leads' + (next.size ? '?' + next : ''); };
  const period = params.get('period') ?? 'all';
  return <div className="dashboard"><PageHeader title={`Здравствуйте, ${data.partnerName}`} /><p className="intro">Ваши сделки и результаты сотрудничества.</p><form className="period-controls" onSubmit={e => { e.preventDefault(); const form = new FormData(e.currentTarget); setParams(new URLSearchParams({ period: 'custom', dateFrom: String(form.get('dateFrom')), dateTo: String(form.get('dateTo')) })); }}><select aria-label="Период аналитики" value={period} onChange={e => { const value = e.target.value; if (value === 'custom') { const now = new Date().toISOString().slice(0, 10); setParams({ period: value, dateFrom: now.slice(0, 8) + '01', dateTo: now }); } else setParams(value === 'all' ? {} : { period: value }); }}><option value="all">За всё время</option><option value="month">Текущий месяц</option><option value="3">Последние 3 месяца</option><option value="6">Последние 6 месяцев</option><option value="custom">Произвольный период</option></select>{period === 'custom' && <><label>С<input name="dateFrom" type="date" required defaultValue={params.get('dateFrom') ?? ''} key={'from' + params.get('dateFrom')} /></label><label>По<input name="dateTo" type="date" required defaultValue={params.get('dateTo') ?? ''} key={'to' + params.get('dateTo')} /></label><button>Применить</button></>}<button type="button" className="secondary" onClick={reload}>Обновить данные</button>{data.fetchedAt && <small>Получены {new Intl.DateTimeFormat('ru-RU', { dateStyle: 'short', timeStyle: 'short', timeZone: 'UTC' }).format(new Date(data.fetchedAt))} UTC</small>}</form><p className="muted">Учитываются сделки, созданные в выбранном периоде, с их текущими статусами.</p><div className="stats">
    <Link className="stat-link" to={target()}><StatCard title="Всего сделок" value={data.totalLeads} caption={period === 'all' ? 'За всё время' : 'За выбранный период'} primary /></Link>
    <Link className="stat-link" to={target('active')}><StatCard title="В работе" value={data.activeLeads} caption="Открытые сделки" /></Link>
    <Link className="stat-link" to={target('won')}><StatCard title="Успешные сделки" value={data.wonDeals} caption="Завершены продажей" /></Link>
    <StatCard title="Конверсия" value={percent(data.conversionRate)} caption="Успешные / все сделки" />
  </div><div className="analytics-grid"><DashboardChart key={params.toString()} months={data.leadDynamics} /><StatusDistribution dashboard={data} query={leadParams} /></div><section className="panel"><LeadsTableHeader base={target()} /><LeadsTable leads={data.recentLeads} base="/leads" returnQuery={leadParams.toString()} /><div className="table-footer"><span>Последние {data.recentLeads.length} из {data.totalLeads} сделок</span><Link to={target()}>Все сделки →</Link></div></section><section className="panel start-here"><h2>Помощь в рекомендациях клиентам</h2><p className="muted">Разберитесь в услугах или подготовьте сообщение по ситуации заказчика.</p><div className="knowledge-tabs"><Link className="button secondary" to="/knowledge">База знаний</Link><Link className="button secondary" to="/knowledge?kind=Script">Готовые скрипты</Link></div></section></div>;
}

