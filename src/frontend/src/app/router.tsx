import { Navigate, Route, Routes } from 'react-router-dom'

import { RequireEmpresa } from '../auth/RequireEmpresa.tsx'
import { RequireRole } from '../auth/RequireRole.tsx'
import { AlmacenesPage } from '../features/almacen/pages/AlmacenesPage.tsx'
import { TaxonomiaPage } from '../features/almacen/pages/TaxonomiaPage.tsx'
import { ProductosPage } from '../features/catalogo/pages/ProductosPage.tsx'
import { UnidadesPage } from '../features/catalogo/pages/UnidadesPage.tsx'
import { AdminUsuariosPage } from '../features/identidad/pages/AdminUsuariosPage.tsx'
import { ConfiguracionSesionPage } from '../features/identidad/pages/ConfiguracionSesionPage.tsx'
import { LoginPage } from '../features/identidad/pages/LoginPage.tsx'
import { OnboardingEmpresaPage } from '../features/identidad/pages/OnboardingEmpresaPage.tsx'
import { ClientesPage } from '../features/pedidos/pages/ClientesPage.tsx'
import { PedidoDetallePage } from '../features/pedidos/pages/PedidoDetallePage.tsx'
import { PedidoEditarPage } from '../features/pedidos/pages/PedidoEditarPage.tsx'
import { PedidoNuevoPage } from '../features/pedidos/pages/PedidoNuevoPage.tsx'
import { PedidosPage } from '../features/pedidos/pages/PedidosPage.tsx'
import { AppShell } from '../layouts/AppShell.tsx'
import { DashboardPage } from './DashboardPage.tsx'

/** Rutas: login público; onboarding de empresa; interno protegido por sesión y rol (spec-001/ADR-0006). */
export function AppRouter() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route
        path="/onboarding"
        element={
          <RequireRole>
            <OnboardingEmpresaPage />
          </RequireRole>
        }
      />
      <Route
        element={
          <RequireRole>
            <RequireEmpresa>
              <AppShell />
            </RequireEmpresa>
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
          path="taxonomia"
          element={
            <RequireRole roles={['Administrador', 'Supervisor', 'Operario']}>
              <TaxonomiaPage />
            </RequireRole>
          }
        />
        <Route
          path="productos"
          element={
            <RequireRole roles={['Administrador', 'Supervisor', 'Operario']}>
              <ProductosPage />
            </RequireRole>
          }
        />
        <Route
          path="unidades"
          element={
            <RequireRole roles={['Administrador', 'Supervisor', 'Operario']}>
              <UnidadesPage />
            </RequireRole>
          }
        />
        <Route
          path="clientes"
          element={
            <RequireRole roles={['Administrador', 'Supervisor', 'Operario']}>
              <ClientesPage />
            </RequireRole>
          }
        />
        <Route
          path="pedidos"
          element={
            <RequireRole roles={['Administrador', 'Supervisor', 'Operario']}>
              <PedidosPage />
            </RequireRole>
          }
        />
        <Route
          path="pedidos/nuevo"
          element={
            <RequireRole roles={['Administrador', 'Supervisor']}>
              <PedidoNuevoPage />
            </RequireRole>
          }
        />
        <Route
          path="pedidos/:id"
          element={
            <RequireRole roles={['Administrador', 'Supervisor', 'Operario']}>
              <PedidoDetallePage />
            </RequireRole>
          }
        />
        <Route
          path="pedidos/:id/editar"
          element={
            <RequireRole roles={['Administrador', 'Supervisor']}>
              <PedidoEditarPage />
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
        <Route
          path="admin/configuracion"
          element={
            <RequireRole roles={['Administrador']}>
              <ConfiguracionSesionPage />
            </RequireRole>
          }
        />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
