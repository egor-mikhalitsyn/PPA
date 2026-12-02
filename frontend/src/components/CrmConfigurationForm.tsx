import { useState, type FormEvent } from 'react';
import { api } from '../api';
import { message, useLoad } from '../shared';
import { Loading, Notice } from './ui';

type Configuration = { useMock: boolean; identificationMode: 'CustomField' | 'Tag'; baseUrl: string; clientId: string; hasClientSecret: boolean;
  redirectUri: string; partnerFieldId: number; serviceFieldId: number; customerNameFieldId: number; paymentRecordsFieldId: number;
  paymentAmountFieldId: number; paymentDateFieldId: number; paymentReferenceFieldId: number; pollIntervalSeconds: number };
export function CrmConfigurationForm({ onSaved }: { onSaved: () => void }) {
  const config = useLoad<Configuration>('/api/admin/integration/configuration'); const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [saved, setSaved] = useState(false); const [open, setOpen] = useState(false);
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const form = e.currentTarget; const data = new FormData(form); setError(''); setSaved(false); setBusy(true);
    const number = (name: string) => Number(data.get(name) || 0);
    try {
      await api('/api/admin/integration/configuration', 'PUT', { useMock: data.get('useMock') === 'on', identificationMode: data.get('identificationMode'),
        baseUrl: data.get('baseUrl'), clientId: data.get('clientId'), clientSecret: data.get('clientSecret') || null, redirectUri: data.get('redirectUri'),
        partnerFieldId: number('partnerFieldId'), serviceFieldId: number('serviceFieldId'), customerNameFieldId: number('customerNameFieldId'),
        paymentRecordsFieldId: number('paymentRecordsFieldId'), paymentAmountFieldId: number('paymentAmountFieldId'), paymentDateFieldId: number('paymentDateFieldId'),
        paymentReferenceFieldId: number('paymentReferenceFieldId'), pollIntervalSeconds: number('pollIntervalSeconds') });
      form.querySelector<HTMLInputElement>('[name=clientSecret]')!.value = ''; setSaved(true); config.reload(); onSaved();
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  if (config.error) return <Notice>{config.error}<button onClick={config.reload}>Повторить</button></Notice>;
  if (!config.data) return <Loading />;
  const s = config.data;
  const fields = [['partnerFieldId', 'ID поля партнёра'], ['serviceFieldId', 'ID поля предложения'], ['customerNameFieldId', 'ID поля заказчика'],
    ['paymentRecordsFieldId', 'ID поля списка подтверждённых оплат'], ['paymentAmountFieldId', 'ID поля суммы оплаты'], ['paymentDateFieldId', 'ID поля даты оплаты'], ['paymentReferenceFieldId', 'ID поля номера оплаты']] as const;
  return <details className="panel workspace-panel crm-configuration" open={open} onToggle={e => setOpen(e.currentTarget.open)}><summary>Настройки подключения этой компании</summary><form className="edit-form" key={JSON.stringify(s)} onSubmit={save}>
    <p>Подключение используется только в текущей компании. При смене аккаунта или реквизитов интеграции потребуется заново ввести код авторизации.</p>
    {error && <Notice>{error}</Notice>}{saved && <p role="status">Настройки подключения сохранены.</p>}
    <label className="knowledge-checkbox"><input type="checkbox" name="useMock" defaultChecked={s.useMock} />Демонстрационные сделки</label>
    <div className="form-grid"><label>Адрес аккаунта amoCRM<input type="url" name="baseUrl" maxLength={200} defaultValue={s.baseUrl} placeholder="https://company.amocrm.ru" /></label>
      <label>Client ID<input name="clientId" maxLength={200} defaultValue={s.clientId} /></label>
      <label>Client Secret<input type="password" name="clientSecret" maxLength={2048} autoComplete="new-password" placeholder={s.hasClientSecret ? 'Сохранён. Оставьте пустым, чтобы сохранить.' : 'Секрет интеграции'} /></label>
      <label>Redirect URI<input type="url" name="redirectUri" maxLength={2000} defaultValue={s.redirectUri} /></label>
      <label>Привязка партнёра<select name="identificationMode" aria-label="Привязка партнёра" defaultValue={s.identificationMode}><option value="CustomField">По полю сделки</option><option value="Tag">По тегу</option></select></label>
      <label>Интервал обновления, секунд<input name="pollIntervalSeconds" type="number" required min={60} max={86400} defaultValue={s.pollIntervalSeconds} /></label>
      {fields.map(([key, label]) => <label key={key}>{label}<input name={key} type="number" min={0} max={Number.MAX_SAFE_INTEGER} defaultValue={s[key]} /></label>)}
    </div><p className="muted">Для оплат укажите либо поле со списком оплат, либо все три отдельных поля. Ноль означает, что поле не используется.</p>
    <button disabled={busy}>{busy ? 'Сохраняем…' : 'Сохранить подключение'}</button>
  </form></details>;
}
