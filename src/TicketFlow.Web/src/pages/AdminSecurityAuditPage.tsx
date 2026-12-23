import { DashboardShell } from '../components/DashboardShell';
import { MOCK_AUDIT_LOG } from '../data/mockData';

export function AdminSecurityAuditPage() {
  return (
    <DashboardShell portal="admin" title="Security & Hash-Chained Audit Logs">
      <div className="flex flex-wrap items-center justify-between gap-3 -mt-2">
        <p className="text-body-md text-light-on-surface-variant">
          Append-only tamper-evident ledger (SHA256(PrevHash + payload), T08 / OWASP A09).
        </p>
        <span className="inline-flex items-center gap-1.5 rounded-full bg-success-container text-on-success-container px-3 py-1 font-label text-label-sm">
          <span className="material-symbols-outlined text-[16px]" aria-hidden="true">
            verified
          </span>
          Chain integrity verified
        </span>
      </div>

      <div className="bg-midnight-navy text-light-inverse-on-surface rounded-2xl border border-white/10 shadow-elevated overflow-x-auto">
        <table className="w-full text-left border-collapse">
          <thead className="bg-dark-surface-container text-label-md text-dark-on-surface-variant">
            <tr>
              <th className="p-4">Seq</th>
              <th className="p-4">Timestamp (UTC)</th>
              <th className="p-4">Actor</th>
              <th className="p-4">Action</th>
              <th className="p-4">Entity</th>
              <th className="p-4">Chained Hash</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-dark-outline-variant font-mono text-mono-sm">
            {MOCK_AUDIT_LOG.map((entry) => (
              <tr key={entry.seq}>
                <td className="p-4 text-dark-primary">#{entry.seq}</td>
                <td className="p-4">{entry.timestamp}</td>
                <td className="p-4">{entry.actor}</td>
                <td className="p-4 text-success">{entry.action}</td>
                <td className="p-4">{entry.entityType}</td>
                <td className="p-4 text-dark-on-surface-variant">{entry.hash.slice(0, 26)}…</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </DashboardShell>
  );
}
