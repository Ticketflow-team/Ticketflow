import type { Role, User } from '../types';

export const ALL_ROLES: Role[] = ['customer', 'organizer', 'admin', 'controller'];

export const ROLE_HOME: Record<Role, string> = {
  customer: '/dashboard',
  organizer: '/organizer',
  admin: '/admin',
  controller: '/tickets/validate',
};

export const ROLE_LABEL: Record<Role, string> = {
  customer: 'Customer',
  organizer: 'Organizer',
  admin: 'Administrator',
  controller: 'Gate controller',
};

/** The most privileged role the user holds. */
export function primaryRole(user: User | null): Role {
  if (!user?.roles || user.roles.length === 0) return 'customer';
  const order: Role[] = ['admin', 'organizer', 'controller', 'customer'];
  return order.find((role) => user.roles?.includes(role)) ?? 'customer';
}

export function homeRouteFor(user: User | null): string {
  return ROLE_HOME[primaryRole(user)];
}

export function canAccess(user: User | null, allowed: Role[]): boolean {
  if (!user) return false;
  const roles: Role[] = user.roles && user.roles.length > 0 ? user.roles : ['customer'];
  return roles.some((role) => allowed.includes(role));
}

/** Demo accounts used by the preview sign-in gate when Keycloak is off. */
export const PREVIEW_ACCOUNTS: Record<Role, User> = {
  customer: { name: 'Amina El Fassi', email: 'amina.el.fassi@example.ma', roles: ['customer'] },
  organizer: { name: 'Yassine Benali', email: 'yassine.benali@atlaslive.ma', roles: ['organizer'] },
  admin: { name: 'Salma Idrissi', email: 'salma.idrissi@guardian.ma', roles: ['admin'] },
  controller: { name: 'Gate Scanner', email: 'gate@guardian.ma', roles: ['controller'] },
};
