import type { ReactNode } from 'react';
import { ChevronLeft, ChevronRight } from 'lucide-react';
export function Notice({ children }: { children: ReactNode }) { return <div className="notice" role="alert">{children}</div>; }
export function Loading() { return <p className="muted loading" role="status">Загрузка…</p>; }
export function LeadStatusBadge({ children }: { children: ReactNode }) {
  const tone = children === 'Успешно' || children === 'Активен' ? 'success' : children === 'Закрыта' || children === 'Отключён' ? 'danger' : children === 'Предложение отправлено' ? 'warning' : children === 'Обсуждение' ? 'blue' : 'neutral';
  return <span className={`badge ${tone}`}>{children}</span>;
}
export function PageHeader({ eyebrow, title, children }: { eyebrow?: string; title: string; children?: ReactNode }) { return <div className="heading"><div>{eyebrow && <p className="eyebrow">{eyebrow}</p>}<h1>{title}</h1></div>{children}</div>; }
export function StatCard({ title, value, caption, primary = false }: { title: string; value: string | number; caption: string; primary?: boolean }) {
  return <section className={`stat ${primary ? 'primary' : ''}`}><div className="stat-label"><span>{title}</span></div><div className="stat-bottom"><strong>{value}</strong><small>{caption}</small></div></section>;
}
export function Pager({ page, total, size, change }: { page: number; total: number; size: number; change: (page: number) => void }) {
  const pages = Math.max(1, Math.ceil(total / size));
  return <div className="pager"><span>{total} записей · страница {page} из {pages}</span><div><button className="secondary" disabled={page <= 1} onClick={() => change(page - 1)}><ChevronLeft size={14} />Назад</button><button className="secondary" disabled={page >= pages} onClick={() => change(page + 1)}>Вперёд<ChevronRight size={14} /></button></div></div>;
}
