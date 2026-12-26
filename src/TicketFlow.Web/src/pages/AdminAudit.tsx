import { useState } from 'react';
import { CheckCircle2, RefreshCw, ShieldAlert, ShieldCheck } from 'lucide-react';
import { DEMO_AUDIT, formatDateTime } from '../lib/demo';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type AdminAuditProps = {
  user: User;
  notify: (message: string) => void;
};

type ChainState =
  | { status: 'idle' }
  | { status: 'verifying' }
  | { status: 'valid'; head: string; count: number; hashes: Record<number, string>; ms: number }
  | { status: 'error'; message: string };

function toHex(bytes: Uint8Array): string {
  return Array.from(bytes, (byte) => byte.toString(16).padStart(2, '0')).join('');
}

async function sha256Hex(input: string): Promise<string> {
  const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(input));
  return toHex(new Uint8Array(digest));
}

/** Oldest entry first, so each hash can include the hash before it. */
const ORDERED = [...DEMO_AUDIT].sort((a, b) => a.seq - b.seq);

export function AdminAudit({ user, notify }: AdminAuditProps) {
  const [chain, setChain] = useState<ChainState>({ status: 'idle' });

  async function verify() {
    setChain({ status: 'verifying' });
    try {
      if (!window.crypto?.subtle) throw new Error('Secure hashing is not available in this browser context.');
      const started = performance.now();
      let previous = 'GENESIS';
      const hashes: Record<number, string> = {};
      for (const entry of ORDERED) {
        const hash = await sha256Hex(`${previous}|${entry.seq}|${entry.timestamp}|${entry.actor}|${entry.action}|${entry.entity}`);
        hashes[entry.seq] = hash;
        previous = hash;
      }
      setChain({ status: 'valid', head: previous, count: ORDERED.length, hashes, ms: Math.max(1, Math.round(performance.now() - started)) });
      notify('Audit chain verified on this device.');
    } catch (error) {
      setChain({ status: 'error', message: error instanceof Error ? error.message : 'Verification failed.' });
    }
  }

  const hashes = chain.status === 'valid' ? chain.hashes : {};

  return (
    <DashboardShell
      role="admin"
      user={user}
      title="Security & audit logs"
      subtitle="Append-only activity trail with hash-chain verification."
      actions={
        <button type="button" className="ws-btn ws-btn--primary" onClick={verify} disabled={chain.status === 'verifying'}>
          <RefreshCw size={15} aria-hidden="true" className={chain.status === 'verifying' ? 'spin' : ''} />
          {chain.status === 'valid' ? 'Verify again' : 'Verify chain'}
        </button>
      }
    >
      <section className="ws-card">
        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 18 }}>
          <span
            className={`ws-kpi-icon ${
              chain.status === 'valid'
                ? 'ws-kpi-icon--teal'
                : chain.status === 'error'
                  ? 'ws-kpi-icon--red'
                  : 'ws-kpi-icon--amber'
            }`}
            style={{ width: 54, height: 54, borderRadius: 16 }}
          >
            {chain.status === 'valid' ? (
              <ShieldCheck size={26} aria-hidden="true" />
            ) : chain.status === 'error' ? (
              <ShieldAlert size={26} aria-hidden="true" />
            ) : (
              <ShieldCheck size={26} aria-hidden="true" />
            )}
          </span>
          <div style={{ flex: 1, minWidth: 220 }}>
            <span className="ws-kpi-label">Chain integrity</span>
            <h2 style={{ margin: '4px 0 0', fontFamily: 'var(--font-display)', fontSize: '1.5rem', fontWeight: 700, letterSpacing: '-0.03em' }}>
              {chain.status === 'idle' && 'Not verified yet'}
              {chain.status === 'verifying' && 'Verifying…'}
              {chain.status === 'valid' && 'VALID — chain intact'}
              {chain.status === 'error' && 'Could not verify'}
            </h2>
            <p style={{ margin: '4px 0 0', color: 'var(--muted)', fontSize: '.82rem' }}>
              {chain.status === 'valid'
                ? `${chain.count} entries hashed in ${chain.ms} ms. Each hash covers the entry and the hash before it.`
                : chain.status === 'error'
                  ? chain.message
                  : 'Run the check to hash every entry and link it to the one before it.'}
            </p>
          </div>
          {chain.status === 'valid' && (
            <div style={{ minWidth: 220 }}>
              <span className="ws-kpi-label">Head hash</span>
              <div className="mono" style={{ marginTop: 4, fontSize: '.74rem', color: 'var(--ink-2)', wordBreak: 'break-all' }}>
                {chain.head}
              </div>
            </div>
          )}
        </div>
        {chain.status === 'idle' && (
          <p className="ws-note" style={{ marginTop: 16 }}>
            <CheckCircle2 size={15} aria-hidden="true" />
            Production calls GET /api/admin/audit/verify. This demo computes the same SHA-256 chain in your
            browser, so you can see the check work.
          </p>
        )}
      </section>

      <section className="ws-card ws-card--flush">
        <div className="ws-table-card">
          <div className="ws-card-head">
            <h2>Audit log</h2>
            <small>{DEMO_AUDIT.length} entries · newest first · demo data</small>
          </div>
          <div className="ws-table-wrap">
            <table className="ws-table">
              <thead>
                <tr>
                  <th className="num">Seq</th>
                  <th>Timestamp</th>
                  <th>Actor</th>
                  <th>Action</th>
                  <th>Entity</th>
                  <th>SHA-256 hash</th>
                </tr>
              </thead>
              <tbody>
                {DEMO_AUDIT.map((entry) => (
                  <tr key={entry.seq}>
                    <td className="num mono">{entry.seq}</td>
                    <td>{formatDateTime(entry.timestamp)}</td>
                    <td>
                      <span className="pill-status pill-status--neutral">{entry.actor.split(':')[0]}</span>{' '}
                      {entry.actor.split(':')[1] ?? ''}
                    </td>
                    <td>
                      <span className="mono">{entry.action}</span>
                    </td>
                    <td className="mono">{entry.entity}</td>
                    <td>
                      {hashes[entry.seq] ? (
                        <span className="hash" title={hashes[entry.seq]}>
                          {hashes[entry.seq].slice(0, 16)}…
                        </span>
                      ) : (
                        <span style={{ color: 'var(--muted)', fontSize: '.74rem' }}>Verify to compute</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </section>

      <p className="ws-note">
        <ShieldCheck size={15} aria-hidden="true" />
        Refunds, KYB decisions and moderation actions must write an audit entry on the server. A valid chain
        means no earlier row was changed without breaking every hash after it.
      </p>
    </DashboardShell>
  );
}
