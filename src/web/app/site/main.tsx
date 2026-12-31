import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import 'bootstrap/dist/css/bootstrap.min.css';
import './site.css';
import { AboutPage } from './AboutPage';
import { CostPage } from './CostPage';
import { HomePage } from './HomePage';
import { Layout } from './Layout';
import { PortalPage } from './PortalPage';
import { TrackPage } from './TrackPage';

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
          <Route path="portal" element={<PortalPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </BrowserRouter>
  </StrictMode>,
);
