import { Link } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { DashboardShell } from '../components/DashboardShell';
import { SHOWCASE_EVENTS } from '../data/mockData';

export function OrganizerDashboardPage() {
  return (
    <DashboardShell
      portal="organizer"
      title="Organizer overview"
      actions={
        <div className="flex gap-2">
          <Link
            to="/organizer/orders"
            className="hidden sm:inline-flex px-3.5 py-2 rounded-lg border border-light-outline-variant bg-light-surface font-label text-label-md hover:border-light-outline hover:bg-light-surface-container-low transition-colors"
          >
            Orders &amp; Attendees
          </Link>
          <Link
            to="/organizer/events/new"
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change"
          >
            <span className="material-symbols-outlined text-[18px]" aria-hidden="true">add</span>
            <span>Create event</span>
          </Link>
        </div>
      }
    >
      {/* Live Box Office Pulse Banner */}
      <section
        aria-label="Live box office status"
        className="relative bg-midnight-navy text-light-inverse-on-surface rounded-2xl overflow-hidden border border-white/10 shadow-elevated"
      >
        <img
          src="/images/hero-stage.png"
          alt="Live box office stage"
          className="absolute inset-0 w-full h-full object-cover opacity-35"
        />
        <div className="relative bg-gradient-to-r from-midnight-navy via-midnight-navy/90 to-midnight-navy/65 px-6 py-4 flex flex-wrap items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <span className="w-2.5 h-2.5 rounded-full bg-success shrink-0" aria-hidden="true" />
            <div className="flex flex-col">
              <span className="font-title text-title-md text-light-inverse-on-surface">
                Live Box Office · Maghreb DevSecOps &amp; Cloud Summit 2026
              </span>
              <span className="font-body text-body-sm text-dark-on-surface-variant tabular-nums">
                142 tickets sold today · 86% capacity reached · 48 scans/min gate capacity · Stripe Connect active
              </span>
            </div>
          </div>
          <Link
            to="/organizer/events/new"
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change shrink-0"
          >
            <span>Manage live event</span>
            <span className="material-symbols-outlined text-[16px]" aria-hidden="true">arrow_forward</span>
          </Link>
        </div>
      </section>

      {/* KPI Row (4 Cards matching Stitch) */}
      <section aria-label="Key metrics" className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-3 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <header className="flex items-center justify-between gap-2">
            <h2 className="font-label text-label-md text-light-on-surface-variant">Gross ticket revenue</h2>
            <span className="w-8 h-8 rounded bg-light-primary-container text-light-primary flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">payments</span>
            </span>
          </header>
          <div className="flex items-baseline justify-between gap-2">
            <p className="font-headline text-headline-md text-light-on-surface tabular-nums">{formatMoney(14850000)}</p>
            <span className="font-label text-label-sm text-on-success-container bg-success-container px-2 py-0.5 rounded-full tabular-nums">+14.2%</span>
          </div>
        </article>

        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-3 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <header className="flex items-center justify-between gap-2">
            <h2 className="font-label text-label-md text-light-on-surface-variant">Tickets sold (30d)</h2>
            <span className="w-8 h-8 rounded bg-light-secondary-container text-light-secondary flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">confirmation_number</span>
            </span>
          </header>
          <div className="flex items-baseline justify-between gap-2">
            <p className="font-headline text-headline-md text-light-on-surface tabular-nums">1,284</p>
            <span className="font-label text-label-sm text-on-success-container bg-success-container px-2 py-0.5 rounded-full tabular-nums">+9.4%</span>
          </div>
        </article>

        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-3 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <header className="flex items-center justify-between gap-2">
            <h2 className="font-label text-label-md text-light-on-surface-variant">Active events</h2>
            <span className="w-8 h-8 rounded bg-light-primary-container text-light-primary flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">event_available</span>
            </span>
          </header>
          <div className="flex items-baseline justify-between gap-2">
            <p className="font-headline text-headline-md text-light-on-surface tabular-nums">{SHOWCASE_EVENTS.length}</p>
            <span className="font-label text-label-sm text-light-on-surface-variant">2 upcoming</span>
          </div>
        </article>

        <article className="bg-light-surface border border-light-outline-variant rounded-2xl p-5 flex flex-col gap-3 shadow-card hover:shadow-card-hover transition-shadow duration-surface-enter">
          <header className="flex items-center justify-between gap-2">
            <h2 className="font-label text-label-md text-light-on-surface-variant">Checkout conversion</h2>
            <span className="w-8 h-8 rounded bg-success-container text-on-success-container flex items-center justify-center">
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">verified</span>
            </span>
          </header>
          <div className="flex items-baseline justify-between gap-2">
            <p className="font-headline text-headline-md text-light-on-surface tabular-nums">74.8%</p>
            <span className="font-label text-label-sm text-on-success-container bg-success-container px-2 py-0.5 rounded-full tabular-nums">+2.1%</span>
          </div>
        </article>
      </section>

      {/* Sales Trend & Event Performance */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        <div className="lg:col-span-8 bg-light-surface border border-light-outline-variant rounded-2xl p-6 flex flex-col gap-5 shadow-card">
          <div className="flex flex-wrap items-center justify-between gap-4">
            <div className="flex flex-col">
              <h2 className="font-title text-title-lg text-light-on-surface">Ticket sales trend</h2>
              <p className="font-body text-body-sm text-light-on-surface-variant">
                Daily gross revenue across published events (7D)
              </p>
            </div>
            <div className="inline-flex items-center rounded border border-light-outline-variant bg-light-surface-container-low p-0.5 font-label text-label-sm shrink-0">
              <span className="px-2.5 py-1 rounded bg-light-surface text-light-on-surface shadow-sm">7D</span>
              <span className="px-2.5 py-1 text-light-on-surface-variant">30D</span>
              <span className="px-2.5 py-1 text-light-on-surface-variant">Season</span>
            </div>
          </div>

          <div className="grid grid-cols-7 gap-3 items-end h-44 pt-4 border-b border-light-outline-variant pb-3">
            {[
              { day: 'Mon', h: 'h-16', color: 'bg-light-primary-container' },
              { day: 'Tue', h: 'h-24', color: 'bg-light-primary-container' },
              { day: 'Wed', h: 'h-32', color: 'bg-electric-blue' },
              { day: 'Thu', h: 'h-20', color: 'bg-light-primary-container' },
              { day: 'Fri', h: 'h-36', color: 'bg-electric-blue' },
              { day: 'Sat', h: 'h-40', color: 'bg-light-primary' },
              { day: 'Sun', h: 'h-28', color: 'bg-violet-accent' },
            ].map((bar) => (
              <div key={bar.day} className="flex flex-col items-center gap-2 h-full justify-end">
                <div className={`w-full max-w-10 rounded-t ${bar.h} ${bar.color}`} />
                <span className="font-label text-label-sm text-light-on-surface-variant">{bar.day}</span>
              </div>
            ))}
          </div>
        </div>

        <div className="lg:col-span-4 bg-light-surface border border-light-outline-variant rounded-2xl p-6 flex flex-col gap-4 shadow-card">
          <h2 className="font-title text-title-lg text-light-on-surface">Event performance</h2>
          <div className="flex flex-col gap-4">
            {SHOWCASE_EVENTS.slice(0, 3).map((ev, idx) => {
              const pcts = ['86%', '92%', '64%'];
              const widths = ['w-5/6', 'w-11/12', 'w-2/3'];
              const colors = ['bg-electric-blue', 'bg-success', 'bg-violet-accent'];
              return (
                <div key={ev.id} className="flex items-center gap-3">
                  <img src={ev.imageUrl} alt={ev.title} className="w-10 h-10 rounded object-cover shrink-0" />
                  <div className="flex-1 flex flex-col gap-1.5 min-w-0">
                    <div className="flex items-center justify-between font-label text-label-md gap-2">
                      <span className="text-light-on-surface truncate">{ev.title}</span>
                      <span className="text-light-on-surface-variant tabular-nums shrink-0">{pcts[idx]}</span>
                    </div>
                    <div className="w-full h-2 rounded-full bg-light-surface-container overflow-hidden">
                      <div className={`h-full rounded-full ${widths[idx]} ${colors[idx]}`} />
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      </section>

      {/* Your Events */}
      <section className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-6 flex flex-col gap-3">
        <div className="flex items-center justify-between">
          <h2 className="font-title text-title-lg text-light-on-surface">Published Events &amp; Inventory</h2>
          <Link to="/organizer/orders" className="font-label text-label-md text-light-primary hover:underline">
            Orders &amp; attendees →
          </Link>
        </div>
        <div className="divide-y divide-light-outline-variant">
          {SHOWCASE_EVENTS.map((ev) => (
            <div key={ev.id} className="py-3 flex items-center justify-between gap-4">
              <div className="flex items-center gap-3 min-w-0">
                <img src={ev.imageUrl} alt={ev.title} className="w-12 h-12 rounded object-cover shrink-0" />
                <div className="min-w-0">
                  <p className="font-title text-title-md truncate">{ev.title}</p>
                  <p className="text-body-sm text-light-on-surface-variant truncate">
                    {ev.venue} · {ev.city} · {ev.status}
                  </p>
                </div>
              </div>
              <Link to={`/events/${ev.id}`} className="font-label text-label-md text-electric-blue hover:underline shrink-0">
                View listing
              </Link>
            </div>
          ))}
        </div>
      </section>
    </DashboardShell>
  );
}
