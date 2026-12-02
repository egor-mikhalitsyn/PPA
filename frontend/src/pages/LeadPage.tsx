import { Link, useParams, useLocation } from 'react-router';
import { ArrowLeft, CalendarDays, Clock3, Coins, Layers, Flag, Check } from 'lucide-react';
import type { Lead } from '../api';
import { date, money, useLoad } from '../shared';
import { Notice, Loading, PageHeader, LeadStatusBadge } from '../components/ui';
import type { LeadHistory } from '../workspace-api';

function DealProgress({ lead, visibleStatuses }: { lead: Lead; visibleStatuses: string[] }) {
  const stages = visibleStatuses.includes(lead.status) ? visibleStatuses : [...visibleStatuses, lead.status];
  return <section className="panel progress-panel"><div className="panel-heading"><h2>Этап сделки</h2><span className="muted">Текущий статус</span></div><ol className="pipeline">{stages.map((stage, i) => <li key={stage} className={stage === lead.status ? 'current' : ''} aria-current={stage === lead.status ? 'step' : undefined}><span className="pipeline-dot">{stage === lead.status ? <Check size={14} /> : i + 1}</span><span>{stage}</span></li>)}</ol></section>;
}

export function LeadPage() {
  const { id, partnerId } = useParams(); const base = partnerId ? `/admin/partners/${partnerId}/leads` : '/leads'; const { data, error, reload } = useLoad<Lead>('/api' + base + '/' + id);
  const { search } = useLocation(); const filters = useLoad<{ stages: string[] }>('/api' + base + '/filters');
  const history = useLoad<LeadHistory[]>(data ? (partnerId ? `/api/admin/workspace/${partnerId}/history/${id}` : `/api/workspace/history/${id}`) : null);
  return <><Link className="back" to={base + search}><ArrowLeft size={15} />К списку сделок</Link>{error ? <Notice>{error} <button onClick={reload}>Повторить</button></Notice> : !data ? <Loading /> : <><PageHeader eyebrow={`Сделка #${data.id}`} title={data.customerName}><LeadStatusBadge>{data.status}</LeadStatusBadge></PageHeader><p className="intro">Информация о сделке вашего партнёрского аккаунта.</p><div className="deal-cards">{[
    { label: 'Услуга', value: data.service ?? '—', Icon: Layers }, { label: 'Дата создания', value: date(data.createdAt), Icon: CalendarDays }, { label: 'Текущий статус', value: data.status, Icon: Flag }, { label: 'Сумма сделки', value: money(data.price), Icon: Coins }, { label: 'Обновлена', value: date(data.updatedAt), Icon: Clock3 }
  ].map(({ label, value, Icon }) => <section className="panel deal-card" key={label}><span className="deal-card-label"><Icon size={16} />{label}</span><strong>{value}</strong></section>)}</div><DealProgress lead={data} visibleStatuses={filters.data?.stages ?? []} /><section className="panel workspace-panel"><div className="panel-heading"><h2>История сделки</h2>{!partnerId && <Link className="button secondary" to={`/manager?leadId=${id}`}>Задать вопрос по сделке</Link>}</div><p className="muted">Изменения записываются с начала наблюдения кабинетом. Между проверками в CRM могли происходить другие переходы.</p>{history.error && <Notice>{history.error}</Notice>}{history.data?.length === 0 && <p>История ещё не записана.</p>}<ol className="timeline">{history.data?.map(h => <li key={h.id}><strong>{h.kind === 'Observed' ? 'Начало наблюдения' : 'Обнаружено изменение этапа'}: {h.status}</strong><p className="muted">Зафиксировано {new Date(h.observedAt).toLocaleString('ru-RU', { timeZone: 'UTC' })} UTC</p></li>)}</ol></section></>}</>;
}
