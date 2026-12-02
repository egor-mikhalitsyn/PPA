import { useState } from 'react';
import type { Dashboard, LeadMonth } from '../api';
import { Link } from 'react-router';

export function DashboardChart({ months }: { months: LeadMonth[] }) {
  const [active, setActive] = useState<number | null>(null);
  const data = months; const max = Math.max(4, Math.ceil(Math.max(...data.map(m => m.leads), 0) / 4) * 4);
  const points = data.map((month, i) => ({ x: 44 + i * (520 / Math.max(1, data.length - 1)), y: 175 - month.leads / max * 140, ...month }));
  const path = points.map((p, i) => `${i ? 'L' : 'M'}${p.x},${p.y}`).join(' ');
  const label = (month: string) => new Intl.DateTimeFormat('ru-RU', { month: 'short', timeZone: 'UTC' }).format(new Date(month)).replace('.', '');
  return <section className="panel chart-panel"><div className="panel-heading"><h2>Динамика сделок</h2><small>Созданные сделки · {months.length} мес.</small></div><div className="chart-area"><svg viewBox="0 0 600 213" role="img" aria-label="Количество созданных сделок по месяцам">
    {[0, 1, 2, 3, 4].map(t => <g key={t}><line className="chart-grid" x1={44} x2={564} y1={175 - t * 35} y2={175 - t * 35} /><text x={31} y={179 - t * 35} textAnchor="end">{max * t / 4}</text></g>)}
    <path d={`${path} L564,175 L44,175 Z`} fill="#1261FF" opacity=".045" /><path d={path} fill="none" stroke="#1261FF" strokeWidth={2} strokeLinejoin="round" />
    {points.map((p, i) => <g key={p.month}>{(i % Math.max(1, Math.ceil(data.length / 8)) === 0 || i === data.length - 1) && <text x={p.x} y={201} textAnchor="middle">{data.length > 12 ? `${label(p.month)} ${p.month.slice(2,4)}` : label(p.month)}</text>}<circle cx={p.x} cy={p.y} r={active === i ? 4 : 2.5} fill="#1261FF" /><circle cx={p.x} cy={p.y} r={15} fill="transparent" tabIndex={0} role="img" aria-label={`${p.month}: ${p.leads} сделок`} onMouseEnter={() => setActive(i)} onMouseLeave={() => setActive(null)} onFocus={() => setActive(i)} onBlur={() => setActive(null)} /></g>)}
    {active !== null && points[active] && <line x1={points[active].x} x2={points[active].x} y1={22} y2={175} stroke="#D8DEE9" strokeDasharray="3 3" />}
  </svg>{active !== null && points[active] && <div role="status" className="chart-tooltip" style={{ left: `${Math.min(75, Math.max(8, points[active].x / 6))}%`, top: `${Math.max(0, points[active].y / 2.13 - 35)}%` }}><span>{label(points[active].month)}</span><strong><i />{points[active].leads} сделок</strong></div>}</div></section>;
}

export function StatusDistribution({ dashboard, query }: { dashboard: Dashboard; query: URLSearchParams }) {
  return <section className="panel"><div className="panel-heading"><h2>Распределение сделок</h2></div><div className="distribution">{dashboard.statusCounts?.map(s => { const target = new URLSearchParams(query); target.set('status', s.status); return <div className={`distribution-row stage-${s.category.toLowerCase()}`} key={s.status + s.category}><Link to={'/leads?' + target}>{s.status}</Link><span className="distribution-bar"><i style={{ width: `${dashboard.totalLeads ? s.count / dashboard.totalLeads * 100 : 0}%` }} /></span><strong>{s.count}</strong></div>; })}{!dashboard.totalLeads && <p>В выбранном периоде сделок нет.</p>}<p className="muted">Текущие статусы сделок выбранной выборки.</p></div></section>;
}


