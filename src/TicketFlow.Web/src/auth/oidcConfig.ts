import { WebStorageStateStore, type UserManagerSettings } from 'oidc-client-ts';

/**
 * DEV-29 : Configuration OIDC + PKCE (S256) pour Keycloak.
 * Les tokens restent en sessionStorage (jamais localStorage) et le flux PKCE empêche l'interception du code.
 */
export const oidcSettings: UserManagerSettings = {
  authority: import.meta.env.VITE_OIDC_AUTHORITY ?? 'http://localhost:8080/realms/ticketflow',
  client_id: import.meta.env.VITE_OIDC_CLIENT_ID ?? 'ticketflow-web',
  redirect_uri: `${window.location.origin}/auth/callback`,
  post_logout_redirect_uri: window.location.origin,
  response_type: 'code',
  scope: 'openid profile email roles',
  automaticSilentRenew: true,
  userStore: new WebStorageStateStore({ store: window.sessionStorage }),
};
