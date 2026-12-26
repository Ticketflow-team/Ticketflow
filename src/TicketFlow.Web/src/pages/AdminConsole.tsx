import { useMemo, useState, type FormEvent } from 'react';
import {
  Activity,
  ArrowRight,
  Bot,
  Check,
  Database,
  ScanSearch,
  ShieldAlert,
  ShieldCheck,
  Ticket,
  Users,
  Wallet,
  X,
} from 'lucide-react';
import { money, type TicketOrder } from '../lib/format';
import { DEMO_ORG_EVENTS, PENDING_ACTIONS, demoFraudScore, formatShortDate } from '../lib/demo';
import { usePortalOrders } from '../lib/usePortalOrders';
import { useStoredState } from '../lib/storage';
import { isKeycloakEnabled } from '../lib/keycloak';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type AdminConsoleProps = {
  user: User;
  tickets: TicketOrder[];
  notify: (message: string) => void;
};

type Decision = 'approved' | 'rejected';
type FraudResult = ReturnType<typeof demoFraudScore>;

export function AdminConsole({ user, tickets, notify }: AdminConsoleProps) {
  const orders = usePortalOrders(tickets);
  const paid = useMemo(() => orders.filter((order) => order.status === 'paid'), [orders]);
  const [decisions, setDecisions] = useStoredState<Record<string, Decision>>('tfg_admin_decisions_v1', {});

  const gmv = paid.reduce((sum, order) => sum + order.amount, 0);
  const flagged = orders.filter((order) => order.status === 'pending' || order.amount >= 3000).length;
  const activeEvents = DEMO_ORG_EVENTS.filter((event) => event.status === 'published').length;
  const pendingLeft = PENDING_ACTIONS.filter((action) => !decisions[action.id]).length;

  const [amount, setAmount] = useState('4200');
  const [email, setEmail] = useState('buyer@example.ma');
  const [velocity, setVelocity] = useState('6');
  const [newAccount, setNewAccount] = useState(true);
  const [floatResult, setFraudResult] = useState<FraudResult | null>(null);
  const [fraudError, setFraudError] = useState('');

  function decide(id: string, decision: Decision) {
    setDecisions({ ...decisions, [id]: decision });
    notify(`Action ${decision}. Recorded on this device (demo).`);
  }

  function handleFraud(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const amountValue = Number(amount);
    const velocityValue = Number(velocity);
    if (!Number.isFinite(amountValue) || amountValue <= 0) {
      setFraudError('Enter a valid order amount in MAD.');
      return;
    }
    if (!Number.isFinite(velocityValue) || velocityValue < 0) {
      setFraudError('Enter how many orders this buyer placed in the last hour (0 or more).');
      return;
    }
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) {
      setFraudError('Enter a valid buyer e-mail address.');
      return;
    }
    setFraudError('');
    const result = demoFraudScore({ amount: amountValue, email: email.trim(), velocity: velocityValue, newAccount });
    setFraudResult(result);
    notify('Fraud assessment finished (deterministic demo model).');
  }

  return (
    <DashboardShell
      role="admin"
      user={user}
      title="Admin console"
      subtitle="Ecosystem health, moderation and fraud tools."
      actions={
        <a href="#/admin/audit" className="ws-btn ws-btn--primary">
          <ShieldCheck size={15} aria-hidden="true" />
          Audit log
        </a>
      }
    >
      <div className="telemetry" aria-label="Platform telemetry">
        <span>
          <i className={isKeycloakEnabled() ? '' : 'is-warn'} aria-hidden="true" />
          Keycloak OIDC · {isKeycloakEnabled() ? 'configured' : 'preview mode'}
        </span>
        <span>
          <i aria-hidden="true" />
          Orders API · demo data
        </span>
        <span>
          <i className="is-warn" aria-hidden="true" />
          Payments · preview only
        </span>
        <span>
          <i aria-hidden="true" />
          Guardian assistant · preview
        </span>
      </div>

      <div className="ws-grid ws-grid--4">
        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Gross booking value</span>
            <span className="ws-kpi-icon ws-kpi-icon--teal">
              <Wallet size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{money(gmv)}</strong>
          <span className="ws-kpi-foot">Paid demo orders</span>
        </article>

        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Paid orders</span>
            <span className="ws-kpi-icon">
              <Ticket size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{paid.length}</strong>
          <span className="ws-kpi-foot">{orders.length - paid.length} pending or refunded</span>
        </article>

        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Active events</span>
            <span className="ws-kpi-icon ws-kpi-icon--violet">
              <Activity size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{activeEvents}</strong>
          <span className="ws-kpi-foot">{formatShortDate('2027-02-27T20:00:00')} next on sale</span>
        </article>

        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Orders to review</span>
            <span className="ws-kpi-icon ws-kpi-icon--red">
              <ShieldAlert size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{flagged}</strong>
          <span className="ws-kpi-foot">Pending payment or high value</span>
        </article>
      </div>

      <div className="ws-grid ws-grid--main">
        <div className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <div>
                <h2>Pending administrative actions</h2>
                <small>{pendingLeft} waiting for a decision</small>
              </div>
              <Users size={18} aria-hidden="true" style={{ color: 'var(--muted)' }} />
            </div>
            <div className="ws-list">
              {PENDING_ACTIONS.map((action) => {
                const decision = decisions[action.id];
                return (
                  <article className="ws-list-item" key={action.id}>
                    <div className="ws-list-item-info">
                      <strong>{action.name}</strong>
                      <small>
                        {action.kind} · submitted {formatShortDate(action.submitted)}
                      </small>
                      <small>{action.detail}</small>
                    </div>
                    <div className="ws-list-item-actions" style={{ alignItems: 'center' }}>
                      <span className={`pill-status pill-status--${action.risk.toLowerCase()}`}>{action.risk} risk</span>
                      {decision ? (
                        <span className={`pill-status ${decision === 'approved' ? 'pill-status--paid' : 'pill-status--refunded'}`}>
                          {decision === 'approved' ? 'Approved' : 'Rejected'}
                        </span>
                      ) : (
                        <>
                          <button type="button" className="ws-btn ws-btn--success" onClick={() => decide(action.id, 'approved')}>
                            <Check size={14} aria-hidden="true" />
                            Approve
                          </button>
                          <button type="button" className="ws-btn ws-btn--danger" onClick={() => decide(action.id, 'rejected')}>
                            <X size={14} aria-hidden="true" />
                            Reject
                          </button>
                        </>
                      )}
                    </div>
                  </article>
                );
              })}
            </div>
          </section>

          <section className="ws-card ws-card--flush">
            <div className="ws-table-card">
              <div className="ws-card-head">
                <h2>Orders needing attention</h2>
                <a href="#/organizer/orders" className="text-link">
                  All orders
                  <ArrowRight size={15} aria-hidden="true" />
                </a>
              </div>
              <div className="ws-table-wrap">
                <table className="ws-table">
                  <thead>
                    <tr>
                      <th>Order</th>
                      <th>Buyer</th>
                      <th>Event</th>
                      <th className="num">Amount</th>
                      <th>Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    {orders
                      .filter((order) => order.status !== 'paid' || order.amount >= 3000)
                      .slice(0, 6)
                      .map((order) => (
                        <tr key={order.id}>
                          <td className="mono">{order.id}</td>
                          <td>
                            <strong>{order.buyer}</strong>
                          </td>
                          <td>{order.eventTitle}</td>
                          <td className="num">{money(order.amount)}</td>
                          <td>
                            <span className={`pill-status pill-status--${order.status}`}>
                              {order.status.charAt(0).toUpperCase() + order.status.slice(1)}
                            </span>
                          </td>
                        </tr>
                      ))}
                  </tbody>
                </table>
              </div>
            </div>
          </section>
        </div>

        <aside className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <div>
                <h2>Anti-fraud assessment</h2>
                <small>Deterministic demo model</small>
              </div>
              <ScanSearch size={18} aria-hidden="true" style={{ color: 'var(--blue)' }} />
            </div>

            <form onSubmit={handleFraud} noValidate>
              <div className="ws-form-grid">
                <label className="field">
                  <span>Order amount (MAD)</span>
                  <input type="number" min={1} step={1} value={amount} onChange={(event) => setAmount(event.target.value)} />
                </label>
                <label className="field">
                  <span>Orders in last hour</span>
                  <input type="number" min={0} step={1} value={velocity} onChange={(event) => setVelocity(event.target.value)} />
                </label>
                <label className="field field--full">
                  <span>Buyer e-mail</span>
                  <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} />
                </label>
                <label className="ws-checkbox field--full">
                  <input type="checkbox" checked={newAccount} onChange={(event) => setNewAccount(event.target.checked)} />
                  Account is less than 24 hours old
                </label>
              </div>

              {fraudError && (
                <p className="form-error" role="alert" style={{ marginTop: 12 }}>
                  {fraudError}
                </p>
              )}

              <button type="submit" className="ws-btn ws-btn--primary" style={{ marginTop: 14, width: '100%' }}>
                <ScanSearch size={15} aria-hidden="true" />
                Run assessment
              </button>
            </form>

            {floatResult && (
              <div style={{ marginTop: 16 }}>
                <div className="fraud-score">
                  <div>
                    <small>Risk score</small>
                    <strong>{floatResult.score}</strong>
                    <small style={{ marginTop: 4 }}>out of 100</small>
                  </div>
                  <div style={{ flex: 1 }}>
                    <span className={`pill-status pill-status--${floatResult.level.toLowerCase()}`}>
                      {floatResult.level} risk
                    </span>
                    <p style={{ margin: '8px 0 0', color: 'var(--muted)', fontSize: '.78rem', lineHeight: 1.5 }}>
                      {floatResult.level === 'High'
                        ? 'Hold the order and ask for a second check before you fulfil it.'
                        : floatResult.level === 'Medium'
                          ? 'Review the signals below before release.'
                          : 'No action needed. Keep normal monitoring.'}
                    </p>
                  </div>
                </div>
                <ul className="fraud-signals">
                  {floatResult.signals.map((signal) => (
                    <li key={signal}>{signal}</li>
                  ))}
                </ul>
              </div>
            )}

            <p className="ws-note" style={{ marginTop: 16 }}>
              <ShieldCheck size={15} aria-hidden="true" />
              Production calls POST /api/admin/fraud/assess. Scores are advisory; the server still owns every
              order decision.
            </p>
          </section>

          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Platform notes</h2>
            </div>
            <div className="ws-list">
              <div className="ws-list-item">
                <span className="ws-kpi-icon">
                  <ShieldCheck size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Server-authoritative pricing</strong>
                  <small>The browser never sends totals or roles to the API.</small>
                </div>
              </div>
              <div className="ws-list-item">
                <span className="ws-kpi-icon ws-kpi-icon--violet">
                  <Database size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Audit trail</strong>
                  <small>Every admin action is append-only and hash-chained.</small>
                </div>
              </div>
              <div className="ws-list-item">
                <span className="ws-kpi-icon ws-kpi-icon--teal">
                  <Bot size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Read-only assistant</strong>
                  <small>The assistant answers questions and never changes bookings.</small>
                </div>
              </div>
            </div>
          </section>
        </aside>
      </div>
    </DashboardShell>
  );
}
