import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider, useAuth, type UserRole } from './auth/AuthContext';
import { AuthGate } from './components/AuthGate';
import { ChatWidget } from './components/ChatWidget';
import { Layout } from './components/Layout';
import { AccountPage } from './pages/AccountPage';
import { AdminDashboardPage } from './pages/AdminDashboardPage';
import { AdminSecurityAuditPage } from './pages/AdminSecurityAuditPage';
import { CustomerDashboardPage } from './pages/CustomerDashboardPage';
import { CustomerSecuritySettingsPage } from './pages/CustomerSecuritySettingsPage';
import { DigitalTicketPassPage } from './pages/DigitalTicketPassPage';
import { EventCataloguePage } from './pages/EventCataloguePage';
import { EventDetailsPage } from './pages/EventDetailsPage';
import { LandingPage } from './pages/LandingPage';
import { OrganizerCreateEventPage } from './pages/OrganizerCreateEventPage';
import { OrganizerDashboardPage } from './pages/OrganizerDashboardPage';
import { OrganizerOrdersAttendeesPage } from './pages/OrganizerOrdersAttendeesPage';
import { SecureCheckoutPage } from './pages/SecureCheckoutPage';
import type { ReactNode } from 'react';

function AuthCallbackPage() {
  const { isLoading, isAuthenticated, homeRoute } = useAuth();

  if (isLoading) {
    return (
      <Layout>
        <div className="flex-1 flex items-center justify-center p-12">
          <div className="bg-light-surface border border-light-outline-variant rounded-md p-6 flex items-center gap-3 shadow-sm">
            <span className="material-symbols-outlined text-electric-blue animate-spin" aria-hidden="true">
              progress_activity
            </span>
            <span className="font-label text-label-lg">Completing Keycloak PKCE sign-in…</span>
          </div>
        </div>
      </Layout>
    );
  }

  return <Navigate to={isAuthenticated ? homeRoute : '/'} replace />;
}

function ProtectedRoute({
  allowedRoles,
  areaLabel,
  children,
}: {
  allowedRoles?: UserRole[];
  areaLabel: string;
  children: ReactNode;
}) {
  const { isAuthenticated, isLoading, roles, homeRoute } = useAuth();

  if (isLoading) {
    return null;
  }

  if (!isAuthenticated) {
    return <AuthGate areaLabel={areaLabel} />;
  }

  if (allowedRoles && roles.length > 0 && !allowedRoles.some((r) => roles.includes(r))) {
    return <Navigate to={homeRoute} replace />;
  }

  return <>{children}</>;
}

export function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          {/* Public Browsing Routes */}
          <Route path="/" element={<Layout><LandingPage /></Layout>} />
          <Route path="/events" element={<Layout><EventCataloguePage /></Layout>} />
          <Route path="/events/:id" element={<Layout><EventDetailsPage /></Layout>} />

          {/* Authenticated Checkout */}
          <Route
            path="/checkout"
            element={
              <ProtectedRoute areaLabel="Secure Checkout">
                <Layout><SecureCheckoutPage /></Layout>
              </ProtectedRoute>
            }
          />

          {/* Customer Portal Routes */}
          <Route
            path="/dashboard"
            element={
              <ProtectedRoute allowedRoles={['customer', 'client', 'admin']} areaLabel="your Customer Portal & Tickets">
                <CustomerDashboardPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/tickets/:id"
            element={
              <ProtectedRoute allowedRoles={['customer', 'client', 'admin']} areaLabel="your Digital QR Pass">
                <DigitalTicketPassPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/account"
            element={
              <ProtectedRoute allowedRoles={['customer', 'client', 'admin']} areaLabel="Mon compte">
                <AccountPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/security"
            element={
              <ProtectedRoute areaLabel="Security & Passkey Settings">
                <CustomerSecuritySettingsPage />
              </ProtectedRoute>
            }
          />

          {/* Organizer Workspace Routes */}
          <Route
            path="/organizer"
            element={
              <ProtectedRoute allowedRoles={['organizer', 'admin']} areaLabel="the Organizer Workspace">
                <OrganizerDashboardPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/organizer/events/new"
            element={
              <ProtectedRoute allowedRoles={['organizer', 'admin']} areaLabel="Event Creation & Ticket Tiers">
                <OrganizerCreateEventPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/organizer/orders"
            element={
              <ProtectedRoute allowedRoles={['organizer', 'admin']} areaLabel="Organizer Orders & Payouts">
                <OrganizerOrdersAttendeesPage />
              </ProtectedRoute>
            }
          />

          {/* Administrator Control Center Routes */}
          <Route
            path="/admin"
            element={
              <ProtectedRoute allowedRoles={['admin']} areaLabel="the Administrator Control Center">
                <AdminDashboardPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/admin/audit"
            element={
              <ProtectedRoute allowedRoles={['admin']} areaLabel="Security & Audit Logs">
                <AdminSecurityAuditPage />
              </ProtectedRoute>
            }
          />

          {/* Keycloak OIDC PKCE Callback — redirects to role-specific dashboard */}
          <Route path="/auth/callback" element={<AuthCallbackPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
        <ChatWidget />
      </BrowserRouter>
    </AuthProvider>
  );
}
