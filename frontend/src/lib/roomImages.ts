const FALLBACK_IMAGES = ['/rooms/standard.svg', '/rooms/superieure.svg', '/hotel-suite.png', '/rooms/suite.svg']

export function resolveRoomTypeImage(images: string[] | undefined, nom: string, index = 0): string {
  const apiUrl = images?.find(url => typeof url === 'string' && url.trim().length > 0)
  if (apiUrl) return apiUrl

  const lower = nom.toLowerCase()
  if (lower.includes('suite')) return '/hotel-suite.png'
  if (lower.includes('sup') || lower.includes('deluxe') || lower.includes('prestige')) return '/rooms/superieure.svg'
  if (lower.includes('standard') || lower.includes('classique')) return '/rooms/standard.svg'
  return FALLBACK_IMAGES[index % FALLBACK_IMAGES.length]
}
