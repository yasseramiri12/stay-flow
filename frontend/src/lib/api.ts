import { clearSession, getStoredToken } from './auth'
import { withBasePath } from './basePath'
import { showToast } from './toast'

const rawApiBase = (import.meta.env.VITE_API_BASE_URL || '/api').trim()
const API_BASE = (/^https?:\/\//i.test(rawApiBase) ? rawApiBase : withBasePath(rawApiBase)).replace(/\/+$/, '')

export class ApiError extends Error {
  status: number
  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

function buildUrl(path: string): string {
  const clean = path.startsWith('/') ? path : `/${path}`
  return `${API_BASE}${clean}`
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit & { silentError?: boolean; skipAuthRedirect?: boolean } = {}
): Promise<T> {
  const token = getStoredToken()
  const headers = new Headers(options.headers)

  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  if (token && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  const response = await fetch(buildUrl(path), { ...options, headers })

  if (response.status === 401) {
    clearSession()
    if (!options.silentError) {
      showToast('Session expirée ou identifiants invalides. Veuillez vous connecter.', 'error')
    }
    const loginPath = withBasePath('/login')
    if (!options.skipAuthRedirect && window.location.pathname !== loginPath) {
      window.location.assign(loginPath)
    }
    throw new ApiError(401, 'Non autorisé')
  }

  if (response.status === 403) {
    if (!options.silentError) {
      showToast('Accès refusé pour votre rôle.', 'error')
    }
    const deniedPath = withBasePath('/acces-refuse')
    if (!options.skipAuthRedirect && window.location.pathname !== deniedPath) {
      window.location.assign(deniedPath)
    }
    throw new ApiError(403, 'Accès refusé')
  }

  if (!response.ok) {
    let message =
      response.status === 409
        ? 'Opération impossible : cet élément est déjà utilisé ou en conflit.'
        : `Erreur HTTP ${response.status}`
    try {
      const problem = (await response.json()) as ProblemDetails
      if (problem.errors) {
        const firstErr = Object.values(problem.errors).flat()[0]
        if (firstErr) message = firstErr
      } else if (problem.detail || problem.title) {
        message = problem.detail || problem.title || message
      }
    } catch {
      // ignore non-JSON error body
    }
    if (!options.silentError) {
      showToast(message, 'error')
    }
    throw new ApiError(response.status, message)
  }

  if (response.status === 204) {
    return undefined as T
  }

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export async function apiDownloadBlob(path: string, filename: string): Promise<void> {
  const token = getStoredToken()
  const headers = new Headers()
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  const response = await fetch(buildUrl(path), { headers })

  if (response.status === 401) {
    clearSession()
    window.location.assign(withBasePath('/login'))
    throw new ApiError(401, 'Non autorisé')
  }
  if (response.status === 403) {
    window.location.assign(withBasePath('/acces-refuse'))
    throw new ApiError(403, 'Accès refusé')
  }
  if (!response.ok) {
    let message = `Impossible de télécharger le document (${response.status}).`
    try {
      const problem = (await response.json()) as ProblemDetails
      message = problem.detail || problem.title || message
    } catch {
      // ignore
    }
    showToast(message, 'error')
    throw new ApiError(response.status, message)
  }

  const blob = await response.blob()
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}
