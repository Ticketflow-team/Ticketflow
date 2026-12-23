import { useEffect, useMemo, useState, type FormEvent } from 'react';
import {
  formatMoney,
  getMyOrders,
  getMyProfile,
  getMyTickets,
  updateMyProfile,
  type OrderDto,
  type ProfileDetailsDto,
  type TicketDto,
} from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { DashboardShell } from '../components/DashboardShell';

const LANGUAGES: Array<{ value: string; label: string }> = [
  { value: 'fr', label: 'Français' },
  { value: 'en', label: 'English' },
  { value: 'ar', label: 'العربية' },
];

function initials(name: string): string {
  return (
    name
      .split(/[.\s_@-]+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((p) => p[0]?.toUpperCase() ?? '')
      .join('') || 'TF'
  );
}

function formatDate(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? '—' : d.toLocaleDateString('fr-FR', { day: '2-digit', month: 'short', year: 'numeric' });
}

const CARD = 'bg-light-surface rounded-[14px] border border-light-outline-variant shadow-card';
const LABEL = 'font-label text-label-sm uppercase tracking-wide text-light-on-surface-variant';
const FIELD =
  'w-full h-[38px] px-3 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest font-body text-body-md text-light-on-surface focus:outline-none focus:border-surgical-teal focus:ring-[3px] focus:ring-surgical-teal/20 transition-shadow';

export function AccountPage() {
  const { accessToken, userName, roles } = useAuth();

  const [profile, setProfile] = useState<ProfileDetailsDto | null>(null);
  const [orders, setOrders] = useState<OrderDto[]>([]);
  const [tickets, setTickets] = useState<TicketDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Champs éditables
  const [displayName, setDisplayName] = useState('');
  const [phone, setPhone] = useState('');
  const [city, setCity] = useState('');
  const [country, setCountry] = useState('');
  const [language, setLanguage] = useState('fr');
  const [marketing, setMarketing] = useState(false);

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.allSettled([
      getMyProfile(accessToken),
      getMyOrders(accessToken),
      getMyTickets(accessToken),
    ]).then((results) => {
      if (!active) return;
      if (results[0].status === 'fulfilled') {
        const p = results[0].value;
        setProfile(p);
        setDisplayName(p.displayName || userName);
        setPhone(p.phone ?? '');
        setCity(p.city ?? '');
        setCountry(p.country ?? '');
        setLanguage(p.preferredLanguage || 'fr');
        setMarketing(p.marketingEmailsOptIn);
      }
      if (results[1].status === 'fulfilled') setOrders(results[1].value);
      if (results[2].status === 'fulfilled') setTickets(results[2].value);
      setLoading(false);
    });
    return () => {
      active = false;
    };
  }, [accessToken, userName]);

  const paidCount = useMemo(() => orders.filter((o) => o.status === 'Paid').length, [orders]);
  const displayed = displayName || userName || 'Client';

  const save = async (e: FormEvent) => {
    e.preventDefault();
    if (saving) return;
    setSaving(true);
    setSaved(false);
    setError(null);
    try {
      const updated = await updateMyProfile(
        {
          displayName: displayName.trim(),
          phone: phone.trim() || null,
          city: city.trim() || null,
          country: country.trim().toUpperCase() || null,
          preferredLanguage: language,
          marketingEmailsOptIn: marketing,
        },
        accessToken,
      );
      setProfile(updated);
      setSaved(true);
      window.setTimeout(() => setSaved(false), 3000);
    } catch {
      setError("Impossible d'enregistrer. Vérifiez vos informations et réessayez.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <DashboardShell portal="customer" title="Mon compte">
      {/* En-tête identité */}
      <section className={`${CARD} p-5 flex flex-col sm:flex-row sm:items-center gap-4`}>
        <div className="w-16 h-16 rounded-full bg-gradient-to-br from-midnight-navy to-surgical-teal text-white flex items-center justify-center font-headline text-headline-md shrink-0 shadow-elevated">
          {initials(displayed)}
        </div>
        <div className="flex-1 min-w-0">
          <h2 className="font-headline text-headline-md text-light-on-surface truncate">{displayed}</h2>
          <p className="font-body text-body-sm text-light-on-surface-variant">@{userName}</p>
          <div className="flex flex-wrap items-center gap-2 mt-2">
            {roles.map((r) => (
              <span key={r} className="px-2.5 py-0.5 rounded-full bg-surgical-teal-container text-on-surgical-teal-container border border-surgical-teal/20 font-label text-label-sm capitalize">
                {r}
              </span>
            ))}
            {profile && (
              <span className="font-label text-label-sm text-light-on-surface-variant">
                Membre depuis {formatDate(profile.createdAt)}
              </span>
            )}
          </div>
        </div>
      </section>

      {/* Tuiles de stats */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        {[
          { label: 'Billets', value: tickets.length, icon: 'confirmation_number' },
          { label: 'Commandes', value: orders.length, icon: 'receipt_long' },
          { label: 'Payées', value: paidCount, icon: 'task_alt' },
          { label: 'Langue', value: (LANGUAGES.find((l) => l.value === language)?.label ?? language), icon: 'translate' },
        ].map((t) => (
          <div key={t.label} className={`${CARD} p-4`}>
            <div className="flex items-center justify-between">
              <span className={LABEL}>{t.label}</span>
              <span className="material-symbols-outlined text-[18px] text-surgical-teal" aria-hidden="true">{t.icon}</span>
            </div>
            <div className="mt-1 font-headline text-headline-lg text-light-on-surface tabular-nums">{t.value}</div>
          </div>
        ))}
      </div>

      {/* Formulaire + Timeline */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
        {/* Colonne édition */}
        <form onSubmit={save} className="lg:col-span-7 flex flex-col gap-5">
          <section className={`${CARD} p-5 flex flex-col gap-4`}>
            <h3 className="font-title text-title-lg text-light-on-surface">Coordonnées</h3>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <label className="flex flex-col gap-1.5 sm:col-span-2">
                <span className={LABEL}>Nom affiché</span>
                <input className={FIELD} value={displayName} maxLength={120} onChange={(e) => setDisplayName(e.target.value)} placeholder="Votre nom" />
              </label>
              <label className="flex flex-col gap-1.5">
                <span className={LABEL}>Téléphone</span>
                <input className={FIELD} value={phone} maxLength={32} onChange={(e) => setPhone(e.target.value)} placeholder="+212 6 12 34 56 78" />
              </label>
              <label className="flex flex-col gap-1.5">
                <span className={LABEL}>Ville</span>
                <input className={FIELD} value={city} maxLength={100} onChange={(e) => setCity(e.target.value)} placeholder="Casablanca" />
              </label>
              <label className="flex flex-col gap-1.5">
                <span className={LABEL}>Pays (ISO-2)</span>
                <input className={`${FIELD} uppercase`} value={country} maxLength={2} onChange={(e) => setCountry(e.target.value)} placeholder="MA" />
              </label>
            </div>
          </section>

          <section className={`${CARD} p-5 flex flex-col gap-4`}>
            <h3 className="font-title text-title-lg text-light-on-surface">Préférences</h3>
            <label className="flex flex-col gap-1.5 max-w-xs">
              <span className={LABEL}>Langue préférée</span>
              <select className={FIELD} value={language} onChange={(e) => setLanguage(e.target.value)}>
                {LANGUAGES.map((l) => (
                  <option key={l.value} value={l.value}>{l.label}</option>
                ))}
              </select>
            </label>
            <label className="flex items-start gap-3 cursor-pointer">
              <input
                type="checkbox"
                checked={marketing}
                onChange={(e) => setMarketing(e.target.checked)}
                className="mt-0.5 w-4 h-4 rounded accent-surgical-teal"
              />
              <span className="font-body text-body-md text-light-on-surface">
                Recevoir les emails marketing (nouveaux événements, offres)
              </span>
            </label>
          </section>

          <div className="flex items-center gap-3">
            <button
              type="submit"
              disabled={saving || loading}
              className="inline-flex items-center gap-2 px-4 py-2.5 rounded-lg bg-surgical-teal text-white font-label text-label-lg hover:bg-surgical-teal-dark transition-colors disabled:opacity-50"
            >
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">save</span>
              {saving ? 'Enregistrement…' : 'Enregistrer'}
            </button>
            {saved && (
              <span className="inline-flex items-center gap-1.5 font-label text-label-md text-on-surgical-teal-container animate-fade-in-up">
                <span className="material-symbols-outlined text-[18px]" aria-hidden="true">check_circle</span>
                Enregistré
              </span>
            )}
            {error && <span className="font-label text-label-md text-error">{error}</span>}
          </div>
        </form>

        {/* Colonne activité (timeline) */}
        <section className={`lg:col-span-5 ${CARD} p-5 flex flex-col gap-4`}>
          <h3 className="font-title text-title-lg text-light-on-surface">Activité récente</h3>
          {loading ? (
            <p className="font-body text-body-sm text-light-on-surface-variant">Chargement…</p>
          ) : orders.length === 0 ? (
            <p className="font-body text-body-sm text-light-on-surface-variant">
              Aucune commande pour l'instant. Parcourez les événements pour acheter votre premier billet.
            </p>
          ) : (
            <ol className="relative flex flex-col gap-5 before:absolute before:left-[7px] before:top-1 before:bottom-1 before:w-px before:bg-light-outline-variant">
              {orders.slice(0, 6).map((o) => (
                <li key={o.id} className="relative pl-7">
                  <span className="absolute left-0 top-1 w-3.5 h-3.5 rounded-full border-2 border-surgical-teal bg-light-surface" aria-hidden="true" />
                  <div className="flex items-center justify-between gap-2">
                    <span className="font-label text-label-sm text-light-on-surface-variant">{formatDate(o.createdAt)}</span>
                    <StatusBadge status={o.status} />
                  </div>
                  <p className="font-title text-title-md text-light-on-surface tabular-nums">
                    {formatMoney(o.amountCents, o.currency)}
                  </p>
                  <p className="font-body text-body-sm text-light-on-surface-variant">Commande #{o.id.slice(0, 8)}</p>
                </li>
              ))}
            </ol>
          )}
        </section>
      </div>
    </DashboardShell>
  );
}

function StatusBadge({ status }: { status: string }) {
  const map: Record<string, string> = {
    Paid: 'bg-success-container text-on-success-container',
    Pending: 'bg-light-surface-container-high text-light-on-surface-variant',
    Cancelled: 'bg-light-surface-container-high text-light-on-surface-variant',
    Refunded: 'bg-light-secondary-container text-light-on-secondary-container',
  };
  const label: Record<string, string> = {
    Paid: 'Payée',
    Pending: 'En attente',
    Cancelled: 'Annulée',
    Refunded: 'Remboursée',
  };
  return (
    <span className={`px-2 py-0.5 rounded-md font-label text-label-sm ${map[status] ?? 'bg-light-surface-container-high text-light-on-surface-variant'}`}>
      {label[status] ?? status}
    </span>
  );
}
