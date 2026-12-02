import { useContext, useEffect, useState, type FormEvent } from 'react';
import { Link, Navigate, Route, Routes, useLocation } from 'react-router';
import { ArrowRight, Handshake } from 'lucide-react';
import { api, ApiError, type User } from './api';
import { Auth } from './auth';
import { useProgram } from './program';
import { CompanySelector, RegisterOrganizationPage, AcceptInvitationPage, OrganizationMembersPage } from './pages/OrganizationPages';
import { ProgramBuilderPage } from './pages/ProgramBuilderPage';
import { message } from './shared';
import { Notice, Loading } from './components/ui';
import { Layout } from './components/AppShell';
import { DashboardPage } from './pages/DashboardPage';
import { ChannelDashboardPage } from './pages/ChannelDashboardPage';
import { LeadsPage } from './pages/LeadsPage';
import { LeadPage } from './pages/LeadPage';
import { PartnersPage } from './pages/PartnersPage';
import { PartnerForm } from './pages/PartnerForm';
import { KnowledgePage, KnowledgeMaterialPage } from './pages/KnowledgePage';
import { KnowledgeEditor, KnowledgeCategoriesPage } from './pages/KnowledgeAdmin';
import { StatusSettingsPage, AuditPage } from './pages/AdminSettings';
import { AdminQuestionsPage, AdminWorkspacePage, IntegrationPage, ManagerPage, NotificationsPage, PublicMaterialPage, ResourcesPage, RewardsPage, ServiceAdvisorPage } from './pages/WorkspacePages';

export function App() {
  const { pathname } = useLocation();
  const [user, setUser] = useState<User | null>(null); const [ready, setReady] = useState(false); const [error, setError] = useState('');
  const [retry, setRetry] = useState(0);
  useEffect(() => { const controller = new AbortController(); setReady(false); setError('');
    api<User>('/api/auth/me', 'GET', undefined, controller.signal).then(setUser).catch(e => { if (!controller.signal.aborted && !(e instanceof ApiError && e.status === 401)) setError(message(e)); }).finally(() => { if (!controller.signal.aborted) setReady(true); });
    return () => controller.abort();
  }, [retry]);
  useEffect(() => { const expire = () => setUser(null); window.addEventListener('session-expired', expire); return () => window.removeEventListener('session-expired', expire); }, []);
  if (pathname === '/register') return <RegisterOrganizationPage />;
  if (pathname === '/join') return <AcceptInvitationPage />;
  const publicKey = /^\/materials\/([a-f0-9]{32})$/.exec(pathname)?.[1];
  if (publicKey) return <PublicMaterialPage shareKey={publicKey} />;
  if (!ready) return <div className="startup"><Loading /></div>;
  if (error) return <div className="startup"><Notice>{error}</Notice><button onClick={() => setRetry(v => v + 1)}>Повторить</button></div>;
  return <Auth.Provider value={{ user, setUser }}><Routes>
    <Route path="/login" element={user ? <Navigate to={user.role === 'Admin' ? '/admin/dashboard' : '/dashboard'} replace /> : <Login />} />
    <Route element={<Protected role="Partner" />}><Route path="/dashboard" element={<DashboardPage />} /><Route path="/leads" element={<LeadsPage />} /><Route path="/leads/:id" element={<LeadPage />} /><Route path="/knowledge" element={<KnowledgePage />} /><Route path="/knowledge/:id" element={<KnowledgeMaterialPage />} /></Route>
    <Route element={<Protected role="Admin" />}><Route path="/admin" element={<Navigate to="/admin/dashboard" replace />} /><Route path="/admin/dashboard" element={<ChannelDashboardPage />} /><Route path="/admin/partners" element={<PartnersPage />} /><Route path="/admin/partners/new" element={<PartnerForm />} /><Route path="/admin/partners/:partnerId" element={<PartnerForm />} /><Route path="/admin/partners/:partnerId/leads" element={<LeadsPage />} /><Route path="/admin/partners/:partnerId/leads/:id" element={<LeadPage />} /></Route>
    <Route element={<Protected role="Admin" />}><Route path="/admin/knowledge" element={<KnowledgePage />} /><Route path="/admin/knowledge/categories" element={<KnowledgeCategoriesPage />} /><Route path="/admin/knowledge/new" element={<KnowledgeEditor />} /><Route path="/admin/knowledge/:id" element={<KnowledgeMaterialPage />} /><Route path="/admin/knowledge/:id/edit" element={<KnowledgeEditor />} /></Route>
    <Route element={<Protected role="Admin" />}><Route path="/admin/organization" element={<OrganizationMembersPage />} /><Route path="/admin/program" element={<ProgramBuilderPage />} /><Route path="/admin/statuses" element={<StatusSettingsPage />} /><Route path="/admin/audit" element={<AuditPage />} /></Route>
    <Route element={<Protected role="Partner" />}><Route path="/manager" element={<ManagerPage />} /><Route path="/rewards" element={<RewardsPage />} /><Route path="/notifications" element={<NotificationsPage />} /><Route path="/resources" element={<ResourcesPage />} /><Route path="/advisor" element={<ServiceAdvisorPage />} /></Route>
    <Route element={<Protected role="Admin" />}><Route path="/admin/workspace" element={<AdminWorkspacePage />} /><Route path="/admin/questions" element={<AdminQuestionsPage />} /><Route path="/admin/resources" element={<ResourcesPage />} /><Route path="/admin/integration" element={<IntegrationPage />} /></Route>
    <Route path="*" element={<Navigate to={user ? user.role === 'Admin' ? '/admin/dashboard' : '/dashboard' : '/login'} replace />} />
  </Routes></Auth.Provider>;
}
function Protected({ role }: { role: User['role'] }) {
  const { user } = useContext(Auth);
  if (!user) return <Navigate to="/login" replace />;
  if (user.role !== role) return <Navigate to={user.role === 'Admin' ? '/admin/dashboard' : '/dashboard'} replace />;
  return <Layout />;
}
function Login() {
  const { settings } = useProgram();
  const { setUser } = useContext(Auth); const [error, setError] = useState(''); const [busy, setBusy] = useState(false);
  async function submit(e: FormEvent<HTMLFormElement>) { e.preventDefault(); const f = new FormData(e.currentTarget); setBusy(true); setError(''); try { const user = await api<User>('/api/auth/login', 'POST', { login: f.get('login'), password: f.get('password') }); setUser(user); } catch (e) { setError(message(e)); } finally { setBusy(false); } }
  return <div className="login"><Link className="brand login-brand" to="/login"><span className="brand-icon"><Handshake size={18} /></span><span>{settings.name}</span></Link><section className="login-form"><form onSubmit={submit}><span className="login-mark"><Handshake size={22} /></span><h1>Вход в кабинет</h1><p className="muted">{settings.description}</p><p className="muted">Используйте данные, полученные от администратора.</p>{error && <Notice>{error}</Notice>}<label>Логин<input name="login" autoComplete="username" required maxLength={100} autoFocus /></label><label>Пароль<input name="password" type="password" autoComplete="current-password" required minLength={8} maxLength={128} /></label><button className="wide" disabled={busy}>{busy ? 'Входим…' : 'Войти в кабинет'}<ArrowRight size={16} /></button><p className="help">Забыли пароль? Обратитесь к администратору вашей партнёрской программы.</p></form><CompanySelector /></section><footer>{settings.companyName} · {settings.name}</footer></div>;
}
