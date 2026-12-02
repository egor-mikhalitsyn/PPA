import { useState, type FormEvent } from 'react';
import { api } from '../api';
import { type Offering } from '../program';
import { message, money, useLoad } from '../shared';
import { Notice } from './ui';
import type { Terms } from '../workspace-api';

export function TermsDescription({ terms }: { terms: Terms }) {
  return <div className="terms-version"><strong>
    С {terms.effectiveFrom.split('-').reverse().join('.')} · {terms.calculation === 'Fixed' ? money(terms.fixedAmount) : `${terms.percent}%`}
    {' · '}{terms.model === 'OneTime' ? 'Однократно по первой учтённой оплате' : 'С каждой учтённой оплаты'}
  </strong><p className="muted">{terms.isDefault ? 'Общие условия программы' : 'Индивидуальные условия'} · {terms.service || 'Все предложения'}</p><p className="preserve-text">{terms.description}</p></div>;
}
export function RewardTermsForm({ endpoint, onSaved, general = false }: { endpoint: string; onSaved: () => void; general?: boolean }) {
  const offerings = useLoad<Offering[]>('/api/admin/program/offerings');
  const [calculation, setCalculation] = useState('Percent'); const [busy, setBusy] = useState(false);
  const [error, setError] = useState(''); const [saved, setSaved] = useState(false);
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const form = e.currentTarget; const f = new FormData(form); setBusy(true); setError(''); setSaved(false);
    try {
      await api(endpoint, 'POST', { effectiveFrom: f.get('effectiveFrom'), service: f.get('service'), model: f.get('model'), calculation,
        percent: calculation === 'Percent' ? Number(f.get('percent')) : 0, fixedAmount: calculation === 'Fixed' ? Number(f.get('fixedAmount')) : 0, description: f.get('description') });
      setSaved(true); form.reset(); setCalculation('Percent'); onSaved();
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <form className="panel edit-form workspace-panel reward-rule-form" onSubmit={submit}>
    <h2>{general ? 'Новое общее правило вознаграждения' : 'Новая версия индивидуальных условий'}</h2>
    <p className="muted">Правило действует для оплат с указанной даты. Уже рассчитанные начисления сохраняют свои суммы.</p>
    {error && <Notice>{error}</Notice>}{offerings.error && <Notice>{offerings.error}</Notice>}{saved && <p role="status">Правило сохранено.</p>}
    <div className="form-grid">
      <label>Действуют с<input type="date" name="effectiveFrom" required /></label>
      <label>Предложение<select aria-label="Предложение" name="service" defaultValue=""><option value="">Все предложения</option>{offerings.data?.map(o => <option key={o.id} value={o.code}>{o.name}{!o.isActive ? ' (в архиве)' : ''}</option>)}</select></label>
      <label>Способ расчёта<select aria-label="Способ расчёта" value={calculation} onChange={e => setCalculation(e.target.value)}><option value="Percent">Процент от оплаты клиента</option><option value="Fixed">Фиксированная сумма</option></select></label>
      {calculation === 'Percent' ? <label>Процент вознаграждения<input type="number" name="percent" min="0.01" max="100" step="0.01" required /></label>
        : <label>Сумма вознаграждения, ₽<input type="number" name="fixedAmount" min="0.01" max="1000000000" step="0.01" required /></label>}
      <label>Периодичность<select aria-label="Периодичность" name="model"><option value="Recurring">С каждой подтверждённой оплаты</option><option value="OneTime">Однократно по первой учтённой оплате</option></select></label>
    </div>
    <label>Описание условий<textarea name="description" required rows={3} maxLength={2000} /></label>
    <button disabled={busy}>{busy ? 'Сохраняем…' : 'Сохранить правило'}</button>
  </form>;
}
