import { Link, useSearchParams } from 'react-router';
import { Plus, Search, Users } from 'lucide-react';
import type { Page, Partner } from '../api';
import { useLoad } from '../shared';
import { Notice, Loading, PageHeader, Pager } from '../components/ui';
import { PartnerTable } from '../components/PartnerTable';

export function PartnersPage() {
  const [params, setParams] = useSearchParams(); const query = new URLSearchParams(params); query.set('pageSize', '20'); const { data, error, reload } = useLoad<Page<Partner>>('/api/admin/partners?' + query);
  return <><PageHeader title="Партнёры"><Link className="button" to="/admin/partners/new"><Plus size={16} />Создать партнёра</Link></PageHeader><p className="intro">Управляйте аккаунтами и отслеживайте результаты сотрудничества.</p><section className="panel"><div className="panel-heading table-heading"><h2><Users size={16} />Все партнёры</h2><span className="muted">{data?.totalCount ?? '…'} аккаунтов</span></div><form className="filter-bar partner-filters" key={params.toString()} onSubmit={e => {
    e.preventDefault(); const f = new FormData(e.currentTarget); const next = new URLSearchParams(); if (f.get('search')) next.set('search', String(f.get('search'))); if (f.get('isActive')) next.set('isActive', String(f.get('isActive'))); setParams(next);
  }}><div className="filter-main"><label className="search-field"><Search size={16} /><input aria-label="Поиск" name="search" placeholder="Название, логин или Partner ID" maxLength={200} defaultValue={params.get('search') ?? ''} /></label><select aria-label="Статус" name="isActive" defaultValue={params.get('isActive') ?? ''}><option value="">Все партнёры</option><option value="true">Активные</option><option value="false">Отключённые</option></select><button><Search size={14} />Найти</button></div></form>{error ? <Notice>{error} <button onClick={reload}>Повторить</button></Notice> : !data ? <Loading /> : <><PartnerTable partners={data.items} /><Pager page={data.page} total={data.totalCount} size={data.pageSize} change={p => { const next = new URLSearchParams(params); next.set('page', String(p)); setParams(next); }} /></>}</section></>;
}
