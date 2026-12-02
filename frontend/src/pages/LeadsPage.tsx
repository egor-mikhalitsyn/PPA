import { Link, useParams, useSearchParams } from 'react-router';
import { ArrowLeft } from 'lucide-react';
import type { Dashboard, Lead, Page } from '../api';
import { useLoad } from '../shared';
import { Notice, Loading, PageHeader, Pager } from '../components/ui';
import { FilterBar, LeadsTable } from '../components/LeadsTable';

export function LeadsPage() {
  const { partnerId } = useParams(); const base = partnerId ? `/api/admin/partners/${partnerId}/leads` : '/api/leads'; const route = partnerId ? `/admin/partners/${partnerId}/leads` : '/leads';
  const [params, setParams] = useSearchParams(); const query = new URLSearchParams(params); query.delete('filters'); if (!query.has('pageSize')) query.set('pageSize', '20');
  const { data, error, reload } = useLoad<Page<Lead>>(base + '?' + query); const filters = useLoad<{ statuses: string[]; services: string[] }>(base + '/filters');
  const partner = useLoad<Dashboard>(partnerId ? `/api/admin/partners/${partnerId}/dashboard` : null);
  return <><PageHeader title={partnerId ? `Сделки · ${partner.data?.partnerName ?? 'партнёр'}` : 'Мои сделки'}>{partnerId && <Link className="button secondary" to="/admin/partners"><ArrowLeft size={15} />К партнёрам</Link>}</PageHeader><p className="intro">Следите за статусами обращений, переданных в рамках партнёрства.</p><section className="panel"><FilterBar params={params} statuses={filters.data?.statuses ?? []} services={filters.data?.services ?? []} change={setParams} />{filters.error && <Notice>{filters.error}</Notice>}{error ? <Notice>{error} <button onClick={reload}>Повторить</button></Notice> : !data ? <Loading /> : <><LeadsTable leads={data.items} base={route} returnQuery={params.toString()} filtered={['search', 'status', 'service', 'category', 'dateFrom', 'dateTo'].some(k => params.has(k))} /><label className="page-size">Строк на странице<select aria-label="Строк на странице" value={data.pageSize} onChange={e => { const next = new URLSearchParams(params); next.set('pageSize', e.target.value); next.delete('page'); setParams(next); }}>{[20,50,100].map(size => <option key={size}>{size}</option>)}</select></label><Pager page={data.page} total={data.totalCount} size={data.pageSize} change={p => { const next = new URLSearchParams(params); next.set('page', String(p)); setParams(next); }} /></>}</section></>;
}
