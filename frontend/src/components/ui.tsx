import type { ReactNode } from 'react'
import { AlertCircle, ArrowRight, LoaderCircle, Search } from 'lucide-react'
import { formatDateFr, formatMad } from '../lib/format'
import type { PreviewState, ReservationResumeDto } from '../types'

export function Button({
  children,
  variant = 'primary',
  onClick,
  type = 'button',
  disabled = false,
  className = ''
}: {
  children: ReactNode
  variant?: 'primary' | 'secondary' | 'ghost'
  onClick?: () => void
  type?: 'button' | 'submit'
  disabled?: boolean
  className?: string
}) {
  return (
    <button type={type} disabled={disabled} onClick={onClick} className={`button button-${variant} ${className}`}>
      {children}
    </button>
  )
}

export function Badge({
  children,
  tone = 'neutral'
}: {
  children: ReactNode
  tone?: 'success' | 'warning' | 'danger' | 'info' | 'neutral'
}) {
  return (
    <span className={`badge badge-${tone}`}>
      <span className="badge-dot" />
      {children}
    </span>
  )
}

export function statusBadge(status: string) {
  const map: Record<string, [string, 'success' | 'warning' | 'danger' | 'info' | 'neutral']> = {
    Confirmee: ['Confirmée', 'success'],
    CheckIn: ['En séjour', 'info'],
    EnAttente: ['En attente', 'warning'],
    Terminee: ['Terminée', 'neutral'],
    Annulee: ['Annulée', 'danger'],
    Disponible: ['Disponible', 'success'],
    Occupee: ['Occupée', 'info'],
    Nettoyage: ['Nettoyage', 'warning'],
    HorsService: ['Hors service', 'danger'],
    Valide: ['Validé', 'success'],
    Rembourse: ['Remboursé', 'neutral']
  }
  const [label, tone] = map[status] || [status, 'neutral']
  return <Badge tone={tone}>{label}</Badge>
}

export function PageHeading({
  eyebrow,
  title,
  description,
  action
}: {
  eyebrow?: string
  title: string
  description?: string
  action?: ReactNode
}) {
  return (
    <div className="page-heading">
      <div>
        {eyebrow && <div className="eyebrow">{eyebrow}</div>}
        <h1>{title}</h1>
        {description && <p>{description}</p>}
      </div>
      {action}
    </div>
  )
}

export function Panel({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <section className={`panel ${className}`}>{children}</section>
}

export function PanelHeading({ title, subtitle, action }: { title: string; subtitle?: string; action?: ReactNode }) {
  return (
    <div className="panel-heading">
      <div>
        <h2>{title}</h2>
        {subtitle && <p>{subtitle}</p>}
      </div>
      {action}
    </div>
  )
}

export function SearchInput({
  value,
  onChange,
  placeholder = 'Rechercher...'
}: {
  value: string
  onChange: (v: string) => void
  placeholder?: string
}) {
  return (
    <label className="search">
      <Search size={17} />
      <span className="sr-only">{placeholder}</span>
      <input value={value} onChange={e => onChange(e.target.value)} placeholder={placeholder} />
      <kbd>⌘ K</kbd>
    </label>
  )
}

export function StateView({
  state,
  children,
  emptyText = 'Aucune donnée à afficher.',
  onRetry
}: {
  state: PreviewState
  children: ReactNode
  emptyText?: string
  onRetry?: () => void
}) {
  if (state === 'loading') {
    return (
      <div className="state-view">
        <LoaderCircle className="spin" />
        <strong>Chargement en cours</strong>
        <span>Nous préparons votre espace.</span>
      </div>
    )
  }
  if (state === 'empty') {
    return (
      <div className="state-view">
        <Search />
        <strong>Rien à afficher</strong>
        <span>{emptyText}</span>
      </div>
    )
  }
  if (state === 'error') {
    return (
      <div className="state-view">
        <AlertCircle />
        <strong>Une erreur est survenue</strong>
        <span>Veuillez réessayer dans quelques instants.</span>
        <Button variant="secondary" onClick={onRetry ?? (() => window.location.reload())}>
          Réessayer
        </Button>
      </div>
    )
  }
  return <>{children}</>
}

export function TextLink({ children, onClick }: { children: ReactNode; onClick?: () => void }) {
  return (
    <button className="text-link" onClick={onClick}>
      {children}
      <ArrowRight size={15} />
    </button>
  )
}

export function Avatar({ initials }: { initials: string }) {
  return <span className="avatar">{initials}</span>
}

export function ReservationTable({
  items,
  onSelect
}: {
  items: ReservationResumeDto[]
  onSelect?: (id: string) => void
}) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>RÉFÉRENCE</th>
            <th>VOYAGEURS</th>
            <th>ARRIVÉE</th>
            <th>DÉPART</th>
            <th>STATUT</th>
            <th>TOTAL</th>
            <th>SOLDE</th>
            <th aria-label="Actions"></th>
          </tr>
        </thead>
        <tbody>
          {items.map(r => (
            <tr key={r.id}>
              <td>
                <div className="guest">
                  <Avatar initials={r.reference.slice(-2)} />
                  <div>
                    <strong>{r.reference}</strong>
                    <small>{r.id.slice(0, 8)}</small>
                  </div>
                </div>
              </td>
              <td>{r.nbPersonnes} pers.</td>
              <td>{formatDateFr(r.dateArrivee)}</td>
              <td>{formatDateFr(r.dateDepart)}</td>
              <td>{statusBadge(r.statut)}</td>
              <td>
                <strong>{formatMad(r.montantTotal)}</strong>
              </td>
              <td>{formatMad(r.soldeRestant)}</td>
              <td>
                {onSelect && (
                  <button className="more" onClick={() => onSelect(r.id)} aria-label={`Détails ${r.reference}`}>
                    ···
                  </button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
