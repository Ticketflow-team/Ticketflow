import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './auth/AuthContext';
import { Layout } from './components/Layout';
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

export function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Layout>
          <Routes>
            <Route path="/" element={<LandingPage />} />
            <Route path="/events" element={<EventCataloguePage />} />
            <Route path="/events/:id" element={<EventDetailsPage />} />
            <Route path="/checkout" element={<SecureCheckoutPage />} />
            <Route path="/dashboard" element={<CustomerDashboardPage />} />
            <Route path="/tickets/:id" element={<DigitalTicketPassPage />} />
            <Route path="/security" element={<CustomerSecuritySettingsPage />} />
            <Route path="/organizer" element={<OrganizerDashboardPage />} />
            <Route path="/organizer/events/new" element={<OrganizerCreateEventPage />} />
            <Route path="/organizer/orders" element={<OrganizerOrdersAttendeesPage />} />
            <Route path="/admin" element={<AdminDashboardPage />} />
            <Route path="/admin/audit" element={<AdminSecurityAuditPage />} />
            <Route path="/auth/callback" element={<CustomerDashboardPage />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </Layout>
      </BrowserRouter>
    </AuthProvider>
  );
}
