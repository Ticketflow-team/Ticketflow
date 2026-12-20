import { Link } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { SHOWCASE_EVENTS } from '../data/mockData';

export function OrganizerDashboardPage() {
  return (
    <div className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">Organizer Dashboard</h1>
          <p className="text-body-md text-light-on-surface-variant">
            Manage events, ticket inventory, revenue, and AI-suggested pricing bounds (UC7, UC12).
          </p>
        </div>
        <div className="flex gap-3">
          <Link
            to="/organizer/orders"
            className="px-4 py-2 rounded border border-light-outline-variant bg-light-surface font-label text-label-md"
          >
            Orders &amp; Attendees
          </Link>
          <Link
            to="/organizer/events/new"
            className="px-4 py-2 rounded bg-electric-blue text-light-on-primary font-label text-label-md"
          >
            + Create Event
          </Link>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant">
          <p className="text-label-md text-light-on-surface-variant">Gross Verified Revenue</p>
          <p className="font-headline text-headline-md mt-1">{formatMoney(14850000)}</p>
        </div>
        <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant">
          <p className="text-label-md text-light-on-surface-variant">Tickets Issued (Ed25519)</p>
          <p className="font-headline text-headline-md mt-1">612</p>
        </div>
        <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant">
          <p className="text-label-md text-light-on-surface-variant">Active Published Events</p>
          <p className="font-headline text-headline-md mt-1">{SHOWCASE_EVENTS.length}</p>
        </div>
      </div>

      <section className="bg-light-surface rounded-md border border-light-outline-variant p-5 flex flex-col gap-3">
        <h2 className="font-title text-title-lg">Your Events</h2>
        <div className="divide-y divide-light-outline-variant">
          {SHOWCASE_EVENTS.map((ev) => (
            <div key={ev.id} className="py-3 flex items-center justify-between gap-4">
              <div>
                <p className="font-title text-title-md">{ev.title}</p>
                <p className="text-body-sm text-light-on-surface-variant">
                  {ev.venue} · {ev.status}
                </p>
              </div>
              <Link to={`/events/${ev.id}`} className="font-label text-label-md text-electric-blue hover:underline">
                View listing
              </Link>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}
