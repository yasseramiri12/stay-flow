const CONFIGURED_PREFIX = (import.meta.env.BASE_URL || '/').replace(/\/+$/, '')

// Auto-détection : utilise '/stayflow' lorsque l'URL commence par '/stayflow' (production Nginx),
// et bascule automatiquement sur '/' en local (ex. Rider sur http://localhost:5041/).
const ACTIVE_PREFIX =
  typeof window !== 'undefined' &&
  CONFIGURED_PREFIX &&
  !(window.location.pathname === CONFIGURED_PREFIX || window.location.pathname.startsWith(`${CONFIGURED_PREFIX}/`))
    ? ''
    : CONFIGURED_PREFIX

export const ROUTER_BASENAME = ACTIVE_PREFIX || '/'

export function withBasePath(path: string): string {
  if (!path) return ACTIVE_PREFIX || '/'
  if (/^(https?:)?\/\//i.test(path) || path.startsWith('data:')) return path
  const clean = path.startsWith('/') ? path : `/${path}`
  if (ACTIVE_PREFIX && (clean === ACTIVE_PREFIX || clean.startsWith(`${ACTIVE_PREFIX}/`))) {
    return clean
  }
  return `${ACTIVE_PREFIX}${clean}`
}
