import { organizationSlug } from './organization';
export type User = { id: number; login: string; role: 'Admin' | 'Partner'; partnerId: number | null };
export type Lead = { id: number; customerName: string; service: string | null; status: string; price: number | null; createdAt: string; updatedAt: string };
export type Page<T> = { items: T[]; totalCount: number; page: number; pageSize: number };
export type LeadMonth = { month: string; leads: number };
export type Dashboard = { partnerName: string; totalLeads: number; activeLeads: number; wonDeals: number; recentLeads: Lead[]; lostDeals: number; conversionRate: number; leadDynamics: LeadMonth[]; lastLeadUpdatedAt: string | null; fetchedAt: string | null; statusCounts: { status: string; count: number; category: string }[]; periodFrom: string | null; periodTo: string | null };
export type Partner = { partnerType?: string | null; category?: string | null; segment?: string | null; cooperationModels?: string[]; id: number; name: string; login: string | null; amoPartnerIdentifier: string; amoTag: string | null; isActive: boolean; userIsActive: boolean | null };
export type KnowledgeCategory = { id: number; name: string; description: string; sortOrder: number; isPublished: boolean };
export type KnowledgeMaterial = { id: number; categoryId: number; categoryName: string; title: string; summary: string; body: string; kind: 'Article' | 'Script' | 'Video' | 'Case'; service: string; scenario: string; tags: string[]; shortScript: string | null; longScript: string | null; sourceUrl: string | null; sortOrder: number; isPublished: boolean; isStartHere: boolean; isFavorite: boolean; updatedAt: string; updatedBy: string | null };
export class ApiError extends Error { constructor(public status: number, message: string) { super(message); } }
export async function api<T>(path: string, method = 'GET', body?: unknown, signal?: AbortSignal): Promise<T> {
  const headers: Record<string, string> = { 'X-Organization-Slug': organizationSlug };
  if (method !== 'GET') {
    const csrf = await fetch('/api/auth/csrf', { credentials: 'same-origin', cache: 'no-store', headers: { 'X-Organization-Slug': organizationSlug }, signal });
    if (!csrf.ok) throw new ApiError(csrf.status, 'Не удалось подготовить запрос. Попробуйте ещё раз.');
    const token: { token: string; headerName: string } = await csrf.json();
    headers[token.headerName] = token.token;
    if (body !== undefined) headers['Content-Type'] = 'application/json';
  }
  const response = await fetch(path, { method, headers, credentials: 'same-origin', cache: 'no-store', body: body === undefined ? undefined : JSON.stringify(body), signal });
  if (!response.ok) {
    if (response.status === 401 && path !== '/api/auth/login' && path !== '/api/auth/me') window.dispatchEvent(new Event('session-expired'));
    const problem = await response.json().catch(() => ({})) as { title?: string; detail?: string; errors?: Record<string, string[]> };
    const defaults: Record<number, string> = { 401: 'Неверный логин или пароль, либо аккаунт отключён.', 403: 'Доступ запрещён.', 404: 'Запись не найдена.', 429: 'Слишком много попыток. Повторите запрос через минуту.', 500: 'Не удалось выполнить запрос. Повторите попытку.' };
    throw new ApiError(response.status, defaults[response.status] ?? (problem.errors ? Object.values(problem.errors).flat().join(' ') : problem.detail ?? problem.title ?? 'Не удалось выполнить запрос.'));
  }
  return response.status === 204 ? undefined as T : await response.json() as T;
}
