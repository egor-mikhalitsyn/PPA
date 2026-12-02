import { useState } from 'react';
import { api } from '../api';
import { organizationSlug } from '../organization';
import { message, useLoad } from '../shared';
import { Notice, Loading } from './ui';

type Member = { id: number; login: string; isActive: boolean };
export function PartnerMembers({ partnerId }: { partnerId: number }) {
  const members = useLoad<Member[]>(`/api/admin/partners/${partnerId}/members`);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [invite, setInvite] = useState<{ token: string; expiresAt: string } | null>(null);
  async function createInvite() {
    setBusy(true); setError('');
    try { setInvite(await api(`/api/admin/partners/${partnerId}/invitations`, 'POST')); }
    catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  async function toggle(member: Member) {
    setBusy(true); setError('');
    try {
      await api(`/api/admin/partners/${partnerId}/members/${member.id}/active`, 'PUT', { isActive: !member.isActive });
      members.reload();
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <section className="panel edit-form"><h2>Представители партнёра</h2>
    <p>Приглашение создаёт доступ только к этому партнёру. Ссылка действует два дня и используется один раз.</p>
    {(error || members.error) && <Notice>{error || members.error}<button onClick={members.reload}>Повторить</button></Notice>}
    {!members.data && !members.error && <Loading />}
    {members.data?.length === 0 && <p>Представителей пока нет.</p>}
    {members.data?.map(m => <div key={m.id}><strong>{m.login}</strong> · {m.isActive ? 'Доступен' : 'Доступ отозван'} <button className="secondary" disabled={busy} onClick={() => toggle(m)}>{m.isActive ? 'Отозвать доступ' : 'Восстановить доступ'}</button></div>)}
    <button disabled={busy} onClick={createInvite}>Пригласить представителя</button>
    {invite && <div role="status"><label>Ссылка приглашения<input readOnly value={`${window.location.origin}/o/${organizationSlug}/join#invite=${invite.token}`} onFocus={e => e.currentTarget.select()} /></label><p>Действует до {new Date(invite.expiresAt).toLocaleString('ru-RU')}. Передайте ссылку представителю.</p></div>}
  </section>;
}
