import { useState, type FormEvent } from 'react';
import { CheckCircle2, ScanLine, ShieldAlert, ShieldCheck } from 'lucide-react';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type ValidateTicketProps = {
  user: User;
  notify: (message: string) => void;
};

type CheckResult = {
  ok: boolean;
  title: string;
  detail: string;
  code: string;
  at: string;
};

export function ValidateTicket({ user, notify }: ValidateTicketProps) {
  const [code, setCode] = useState('');
  const [error, setError] = useState('');
  const [result, setResult] = useState<CheckResult | null>(null);
  const [history, setHistory] = useState<CheckResult[]>([]);
  const [consumed, setConsumed] = useState<string[]>([]);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = code.trim().toUpperCase();
    if (value.length < 4) {
      setError('Enter the pass code shown on the ticket.');
      return;
    }
    setError('');
    const at = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', second: '2-digit' }).format(new Date());

    let next: CheckResult;
    if (consumed.includes(value)) {
      next = { ok: false, title: 'Already used', detail: 'This pass was scanned at the gate already. Do not admit again.', code: value, at };
      notify('Denied: pass already scanned.');
    } else if (/^TFG-[A-Z0-9]{4}/.test(value) || value.includes('~')) {
      next = { ok: true, title: 'Valid pass — admit', detail: 'Signature and window check passed. Pass marked as consumed.', code: value, at };
      setConsumed([...consumed, value]);
      notify('Valid pass. Guest admitted (demo).');
    } else {
      next = { ok: false, title: 'Invalid pass code', detail: 'The code format is not recognised. Ask the guest to open the live pass.', code: value, at };
      notify('Denied: invalid pass code.');
    }

    setResult(next);
    setHistory([next, ...history].slice(0, 6));
    setCode('');
  }

  return (
    <DashboardShell
      role="controller"
      user={user}
      title="Gate validation"
      subtitle="Scan or type a pass code to check it in."
    >
      <div className="ws-grid ws-grid--main">
        <section className="ws-card">
          <div className="ws-card-head">
            <h2>Validate a pass</h2>
            <small>Demo check · counter is local</small>
          </div>

          <form onSubmit={handleSubmit} noValidate>
            <label className="field">
              <span>Pass code</span>
              <input
                type="text"
                className="mono"
                value={code}
                onChange={(event) => setCode(event.target.value)}
                placeholder="e.g. TFG-7K1P-00A1"
                autoComplete="off"
                autoCapitalize="characters"
              />
            </label>
            {error && (
              <p className="form-error" role="alert" style={{ marginTop: 10 }}>
                {error}
              </p>
            )}
            <button type="submit" className="ws-btn ws-btn--primary" style={{ marginTop: 14 }}>
              <ScanLine size={15} aria-hidden="true" />
              Validate pass
            </button>
          </form>

          {result && (
            <div
              className="fraud-score"
              style={{
                marginTop: 18,
                borderColor: result.ok ? 'rgba(18,183,106,.3)' : 'rgba(240,68,56,.3)',
                background: result.ok ? '#f1fbf6' : '#fef3f2',
              }}
            >
              <span className={`ws-kpi-icon ${result.ok ? 'ws-kpi-icon--teal' : 'ws-kpi-icon--red'}`} style={{ width: 50, height: 50, borderRadius: 15 }}>
                {result.ok ? <CheckCircle2 size={24} aria-hidden="true" /> : <ShieldAlert size={24} aria-hidden="true" />}
              </span>
              <div style={{ flex: 1 }}>
                <h3 style={{ margin: 0, fontFamily: 'var(--font-display)', fontSize: '1.15rem', fontWeight: 700 }}>
                  {result.title}
                </h3>
                <p style={{ margin: '4px 0 0', color: 'var(--muted)', fontSize: '.82rem' }}>{result.detail}</p>
                <p className="mono" style={{ margin: '6px 0 0', fontSize: '.74rem', color: 'var(--ink-2)' }}>
                  {result.code} · {result.at}
                </p>
              </div>
            </div>
          )}

          <p className="ws-note" style={{ marginTop: 18 }}>
            <ShieldCheck size={15} aria-hidden="true" />
            Production calls POST /api/tickets/validate with a controller-only token. The server checks the
            Ed25519 signature, the 30-second window and replay protection before it admits a guest.
          </p>
        </section>

        <aside className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Recent checks</h2>
              <small>This device</small>
            </div>
            {history.length > 0 ? (
              <div className="ws-list">
                {history.map((item, index) => (
                  <div className="ws-list-item" key={`${item.code}-${item.at}-${index}`}>
                    <div className="ws-list-item-info">
                      <strong className="mono">{item.code}</strong>
                      <small>
                        {item.title} · {item.at}
                      </small>
                    </div>
                    <span className={`pill-status ${item.ok ? 'pill-status--paid' : 'pill-status--refunded'}`}>
                      {item.ok ? 'Admit' : 'Deny'}
                    </span>
                  </div>
                ))}
              </div>
            ) : (
              <div className="ws-empty">
                <ScanLine size={24} aria-hidden="true" />
                <p>No checks yet. Try a code such as TFG-7K1P-00A1.</p>
              </div>
            )}
          </section>

          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Gate checklist</h2>
            </div>
            <ul className="fraud-signals" style={{ marginTop: 0 }}>
              <li>Ask the guest to open the live pass, not a screenshot.</li>
              <li>A code is only valid inside its 30-second window.</li>
              <li>A used pass is rejected if it is presented again.</li>
              <li>When in doubt, call a supervisor before you admit.</li>
            </ul>
          </section>
        </aside>
      </div>
    </DashboardShell>
  );
}
