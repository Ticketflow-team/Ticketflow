import { Link } from 'react-router-dom';

export function AdminDashboardPage() {
  return (
    <div className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">
            Administrator Overview Console
          </h1>
          <p className="text-body-md text-light-on-surface-variant">
            Platform health, UC9 deterministic anti-fraud scoring, and compliance governance.
          </p>
        </div>
        <Link
          to="/admin/audit"
          className="self-start px-4 py-2 rounded bg-midnight-navy text-light-inverse-on-surface font-label text-label-md"
        >
          View Hash-Chained Audit Log →
        </Link>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant">
          <p className="text-label-md text-light-on-surface-variant">Risk Gate Policy</p>
          <p className="font-headline text-headline-md text-success mt-1">OPA / Conftest ENFORCED</p>
        </div>
        <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant">
          <p className="text-label-md text-light-on-surface-variant">High-Risk Fraud Orders Blocked</p>
          <p className="font-headline text-headline-md mt-1">3</p>
        </div>
        <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant">
          <p className="text-label-md text-light-on-surface-variant">Admission Policy (Kyverno)</p>
          <p className="font-headline text-headline-md text-success mt-1">SLSA L3 + Cosign OIDC</p>
        </div>
      </div>

      <section className="bg-light-surface rounded-md border border-light-outline-variant p-5 flex flex-col gap-3">
        <h2 className="font-title text-title-lg">UC9 Anti-Fraud Evaluation Queue</h2>
        <div className="p-4 rounded bg-warning-container text-on-warning-container flex flex-col gap-1">
          <div className="flex items-center justify-between font-label text-label-lg">
            <span>Order 01941234-9001…0010 · Deterministic Score: 82 / 100 (BLOCKED)</span>
            <span className="font-mono text-mono-sm">Rule: DEVICE_VELOCITY_15</span>
          </div>
          <p className="text-body-sm">
            LLM Explanation (Advisory only): Device fingerprint shared across 15 distinct buyer accounts within 4 minutes.
          </p>
        </div>
      </section>
    </div>
  );
}
