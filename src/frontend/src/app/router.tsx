import { Navigate, Route, Routes } from 'react-router-dom'

import { RequireRole } from '../auth/RequireRole.tsx'
import { AlmacenesPage } from '../features/almacen/pages/AlmacenesPage.tsx'
import { AdminUsuariosPage } from '../features/identidad/pages/AdminUsuariosPage.tsx'
import { LoginPage } from '../features/identidad/pages/LoginPage.tsx'
import { AppShell } from '../layouts/AppShell.tsx'
import { DashboardPage } from './DashboardPage.tsx'

/** Rutas: login público; interno protegido por sesión y rol (spec-001). */
export function AppRouter() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route
        element={
          <RequireRole>
            <AppShell />
          </RequireRole>
        }
      >
        <Route index element={<DashboardPage />} />
        <Route
          path="almacenes"
          element={
            <RequireRole roles={['Administrador', 'Supervisor', 'Operario']}>
              <AlmacenesPage />
            </RequireRole>
          }
        />
        <Route
          path="admin/usuarios"
          element={
            <RequireRole roles={['Administrador']}>
              <AdminUsuariosPage />
            </RequireRole>
          }
        />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
