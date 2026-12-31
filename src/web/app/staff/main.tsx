import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import 'bootstrap/dist/css/bootstrap.min.css';
import { HomePage } from './HomePage';
import { RequireRole } from './RequireRole';
import { StaffLayout } from './StaffLayout';
import { StaffLoginPage } from './StaffLoginPage';
import { StaffRoot } from './StaffRoot';
import { staffPages } from './menu';

const root = document.getElementById('root');
if (!root) {
  throw new Error('missing #root');
}

createRoot(root).render(
  <StrictMode>
    <BrowserRouter>
      <Routes>
        <Route path="staff" element={<StaffRoot />}>
          <Route path="login" element={<StaffLoginPage />} />
          <Route element={<StaffLayout />}>
            <Route index element={<HomePage />} />
            {staffPages.map(({ name, path, roles, Page }) => (
              <Route
                key={name}
                path={path}
                element={<RequireRole roles={roles}><Page /></RequireRole>}
              />
            ))}
            <Route path="*" element={<Navigate to="/staff" replace />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/staff" replace />} />
      </Routes>
    </BrowserRouter>
  </StrictMode>,
);
