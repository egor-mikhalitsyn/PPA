import { useEffect, useState } from 'react';
import { api } from './api';
export const message = (error: unknown) => error instanceof Error ? error.message : 'Не удалось выполнить запрос.';
export const date = (value: string) => new Intl.DateTimeFormat('ru-RU', { timeZone: 'UTC' }).format(new Date(value));
export const money = (value: number | null) => value === null ? '—' : new Intl.NumberFormat('ru-RU', { style: 'currency', currency: 'RUB', maximumFractionDigits: 0 }).format(value);
export const percent = (value: number) => new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 }).format(value) + '%';
export function useLoad<T>(path: string | null) {
  const [data, setData] = useState<T>(); const [error, setError] = useState(''); const [version, setVersion] = useState(0);
  useEffect(() => {
    const controller = new AbortController(); setData(undefined); setError('');
    if (!path) return () => controller.abort();
    api<T>(path, 'GET', undefined, controller.signal).then(setData).catch(e => { if (!controller.signal.aborted) setError(message(e)); });
    return () => controller.abort();
  }, [path, version]);
  return { data, error, reload: () => setVersion(v => v + 1) };
}
