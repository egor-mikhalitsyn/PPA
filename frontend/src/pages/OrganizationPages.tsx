import { useState, type FormEvent } from 'react';
import { Link } from 'react-router';
import { api } from '../api';
import { organizationSlug, type Organization, type OrganizationMember } from '../organization';
import { useProgram } from '../program';
import { message, useLoad } from '../shared';
import { Loading, Notice, PageHeader } from '../components/ui';
import './organization.css';

export function CompanySelector() {
  return <form className="company-selector" onSubmit={e => { e.preventDefault(); const slug = String(new FormData(e.currentTarget).get('slug')); window.location.assign(`/o/${slug}/login`); }}>
    <label>Код компании<input name="slug" required pattern="[a-z][a-z0-9-]{2,47}" maxLength={48} defaultValue={organizationSlug === 'default' ? '' : organizationSlug} placeholder="Например, my-company" /></label>
    <button className="secondary">Открыть кабинет компании</button><Link to="/register">Зарегистрировать компанию</Link>
  </form>;
}

export function RegisterOrganizationPage() {
  const [error, setError] = useState(''); const [busy, setBusy] = useState(false);
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const f = new FormData(e.currentTarget); setBusy(true); setError('');
    try {
      const result = await api<{ slug: string }>('/api/organizations/register', 'POST', { companyName: f.get('companyName'), slug: f.get('slug'), login: f.get('login'), password: f.get('password') });
      window.location.assign(`/o/${result.slug}/login`);
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <main className="organization-public"><Link to="/login">Вход в кабинет</Link><h1>Создать кабинет компании</h1>
    <p>Ваша программа, партнёры, материалы и настройки CRM в отдельном рабочем пространстве.</p>
    {error && <Notice>{error}</Notice>}<form onSubmit={submit} className="panel edit-form">
      <label>Название компании<input name="companyName" required maxLength={150} autoComplete="organization" /></label>
      <label>Код компании<input name="slug" required pattern="[a-z][a-z0-9-]{2,47}" minLength={3} maxLength={48} placeholder="my-company" /></label>
      <p className="muted">От 3 до 48 символов: латинские буквы в нижнем регистре, цифры и дефис. Код начинается с буквы и используется в адресе кабинета.</p>
      <label>Логин владельца<input name="login" required minLength={3} maxLength={100} autoComplete="username" /></label>
      <label>Пароль владельца<input name="password" type="password" required minLength={12} maxLength={128} autoComplete="new-password" /></label>
      <button disabled={busy}>{busy ? 'Создаём компанию…' : 'Создать компанию'}</button>
    </form>
  </main>;
}

export function AcceptInvitationPage() {
  const { settings } = useProgram();
  const [token] = useState(() => new URLSearchParams(window.location.hash.slice(1)).get('invite') ?? '');
  const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [done, setDone] = useState(false);
  async function accept(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const f = new FormData(e.currentTarget); setError(''); setBusy(true);
    try { await api('/api/organizations/accept-invitation', 'POST', { token, login: f.get('login'), password: f.get('password') }); setDone(true); window.history.replaceState(null, '', window.location.pathname); }
    catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <main className="organization-public"><h1>Принять приглашение</h1><p>{settings.companyName}</p>
    {!token ? <Notice>Откройте полную ссылку приглашения, полученную от администратора программы.</Notice> : done ? <section className="panel edit-form"><h2>Доступ создан</h2><p>Войдите под новым логином и паролем.</p><Link className="button" to="/login">Войти в кабинет</Link></section>
      : <form className="panel edit-form" onSubmit={accept}>{error && <Notice>{error}</Notice>}<p>Доступ определяется приглашением. Приглашение представителя открывает кабинет его партнёра.</p>
        <label>Ваш логин<input name="login" required minLength={3} maxLength={100} autoComplete="username" /></label><label>Ваш пароль<input name="password" type="password" required minLength={12} maxLength={128} autoComplete="new-password" /></label>
        <button disabled={busy}>{busy ? 'Создаём доступ…' : 'Принять приглашение'}</button>
      </form>}
  </main>;
}

export function OrganizationMembersPage() {
  const company = useLoad<Organization>('/api/organizations/current'); const members = useLoad<OrganizationMember[]>('/api/organizations/members');
  const [invitation, setInvitation] = useState(''); const [expires, setExpires] = useState(''); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [feedback, setFeedback] = useState('');
  async function invite() {
    setBusy(true); setError(''); setFeedback('');
    try { const data = await api<{ token: string; expiresAt: string }>('/api/organizations/invitations', 'POST'); setInvitation(`${window.location.origin}/o/${company.data!.slug}/join#invite=${data.token}`); setExpires(data.expiresAt); }
    catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  async function copy() { try { await navigator.clipboard.writeText(invitation); setFeedback('Ссылка скопирована.'); } catch { setFeedback('Скопируйте ссылку из поля вручную.'); } }
  async function active(member: OrganizationMember) {
    setBusy(true); setError('');
    try { await api(`/api/organizations/members/${member.id}/active`, 'PUT', { isActive: !member.isActive }); members.reload(); }
    catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <div className="organization-members"><PageHeader title="Компания и сотрудники" />
    {(error || company.error || members.error) && <Notice>{error || company.error || members.error}</Notice>}
    {(!company.data || !members.data) && !company.error && !members.error && <Loading />}
    {company.data && <section className="panel workspace-panel"><h2>{company.data.name}</h2><p>Адрес кабинета: <a href={`/o/${company.data.slug}/login`}>{window.location.origin}/o/{company.data.slug}</a></p>
      <p>{company.data.isOwner ? 'Вы владелец компании и управляете доступом сотрудников.' : 'Приглашениями и доступом сотрудников управляет владелец компании.'}</p>
      {company.data.isOwner && <><button onClick={invite} disabled={busy}>Создать приглашение сотрудника</button><p className="muted">Одноразовая ссылка действует 48 часов и предоставляет доступ администратора. Передайте её будущему сотруднику.</p></>}
      {invitation && <div className="invitation-result"><label>Ссылка приглашения<textarea aria-label="Ссылка приглашения" readOnly value={invitation} rows={3} /></label><p>Действует до {new Date(expires).toLocaleString('ru-RU', { timeZone: 'UTC' })} UTC</p><button className="secondary" onClick={copy}>Скопировать приглашение</button>{feedback && <p role="status">{feedback}</p>}</div>}
    </section>}
    <section className="panel workspace-panel"><h2>Сотрудники компании</h2>{members.data?.map(m => <article className="organization-member" key={m.id}><div><strong>{m.login}</strong><p>{m.isOwner ? 'Владелец' : 'Администратор'} · {m.isActive ? 'Активен' : 'Отключён'}</p></div>
      {company.data?.isOwner && !m.isOwner && <button className="secondary" disabled={busy} onClick={() => active(m)}>{m.isActive ? 'Отключить сотрудника' : 'Восстановить доступ'}</button>}
    </article>)}</section>
  </div>;
}
