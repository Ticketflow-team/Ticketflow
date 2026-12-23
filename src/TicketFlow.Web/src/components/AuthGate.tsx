import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { Layout } from './Layout';

export function AuthGate({ areaLabel }: { areaLabel: string }) {
  const { signIn, signUp, signInWithGoogle } = useAuth();

  return (
    <Layout>
      <div className="flex-1 flex items-center justify-center px-gutter-md py-16 bg-brand-radial">
        <div className="max-w-md w-full bg-light-surface border border-light-outline-variant rounded-2xl p-6 sm:p-8 shadow-elevated flex flex-col gap-5 animate-fade-in-up">
          <div className="flex items-center gap-3">
            <div className="w-12 h-12 rounded-xl bg-midnight-navy flex items-center justify-center shrink-0 shadow-sm">
              <img src="/logo-ticket.png" alt="" aria-hidden="true" className="w-8 h-8 object-contain" />
            </div>
            <div>
              <span className="font-label text-label-sm text-light-secondary uppercase tracking-wider">
                Keycloak OIDC PKCE
              </span>
              <h1 className="font-headline text-title-lg text-light-on-surface">
                Do you have an account?
              </h1>
            </div>
          </div>

          <p className="text-body-md text-light-on-surface-variant">
            Sign in or create a TicketFlow Guardian account to access{' '}
            <strong className="text-light-on-surface">{areaLabel}</strong>.
          </p>

          <div className="flex flex-col gap-3">
            <button
              type="button"
              onClick={() => void signIn()}
              className="w-full py-2.5 px-4 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand hover:brightness-110 transition duration-state-change flex items-center justify-center gap-2"
            >
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                login
              </span>
              <span>Sign in to existing account</span>
            </button>

            <button
              type="button"
              onClick={() => void signUp()}
              className="w-full py-2.5 px-4 rounded-lg bg-midnight-navy text-light-inverse-on-surface font-label text-label-lg hover:bg-deep-navy transition-colors flex items-center justify-center gap-2"
            >
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                person_add
              </span>
              <span>Create an account (Sign up)</span>
            </button>

            <div className="relative flex items-center py-1">
              <div className="flex-grow border-t border-light-outline-variant" />
              <span className="px-3 font-label text-label-sm text-light-on-surface-variant">or</span>
              <div className="flex-grow border-t border-light-outline-variant" />
            </div>

            <button
              type="button"
              onClick={() => void signInWithGoogle()}
              className="w-full py-2.5 px-4 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest text-light-on-surface font-label text-label-lg hover:bg-light-surface-container-low hover:border-light-outline transition-colors flex items-center justify-center gap-2.5"
            >
              <svg className="w-4 h-4" viewBox="0 0 24 24" aria-hidden="true">
                <path
                  fill="#4285F4"
                  d="M23.745 12.27c0-.7-.06-1.4-.19-2.07H12v4.51h6.6c-.29 1.52-1.14 2.82-2.4 3.68v3.05h3.88c2.27-2.09 3.665-5.17 3.665-9.17Z"
                />
                <path
                  fill="#34A853"
                  d="M12 24c3.24 0 5.95-1.08 7.93-2.91l-3.88-3.05c-1.08.72-2.45 1.16-4.05 1.16-3.12 0-5.77-2.11-6.72-4.96H1.29v3.14C3.26 21.3 7.31 24 12 24Z"
                />
                <path
                  fill="#FBBC05"
                  d="M5.28 14.24c-.24-.72-.38-1.49-.38-2.24s.14-1.52.38-2.24V6.62H1.29C.47 8.24 0 10.06 0 12s.47 3.76 1.29 5.38l3.99-3.14Z"
                />
                <path
                  fill="#EA4335"
                  d="M12 4.75c1.77 0 3.35.61 4.6 1.8l3.42-3.42C17.95 1.19 15.24 0 12 0 7.31 0 3.26 2.7 1.29 6.62l3.99 3.14c.95-2.85 3.6-4.96 6.72-4.96Z"
                />
              </svg>
              <span>Continue with Google</span>
            </button>
          </div>

          <div className="pt-3 border-t border-light-outline-variant flex items-center justify-between text-body-sm">
            <Link to="/events" className="font-label text-label-md text-light-primary hover:underline">
              ← Back to Discover events
            </Link>
            <span className="font-mono text-mono-sm text-light-on-surface-variant">PKCE · WebAuthn</span>
          </div>
        </div>
      </div>
    </Layout>
  );
}
