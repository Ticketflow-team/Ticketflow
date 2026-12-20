/**
 * DEV-30 : Configuration stricte de Trusted Types (OWASP XSS / DOM Injection).
 * Empêche toute assignation brute à innerHTML / script.src sans passage par la politique validée.
 */
interface TrustedTypePolicyFactory {
  createPolicy: (
    name: string,
    rules: {
      createHTML?: (input: string) => string;
      createScriptURL?: (input: string) => string;
    },
  ) => unknown;
}

declare global {
  interface Window {
    trustedTypes?: TrustedTypePolicyFactory;
  }
}

const ALLOWED_SCRIPT_ORIGINS = [
  window.location.origin,
  'https://js.stripe.com',
];

export function initTrustedTypes(): void {
  if (typeof window === 'undefined' || !window.trustedTypes) {
    return;
  }

  try {
    window.trustedTypes.createPolicy('default', {
      createHTML: (input: string) =>
        input
          .replace(/&/g, '&amp;')
          .replace(/</g, '&lt;')
          .replace(/>/g, '&gt;')
          .replace(/"/g, '&quot;')
          .replace(/'/g, '&#39;'),
      createScriptURL: (url: string) => {
        const parsed = new URL(url, window.location.origin);
        if (!ALLOWED_SCRIPT_ORIGINS.includes(parsed.origin)) {
          throw new TypeError(`Blocked untrusted script URL: ${parsed.origin}`);
        }
        return parsed.toString();
      },
    });
  } catch {
    // Policy already registered in HMR/StrictMode
  }
}
