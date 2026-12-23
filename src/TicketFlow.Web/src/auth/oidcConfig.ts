import { WebStorageStateStore, type UserManagerSettings } from 'oidc-client-ts';

const authority = import.meta.env.VITE_OIDC_AUTHORITY ?? 'http://localhost:8080/realms/ticketflow';

/**
 * DEV-29 : Configuration OIDC + PKCE (S256) pour Keycloak.
 * Les tokens restent en sessionStorage (jamais localStorage) et le flux PKCE empêche l'interception du code.
 */
export const oidcSettings: UserManagerSettings = {
  authority,
  client_id: import.meta.env.VITE_OIDC_CLIENT_ID ?? 'ticketflow-web',
  redirect_uri: `${window.location.origin}/auth/callback`,
  post_logout_redirect_uri: window.location.origin,
  response_type: 'code',
  scope: 'openid profile email roles',
  automaticSilentRenew: true,
  userStore: new WebStorageStateStore({ store: window.sessionStorage }),
};

/**
 * Inscription : Keycloak expose le formulaire de création de compte sur l'endpoint
 * `.../protocol/openid-connect/registrations` (mêmes paramètres que l'autorisation, PKCE compris).
 * On réutilise toute la config OIDC mais on force `authorization_endpoint` vers cet endpoint ;
 * le retour passe par le même `/auth/callback` et l'échange de code reste standard.
 */
export const registrationSettings: UserManagerSettings = {
  ...oidcSettings,
  metadata: {
    issuer: authority,
    authorization_endpoint: `${authority}/protocol/openid-connect/registrations`,
    token_endpoint: `${authority}/protocol/openid-connect/token`,
    userinfo_endpoint: `${authority}/protocol/openid-connect/userinfo`,
    end_session_endpoint: `${authority}/protocol/openid-connect/logout`,
    jwks_uri: `${authority}/protocol/openid-connect/certs`,
  },
};
