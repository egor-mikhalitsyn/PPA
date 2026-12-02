import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { Link } from 'react-router';
import { ChevronRight, MoreVertical } from 'lucide-react';

export function RowActions({ label, actions }: { label: string; actions: { label: string; to: string }[] }) {
  const button = useRef<HTMLButtonElement>(null); const menu = useRef<HTMLDivElement>(null);
  const [position, setPosition] = useState<{ top: number; left: number } | null>(null);
  useEffect(() => {
    if (!position) return;
    menu.current?.querySelector('a')?.focus({ preventScroll: true });
    const close = (e: Event) => {
      const target = e.target instanceof Node ? e.target : null;
      if (!target || (!menu.current?.contains(target) && !button.current?.contains(target))) setPosition(null);
    };
    const key = (e: KeyboardEvent) => { if (e.key === 'Escape') { setPosition(null); button.current?.focus(); } };
    const reposition = () => {
      const rect = button.current?.getBoundingClientRect();
      if (!rect || rect.bottom < 0 || rect.top > window.innerHeight) { setPosition(null); return; }
      const next = { top: Math.min(rect.bottom + 4, window.innerHeight - actions.length * 36 - 20), left: Math.max(8, Math.min(rect.right - 180, window.innerWidth - 188)) };
      setPosition(current => current && (current.top !== next.top || current.left !== next.left) ? next : current);
    };
    document.addEventListener('pointerdown', close); document.addEventListener('keydown', key);
    window.addEventListener('resize', reposition); window.addEventListener('scroll', reposition, true);
    return () => { document.removeEventListener('pointerdown', close); document.removeEventListener('keydown', key); window.removeEventListener('resize', reposition); window.removeEventListener('scroll', reposition, true); };
  }, [position]);
  return <><button ref={button} type="button" className="icon-button" aria-label={label} aria-expanded={!!position} onClick={() => {
    if (position) { setPosition(null); return; }
    const rect = button.current!.getBoundingClientRect();
    setPosition({ top: Math.min(rect.bottom + 4, window.innerHeight - actions.length * 36 - 20), left: Math.max(8, Math.min(rect.right - 180, window.innerWidth - 188)) });
  }}><MoreVertical size={16} /></button>{position && createPortal(<div ref={menu} className="row-actions-menu" style={position}>{actions.map(action => <Link key={action.to} to={action.to} onClick={() => setPosition(null)}>{action.label}<ChevronRight size={14} /></Link>)}</div>, document.body)}</>;
}
