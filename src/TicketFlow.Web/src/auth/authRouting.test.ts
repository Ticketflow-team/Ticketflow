import { describe, expect, it } from 'vitest';
import type { User } from 'oidc-client-ts';
import { extractRoles, getHomeRouteForRoles } from './roleRouting';

function makeMockUser(roles: string[]): User {
  return {
    profile: {
      sub: 'user-123',
      iss: 'http://localhost:8080/realms/ticketflow',
      aud: 'ticketflow-web',
      exp: 9999999999,
      iat: 1000000000,
      realm_access: { roles },
    },
  } as unknown as User;
}

describe('Keycloak role extraction and home routing', () => {
  it('redirects admin.user (admin role) to /admin', () => {
    const roles = extractRoles(makeMockUser(['default-roles-ticketflow', 'admin']));
    expect(roles).toContain('admin');
    expect(getHomeRouteForRoles(roles)).toBe('/admin');
  });

  it('redirects organizer.user (organizer role) to /organizer', () => {
    const roles = extractRoles(makeMockUser(['default-roles-ticketflow', 'organizer']));
    expect(roles).toContain('organizer');
    expect(getHomeRouteForRoles(roles)).toBe('/organizer');
  });

  it('redirects customer.user (customer role) to /dashboard', () => {
    const roles = extractRoles(makeMockUser(['default-roles-ticketflow', 'customer']));
    expect(roles).toContain('customer');
    expect(getHomeRouteForRoles(roles)).toBe('/dashboard');
  });

  it('extracts roles from access_token JWT when id_token profile omits realm_access', () => {
    const payload = Buffer.from(
      JSON.stringify({ realm_access: { roles: ['default-roles-ticketflow', 'admin'] } }),
    ).toString('base64url');
    const tokenUser = {
      profile: { sub: 'admin-sub' },
      access_token: `hdr.${payload}.sig`,
    } as unknown as User;
    const roles = extractRoles(tokenUser);
    expect(roles).toContain('admin');
    expect(getHomeRouteForRoles(roles)).toBe('/admin');
  });
});
