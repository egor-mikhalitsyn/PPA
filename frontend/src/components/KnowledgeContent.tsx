import { useState } from 'react';
import { Copy, ExternalLink } from 'lucide-react';
import type { KnowledgeMaterial } from '../api';

export const materialKinds = { Article: 'Гайд', Script: 'Скрипт', Video: 'Видео', Case: 'Кейс' };
export function safeResource(url: string | null) {
  if (!url) return null;
  try { const parsed = new URL(url); return ['https:', 'http:'].includes(parsed.protocol) && !parsed.username && !parsed.password ? parsed.href : null; } catch { return null; }
}
function blocks(body: string) { return body.replace(/\r/g, '').split(/\n\s*\n/).filter(Boolean); }
export function KnowledgeContent({ material }: { material: Pick<KnowledgeMaterial, 'body' | 'kind' | 'shortScript' | 'longScript' | 'sourceUrl'> }) {
  const content = blocks(material.body); const headings = content.map((b, i) => ({ text: b.split('\n')[0].replace(/^##\s+/, ''), index: i })).filter(h => content[h.index].startsWith('## '));
  const source = safeResource(material.sourceUrl);
  return <><div className="article-layout">{headings.length > 1 && <aside className="article-toc"><strong>В этом материале</strong>{headings.map(h => <a href={`#section-${h.index}`} key={h.index}>{h.text}</a>)}</aside>}<div className="article-body">{content.map((block, i) => {
    const lines = block.split('\n'); const heading = lines[0].startsWith('## '); const text = heading ? lines.slice(1) : lines;
    return <div key={i}>{heading && <h2 id={`section-${i}`}>{lines[0].slice(3)}</h2>}{text.length > 0 && (text.every(l => l.startsWith('- ')) ? <ul>{text.map((l, j) => <li key={j}>{l.slice(2)}</li>)}</ul> : <p>{text.join('\n')}</p>)}</div>;
  })}{source && <a className="button secondary resource-link" href={source} target="_blank" rel="noopener noreferrer"><ExternalLink size={15} />{material.kind === 'Case' ? 'Посмотреть кейсы' : material.kind === 'Video' ? 'Открыть обучение' : 'Официальный источник'}</a>}</div></div>{material.kind === 'Script' && <ScriptComposer short={material.shortScript ?? ''} long={material.longScript ?? ''} />}</>;
}
function ScriptComposer({ short, long }: { short: string; long: string }) {
  const [version, setVersion] = useState<'short' | 'long'>('short'); const [fields, setFields] = useState<Record<string, string>>({}); const [status, setStatus] = useState('');
  const names = [...new Set(Array.from((short + '\n' + long).matchAll(/\[([^\]\n]+)\]/g), m => m[1]))];
  const template = version === 'short' ? short : long;
  const text = template.replace(/\[([^\]\n]+)\]/g, (match, name: string) => fields[name]?.trim() || match);
  async function copy() { try { await navigator.clipboard.writeText(text); setStatus('Скопировано'); } catch { setStatus('Копирование недоступно. Выделите текст сообщения и скопируйте вручную.'); } }
  return <section className="script-composer"><div className="panel-heading"><h2>Подготовьте сообщение</h2><div className="knowledge-tabs"><button className={version === 'short' ? 'selected secondary' : 'secondary'} onClick={() => { setVersion('short'); setStatus(''); }}>Короткий</button><button className={version === 'long' ? 'selected secondary' : 'secondary'} onClick={() => { setVersion('long'); setStatus(''); }}>Развёрнутый</button></div></div><div className="script-fields">{names.map(name => <label key={name}>{name}<input aria-label={`Подстановка: ${name}`} maxLength={500} placeholder={name === 'Имя' ? 'Например, Алексей' : name === 'Сайт' ? 'https://example.ru' : 'Что хочет решить клиент'} value={fields[name] ?? ''} onChange={e => { setFields({ ...fields, [name]: e.target.value }); setStatus(''); }} /></label>)}</div><p className="muted">Незаполненные поля останутся в сообщении в квадратных скобках.</p><textarea className="script-preview" aria-label="Готовое сообщение" readOnly value={text} rows={6} /><div className="script-actions"><button onClick={copy}><Copy size={15} />Скопировать</button><span role="status">{status}</span></div></section>;
}
