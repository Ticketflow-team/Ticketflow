import { MOCK_AUDIT_LOG } from '../data/mockData';

export function AdminSecurityAuditPage() {
  return (
    <div className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div>
        <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">
          Security &amp; Hash-Chained Audit Logs
        </h1>
        <p className="text-body-md text-light-on-surface-variant">
          Append-only tamper-evident ledger (SHA256(PrevHash + payload), T08 / OWASP A09).
        </p>
      </div>

      <div className="bg-midnight-navy text-light-inverse-on-surface rounded-md border border-dark-outline overflow-x-auto">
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
    </div>
  );
}
