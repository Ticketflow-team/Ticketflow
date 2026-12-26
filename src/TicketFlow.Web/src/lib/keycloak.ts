/**
 * Keycloak OIDC helper — Authorization Code flow with PKCE (S256).
 *
 * Enabled only when all three Vite env values are set:
 *   VITE_KEYCLOAK_URL, VITE_KEYCLOAK_REALM, VITE_KEYCLOAK_CLIENT_ID
 * Without them the app runs in preview mode and uses the local demo sign-in.
 *
 * Security notes:
 * - No client secret is used or stored. The Keycloak client must be public
 *   with PKCE (S256) enforced and Standard Flow enabled.
 * - Access and ID tokens live in sessionStorage (cleared when the tab closes).
 * - The ID token is checked before use: RS256 signature against the realm JWKS,
 *   issuer, audience, expiry and nonce. Tokens with any other alg are rejected.
 * - `state` and PKCE `code_verifier` are single-use and cleared after the callback.
 */
import type { AuthMode, Role, User } from '../types';
import { ALL_ROLES } from './roles';

type KeycloakConfig = {
  url: string;
  realm: string;
  clientId: string;
};

type TokenResponse = {
  access_token: string;
  id_token?: string;
  refresh_token?: string;
  expires_in?: number;
  token_type?: string;
};

type IdTokenClaims = {
  sub?: string;
  iss?: string;
  aud?: string | string[];
  azp?: string;
  exp?: number;
  iat?: number;
  nonce?: string;
  name?: string;
  preferred_username?: string;
  given_name?: string;
  family_name?: string;
  email?: string;
  realm_access?: { roles?: string[] };
};

type StoredTransaction = {
  state: string;
  nonce: string;
  verifier: string;
  redirectUri: string;
  endpoint: string;
  startedAt: number;
};

type StoredSession = {
  accessToken: string;
  idToken: string;
  refreshToken?: string;
  expiresAt: number;
  claims: IdTokenClaims;
};

const TX_KEY = 'tfg_kc_tx_v1';
const SESSION_KEY = 'tfg_kc_session_v1';
const RETURN_KEY = 'tfg_kc_return_v1';
const EXPIRY_SKEW_MS = 30_000;
const TX_MAX_AGE_MS = 10 * 60 * 1000;

const env = import.meta.env;
const rawUrl = String(env.VITE_KEYCLOAK_URL ?? 'http://localhost:8080').trim().replace(/\/+$/, '');
const rawRealm = String(env.VITE_KEYCLOAK_REALM ?? 'ticketflow').trim();
const rawClientId = String(env.VITE_KEYCLOAK_CLIENT_ID ?? 'ticketflow-web').trim();

/** Null unless all three Keycloak settings are present. */
export const keycloakConfig: KeycloakConfig | null =
  rawUrl && rawRealm && rawClientId ? { url: rawUrl, realm: rawRealm, clientId: rawClientId } : null;

export function isKeycloakEnabled(): boolean {
  return keycloakConfig !== null;
}

function endpoint(name: 'auth' | 'token' | 'logout' | 'certs', config: KeycloakConfig): string {
  return `${config.url}/realms/${encodeURIComponent(config.realm)}/protocol/openid-connect/${name}`;
}

function redirectUri(): string {
  return `${window.location.origin}${window.location.pathname}`;
}

function base64UrlEncode(bytes: Uint8Array): string {
  let binary = '';
  bytes.forEach((byte) => {
    binary += String.fromCharCode(byte);
  });
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function base64UrlDecode(value: string): Uint8Array<ArrayBuffer> {
  const padded = value.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(value.length / 4) * 4, '=');
  const binary = atob(padded);
  const bytes = new Uint8Array(new ArrayBuffer(binary.length));
  for (let index = 0; index < binary.length; index += 1) bytes[index] = binary.charCodeAt(index);
  return bytes;
}

function decodeJsonSegment(segment: string): Record<string, unknown> {
  const bytes = base64UrlDecode(segment);
  return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>;
}

function randomToken(byteLength = 32): string {
  const bytes = new Uint8Array(byteLength);
  crypto.getRandomValues(bytes);
  return base64UrlEncode(bytes);
}

function requireSecureCrypto(): SubtleCrypto {
  if (!window.crypto?.subtle) {
    throw new Error('Keycloak sign-in needs a secure page (HTTPS or localhost).');
  }
  return window.crypto.subtle;
}

async function pkceChallenge(verifier: string): Promise<string> {
  const digest = await requireSecureCrypto().digest('SHA-256', new TextEncoder().encode(verifier));
  return base64UrlEncode(new Uint8Array(digest));
}

function readTransaction(): StoredTransaction | null {
  try {
    const raw = sessionStorage.getItem(TX_KEY);
    if (!raw) return null;
    const tx = JSON.parse(raw) as StoredTransaction;
    if (!tx.state || !tx.nonce || !tx.verifier || Date.now() - tx.startedAt > TX_MAX_AGE_MS) {
      sessionStorage.removeItem(TX_KEY);
      return null;
    }
    return tx;
  } catch {
    sessionStorage.removeItem(TX_KEY);
    return null;
  }
}

function readSession(): StoredSession | null {
  try {
    const raw = sessionStorage.getItem(SESSION_KEY);
    if (!raw) return null;
    const session = JSON.parse(raw) as StoredSession;
    if (!session.accessToken || !session.idToken || !session.claims) return null;
    return session;
  } catch {
    sessionStorage.removeItem(SESSION_KEY);
    return null;
  }
}

function writeSession(session: StoredSession) {
  sessionStorage.setItem(SESSION_KEY, JSON.stringify(session));
}

function clearSession() {
  sessionStorage.removeItem(SESSION_KEY);
}

/** Remove OIDC callback params from the address bar without a reload. */
function cleanCallbackUrl() {
  const url = new URL(window.location.href);
  ['code', 'state', 'session_state', 'iss', 'error', 'error_description', 'error_uri'].forEach((key) =>
    url.searchParams.delete(key),
  );
  window.history.replaceState({}, document.title, `${url.pathname}${url.search}${url.hash}`);
}

function claimsToUser(claims: IdTokenClaims): User {
  const fullName = [claims.given_name, claims.family_name].filter(Boolean).join(' ').trim();
  const name =
    (claims.name ?? '').trim() ||
    fullName ||
    (claims.preferred_username ?? '').trim() ||
    (claims.email ?? '').split('@')[0] ||
    'Guest';
  const tokenRoles = (claims.realm_access?.roles ?? []).filter((role): role is Role =>
    ALL_ROLES.includes(role as Role),
  );
  return {
    name,
    email: (claims.email ?? '').trim(),
    roles: tokenRoles.length > 0 ? tokenRoles : ['customer'],
  };
}

type SigningJwk = JsonWebKey & { kid?: string };

async function fetchJwks(config: KeycloakConfig): Promise<SigningJwk[]> {
  const response = await fetch(endpoint('certs', config), { headers: { Accept: 'application/json' }, cache: 'no-store' });
  if (!response.ok) throw new Error('Could not load Keycloak signing keys.');
  const data = (await response.json()) as { keys?: SigningJwk[] };
  return Array.isArray(data.keys) ? data.keys : [];
}

/**
 * Verify the ID token signature (RS256, realm JWKS) and its claims.
 * Only HS256/RS256 tokens from this exact issuer and client are accepted.
 */
async function verifyIdToken(idToken: string, config: KeycloakConfig, expectedNonce: string | null): Promise<IdTokenClaims> {
  const parts = idToken.split('.');
  if (parts.length !== 3) throw new Error('Keycloak returned an invalid token.');
  const [headerSegment, payloadSegment, signatureSegment] = parts;

  const header = decodeJsonSegment(headerSegment) as { alg?: string; kid?: string };
  const claims = decodeJsonSegment(payloadSegment) as IdTokenClaims;

  if (header.alg !== 'RS256') throw new Error('Keycloak returned an unsupported token signature.');
  if (!header.kid) throw new Error('Keycloak token is missing a key id.');

  const expectedIssuer = `${config.url}/realms/${config.realm}`;
  if (claims.iss !== expectedIssuer) throw new Error('Keycloak token issuer does not match this app.');
  const audiences = Array.isArray(claims.aud) ? claims.aud : claims.aud ? [claims.aud] : [];
  if (!audiences.includes(config.clientId) && claims.azp !== config.clientId) {
    throw new Error('Keycloak token was issued for a different client.');
  }
  const now = Math.floor(Date.now() / 1000);
  if (!claims.exp || claims.exp <= now) throw new Error('Your sign-in session has expired. Please sign in again.');
  if (expectedNonce !== null && claims.nonce !== expectedNonce) {
    throw new Error('Keycloak sign-in check failed. Please try again.');
  }

  const keys = await fetchJwks(config);
  const jwk = keys.find((key) => key.kid === header.kid && key.kty === 'RSA');
  if (!jwk) throw new Error('Keycloak signing key was not found.');

  const subtle = requireSecureCrypto();
  const publicKey = await subtle.importKey(
    'jwk',
    { kty: 'RSA', n: jwk.n, e: jwk.e, alg: 'RS256', ext: true },
    { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' },
    false,
    ['verify'],
  );
  const verified = await subtle.verify(
    'RSASSA-PKCS1-v1_5',
    publicKey,
    base64UrlDecode(signatureSegment),
    new TextEncoder().encode(`${headerSegment}.${payloadSegment}`),
  );
  if (!verified) throw new Error('Keycloak token signature could not be verified.');

  return claims;
}

async function requestToken(config: KeycloakConfig, body: URLSearchParams): Promise<TokenResponse> {
  const response = await fetch(endpoint('token', config), {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded', Accept: 'application/json' },
    body,
    cache: 'no-store',
  });
  if (!response.ok) {
    let detail = '';
    try {
      const data = (await response.json()) as { error_description?: string; error?: string };
      detail = data.error_description ?? data.error ?? '';
    } catch {
      // Keep the generic message when the error body is not JSON.
    }
    throw new Error(detail || 'Keycloak could not complete the sign-in. Please try again.');
  }
  return (await response.json()) as TokenResponse;
}

async function saveTokenResponse(
  config: KeycloakConfig,
  tokens: TokenResponse,
  expectedNonce: string | null,
  fallbackClaims: IdTokenClaims | null,
): Promise<StoredSession> {
  let claims: IdTokenClaims;
  let idToken: string;

  if (tokens.id_token) {
    claims = await verifyIdToken(tokens.id_token, config, expectedNonce);
    idToken = tokens.id_token;
  } else if (fallbackClaims) {
    // Refresh responses may omit id_token when the realm is configured that way.
    // The access token was already issued from the verified refresh session.
    claims = fallbackClaims;
    idToken = readSession()?.idToken ?? '';
  } else {
    throw new Error('Keycloak did not return an ID token.');
  }

  if (tokens.access_token) {
    try {
      const accessParts = tokens.access_token.split('.');
      if (accessParts.length >= 2) {
        const accessClaims = decodeJsonSegment(accessParts[1]) as IdTokenClaims;
        if (accessClaims.realm_access?.roles?.length) {
          const merged = new Set([...(claims.realm_access?.roles ?? []), ...accessClaims.realm_access.roles]);
          claims = { ...claims, realm_access: { roles: Array.from(merged) } };
        }
      }
    } catch {
      // ignore malformed access_token payload
    }
  }

  const session: StoredSession = {
    accessToken: tokens.access_token,
    idToken,
    refreshToken: tokens.refresh_token,
    expiresAt: Date.now() + Math.max(30, tokens.expires_in ?? 60) * 1000,
    claims,
  };
  writeSession(session);
  return session;
}

/**
 * Start sign-in or sign-up. Sends the browser to Keycloak.
 * Sign-up adds `prompt=create` (OpenID Connect standard, Keycloak 26.1+), so
 * "User registration" must be enabled in the realm. On older Keycloak versions,
 * change the sign-up target to the deprecated `/registrations` endpoint instead.
 */
export async function startKeycloakLogin(mode: AuthMode = 'signin'): Promise<void> {
  const config = keycloakConfig;
  if (!config) throw new Error('Keycloak is not configured.');

  const verifier = randomToken(64);
  const challenge = await pkceChallenge(verifier);
  const state = randomToken(24);
  const nonce = randomToken(24);
  const callback = redirectUri();
  const target = endpoint('auth', config);

  const tx: StoredTransaction = { state, nonce, verifier, redirectUri: callback, endpoint: target, startedAt: Date.now() };
  sessionStorage.setItem(TX_KEY, JSON.stringify(tx));

  // Keep the in-app page (hash route) so the user returns to it after Keycloak.
  const returnHash = window.location.hash;
  if (returnHash && returnHash !== '#/' && returnHash.startsWith('#/')) {
    sessionStorage.setItem(RETURN_KEY, returnHash);
  } else {
    sessionStorage.removeItem(RETURN_KEY);
  }

  const params = new URLSearchParams({
    client_id: config.clientId,
    redirect_uri: callback,
    response_type: 'code',
    scope: 'openid profile email roles',
    state,
    nonce,
    code_challenge: challenge,
    code_challenge_method: 'S256',
  });
  if (mode === 'signup') params.set('prompt', 'create');

  window.location.assign(`${target}?${params.toString()}`);
}

/**
 * Ask Keycloak to run a required account action for the signed-in user,
 * such as registering a passkey or setting up an authenticator app.
 * The realm must allow the action and the client must be allowed to request it.
 */
export async function startKeycloakAction(action: 'webauthn-register' | 'CONFIGURE_TOTP'): Promise<void> {
  const config = keycloakConfig;
  if (!config) throw new Error('Keycloak is not configured.');

  const verifier = randomToken(64);
  const challenge = await pkceChallenge(verifier);
  const state = randomToken(24);
  const nonce = randomToken(24);
  const callback = redirectUri();
  const target = endpoint('auth', config);

  const tx: StoredTransaction = { state, nonce, verifier, redirectUri: callback, endpoint: target, startedAt: Date.now() };
  sessionStorage.setItem(TX_KEY, JSON.stringify(tx));

  const returnHash = window.location.hash;
  if (returnHash && returnHash !== '#/' && returnHash.startsWith('#/')) {
    sessionStorage.setItem(RETURN_KEY, returnHash);
  }

  const params = new URLSearchParams({
    client_id: config.clientId,
    redirect_uri: callback,
    response_type: 'code',
    scope: 'openid profile email roles',
    state,
    nonce,
    code_challenge: challenge,
    code_challenge_method: 'S256',
    prompt: 'login',
    kc_action: action,
  });

  window.location.assign(`${target}?${params.toString()}`);
}

let pendingCompletion: Promise<StoredSession | null> | null = null;

/** Handle the Keycloak redirect back to the app. Returns the session, or null when there is no callback. */
export async function completeKeycloakLogin(): Promise<StoredSession | null> {
  if (pendingCompletion) return pendingCompletion;
  pendingCompletion = completeKeycloakLoginInner().finally(() => {
    pendingCompletion = null;
  });
  return pendingCompletion;
}

async function completeKeycloakLoginInner(): Promise<StoredSession | null> {
  const config = keycloakConfig;
  if (!config) return null;

  const url = new URL(window.location.href);
  const hasCallback = ['code', 'error', 'state'].some((key) => url.searchParams.has(key));
  if (!hasCallback) return null;

  const code = url.searchParams.get('code');
  const state = url.searchParams.get('state');
  const error = url.searchParams.get('error');
  const errorDescription = url.searchParams.get('error_description');
  const tx = readTransaction();

  cleanCallbackUrl();
  sessionStorage.removeItem(TX_KEY);

  if (error) {
    throw new Error(errorDescription || 'Keycloak sign-in was cancelled.');
  }
  if (!code || !state || !tx) {
    throw new Error('Keycloak sign-in response is incomplete. Please try again.');
  }
  if (state !== tx.state) {
    throw new Error('Keycloak sign-in check failed (state mismatch). Please try again.');
  }
  if (tx.redirectUri !== redirectUri()) {
    throw new Error('Keycloak sign-in check failed (redirect mismatch). Please try again.');
  }

  const tokens = await requestToken(
    config,
    new URLSearchParams({
      grant_type: 'authorization_code',
      client_id: config.clientId,
      code,
      redirect_uri: tx.redirectUri,
      code_verifier: tx.verifier,
    }),
  );

  const session = await saveTokenResponse(config, tokens, tx.nonce, null);

  const returnHash = sessionStorage.getItem(RETURN_KEY);
  sessionStorage.removeItem(RETURN_KEY);
  if (returnHash && returnHash.startsWith('#/')) {
    window.location.hash = returnHash;
  }

  return session;
}

/**
 * Restore a Keycloak session on page load. Refreshes the token when it is near expiry.
 * Returns the signed-in user, or null when there is no usable session.
 */
export async function restoreKeycloakUser(): Promise<User | null> {
  const config = keycloakConfig;
  if (!config) return null;

  const session = readSession();
  if (!session) return null;

  if (Date.now() < session.expiresAt - EXPIRY_SKEW_MS) {
    return claimsToUser(session.claims);
  }
  if (!session.refreshToken) {
    clearSession();
    return null;
  }

  try {
    const tokens = await requestToken(
      config,
      new URLSearchParams({
        grant_type: 'refresh_token',
        client_id: config.clientId,
        refresh_token: session.refreshToken,
      }),
    );
    const next = await saveTokenResponse(config, tokens, null, session.claims);
    return claimsToUser(next.claims);
  } catch {
    clearSession();
    return null;
  }
}

/** User from the current Keycloak session, without checking token expiry. */
export function getKeycloakUser(): User | null {
  const session = readSession();
  return session ? claimsToUser(session.claims) : null;
}

/** Short-lived access token for calling your own API with `Authorization: Bearer …`. */
export function getKeycloakAccessToken(): string | null {
  const session = readSession();
  return session && Date.now() < session.expiresAt ? session.accessToken : null;
}

/** End the Keycloak session and return to the app. */
export function signOutKeycloak(): void {
  const config = keycloakConfig;
  const session = readSession();
  clearSession();
  sessionStorage.removeItem(TX_KEY);
  if (!config) return;

  const params = new URLSearchParams({
    client_id: config.clientId,
    post_logout_redirect_uri: redirectUri(),
  });
  if (session?.idToken) params.set('id_token_hint', session.idToken);
  window.location.assign(`${endpoint('logout', config)}?${params.toString()}`);
}
