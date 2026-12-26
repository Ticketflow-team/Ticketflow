import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Eye, EyeOff, ShieldCheck, Ticket, X, Zap } from 'lucide-react';
import { friendlyName } from '../lib/format';
import type { AuthMode, User } from '../types';
import { Logo } from './Logo';

type AuthModalProps = {
  initialMode: AuthMode;
  onClose: () => void;
  onAuthenticate: (user: User) => void;
  notice?: string;
};

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function AuthModal({ initialMode, onClose, onAuthenticate, notice }: AuthModalProps) {
  const [mode, setMode] = useState<AuthMode>(initialMode);
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState('');
  const firstFieldRef = useRef<HTMLInputElement>(null);
  const dialogRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    firstFieldRef.current?.focus();

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose();
      if (event.key !== 'Tab' || !dialogRef.current) return;

      const focusable = dialogRef.current.querySelectorAll<HTMLElement>(
        'button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])',
      );
      if (focusable.length === 0) return;
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    window.addEventListener('keydown', onKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', onKeyDown);
    };
  }, [onClose]);

  useEffect(() => {
    setError('');
    firstFieldRef.current?.focus();
  }, [mode]);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedName = name.trim();
    const trimmedEmail = email.trim();

    if (mode === 'signup' && trimmedName.length < 2) {
      setError('Please enter your full name.');
      return;
    }
    if (!EMAIL_PATTERN.test(trimmedEmail)) {
      setError('Please enter a valid email address.');
      return;
    }
    if (password.length < 6) {
      setError('Your password needs at least 6 characters.');
      return;
    }

    const displayName = mode === 'signup' ? trimmedName : friendlyName(trimmedEmail);
    onAuthenticate({ name: displayName, email: trimmedEmail });
  }

  return (
    <div
      className="modal-overlay"
      role="presentation"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose();
      }}
    >
      <div className="auth-modal" role="dialog" aria-modal="true" aria-labelledby="auth-title" ref={dialogRef}>
        <button type="button" className="modal-close" onClick={onClose} aria-label="Close sign in dialog">
          <X size={20} aria-hidden="true" />
        </button>

        <aside className="auth-aside">
          <div className="auth-aside-glow" aria-hidden="true" />
          <div className="auth-aside-top">
            <span className="pill pill--glass">
              <ShieldCheck size={14} aria-hidden="true" />
              Verified event ticketing
            </span>
            <h2>
              Your next great night is <em>one ticket away.</em>
            </h2>
            <p>One secure account for every pass, saved event and order — from Essaouira to Agadir.</p>
          </div>
          <ul className="auth-benefits">
            <li>
              <span>
                <Ticket size={17} aria-hidden="true" />
              </span>
              <div>
                <strong>All passes in one wallet</strong>
                <small>Easy to find at the gate.</small>
              </div>
            </li>
            <li>
              <span>
                <Zap size={17} aria-hidden="true" />
              </span>
              <div>
                <strong>Faster checkout</strong>
                <small>Your details are ready when you are.</small>
              </div>
            </li>
            <li>
              <span>
                <ShieldCheck size={17} aria-hidden="true" />
              </span>
              <div>
                <strong>Trusted at every step</strong>
                <small>Protected passes and clear pricing.</small>
              </div>
            </li>
          </ul>
          <div className="auth-aside-logo">
            <Logo theme="light" />
          </div>
        </aside>

        <section className="auth-main">
          <div className="auth-tabs" role="tablist" aria-label="Account access">
            <button
              type="button"
              role="tab"
              aria-selected={mode === 'signin'}
              className={mode === 'signin' ? 'is-active' : ''}
              onClick={() => setMode('signin')}
            >
              Sign in
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={mode === 'signup'}
              className={mode === 'signup' ? 'is-active' : ''}
              onClick={() => setMode('signup')}
            >
              Create account
            </button>
          </div>

          <h2 id="auth-title">{mode === 'signin' ? 'Welcome back.' : 'Join the good nights.'}</h2>
          <p className="auth-sub">
            {mode === 'signin'
              ? 'Sign in to access your tickets, saved events and portal.'
              : 'Create an account to save events and keep your passes together.'}
          </p>

          {notice && (
            <p className="auth-notice" role="status">
              {notice}
            </p>
          )}

          <form className="auth-form" onSubmit={handleSubmit} noValidate>
            {mode === 'signup' && (
              <label className="field">
                <span>Full name</span>
                <input
                  ref={mode === 'signup' ? firstFieldRef : undefined}
                  type="text"
                  value={name}
                  onChange={(event) => setName(event.target.value)}
                  placeholder="Amina El Fassi"
                  autoComplete="name"
                  required
                />
              </label>
            )}

            <label className="field">
              <span>Email address</span>
              <input
                ref={mode === 'signin' ? firstFieldRef : undefined}
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                                  placeholder="you@example.ma"
                  autoComplete="email"
                required
              />
            </label>

            <label className="field">
              <span>Password</span>
              <div className="password-field">
                <input
                  type={showPassword ? 'text' : 'password'}
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder={mode === 'signup' ? 'At least 6 characters' : 'Enter your password'}
                  autoComplete={mode === 'signup' ? 'new-password' : 'current-password'}
                  required
                />
                <button
                  type="button"
                  className="password-toggle"
                  onClick={() => setShowPassword((value) => !value)}
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                >
                  {showPassword ? <EyeOff size={18} aria-hidden="true" /> : <Eye size={18} aria-hidden="true" />}
                </button>
              </div>
            </label>

            {error && (
              <p className="form-error" role="alert">
                {error}
              </p>
            )}

            <button type="submit" className="btn btn-primary btn-lg btn-block">
              {mode === 'signin' ? 'Sign in' : 'Create my account'}
            </button>
          </form>

          <p className="auth-demo-note">
            Preview mode: this demo keeps your account on this device only. No password is stored or sent
            anywhere. To switch to Keycloak sign-in and sign-up, set VITE_KEYCLOAK_URL, VITE_KEYCLOAK_REALM
            and VITE_KEYCLOAK_CLIENT_ID and rebuild. See KEYCLOAK_HANDOFF.md.
          </p>
        </section>
      </div>
    </div>
  );
}
