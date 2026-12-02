import { useState, type FormEvent } from 'react';
import { api } from '../api';
import { message, useLoad } from '../shared';
import { Loading, Notice } from './ui';

type Contact = { id: number; name: string; position: string | null; phone: string | null; email: string | null; isArchived: boolean; revision: number };
type Candidate = { id: number; login: string; isActive: boolean };
type Change = { id: number; previousLogin: string | null; newLogin: string | null; actorLogin: string; occurredAt: string };
type Assignment = { userId: number | null; login: string | null; isActive: boolean | null; revision: number; history: Change[] };

export function PartnerContacts({ partnerId }: { partnerId: number }) {
  const contacts = useLoad<Contact[]>(`/api/admin/partners/${partnerId}/contacts`);
  const [editing, setEditing] = useState<Contact | null>(null);
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [feedback, setFeedback] = useState('');
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    setBusy(true); setError(''); setFeedback('');
    try {
      await api(`/api/admin/partners/${partnerId}/contacts${editing ? '/' + editing.id : ''}`, editing ? 'PUT' : 'POST',
        { name: f.get('name'), position: f.get('position') || null, phone: f.get('phone') || null,
          email: f.get('email') || null, isArchived: f.has('isArchived'), revision: editing?.revision ?? 0 });
      setOpen(false); setEditing(null); contacts.reload(); setFeedback('Контакт сохранён.');
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <section className="panel edit-form"><h2>Контакты партнёра</h2>
    <p>Только для KeyCraft. Контакт не создаёт учётную запись и не предоставляет доступ к кабинету.</p>
    {(contacts.error || error) && <Notice>{error || contacts.error}<button disabled={busy} onClick={contacts.reload}>Обновить список</button></Notice>}
    {feedback && <p role="status">{feedback}</p>}
    {!contacts.data && !contacts.error && <Loading />}
    {contacts.data?.length === 0 && <p>Контакты пока не добавлены.</p>}
    {contacts.data?.map(c => <article key={c.id}><h3>{c.name}</h3>
      <p>{c.position || 'Должность не указана'} · {c.isArchived ? 'В архиве' : 'Действующий контакт'}</p>
      <p>Телефон — {c.phone || 'не указан'}. Почта — {c.email || 'не указана'}.</p>
      <button className="secondary" disabled={busy} onClick={() => { setEditing(c); setOpen(true); setError(''); setFeedback(''); }}>Изменить контакт {c.name}</button>
    </article>)}
    {!open && <button onClick={() => { setEditing(null); setOpen(true); setFeedback(''); }}>Добавить контакт</button>}
    {open && <form onSubmit={save} key={editing ? `${editing.id}-${editing.revision}` : 'new'}>
      <h3>{editing ? 'Изменить контакт' : 'Новый контакт'}</h3>
      <div className="form-grid">
        <label>Имя контакта<input name="name" required maxLength={200} defaultValue={editing?.name ?? ''} /></label>
        <label>Должность<input name="position" maxLength={200} defaultValue={editing?.position ?? ''} /></label>
        <label>Телефон контакта<input name="phone" type="tel" maxLength={50} defaultValue={editing?.phone ?? ''} /></label>
        <label>Почта контакта<input name="email" type="email" maxLength={254} defaultValue={editing?.email ?? ''} /></label>
      </div>
      {editing && <label className="knowledge-checkbox"><input type="checkbox" name="isArchived" defaultChecked={editing.isArchived} />В архиве</label>}
      <button disabled={busy}>Сохранить контакт</button>{' '}
      <button className="secondary" type="button" disabled={busy} onClick={() => { setOpen(false); setError(''); }}>Отмена</button>
    </form>}
  </section>;
}

export function PartnerAssignment({ partnerId }: { partnerId: number }) {
  const assignment = useLoad<Assignment>(`/api/admin/partners/${partnerId}/assignment`);
  const candidates = useLoad<Candidate[]>('/api/admin/partners/manager-candidates');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [feedback, setFeedback] = useState('');
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const value = new FormData(e.currentTarget).get('userId');
    setBusy(true); setError(''); setFeedback('');
    try {
      await api(`/api/admin/partners/${partnerId}/assignment`, 'PUT', { userId: value ? Number(value) : null, revision: assignment.data!.revision });
      assignment.reload(); setFeedback('Ответственный сохранён.');
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <section className="panel edit-form"><h2>Ответственный сотрудник</h2>
    <p>Только для KeyCraft. Выберите активного сотрудника программы. Каждая смена сохраняется в истории.</p>
    {(error || assignment.error || candidates.error) && <Notice>{error || assignment.error || candidates.error}
      <button disabled={busy} onClick={() => { assignment.reload(); candidates.reload(); }}>Обновить данные</button></Notice>}
    {feedback && <p role="status">{feedback}</p>}
    {!assignment.data && !assignment.error && <Loading />}
    {assignment.data && <><p>Текущий ответственный — {assignment.data.login ?? 'не назначен'}{assignment.data.isActive === false ? ' (доступ сотрудника отключён)' : ''}.</p>
      {candidates.data && <form onSubmit={save} key={assignment.data.revision}>
        <label>Ответственный менеджер<select name="userId" defaultValue={assignment.data.userId ?? ''}>
          <option value="">Не назначен</option>
          {assignment.data.userId && !candidates.data.some(c => c.id === assignment.data!.userId) &&
            <option value={assignment.data.userId} disabled>{assignment.data.login} (недоступен)</option>}
          {candidates.data.map(c => <option key={c.id} value={c.id}>{c.login}</option>)}
        </select></label>
        <button disabled={busy}>Назначить ответственного</button>
      </form>}
      <h3>История назначений</h3>
      {assignment.data.history.length === 0 && <p>Назначений пока не было.</p>}
      <ol>{assignment.data.history.map(c => <li key={c.id}>
        {c.previousLogin ?? 'Не назначен'} → {c.newLogin ?? 'Не назначен'}.
        {' '}Изменил {c.actorLogin}, {new Date(c.occurredAt).toLocaleString('ru-RU')}.
      </li>)}</ol>
    </>}
  </section>;
}
