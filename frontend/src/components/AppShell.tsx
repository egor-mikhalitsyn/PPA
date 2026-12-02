import { useContext, useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router';
import { BookOpen, ChevronDown, Handshake, LayoutDashboard, ListFilter, LogOut, Menu, PanelLeftClose, PanelLeftOpen, Users, X, LifeBuoy, Settings, History, Bell, Wallet, FileText, Sparkles, MessageCircle, Plug } from 'lucide-react';
import { Auth } from '../auth';
import { useProgram } from '../program';
import { api, type Dashboard, type User } from '../api';
import type { Notifications } from '../workspace-api';
import { message, useLoad } from '../shared';
import { Notice } from './ui';

export function AppSidebar({ user, open, close, collapsed, toggle }: { user: User; open: boolean; close: () => void; collapsed: boolean; toggle: () => void }) {
  const { settings } = useProgram();
  const ref = useRef<HTMLElement>(null);
  useEffect(() => {
    if (!open) return;
    const previous = document.activeElement as HTMLElement; const overflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden'; ref.current?.querySelector<HTMLElement>('button, a')?.focus();
    function key(e: KeyboardEvent) {
      if (e.key === 'Escape') close();
      if (e.key !== 'Tab') return;
      const items = Array.from(ref.current?.querySelectorAll<HTMLElement>('a, button') ?? []).filter(el => el.getClientRects().length);
      const first = items[0], last = items[items.length - 1];
      if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last?.focus(); }
      else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first?.focus(); }
    }
    document.addEventListener('keydown', key);
    return () => { document.body.style.overflow = overflow; document.removeEventListener('keydown', key); previous?.focus(); };
  }, [open, close]);
  return <>{open && <button className="drawer-backdrop" onClick={close} aria-label="Закрыть меню" tabIndex={-1} />}<aside ref={ref} className={`app-sidebar ${open ? 'open' : ''}`} aria-label="Главное меню">
    <div className="sidebar-brand"><Link className="brand" to="/" onClick={close}><span className="brand-icon"><Handshake size={17} /></span><span>{settings.name}</span></Link><button className="icon-button sidebar-close" aria-label="Закрыть навигацию" onClick={close}><X size={16} /></button><button className="icon-button sidebar-collapse" onClick={toggle} aria-label={collapsed ? 'Развернуть навигацию' : 'Свернуть навигацию'}>{collapsed ? <PanelLeftOpen size={15} /> : <PanelLeftClose size={15} />}</button></div>
    <p className="nav-label">{user.role === 'Admin' ? 'Администрирование' : 'Главное меню'}</p><nav>{user.role === 'Partner' && <><NavLink to="/dashboard" onClick={close} aria-label="Обзор" title="Обзор"><LayoutDashboard size={16} /><span>Обзор</span></NavLink><NavLink to="/leads" onClick={close} aria-label="Мои сделки" title="Мои сделки"><ListFilter size={16} /><span>Мои сделки</span></NavLink></>}{user.role === 'Admin' && <NavLink to="/admin/dashboard" onClick={close} aria-label="Обзор канала" title="Обзор канала"><LayoutDashboard size={16} /><span>Обзор канала</span></NavLink>}{user.role === 'Admin' && <NavLink to="/admin/partners" onClick={close} aria-label="Партнёры" title="Партнёры"><Users size={16} /><span>Партнёры</span></NavLink>}<NavLink to={user.role === 'Admin' ? '/admin/knowledge' : '/knowledge'} onClick={close} aria-label="База знаний" title="База знаний"><BookOpen size={16} /><span>База знаний</span></NavLink>{user.role === 'Admin' && <><NavLink to="/admin/statuses" aria-label="Статусы" title="Статусы" onClick={close}><Settings size={16} /><span>Статусы</span></NavLink><NavLink to="/admin/audit" aria-label="Журнал действий" title="Журнал действий" onClick={close}><History size={16} /><span>Журнал действий</span></NavLink></>}</nav>
    <nav className="workspace-nav">{user.role === 'Partner' ? <><NavLink to="/rewards" onClick={close} title="Вознаграждение"><Wallet size={16} /><span>Вознаграждение</span></NavLink><NavLink to="/advisor" onClick={close} title="Каталог предложений"><Sparkles size={16} /><span>Каталог предложений</span></NavLink><NavLink to="/resources" onClick={close} title="Для заказчика"><FileText size={16} /><span>Для заказчика</span></NavLink><NavLink to="/notifications" onClick={close} title="Уведомления"><Bell size={16} /><span>Уведомления</span></NavLink></> : <><NavLink to="/admin/workspace" onClick={close} title="Условия и менеджеры"><Wallet size={16} /><span>Условия и менеджеры</span></NavLink><NavLink to="/admin/questions" onClick={close} title="Обращения"><MessageCircle size={16} /><span>Обращения</span></NavLink><NavLink to="/admin/resources" onClick={close} title="Для заказчика"><FileText size={16} /><span>Для заказчика</span></NavLink><NavLink to="/admin/organization" onClick={close} title="Компания и сотрудники"><Users size={16} /><span>Компания и сотрудники</span></NavLink><NavLink to="/admin/program" onClick={close} title="Конструктор программы"><Settings size={16} /><span>Конструктор программы</span></NavLink><NavLink to="/admin/integration" onClick={close} title="Интеграция"><Plug size={16} /><span>Интеграция</span></NavLink></>}</nav>
    {user.role === 'Partner' ? <Link className="sidebar-contact" to="/manager" onClick={close} title="Мой менеджер"><LifeBuoy size={16} /><span>Мой менеджер</span></Link> : (settings.supportUrl && <a className="sidebar-contact" href={settings.supportUrl} target="_blank" rel="noopener noreferrer" title="Связаться с компанией"><LifeBuoy size={16} /><span>Связаться с компанией</span></a>)}
  </aside></>;
}

export function AppHeader({ user, company, logout, busy, openMenu }: { user: User; company?: string; logout: () => void; busy: boolean; openMenu: () => void }) {
  const notifications = useLoad<Notifications>(user.role === 'Partner' ? '/api/workspace/notifications' : null);
  useEffect(() => { const changed = () => notifications.reload(); window.addEventListener('notifications-changed', changed); const timer = user.role === 'Partner' ? window.setInterval(changed, 60000) : undefined; return () => { window.removeEventListener('notifications-changed', changed); window.clearInterval(timer); }; }, [user.id]);
  const { pathname } = useLocation(); const [menu, setMenu] = useState(false); const popover = useRef<HTMLDivElement>(null); const trigger = useRef<HTMLButtonElement>(null);
  const workspaceTitles: Record<string,string> = { '/admin/organization': 'Компания и сотрудники', '/admin/program': 'Конструктор программы', '/admin/dashboard': 'Обзор канала', '/manager': 'Мой менеджер', '/rewards': 'Вознаграждение', '/notifications': 'Уведомления', '/resources': 'Для заказчика', '/advisor': 'Каталог предложений', '/admin/workspace': 'Условия и менеджеры', '/admin/questions': 'Обращения', '/admin/resources': 'Для заказчика', '/admin/integration': 'Интеграция' };
  const title = workspaceTitles[pathname] ?? (pathname.includes('/knowledge') ? 'База знаний' : pathname === '/admin/statuses' ? 'Статусы' : pathname === '/admin/audit' ? 'Журнал действий' : pathname === '/dashboard' ? 'Обзор' : pathname.includes('/leads/') ? 'Детали сделки' : pathname.includes('/leads') ? 'Мои сделки' : pathname.endsWith('/new') ? 'Новый партнёр' : /^\/admin\/partners\/\d+$/.test(pathname) ? 'Партнёр' : 'Партнёры');
  useEffect(() => { setMenu(false); }, [pathname]);
  useEffect(() => { if (!menu) return; function pointer(e: PointerEvent) { if (!popover.current?.contains(e.target as Node)) setMenu(false); } function key(e: KeyboardEvent) { if (e.key === 'Escape') { setMenu(false); trigger.current?.focus(); } } document.addEventListener('pointerdown', pointer); document.addEventListener('keydown', key); return () => { document.removeEventListener('pointerdown', pointer); document.removeEventListener('keydown', key); }; }, [menu]);
  return <header className="app-header"><div className="header-page"><button className="icon-button mobile-menu" aria-label="Открыть меню" onClick={openMenu}><Menu size={19} /></button><span>{title}</span></div><div className="header-actions">
    {user.role === 'Partner' && <Link className="icon-button notification-bell" to="/notifications" aria-label={`Уведомления: ${notifications.data?.unreadCount ?? 0} непрочитанных`}><Bell size={18} />{!!notifications.data?.unreadCount && <span className="notification-count">{Math.min(notifications.data.unreadCount, 99)}</span>}</Link>}
    <div className="header-popover" ref={popover}><button ref={trigger} className="header-user text-button" aria-label="Меню пользователя" aria-expanded={menu} aria-controls="user-menu" onClick={() => setMenu(v => !v)}><span className="avatar small-avatar">{user.login[0].toUpperCase()}</span><span>{company ?? user.login}</span><ChevronDown size={13} /></button>{menu && <div id="user-menu" className="popover-content user-popover"><strong>{company ?? user.login}</strong><span>{user.login} · {user.role === 'Admin' ? 'Администратор' : 'Партнёр'}</span><button className="text-button" onClick={logout} disabled={busy}><LogOut size={15} />Выйти</button></div>}</div>
  </div></header>;
}

export function Layout() {
  const { settings } = useProgram();
  const { user, setUser } = useContext(Auth); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [drawer, setDrawer] = useState(false); const [collapsed, setCollapsed] = useState(false);
  const profile = useLoad<Dashboard>(user?.role === 'Partner' ? '/api/dashboard' : null);
  const { pathname } = useLocation(); useEffect(() => setDrawer(false), [pathname]);
  async function logout() { setBusy(true); setError(''); try { await api('/api/auth/logout', 'POST'); setUser(null); } catch (e) { setError(message(e)); } finally { setBusy(false); } }
  if (!user) return null;
  return <div className={`shell ${collapsed ? 'sidebar-collapsed' : ''}`}><AppSidebar user={user} open={drawer} close={() => setDrawer(false)} collapsed={collapsed} toggle={() => setCollapsed(v => !v)} /><main><AppHeader user={user} company={profile.data?.partnerName} logout={logout} busy={busy} openMenu={() => setDrawer(true)} /><div className="content">{error && <Notice>{error}</Notice>}<Outlet context={profile} /></div><footer><span>{settings.name}</span><span>Даты указаны в UTC</span></footer></main></div>;
}

