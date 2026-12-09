export function formatMad(amount: number): string {
  return `${amount.toLocaleString('fr-FR', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  })} MAD`
}

export function formatDateFr(iso: string): string {
  if (!iso) return '—'
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleDateString('fr-FR')
}

export function formatDateTimeFr(iso: string): string {
  if (!iso) return '—'
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleString('fr-FR')
}

export function nightsBetween(arrivee: string, depart: string): number {
  const a = new Date(arrivee)
  const d = new Date(depart)
  const diff = Math.round((d.getTime() - a.getTime()) / (1000 * 60 * 60 * 24))
  return diff > 0 ? diff : 0
}
