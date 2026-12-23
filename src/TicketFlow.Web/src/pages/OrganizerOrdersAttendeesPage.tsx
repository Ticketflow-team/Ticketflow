import { formatMoney } from '../api/client';
import { DashboardShell } from '../components/DashboardShell';
import { Badge } from '../components/ui';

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

      <div className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card overflow-x-auto">
        <table className="w-full text-left border-collapse">
          <thead className="bg-light-surface-container-low text-label-md text-light-on-surface-variant border-b border-light-outline-variant">
            <tr>
              <th scope="col" className="p-4">Order ID (GUIDv7)</th>
              <th scope="col" className="p-4">Buyer Subject</th>
              <th scope="col" className="p-4">Tier</th>
              <th scope="col" className="p-4">Server Amount</th>
              <th scope="col" className="p-4">Order Status</th>
              <th scope="col" className="p-4">QR Check-in</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-light-outline-variant text-body-md">
            {SAMPLE_ORDERS.map((o) => (
              <tr key={o.id} className="hover:bg-light-surface-container-low transition-colors">
                <td className="p-4 font-mono text-mono-sm text-light-on-surface">{o.id.slice(0, 18)}…</td>
                <td className="p-4 font-mono text-mono-sm text-light-on-surface-variant">{o.buyer}</td>
                <td className="p-4 text-light-on-surface">{o.tier}</td>
                <td className="p-4 font-mono text-light-on-surface">{formatMoney(o.amountCents)}</td>
                <td className="p-4">
                  <Badge tone={o.status === 'Paid' ? 'success' : 'warning'} dot>
                    {o.status}
                  </Badge>
                </td>
                <td className="p-4">
                  <Badge
                    tone={o.scan === 'Valid' ? 'success' : o.scan.startsWith('Used') ? 'neutral' : 'outline'}
                  >
                    {o.scan}
                  </Badge>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </DashboardShell>
  );
}
