import { useId } from 'react';
import { type Offering } from '../program';
import { useLoad } from '../shared';

export function OfferingField({ value, defaultValue, onChange }: { value?: string; defaultValue?: string; onChange?: (value: string) => void }) {
  const id = useId(); const offerings = useLoad<Offering[]>('/api/admin/program/offerings');
  return <label>Предложение<input name="service" list={id} value={value} defaultValue={defaultValue} onChange={onChange ? e => onChange(e.target.value) : undefined} maxLength={100} placeholder="Значение из каталога программы" />
    <datalist id={id}>{offerings.data?.map(o => <option key={o.id} value={o.code}>{o.name}</option>)}</datalist>
  </label>;
}
