import { createContext, useContext, useEffect, type ReactNode } from 'react';
import { useLoad } from './shared';

export type ProgramSettings = { name: string; companyName: string; description: string; websiteUrl: string | null; supportUrl: string | null; primaryColor: string };
export type Offering = { id: number; code: string; name: string; description: string; audience: string; questions: string[]; sortOrder: number; isActive: boolean };
const defaults: ProgramSettings = { name: 'Партнёрский портал', companyName: 'Компания', description: 'Приводите клиентов и отслеживайте результаты сотрудничества.', websiteUrl: null, supportUrl: null, primaryColor: '#1261ff' };
const Program = createContext({ settings: defaults, reload: () => {} });
export const useProgram = () => useContext(Program);
export function ProgramProvider({ children }: { children: ReactNode }) {
  const config = useLoad<ProgramSettings>('/api/public/program');
  const settings = config.data ?? defaults;
  useEffect(() => {
    document.title = settings.name;
    document.documentElement.style.setProperty('--blue', settings.primaryColor);
    document.documentElement.style.setProperty('--blue-hover', `color-mix(in srgb, ${settings.primaryColor}, black 12%)`);
  }, [settings.name, settings.primaryColor]);
  return <Program.Provider value={{ settings, reload: config.reload }}>{children}</Program.Provider>;
}
