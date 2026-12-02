import { Link, useNavigate } from 'react-router';
import { ArrowUpDown, CalendarDays, Filter, Search } from 'lucide-react';
import { useState } from 'react';
import type { Lead } from '../api';
import { date, money } from '../shared';
import { LeadStatusBadge } from './ui';
import { RowActions } from './RowActions';

export function LeadsTable({ leads, base, returnQuery = '', filtered = false }: { leads: Lead[]; base: string; returnQuery?: string; filtered?: boolean }) {
  const navigate = useNavigate();
  if (!leads.length) return <div className="empty"><h3>{filtered ? 'По заданным условиям ничего не найдено' : 'Сделок пока нет'}</h3><p>{filtered ? 'Измените условия или сбросьте фильтры.' : 'Обращения появятся после регистрации и привязки к партнёру.'}</p></div>;
  return <div className="table-wrap"><table className="leads-table"><thead><tr><th>Клиент</th><th>Услуга</th><th>Статус</th><th>Дата создания</th><th>Обновлена</th><th className="numeric">Сумма сделки</th><th aria-label="Действия" /></tr></thead><tbody>{leads.map(l => <tr key={l.id} onClick={e => { if (!(e.target as HTMLElement).closest('a,button,summary,details')) navigate(`${base}/${l.id}${returnQuery ? '?' + returnQuery : ''}`); }}><td><Link className="customer" to={`${base}/${l.id}${returnQuery ? '?' + returnQuery : ''}`}><span className="company-mark">{l.customerName.slice(0, 1)}</span>{l.customerName}</Link></td><td><span className="service-tag">{l.service ?? '—'}</span></td><td><LeadStatusBadge>{l.status}</LeadStatusBadge></td><td>{date(l.createdAt)}</td><td>{date(l.updatedAt)}</td><td className="numeric">{money(l.price)}</td><td className="row-menu-cell"><RowActions label={`Действия: ${l.customerName}`} actions={[{ label: 'Открыть сделку', to: `${base}/${l.id}${returnQuery ? '?' + returnQuery : ''}` }]} /></td></tr>)}</tbody></table></div>;
}

export function LeadsTableHeader({ title = 'Мои сделки', base = '/leads' }: { title?: string; base?: string }) {
  function target(key: string, value: string) { const [path, search] = base.split('?'); const query = new URLSearchParams(search); query.set(key, value); return path + '?' + query; }
  return <div className="panel-heading table-heading"><h2><CalendarDays size={16} />{title}</h2><div className="table-controls"><Link className="button secondary icon-control" to={base} aria-label="Поиск сделок"><Search size={14} /><span>Поиск</span></Link><Link className="button secondary icon-control" to={target('sort', 'oldest')}><ArrowUpDown size={14} />Сортировка</Link><Link className="button secondary icon-control" to={target('filters', 'open')}><Filter size={14} />Фильтры</Link></div></div>;
}

export function FilterBar({ params, statuses, services, change }: { params: URLSearchParams; statuses: string[]; services: string[]; change: (params: URLSearchParams) => void }) {
  const [expanded, setExpanded] = useState(params.has('dateFrom') || params.has('dateTo') || params.get('filters') === 'open');
  const count = ['status', 'service', 'category', 'dateFrom', 'dateTo'].filter(k => params.get(k)).length;
  return <form className="filter-bar" key={params.toString()} onSubmit={e => {
    e.preventDefault(); const next = new URLSearchParams(); if (params.has('pageSize')) next.set('pageSize', params.get('pageSize')!); if (params.has('category')) next.set('category', params.get('category')!); new FormData(e.currentTarget).forEach((value, key) => { if (String(value).trim()) next.set(key, String(value).trim()); }); change(next);
  }}><div className="filter-main"><label className="search-field"><Search size={16} /><input aria-label="Клиент" name="search" placeholder="Поиск по клиенту" maxLength={200} defaultValue={params.get('search') ?? ''} /></label><select aria-label="Статус" name="status" defaultValue={params.get('status') ?? ''}><option value="">Все статусы</option>{statuses.map(s => <option key={s}>{s}</option>)}</select><select aria-label="Услуга" name="service" defaultValue={params.get('service') ?? ''}><option value="">Все услуги</option>{services.map(s => <option key={s}>{s}</option>)}</select><label className="sort-control"><ArrowUpDown size={14} /><select aria-label="Сортировка" name="sort" defaultValue={params.get('sort') ?? 'newest'}><option value="newest">Сначала новые</option><option value="oldest">Сначала ранние</option><option value="value">По сумме</option></select></label><button className={`secondary ${expanded ? 'selected' : ''}`} type="button" onClick={() => setExpanded(v => !v)} aria-expanded={expanded}><Filter size={14} />Даты{count ? <span className="filter-count">{count}</span> : null}</button><button><Search size={14} />Найти</button></div><div className={`filter-dates ${expanded ? 'expanded' : ''}`}><label>Создана с<input type="date" name="dateFrom" defaultValue={params.get('dateFrom') ?? ''} /></label><label>По<input type="date" name="dateTo" defaultValue={params.get('dateTo') ?? ''} /></label><button type="button" className="text-button" onClick={() => change(new URLSearchParams())}>Сбросить фильтры</button></div>{['search', 'status', 'service', 'category', 'dateFrom', 'dateTo'].some(k => params.get(k)) && <div className="filter-chips">{['search', 'status', 'service', 'category', 'dateFrom', 'dateTo'].filter(k => params.get(k)).map(k => <span key={k}>{({ search: 'Клиент', status: 'Статус', service: 'Услуга', category: 'Группа', dateFrom: 'С', dateTo: 'По' } as Record<string, string>)[k]}: {params.get(k) === 'won' ? 'Успешно' : params.get(k) === 'active' ? 'В работе' : params.get(k) === 'lost' ? 'Закрыто' : params.get(k)}</span>)}<button type="button" className="text-button" onClick={() => change(new URLSearchParams())}>Сбросить</button></div>}</form>;
}



