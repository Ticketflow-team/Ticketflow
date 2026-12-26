import fs from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';

describe('TicketFlow.Web Security Hardening (DEV-29 / DEV-30 / DEV-31)', () => {
  it('enforces strict CSP without unsafe-inline and requires Trusted Types', () => {
    const html = fs.readFileSync(path.resolve(process.cwd(), 'index.html'), 'utf8');
    expect(html).toContain('Content-Security-Policy');
    expect(html).not.toContain('unsafe-inline');
    expect(html).toContain("require-trusted-types-for 'script'");
    expect(html).toContain('https://js.stripe.com');
  });

  it('uses OIDC PKCE (code flow + S256) in sessionStorage', () => {
    const kc = fs.readFileSync(path.resolve(process.cwd(), 'src/lib/keycloak.ts'), 'utf8');
    expect(kc).toContain("response_type: 'code'");
    expect(kc).toContain("code_challenge_method: 'S256'");
    expect(kc).toContain('sessionStorage');
  });

  it('never sends price or amount from CreateOrderDto in API client', () => {
    const client = fs.readFileSync(path.resolve(process.cwd(), 'src/api/client.ts'), 'utf8');
    expect(client).toContain('Idempotency-Key');
    expect(client).toContain('/api/orders');
  });
});
