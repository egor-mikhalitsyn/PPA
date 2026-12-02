import { Link } from 'react-router';
import type { Dashboard, Partner } from '../api';
import { date, useLoad } from '../shared';
import { LeadStatusBadge } from './ui';
import { RowActions } from './RowActions';

function PartnerRow({ partner: p }: { partner: Partner }) {
  const { data, error } = useLoad<Dashboard>(`/api/admin/partners/${p.id}/dashboard`);
  const count = error ? '—' : data?.totalLeads ?? '…';
  return <tr><td><Link className="customer" to={`/admin/partners/${p.id}`}><span className="company-mark" aria-hidden="true">{p.name.slice(0, 1)}</span>{p.name}</Link></td><td>{p.amoPartnerIdentifier}</td><td>{p.login ?? '—'}</td><td className="numeric" title={error}>{count}</td><td className="numeric" title={error}>{error ? '—' : data?.wonDeals ?? '…'}</td><td><LeadStatusBadge>{p.isActive && p.userIsActive ? 'Активен' : 'Отключён'}</LeadStatusBadge></td><td title="Последнее обновление видимой сделки">{data?.lastLeadUpdatedAt ? date(data.lastLeadUpdatedAt) : '—'}</td><td className="row-menu-cell"><RowActions label={`Управление: ${p.name}`} actions={[{ label: 'Управление', to: `/admin/partners/${p.id}` }, { label: 'Сделки', to: `/admin/partners/${p.id}/leads` }]} /></td></tr>;
}
export function PartnerTable({ partners }: { partners: Partner[] }) {
  if (!partners.length) return <div className="empty">Партнёры не найдены.</div>;
  return <div className="table-wrap"><table><thead><tr><th>Партнёр</th><th>Partner ID</th><th>Логин</th><th className="numeric">Сделки</th><th className="numeric">Успешные</th><th>Статус</th><th>Активность сделок</th><th aria-label="Действия" /></tr></thead><tbody>{partners.map(p => <PartnerRow partner={p} key={p.id} />)}</tbody></table></div>;
}

