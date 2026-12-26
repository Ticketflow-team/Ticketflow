import { useMemo, useState } from 'react';
import { Download, Search } from 'lucide-react';
import { money, type TicketOrder } from '../lib/format';
import { formatDateTime } from '../lib/demo';
import { usePortalOrders } from '../lib/usePortalOrders';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type OrganizerOrdersProps = {
  user: User;
  tickets: TicketOrder[];
  notify: (message: string) => void;
};

type StatusFilter = 'all' | 'paid' | 'pending' | 'refunded';

function csvCell(value: string | number): string {
  const text = String(value);
  return /[",\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
}

export function OrganizerOrders({ user, tickets, notify }: OrganizerOrdersProps) {
  const orders = usePortalOrders(tickets);
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState<StatusFilter>('all');

  const filtered = useMemo(() => {
    const needle = query.trim().toLowerCase();
    return orders.filter((order) => {
      const matchesStatus = status === 'all' || order.status === status;
      const matchesQuery =
        !needle ||
        [order.id, order.buyer, order.email, order.eventTitle, order.tier].join(' ').toLowerCase().includes(needle);
      return matchesStatus && matchesQuery;
    });
  }, [orders, query, status]);

  const collected = filtered
    .filter((order) => order.status === 'paid')
    .reduce((sum, order) => sum + order.amount, 0);

  function exportCsv() {
    const header = ['Order ID', 'Buyer', 'Email', 'Event', 'Tier', 'Qty', 'Amount (MAD)', 'Status', 'Checked in', 'Created at'];
    const rows = filtered.map((order) => [
      order.id,
      order.buyer,
      order.email,
      order.eventTitle,
      order.tier,
      order.qty,
      order.amount.toFixed(2),
      order.status,
      order.checkedIn ? 'yes' : 'no',
      order.createdAt,
    ]);
    const csv = [header, ...rows].map((row) => row.map(csvCell).join(',')).join('\r\n');
    const blob = new Blob([`\uFEFF${csv}`], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `ticketflow-orders-${new Date().toISOString().slice(0, 10)}.csv`;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
    notify(`Exported ${filtered.length} order${filtered.length === 1 ? '' : 's'} to CSV.`);
  }

  return (
    <DashboardShell
      role="organizer"
      user={user}
      title="Orders & attendees"
      subtitle="Reconcile payments, check-ins and refunds in one table."
      actions={
        <button type="button" className="ws-btn ws-btn--primary" onClick={exportCsv} disabled={filtered.length === 0}>
          <Download size={15} aria-hidden="true" />
          Export CSV
        </button>
      }
    >
      <div className="ws-grid ws-grid--4">
        <article className="ws-kpi">
          <span className="ws-kpi-label">Orders shown</span>
          <strong className="ws-kpi-value">{filtered.length}</strong>
          <span className="ws-kpi-foot">of {orders.length} total</span>
        </article>
        <article className="ws-kpi">
          <span className="ws-kpi-label">Collected (paid)</span>
          <strong className="ws-kpi-value">{money(collected)}</strong>
          <span className="ws-kpi-foot">Demo amounts include the 6% fee</span>
        </article>
        <article className="ws-kpi">
          <span className="ws-kpi-label">Pending payment</span>
          <strong className="ws-kpi-value">{orders.filter((order) => order.status === 'pending').length}</strong>
          <span className="ws-kpi-foot">Awaiting confirmation</span>
        </article>
        <article className="ws-kpi">
          <span className="ws-kpi-label">Checked in</span>
          <strong className="ws-kpi-value">{orders.filter((order) => order.checkedIn).length}</strong>
          <span className="ws-kpi-foot">Scanned at the gate</span>
        </article>
      </div>

      <section className="ws-card ws-card--flush">
        <div className="ws-table-card">
          <div className="ws-toolbar" style={{ padding: '0 12px' }}>
            <div className="ws-toolbar-group" style={{ flex: 1 }}>
              <label className="ws-search">
                <Search size={15} aria-hidden="true" />
                <span className="sr-only">Search orders</span>
                <input
                  className="ws-input"
                  type="search"
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                  placeholder="Search order, buyer, event or tier"
                />
              </label>
            </div>
            <div className="ws-toolbar-group">
              <label>
                <span className="sr-only">Filter by status</span>
                <select
                  className="ws-select"
                  value={status}
                  onChange={(event) => setStatus(event.target.value as StatusFilter)}
                >
                  <option value="all">All statuses</option>
                  <option value="paid">Paid</option>
                  <option value="pending">Pending</option>
                  <option value="refunded">Refunded</option>
                </select>
              </label>
            </div>
          </div>

          {filtered.length > 0 ? (
            <div className="ws-table-wrap">
              <table className="ws-table">
                <thead>
                  <tr>
                    <th>Order</th>
                    <th>Buyer</th>
                    <th>Event</th>
                    <th>Tier</th>
                    <th className="num">Qty</th>
                    <th className="num">Amount</th>
                    <th>Status</th>
                    <th>Check-in</th>
                    <th>Placed</th>
                  </tr>
                </thead>
                <tbody>
                  {filtered.map((order) => (
                    <tr key={order.id}>
                      <td className="mono">{order.id}</td>
                      <td>
                        <strong>{order.buyer}</strong>
                        <br />
                        <small style={{ color: 'var(--muted)' }}>{order.email}</small>
                      </td>
                      <td>{order.eventTitle}</td>
                      <td>{order.tier}</td>
                      <td className="num">{order.qty}</td>
                      <td className="num">{money(order.amount)}</td>
                      <td>
                        <span className={`pill-status pill-status--${order.status}`}>
                          {order.status.charAt(0).toUpperCase() + order.status.slice(1)}
                        </span>
                      </td>
                      <td>
                        <span className={`pill-status ${order.checkedIn ? 'pill-status--paid' : 'pill-status--neutral'}`}>
                          {order.checkedIn ? 'Checked in' : 'Not yet'}
                        </span>
                      </td>
                      <td>{formatDateTime(order.createdAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <div className="ws-empty">
              <Search size={24} aria-hidden="true" />
              <p>No orders match those filters. Try another search or status.</p>
            </div>
          )}
        </div>
      </section>

      <p className="ws-note">
        Amounts here are demo data. In production the server computes totals, creates the payment intent
        and records refunds in the audit log. Use Export CSV for offline reconciliation.
      </p>
    </DashboardShell>
  );
}
