import { withBasePath } from './basePath'

const ASSET_VERSION = '20261212'

const FALLBACK_IMAGES = [
  '/rooms/standard.svg',
  '/rooms/superieure.svg',
  '/rooms/familiale.png',
  '/hotel-suite.png',
  '/rooms/suite.svg'
]

function withAssetVersion(resolvedUrl: string): string {
  if (!resolvedUrl || /^(https?:)?\/\//i.test(resolvedUrl) || resolvedUrl.startsWith('data:')) {
    return resolvedUrl
  }
  if (resolvedUrl.includes('?')) {
    return resolvedUrl
  }
  return `${resolvedUrl}?v=${ASSET_VERSION}`
}

export function resolveRoomTypeFallbackImage(nom: string, index = 0): string {
  const lower = nom.toLowerCase()
  if (lower.includes('famil')) return withAssetVersion(withBasePath('/rooms/familiale.png'))
  if (lower.includes('suite')) return withAssetVersion(withBasePath('/hotel-suite.png'))
  if (lower.includes('sup') || lower.includes('deluxe') || lower.includes('prestige')) {
    return withAssetVersion(withBasePath('/rooms/superieure.svg'))
  }
  if (lower.includes('standard') || lower.includes('classique')) {
    return withAssetVersion(withBasePath('/rooms/standard.svg'))
  }
  return withAssetVersion(withBasePath(FALLBACK_IMAGES[index % FALLBACK_IMAGES.length]))
}

export function resolveRoomTypeImage(images: string[] | undefined, nom: string, index = 0): string {
  const apiUrl = images?.find(url => typeof url === 'string' && url.trim().length > 0)
  if (apiUrl) {
    return withAssetVersion(withBasePath(apiUrl.trim()))
  }
  return resolveRoomTypeFallbackImage(nom, index)
}
