import { createContext, useCallback, useContext, useState, type ReactNode } from 'react'
import type { AuthUser, Role } from '../types'

const TOKEN_KEY = 'stayflow_token'
const USER_KEY = 'stayflow_user'

export function getStoredToken(): string | null {
  return sessionStorage.getItem(TOKEN_KEY)
}

export function clearSession(): void {
  sessionStorage.removeItem(TOKEN_KEY)
  sessionStorage.removeItem(USER_KEY)
}

export function decodeJwtPayload(token: string): { utilisateurId?: string; role?: Role; email?: string; nomComplet?: string; exp?: number } | null {
  try {
    const parts = token.split('.')
    if (parts.length !== 3) return null
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/')
    const json = decodeURIComponent(
      atob(base64)
        .split('')
        .map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    )
    const payload = JSON.parse(json) as Record<string, unknown>
    const role = (payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? payload.role) as Role | undefined
    const utilisateurId = (payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ?? payload.sub) as string | undefined
    const email = (payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] ?? payload.email) as string | undefined
    const nomComplet = (payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ?? payload.name) as string | undefined
    const exp = typeof payload.exp === 'number' ? payload.exp : undefined
    return { utilisateurId, role, email, nomComplet, exp }
  } catch {
    return null
  }
}

function loadStoredUser(): AuthUser | null {
  const token = getStoredToken()
  if (!token) return null
  const claims = decodeJwtPayload(token)
  if (!claims?.role || !claims.utilisateurId) {
    clearSession()
    return null
  }
  if (claims.exp && claims.exp * 1000 < Date.now()) {
    clearSession()
    return null
  }
  const rawUser = sessionStorage.getItem(USER_KEY)
  if (rawUser) {
    try {
      return JSON.parse(rawUser) as AuthUser
    } catch {
      // fallback to decoded claims
    }
  }
  return {
    utilisateurId: claims.utilisateurId,
    email: claims.email ?? '',
    role: claims.role,
    nomComplet: claims.nomComplet ?? claims.email ?? '',
    token,
    expireLeUtc: claims.exp ? new Date(claims.exp * 1000).toISOString() : ''
  }
}

interface AuthContextValue {
  user: AuthUser | null
  setSession: (user: AuthUser) => void
  logout: () => void
}

const AuthContext = createContext<AuthContextValue>({
  user: null,
  setSession: () => {},
  logout: () => {}
})

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(() => loadStoredUser())

  const setSession = useCallback((auth: AuthUser) => {
    sessionStorage.setItem(TOKEN_KEY, auth.token)
    sessionStorage.setItem(USER_KEY, JSON.stringify(auth))
    setUser(auth)
  }, [])

  const logout = useCallback(() => {
    clearSession()
    setUser(null)
  }, [])

  return (
    <AuthContext.Provider value={{ user, setSession, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  return useContext(AuthContext)
}
