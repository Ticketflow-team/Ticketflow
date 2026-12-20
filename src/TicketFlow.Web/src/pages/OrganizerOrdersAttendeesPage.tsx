import { formatMoney } from '../api/client';
import { DashboardShell } from '../components/DashboardShell';

const SAMPLE_ORDERS = [
  { id: '01941234-9001-7000-8000-000000000011', buyer: 'sub-88412', tier: 'VIP Courtyard', amountCents: 65000, status: 'Paid', scan: 'Valid' },
  { id: '01941234-9001-7000-8000-000000000012', buyer: 'sub-91004', tier: 'General Admission', amountCents: 25000, status: 'Paid', scan: 'Used (12:04Z)' },
  { id: '01941234-9001-7000-8000-000000000013', buyer: 'sub-33219', tier: 'General Admission', amountCents: 25000, status: 'Pending', scan: 'Not issued' },
];

export function OrganizerOrdersAttendeesPage() {
  return (
    <DashboardShell portal="organizer" title="Orders & Attendees">
      <p className="text-body-md text-light-on-surface-variant -mt-2">
        Real-time order reconciliation and ticket check-in status (UC6, UC7).
      </p>

      <div className="bg-light-surface rounded-md border border-light-outline-variant overflow-x-auto">
        <table className="w-full text-left border-collapse">
          <thead className="bg-light-surface-container-low text-label-md text-light-on-surface-variant">
            <tr>
              <th className="p-4">Order ID (GUIDv7)</th>
              <th className="p-4">Buyer Subject</th>
              <th className="p-4">Tier</th>
              <th className="p-4">Server Amount</th>
              <th className="p-4">Order Status</th>
              <th className="p-4">QR Check-in</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-light-outline-variant text-body-md">
            {SAMPLE_ORDERS.map((o) => (
              <tr key={o.id}>
                <td className="p-4 font-mono text-mono-sm">{o.id.slice(0, 18)}…</td>
                <td className="p-4 font-mono text-mono-sm">{o.buyer}</td>
                <td className="p-4">{o.tier}</td>
                <td className="p-4 font-mono">{formatMoney(o.amountCents)}</td>
                <td className="p-4">{o.status}</td>
                <td className="p-4">{o.scan}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </DashboardShell>
  );
}
