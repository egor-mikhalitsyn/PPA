import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router';
import { Building2, Package, Wallet } from 'lucide-react';
import { api } from '../api';
import { type Offering, type ProgramSettings, useProgram } from '../program';
import type { Terms } from '../workspace-api';
import { message, useLoad } from '../shared';
import { Loading, Notice, PageHeader } from '../components/ui';
import { RewardTermsForm, TermsDescription } from '../components/RewardTermsForm';
import './program-builder.css';

export function ProgramBuilderPage() {
  const [params, setParams] = useSearchParams(); const tab = params.get('tab') ?? 'company';
  return <div className="program-builder"><PageHeader eyebrow="Настройки компании" title="Конструктор программы" />
    <p className="intro">Оформление, предложения и вознаграждения под ваш бизнес.</p>
    <nav className="builder-tabs" aria-label="Разделы конструктора">
      <button className={`secondary ${tab === 'company' ? 'selected' : ''}`} aria-current={tab === 'company' ? 'page' : undefined} onClick={() => setParams({ tab: 'company' })}><Building2 size={17} />Компания</button>
      <button className={`secondary ${tab === 'offerings' ? 'selected' : ''}`} aria-current={tab === 'offerings' ? 'page' : undefined} onClick={() => setParams({ tab: 'offerings' })}><Package size={17} />Предложения</button>
      <button className={`secondary ${tab === 'rewards' ? 'selected' : ''}`} aria-current={tab === 'rewards' ? 'page' : undefined} onClick={() => setParams({ tab: 'rewards' })}><Wallet size={17} />Вознаграждения</button>
    </nav>
    {tab === 'offerings' ? <OfferingsEditor /> : tab === 'rewards' ? <DefaultRewards /> : <CompanyEditor />}
  </div>;
}

function CompanyEditor() {
  const config = useLoad<ProgramSettings>('/api/admin/program'); const { reload } = useProgram();
  const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [saved, setSaved] = useState(false);
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const f = new FormData(e.currentTarget); setError(''); setSaved(false); setBusy(true);
    try {
      await api('/api/admin/program', 'PUT', { name: f.get('name'), companyName: f.get('companyName'), description: f.get('description'), websiteUrl: f.get('websiteUrl') || null, supportUrl: f.get('supportUrl') || null, primaryColor: f.get('primaryColor') });
      setSaved(true); config.reload(); reload();
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  if (config.error) return <Notice>{config.error}<button onClick={config.reload}>Повторить</button></Notice>;
  if (!config.data) return <Loading />;
  const s = config.data;
  return <form className="panel edit-form workspace-panel" onSubmit={save} key={JSON.stringify(s)}><h2>Компания и оформление</h2>
    <p className="muted">Название и ссылки используются в кабинете, на странице входа и в материалах для заказчика.</p>
    {error && <Notice>{error}</Notice>}{saved && <p role="status">Настройки программы сохранены.</p>}
    <div className="form-grid">
      <label>Название программы<input name="name" required maxLength={80} defaultValue={s.name} /></label>
      <label>Название компании<input name="companyName" required maxLength={150} defaultValue={s.companyName} /></label>
      <label>Сайт компании<input name="websiteUrl" type="url" maxLength={2000} defaultValue={s.websiteUrl ?? ''} placeholder="https://example.ru" /></label>
      <label>Ссылка для связи<input name="supportUrl" type="url" maxLength={2000} defaultValue={s.supportUrl ?? ''} placeholder="Страница контактов или чат" /></label>
      <label>Основной цвет<input name="primaryColor" type="color" defaultValue={s.primaryColor} /></label>
    </div>
    <label>Описание программы<textarea name="description" required rows={3} maxLength={1000} defaultValue={s.description} /></label>
    <p className="muted">Выберите тёмный основной цвет: на кнопках используется белый текст.</p>
    <button disabled={busy}>{busy ? 'Сохраняем…' : 'Сохранить настройки'}</button>
  </form>;
}

const blank: Offering = { id: 0, code: '', name: '', description: '', audience: '', questions: [], sortOrder: 0, isActive: true };
function OfferingsEditor() {
  const catalog = useLoad<Offering[]>('/api/admin/program/offerings'); const [editing, setEditing] = useState<Offering>(blank);
  const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [saved, setSaved] = useState(false);
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const f = new FormData(e.currentTarget); setError(''); setSaved(false); setBusy(true);
    try {
      await api('/api/admin/program/offerings' + (editing.id ? '/' + editing.id : ''), editing.id ? 'PUT' : 'POST', {
        code: f.get('code'), name: f.get('name'), description: f.get('description'), audience: f.get('audience'),
        questions: String(f.get('questions')).split('\n').map(q => q.trim()).filter(Boolean), sortOrder: Number(f.get('sortOrder')), isActive: f.get('isActive') === 'on',
      });
      catalog.reload(); setEditing(blank); setSaved(true);
    } catch (e) { setError(message(e)); } finally { setBusy(false); }
  }
  return <>
    <section className="panel workspace-panel"><h2>Ваши предложения</h2><p>Добавляйте услуги, товары, тарифы или продукты. Активные предложения доступны партнёру в каталоге.</p>
      {catalog.error && <Notice>{catalog.error}<button onClick={catalog.reload}>Повторить</button></Notice>}
      {!catalog.data && !catalog.error && <Loading />}{catalog.data?.length === 0 && <p className="muted">Каталог пуст. Добавьте первое предложение для вашего бизнеса.</p>}
      <div className="offering-list">{catalog.data?.map(o => <button key={o.id} className="secondary" onClick={() => { setEditing(o); setError(''); setSaved(false); }}>
        <strong>{o.name}</strong><span>{o.code} · {o.isActive ? 'Активно' : 'В архиве'}</span><span>Редактировать</span>
      </button>)}</div>
    </section>
    {saved && <p role="status">Предложение сохранено.</p>}{error && <Notice>{error}</Notice>}
    <form className="panel edit-form workspace-panel" key={editing.id} onSubmit={save}><h2>{editing.id ? 'Редактирование предложения' : 'Новое предложение'}</h2>
      <div className="form-grid"><label>Название предложения<input name="name" required maxLength={150} defaultValue={editing.name} /></label>
        <label>Значение в CRM и материалах<input name="code" required maxLength={100} defaultValue={editing.code} readOnly={!!editing.id} /></label></div>
      <p className="muted">Укажите точное значение поля услуги в amoCRM. Оно связывает сделки, материалы и правила вознаграждения; после создания его нельзя изменить.</p>
      <label>Описание предложения<textarea name="description" required rows={3} maxLength={2000} defaultValue={editing.description} /></label>
      <label>Кому подходит<textarea name="audience" rows={2} maxLength={1000} defaultValue={editing.audience} /></label>
      <label>Что уточнить у клиента — по одному вопросу в строке<textarea name="questions" rows={5} maxLength={4514} defaultValue={editing.questions.join('\n')} /></label>
      <label>Порядок отображения<input name="sortOrder" type="number" min={0} max={10000} defaultValue={editing.sortOrder} required /></label>
      <label className="knowledge-checkbox"><input name="isActive" type="checkbox" defaultChecked={editing.isActive} />Показывать партнёрам</label>
      <p className="muted">Снятие с показа убирает предложение из каталога. История сделок и действующие условия вознаграждения сохраняются.</p>
      <div className="workspace-actions"><button disabled={busy}>Сохранить предложение</button>{editing.id !== 0 && <button type="button" className="secondary" onClick={() => setEditing(blank)}>Новое предложение</button>}</div>
    </form>
    <p><Link to="/admin/knowledge">Подготовить обучающие материалы</Link> · <Link to="/admin/resources">Материалы для заказчика</Link></p>
  </>;
}

function DefaultRewards() {
  const rules = useLoad<Terms[]>('/api/admin/program/reward-rules');
  return <><section className="panel workspace-panel"><h2>Правила программы</h2>
    <p>Начисления рассчитываются по подтверждённым оплатам в amoCRM. Перевод денег отмечает администратор.</p>
    <p>Приоритет: индивидуальное правило для предложения, индивидуальное общее правило, правило программы для предложения, общее правило программы. Внутри каждого уровня используется версия на дату оплаты.</p>
    <p><Link to="/admin/workspace">Настроить индивидуальные условия партнёра</Link></p>
    {rules.error && <Notice>{rules.error}<button onClick={rules.reload}>Повторить</button></Notice>}
    {!rules.data && !rules.error && <Loading />}{rules.data?.length === 0 && <p className="muted">Правила программы ещё не заданы. Добавьте общее правило или условия для отдельного предложения.</p>}
    {rules.data?.map(t => <TermsDescription key={t.id} terms={t} />)}
  </section><RewardTermsForm general endpoint="/api/admin/program/reward-rules" onSaved={rules.reload} /></>;
}
