import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'

import { useAuth } from './AuthProvider.tsx'

/**
 * Guarda de ruta por rol. Sin sesión → /login; con sesión sin el rol
 * requerido → /. Se aplica a rutas internas al implementar la spec-001.
 */
export function RequireRole({
  roles,
  children,
}: {
  roles?: readonly string[]
  children: ReactNode
}) {
  const { user } = useAuth()

  if (!user) return <Navigate to="/login" replace />
  if (roles && roles.length > 0 && !roles.some((r) => user.roles.includes(r))) {
    return <Navigate to="/" replace />
  }
  return <>{children}</>
}
