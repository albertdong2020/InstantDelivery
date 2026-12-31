import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import 'bootstrap/dist/css/bootstrap.min.css';
import './site.css';
import { AboutPage } from './AboutPage';
import { AccountCreatedPage } from './AccountCreatedPage';
import { CostPage } from './CostPage';
import { HomePage } from './HomePage';
import { Layout } from './Layout';
import { LoginPage } from './LoginPage';
import { PackagesPage } from './PackagesPage';
import { PortalLayout } from './PortalLayout';
import { PortalRoot } from './PortalRoot';
import { ProfilePage } from './ProfilePage';
import { RequireLogin } from './RequireLogin';
import { SignupPage } from './SignupPage';
import { StatisticsPage } from './StatisticsPage';
import { TrackPage } from './TrackPage';
import { AddressStep } from './send/AddressStep';
import { DimensionsStep } from './send/DimensionsStep';
import { SendLayout } from './send/SendLayout';
import { SummaryStep } from './send/SummaryStep';

const root = document.getElementById('root');
if (!root) {
  throw new Error('missing #root');
}

createRoot(root).render(
  <StrictMode>
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<HomePage />} />
          <Route path="about" element={<AboutPage />} />
          <Route path="cost" element={<CostPage />} />
          <Route path="track/:id" element={<TrackPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
        <Route path="portal" element={<PortalRoot />}>
          <Route path="login" element={<LoginPage />} />
          <Route path="signup" element={<SignupPage />} />
          <Route path="account-created" element={<AccountCreatedPage />} />
          <Route element={<RequireLogin />}>
            <Route element={<PortalLayout />}>
              <Route path="packages" element={<PackagesPage />} />
              <Route path="send" element={<SendLayout />}>
                <Route index element={<Navigate to="/portal/send/address" replace />} />
                <Route path="address" element={<AddressStep />} />
                <Route path="dimensions" element={<DimensionsStep />} />
                <Route path="summary" element={<SummaryStep />} />
                <Route path="*" element={<Navigate to="/portal/send/address" replace />} />
              </Route>
              <Route path="statistics" element={<StatisticsPage />} />
              <Route path="profile" element={<ProfilePage />} />
            </Route>
          </Route>
          <Route index element={<Navigate to="/portal/packages" replace />} />
          <Route path="*" element={<Navigate to="/portal/packages" replace />} />
        </Route>
      </Routes>
    </BrowserRouter>
  </StrictMode>,
);
