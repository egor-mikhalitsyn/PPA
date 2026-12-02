import { organizationPath, organizationBasePath } from '../organization';
import { useState } from 'react';
import { Link } from 'react-router';
import { type Offering } from '../program';
import { type KnowledgeMaterial, type Page } from '../api';
import type { ClientResource } from '../workspace-api';
import { useLoad } from '../shared';
import { Loading, Notice, PageHeader } from '../components/ui';

export function OfferingCatalogPage() {
  const catalog = useLoad<Offering[]>('/api/program/offerings'); const [selected, setSelected] = useState<number | null>(null);
  const offering = catalog.data?.find(o => o.id === selected);
  const guides = useLoad<Page<KnowledgeMaterial>>(offering ? `/api/knowledge?service=${encodeURIComponent(offering.code)}&pageSize=100` : null);
  const resources = useLoad<ClientResource[]>(offering ? '/api/workspace/resources' : null);
  return <div className="offering-catalog"><PageHeader title="Каталог предложений" /><p className="intro">Выберите предложение, изучите условия и подготовьтесь к разговору с клиентом.</p>
    {catalog.error && <Notice>{catalog.error}<button onClick={catalog.reload}>Повторить</button></Notice>}{!catalog.data && !catalog.error && <Loading />}
    {catalog.data?.length === 0 && <section className="panel empty"><h2>Предложения ещё не опубликованы</h2><p>Администратор подготовит каталог. Уточнить доступные продукты и услуги можно у менеджера.</p><Link className="button secondary" to="/manager">Мой менеджер</Link></section>}
    <div className="knowledge-grid">{catalog.data?.map(o => <article key={o.id} className="panel knowledge-card"><h2>{o.name}</h2><p>{o.description}</p><button className={selected === o.id ? 'secondary selected' : 'secondary'} aria-expanded={selected === o.id} onClick={() => setSelected(selected === o.id ? null : o.id)}>Подробнее о предложении</button></article>)}</div>
    {offering && <section className="panel workspace-panel offering-details"><h2>{offering.name}</h2><p className="preserve-text">{offering.description}</p>
      {offering.audience && <><h3>Кому подходит</h3><p className="preserve-text">{offering.audience}</p></>}
      {offering.questions.length > 0 && <><h3>Что уточнить у клиента</h3><ul>{offering.questions.map(q => <li key={q}>{q}</li>)}</ul></>}
      {(guides.error || resources.error) && <Notice>{guides.error || resources.error}</Notice>}
      {!guides.data && !guides.error && <Loading />}<h3>Обучающие материалы</h3>{guides.data?.items.map(m => <p key={m.id}><Link to={`/knowledge/${m.id}`}>{m.title}</Link></p>)}
      {guides.data?.items.length === 0 && <p className="muted">Материалы для этого предложения ещё не опубликованы.</p>}
      {resources.data?.some(r => r.service === offering.code) && <><h3>Материалы для заказчика</h3>{resources.data.filter(r => r.service === offering.code).map(r => <p key={r.id}><a href={organizationPath(`/materials/${r.shareKey}`)} target="_blank" rel="noopener noreferrer">{r.title}</a></p>)}</>}
      <div className="workspace-actions"><Link className="button secondary" to="/rewards">Условия вознаграждения</Link><Link className="button" to="/manager">Обсудить с менеджером</Link></div>
    </section>}
  </div>;
}
