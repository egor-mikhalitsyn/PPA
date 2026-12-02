const match = /^\/o\/([a-z][a-z0-9-]{2,47})(?=\/|$)/.exec(window.location.pathname);
export const organizationSlug = match?.[1] ?? 'default';
export const organizationBasePath = match ? `/o/${organizationSlug}` : '';
export const organizationPath = (path: string) => organizationBasePath + path;
export type Organization = { id: number; slug: string; name: string; isOwner: boolean };
export type OrganizationMember = { id: number; login: string; isActive: boolean; isOwner: boolean };
