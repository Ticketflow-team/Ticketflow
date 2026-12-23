import { Link } from 'react-router-dom';
import { DashboardShell } from '../components/DashboardShell';

export function AdminDashboardPage() {
  return (
    <DashboardShell
      portal="admin"
      title="Platform overview"
      actions={
        <div className="flex items-center gap-3">
          <span className="hidden sm:inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
            <span className="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true" />
            All services operational
          </span>
          <Link
            to="/admin/audit"
            className="px-3.5 py-2 rounded-lg bg-midnight-navy text-light-inverse-on-surface font-label text-label-md hover:bg-deep-navy transition-colors"
          >
            View Audit Log →
          </Link>
        </div>
      }
    >
      {/* Live Platform Telemetry Strip */}
      <section
        aria-label="Live platform telemetry"
        className="bg-midnight-navy text-light-inverse-on-surface rounded-2xl px-6 py-4 border border-white/10 flex flex-wrap items-center justify-between gap-4 shadow-elevated"
      >
        <div className="flex items-center gap-3">
          <span className="w-2.5 h-2.5 rounded-full bg-success shrink-0" aria-hidden="true" />
          <span className="font-title text-title-md text-light-inverse-on-surface">Ecosystem Telemetry</span>
        </div>
        <div className="flex flex-wrap items-center gap-6 font-label text-label-md text-light-inverse-on-surface/90 tabular-nums">
          <span>Keycloak OIDC · Healthy</span>
          <span>Stripe Connect · 99.98%</span>
          <span>412 Live Events · 1,420 bookings/hr</span>
        </div>
      </section>

      {/* Platform KPI Cards */}
      <section aria-label="Platform key metrics" className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-2.5 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <div className="flex items-center justify-between">
            <span className="font-label text-label-md text-light-on-surface-variant">Total Users</span>
            <span className="w-8 h-8 rounded bg-light-primary-container text-light-primary flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">group</span>
            </span>
          </div>
          <div className="flex items-baseline justify-between">
            <span className="font-headline text-headline-md text-light-on-surface tabular-nums">48,920</span>
            <span className="font-label text-label-sm text-on-success-container bg-success-container px-2 py-0.5 rounded-full tabular-nums">+6.4%</span>
          </div>
        </article>

        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-2.5 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <div className="flex items-center justify-between">
            <span className="font-label text-label-md text-light-on-surface-variant">Customers / Organizers</span>
            <span className="w-8 h-8 rounded bg-light-secondary-container text-light-secondary flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">storefront</span>
            </span>
          </div>
          <div className="flex items-baseline justify-between">
            <span className="font-headline text-headline-md text-light-on-surface tabular-nums">47.6k / 1,320</span>
          </div>
        </article>

        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-2.5 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <div className="flex items-center justify-between">
            <span className="font-label text-label-md text-light-on-surface-variant">Active Events</span>
            <span className="w-8 h-8 rounded bg-light-primary-container text-light-primary flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">event</span>
            </span>
          </div>
          <div className="flex items-baseline justify-between">
            <span className="font-headline text-headline-md text-light-on-surface tabular-nums">412</span>
            <span className="font-body text-body-sm text-light-on-surface-variant tabular-nums">1,890 total</span>
          </div>
        </article>

        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-2.5 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <div className="flex items-center justify-between">
            <span className="font-label text-label-md text-light-on-surface-variant">Platform Revenue (30d)</span>
            <span className="w-8 h-8 rounded bg-success-container text-on-success-container flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">payments</span>
            </span>
          </div>
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <span className="font-headline text-headline-md text-light-on-surface tabular-nums">$2,481,900</span>
            <span className="font-label text-label-sm text-on-success-container bg-success-container px-2 py-0.5 rounded-full tabular-nums">+11.8%</span>
          </div>
        </article>
      </section>

      {/* Pending Administrative Actions & Security Alerts */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        <div className="lg:col-span-7 bg-light-surface border border-light-outline-variant rounded-2xl shadow-card p-6 flex flex-col gap-4">
          <div className="flex items-center justify-between gap-4">
            <h2 className="font-title text-title-lg text-light-on-surface">Pending administrative actions</h2>
            <span className="font-label text-label-sm text-light-on-surface bg-light-surface-container px-2.5 py-0.5 rounded-full tabular-nums">
              3 open
            </span>
          </div>
          <div className="divide-y divide-light-outline-variant">
            <div className="py-3.5 flex items-center justify-between gap-4">
              <div className="flex flex-col">
                <span className="font-title text-title-md text-light-on-surface">
                  Organizer verification: Apex Live Audio
                </span>
                <span className="font-body text-body-sm text-light-on-surface-variant">
                  Submitted Stripe Connect &amp; KYB documentation · 2h ago
                </span>
              </div>
              <Link
                to="/organizer"
                className="px-3.5 py-1.5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change shrink-0"
              >
                Review
              </Link>
            </div>
            <div className="py-3.5 flex items-center justify-between gap-4">
              <div className="flex flex-col">
                <span className="font-title text-title-md text-light-on-surface">
                  Event moderation: Neon Warehouse Festival
                </span>
                <span className="font-body text-body-sm text-light-on-surface-variant">
                  Capacity exceeds venue threshold (5,000+) · 5h ago
                </span>
              </div>
              <Link
                to="/events"
                className="px-3.5 py-1.5 rounded-lg border border-light-outline-variant font-label text-label-md text-light-on-surface hover:border-light-outline hover:bg-light-surface-container-low transition-colors shrink-0"
              >
                Inspect
              </Link>
            </div>
          </div>
        </div>

        <div className="lg:col-span-5 bg-light-surface border border-light-outline-variant rounded-2xl shadow-card p-6 flex flex-col gap-4">
          <div className="flex items-center justify-between gap-4">
            <h2 className="font-title text-title-lg text-light-on-surface">Security alerts (UC9)</h2>
            <Link to="/admin/audit" className="font-label text-label-md text-light-primary hover:underline">
              Audit ledger
            </Link>
          </div>
          <div className="flex flex-col gap-3">
            <div className="p-3.5 rounded-xl bg-warning-container border border-warning/30 flex items-start gap-3">
              <span className="material-symbols-outlined text-on-warning-container text-[20px] shrink-0" aria-hidden="true">
                gpp_maybe
              </span>
              <div className="flex flex-col gap-0.5">
                <span className="font-label text-label-md text-on-warning-container">
                  Order 01941234…0010 · Score 82/100 (BLOCKED)
                </span>
                <span className="font-body text-body-sm text-on-warning-container">
                  Rule: DEVICE_VELOCITY_15 · Rate-limited &amp; auto-mitigated
                </span>
              </div>
            </div>
            <div className="p-3.5 rounded-xl bg-light-surface-container-low border border-light-outline-variant flex items-start gap-3">
              <span className="material-symbols-outlined text-success text-[20px] shrink-0" aria-hidden="true">
                passkey
              </span>
              <div className="flex flex-col gap-0.5">
                <span className="font-label text-label-md text-light-on-surface">MFA / Passkey adoption at 82.4%</span>
                <span className="font-body text-body-sm text-light-on-surface-variant">
                  100% of administrator accounts enforce WebAuthn.
                </span>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* Recent Platform Bookings */}
      <section className="bg-light-surface border border-light-outline-variant rounded-2xl shadow-card overflow-hidden">
        <div className="px-6 py-4 border-b border-light-outline-variant flex items-center justify-between gap-4">
          <h2 className="font-title text-title-lg text-light-on-surface">Recent platform bookings</h2>
          <Link to="/organizer/orders" className="font-label text-label-md text-light-primary hover:underline">
            View all bookings
          </Link>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead className="bg-light-surface-container-low border-b border-light-outline-variant">
              <tr>
                <th scope="col" className="px-5 py-3 font-label text-label-md text-light-on-surface-variant">Booking ref</th>
                <th scope="col" className="px-5 py-3 font-label text-label-md text-light-on-surface-variant">Event</th>
                <th scope="col" className="px-5 py-3 font-label text-label-md text-light-on-surface-variant">Organizer</th>
                <th scope="col" className="px-5 py-3 font-label text-label-md text-light-on-surface-variant">Payment</th>
                <th scope="col" className="px-5 py-3 font-label text-label-md text-light-on-surface-variant text-right">Amount</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-light-outline-variant">
              <tr>
                <td className="px-5 py-3.5 font-mono text-mono-md text-light-on-surface tabular-nums">TFG-2026-8492</td>
                <td className="px-5 py-3.5 font-body text-body-md text-light-on-surface">Maghreb DevSecOps &amp; Cloud Summit 2026</td>
                <td className="px-5 py-3.5 font-body text-body-md text-light-on-surface-variant">FST Security Collective</td>
                <td className="px-5 py-3.5"><span className="px-2.5 py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">Settled</span></td>
                <td className="px-5 py-3.5 font-body text-body-md text-light-on-surface text-right tabular-nums">309.90 MAD</td>
              </tr>
              <tr>
                <td className="px-5 py-3.5 font-mono text-mono-md text-light-on-surface tabular-nums">TFG-2026-8490</td>
                <td className="px-5 py-3.5 font-body text-body-md text-light-on-surface">Midnight Acoustic Philharmonic</td>
                <td className="px-5 py-3.5 font-body text-body-md text-light-on-surface-variant">Tangier Philharmonia Guild</td>
                <td className="px-5 py-3.5"><span className="px-2.5 py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">Settled</span></td>
                <td className="px-5 py-3.5 font-body text-body-md text-light-on-surface text-right tabular-nums">176.40 MAD</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      {/* Payment & Security Snapshot Row */}
      <section aria-label="Payment and security snapshot" className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-4 flex items-center justify-between shadow-card">
          <div className="flex flex-col">
            <span className="font-label text-label-sm text-light-on-surface-variant">Bookings (24h)</span>
            <span className="font-headline text-title-lg text-light-on-surface tabular-nums">3,842</span>
          </div>
          <span className="font-label text-label-sm text-on-success-container bg-success-container px-2 py-0.5 rounded-full tabular-nums">+8.1%</span>
        </article>
        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-4 flex items-center justify-between shadow-card">
          <div className="flex flex-col">
            <span className="font-label text-label-sm text-light-on-surface-variant">Successful Payments</span>
            <span className="font-headline text-title-lg text-light-on-surface tabular-nums">99.4%</span>
          </div>
          <span className="material-symbols-outlined text-success text-[20px]" aria-hidden="true">check_circle</span>
        </article>
        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-4 flex items-center justify-between shadow-card">
          <div className="flex flex-col">
            <span className="font-label text-label-sm text-light-on-surface-variant">Failed / Flagged</span>
            <span className="font-headline text-title-lg text-light-on-surface tabular-nums">19</span>
          </div>
          <span className="font-label text-label-sm text-on-warning-container bg-warning-container px-2 py-0.5 rounded-full">0.5%</span>
        </article>
        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-4 flex items-center justify-between shadow-card">
          <div className="flex flex-col">
            <span className="font-label text-label-sm text-light-on-surface-variant">OPA / Kyverno Policy</span>
            <span className="font-headline text-title-lg text-success">SLSA L3</span>
          </div>
          <span className="material-symbols-outlined text-light-primary text-[20px]" aria-hidden="true">verified_user</span>
        </article>
      </section>
    </DashboardShell>
  );
}
