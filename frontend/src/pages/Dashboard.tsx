import { Link, useNavigate } from 'react-router-dom'
import {
  ArrowDownLeft,
  ArrowRight,
  ArrowUpRight,
  BedDouble,
  CalendarDays,
  CircleDollarSign,
  Clock3,
  DoorOpen,
  LogIn,
  Plus,
  UsersRound
} from 'lucide-react'
import { useDashboard } from '../hooks/useData'
import { useAuth } from '../lib/auth'
import { formatMad } from '../lib/format'
import { Button, PageHeading, Panel, PanelHeading, ReservationTable, StateView, TextLink } from '../components/ui'

export function Dashboard() {
  const { data, state, reload } = useDashboard()
  const { user } = useAuth()
  const navigate = useNavigate()
  const { kpi, reservations, alertes } = data

  const stats = [
    {
      label: 'Chambres disponibles',
      value: String(kpi.chambresDisponibles),
      detail: `sur ${kpi.chambresTotales} chambres`,
      icon: BedDouble
    },
    {
      label: 'Arrivées du jour',
      value: String(kpi.arriveesAujourdhui),
      detail: 'confirmées ou en séjour',
      icon: CalendarDays
    },
    {
      label: 'Chiffre d’affaires validé',
      value: formatMad(kpi.chiffreAffairesValide),
      detail: 'paiements validés',
      icon: CircleDollarSign
    },
    {
      label: 'Taux d’occupation',
      value: `${kpi.tauxOccupationPourcent.toLocaleString('fr-FR')} %`,
      detail: `${kpi.chambresOccupees} occupée(s)`,
      icon: UsersRound
    }
  ]

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="VUE D’ENSEMBLE"
        title={`Bonjour ${user?.nomComplet || 'Équipe'}, bienvenue !`}
        description="Indicateurs en temps réel de votre établissement."
        action={
          <div className="heading-actions">
            <Button variant="secondary" onClick={() => navigate('/staff/planning')}>
              <CalendarDays size={16} /> Planning
            </Button>
            <Button onClick={() => navigate('/staff/reservations/nouvelle')}>
              <Plus size={17} /> Nouvelle réservation
            </Button>
          </div>
        }
      />

      <div className="stats-grid">
        {stats.map((stat, i) => {
          const Icon = stat.icon
          return (
            <Panel key={stat.label} className="stat-card">
              <div className="stat-top">
                <span>{stat.label}</span>
                <span className={`stat-icon stat-icon-${i}`}>
                  <Icon size={19} />
                </span>
              </div>
              <strong className="stat-value">{stat.value}</strong>
              <div className="stat-foot">
                <span>
                  <ArrowUpRight size={14} /> {stat.detail}
                </span>
              </div>
            </Panel>
          )
        })}
      </div>

      <div className="dashboard-grid">
        <Panel className="activity-panel">
          <PanelHeading title="État des chambres" subtitle="Répartition actuelle du parc" />
          <div className="activity-list">
            <div>
              <span className="activity-icon arrivals">
                <LogIn size={18} />
              </span>
              <span>
                <strong>Arrivées aujourd’hui</strong>
                <small>Attendues ou en cours</small>
              </span>
              <b>{kpi.arriveesAujourdhui}</b>
            </div>
            <div>
              <span className="activity-icon stay">
                <DoorOpen size={18} />
              </span>
              <span>
                <strong>Occupées</strong>
                <small>Clients en séjour</small>
              </span>
              <b>{kpi.chambresOccupees}</b>
            </div>
            <div>
              <span className="activity-icon clean">
                <Clock3 size={18} />
              </span>
              <span>
                <strong>À nettoyer</strong>
                <small>En attente de remise en état</small>
              </span>
              <b>{kpi.chambresNettoyage}</b>
            </div>
            <div>
              <span className="activity-icon departures">
                <ArrowDownLeft size={18} />
              </span>
              <span>
                <strong>Hors service</strong>
                <small>Maintenance ou bloquées</small>
              </span>
              <b>{kpi.chambresHorsService}</b>
            </div>
          </div>
          <button className="outline-wide" onClick={() => navigate('/staff/planning')}>
            Voir le planning des chambres <ArrowRight size={15} />
          </button>
        </Panel>

        <Panel className="reservations-panel">
          <PanelHeading
            title="Réservations récentes"
            subtitle={`${reservations.length} réservation(s) enregistrée(s)`}
            action={<TextLink onClick={() => navigate('/staff/reservations')}>Voir tout</TextLink>}
          />
          <ReservationTable
            items={reservations.slice(0, 6)}
            onSelect={id => navigate(`/staff/reservations/${id}`)}
          />
        </Panel>
      </div>

      <div className="dashboard-alert">
        <span className="alert-symbol">✳</span>
        <div>
          <strong>{alertes.length > 0 ? `${alertes.length} alerte(s) non lue(s)` : 'Tout est sous contrôle.'}</strong>
          <span>
            {alertes.length > 0
              ? alertes[0].message
              : 'Aucune alerte non lue pour le moment.'}
          </span>
        </div>
        <Link to="/staff/alertes">
          Voir les alertes <ArrowRight size={15} />
        </Link>
      </div>
    </StateView>
  )
}
