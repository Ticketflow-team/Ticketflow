import type { User } from 'oidc-client-ts';

export type UserRole = 'customer' | 'client' | 'organizer' | 'admin' | 'controller';

const VALID_ROLES: UserRole[] = ['customer', 'client', 'organizer', 'admin', 'controller'];

function decodeJwtPayload(token: string | undefined): Record<string, unknown> | null {
  if (!token) return null;
  const parts = token.split('.');
  if (parts.length < 2) return null;
  try {
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
    const json = atob(padded);
    return JSON.parse(json) as Record<string, unknown>;
  } catch {
    return null;
  }
}

export function extractRoles(user: User | null): UserRole[] {
  if (!user) return [];

  const collected = new Set<string>();

  const profile = user.profile as Record<string, unknown> | undefined;
  const profileRealmAccess = profile?.['realm_access'] as { roles?: string[] } | undefined;
  for (const r of profileRealmAccess?.roles ?? []) {
    collected.add(r);
  }

  // Keycloak puts realm_access.roles in access_token by default (not always in id_token)
  const accessPayload = decodeJwtPayload(user.access_token);
  const accessRealmAccess = accessPayload?.['realm_access'] as { roles?: string[] } | undefined;
  for (const r of accessRealmAccess?.roles ?? []) {
    collected.add(r);
  }

  return Array.from(collected).filter((r): r is UserRole => VALID_ROLES.includes(r as UserRole));
}

export function getHomeRouteForRoles(roles: UserRole[]): string {
  if (roles.includes('admin')) return '/admin';
  if (roles.includes('organizer')) return '/organizer';
  return '/dashboard';
}
