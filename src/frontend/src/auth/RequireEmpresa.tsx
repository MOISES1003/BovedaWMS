import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'

import { useAuth } from './AuthProvider.tsx'

/**
 * Guarda de onboarding (ADR-0006): si la cuenta aún no tiene empresa, no se
 * monta el shell interno; se va al formulario de alta. Sin sesión → /login.
 */
export function RequireEmpresa({ children }: { children: ReactNode }) {
  const { user } = useAuth()

  if (!user) return <Navigate to="/login" replace />
  if (user.empresaPendiente) return <Navigate to="/onboarding" replace />
  return <>{children}</>
}
