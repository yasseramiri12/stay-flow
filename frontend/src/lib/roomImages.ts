import { withBasePath } from './basePath'

const FALLBACK_IMAGES = [
  '/rooms/standard.svg',
  '/rooms/superieure.svg',
  '/rooms/familiale.png',
  '/hotel-suite.png',
  '/rooms/suite.svg'
]

export function resolveRoomTypeImage(images: string[] | undefined, nom: string, index = 0): string {
  const apiUrl = images?.find(url => typeof url === 'string' && url.trim().length > 0)
  if (apiUrl) return withBasePath(apiUrl.trim())

  const lower = nom.toLowerCase()
  if (lower.includes('famil')) return withBasePath('/rooms/familiale.png')
  if (lower.includes('suite')) return withBasePath('/hotel-suite.png')
  if (lower.includes('sup') || lower.includes('deluxe') || lower.includes('prestige')) {
    return withBasePath('/rooms/superieure.svg')
  }
  if (lower.includes('standard') || lower.includes('classique')) return withBasePath('/rooms/standard.svg')
  return withBasePath(FALLBACK_IMAGES[index % FALLBACK_IMAGES.length])
}
