const BASE_PREFIX = (import.meta.env.BASE_URL || '/').replace(/\/+$/, '')

export const ROUTER_BASENAME = BASE_PREFIX || '/'

export function withBasePath(path: string): string {
  if (!path) return BASE_PREFIX || '/'
  if (/^(https?:)?\/\//i.test(path) || path.startsWith('data:')) return path
  const clean = path.startsWith('/') ? path : `/${path}`
  if (BASE_PREFIX && (clean === BASE_PREFIX || clean.startsWith(`${BASE_PREFIX}/`))) {
    return clean
  }
  return `${BASE_PREFIX}${clean}`
}
