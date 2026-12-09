import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { ArrowRight, CalendarDays, Download, Gift, MapPin, Sparkles, XCircle } from 'lucide-react'
import { useClientProfile, useMyReservations } from '../hooks/useData'
import { apiDownloadBlob, apiFetch } from '../lib/api'
import { formatDateFr, formatMad, nightsBetween } from '../lib/format'
import { showToast } from '../lib/toast'
import { Badge, Button, PageHeading, Panel, PanelHeading, StateView, statusBadge } from '../components/ui'

export function ClientHome() {
  const { data: reservations, state, reload } = useMyReservations()
  const { data: profile } = useClientProfile()
  const [busyId, setBusyId] = useState<string | null>(null)

  const upcoming = reservations.find(r => r.statut === 'Confirmee' || r.statut === 'EnAttente' || r.statut === 'CheckIn')

  const handleCancel = async (id: string) => {
    setBusyId(id)
    try {
      await apiFetch(`/reservations/${id}/annuler`, { method: 'POST' })
      showToast('Réservation annulée.', 'success')
      reload()
    } finally {
      setBusyId(null)
    }
  }

  return (
    <StateView state={state} onRetry={reload} emptyText="Vous n’avez pas encore de réservation.">
      <PageHeading
        eyebrow="VOTRE ESPACE PERSONNEL"
        title={`Bonjour ${profile?.prenom || ''} !`}
        description="Retrouvez ici vos séjours, téléchargez votre bon PDF ou gérez vos réservations."
      />
      <div className="client-grid">
        {upcoming ? (
          <Panel className="upcoming">
            <PanelHeading title="Votre prochain séjour" subtitle={`Référence ${upcoming.reference}`} />
            <img src="/hotel-suite.png" alt="Suite de Maison Étoile" />
            <div className="upcoming-body">
              <div>
                {statusBadge(upcoming.statut)}
                <h2>{upcoming.reference}</h2>
                <p>
                  <MapPin size={15} /> {upcoming.nbPersonnes} personne{upcoming.nbPersonnes > 1 ? 's' : ''} · Solde :{' '}
                  {formatMad(upcoming.soldeRestant)}
                </p>
              </div>
              <div className="stay-dates">
                <span>
                  <small>ARRIVÉE</small>
                  <strong>{formatDateFr(upcoming.dateArrivee)}</strong>
                </span>
                <span>
                  <small>DÉPART</small>
                  <strong>{formatDateFr(upcoming.dateDepart)}</strong>
                </span>
                <span>
                  <small>DURÉE</small>
                  <strong>{nightsBetween(upcoming.dateArrivee, upcoming.dateDepart)} nuits</strong>
                </span>
              </div>
              <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                <Button
                  variant="secondary"
                  onClick={() => apiDownloadBlob(`/reservations/${upcoming.id}/bon`, `${upcoming.reference}.pdf`)}
                >
                  <Download size={15} /> Bon PDF
                </Button>
                {(upcoming.statut === 'EnAttente' || upcoming.statut === 'Confirmee') && (
                  <Button variant="ghost" disabled={busyId === upcoming.id} onClick={() => handleCancel(upcoming.id)}>
                    <XCircle size={15} /> Annuler
                  </Button>
                )}
              </div>
            </div>
          </Panel>
        ) : (
          <Panel className="upcoming">
            <PanelHeading title="Aucun séjour à venir" subtitle="Réservez votre prochain séjour dès maintenant." />
            <div className="upcoming-body">
              <Link className="button button-primary" to="/chambres">
                Rechercher une chambre <ArrowRight size={15} />
              </Link>
            </div>
          </Panel>
        )}

        <Panel className="loyalty-card">
          <div className="loyalty-icon">
            <Sparkles />
          </div>
          <span>PROGRAMME DE FIDÉLITÉ</span>
          <h2>
            Les belles habitudes
            <br />
            se récompensent.
          </h2>
          <p>À partir de 100 points, bénéficiez des tarifs fidélité.</p>
          <div className="loyalty-points">
            <strong>{(profile?.pointsFidelite ?? 0).toLocaleString('fr-FR')}</strong>
            <span>points disponibles</span>
          </div>
          <Link className="button button-secondary" to="/client/fidelite">
            Découvrir mes avantages <ArrowRight size={15} />
          </Link>
        </Panel>
      </div>

      <Panel className="client-history">
        <PanelHeading title="Toutes vos réservations" subtitle={`${reservations.length} réservation(s)`} />
        {reservations.map(r => (
          <div className="history-row" key={r.id}>
            <CalendarDays size={19} />
            <div>
              <strong>{r.reference}</strong>
              <small>
                Du {formatDateFr(r.dateArrivee)} au {formatDateFr(r.dateDepart)} ·{' '}
                {nightsBetween(r.dateArrivee, r.dateDepart)} nuit(s)
              </small>
            </div>
            {statusBadge(r.statut)}
            <strong>{formatMad(r.montantTotal)}</strong>
            <div style={{ display: 'flex', gap: 8 }}>
              <Button
                variant="secondary"
                onClick={() => apiDownloadBlob(`/reservations/${r.id}/bon`, `${r.reference}.pdf`)}
              >
                <Download size={14} /> PDF
              </Button>
              {(r.statut === 'EnAttente' || r.statut === 'Confirmee') && (
                <Button variant="ghost" disabled={busyId === r.id} onClick={() => handleCancel(r.id)}>
                  Annuler
                </Button>
              )}
            </div>
          </div>
        ))}
      </Panel>
    </StateView>
  )
}

export function Loyalty() {
  const { data: profile, state, reload } = useClientProfile()
  const points = profile?.pointsFidelite ?? 0

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="MAISON ÉTOILE & VOUS"
        title="Vos attentions fidélité"
        description="Vos points sont automatiquement pris en compte lors du calcul de vos séjours."
      />
      <div className="client-grid">
        <Panel className="loyalty-card large">
          <div className="loyalty-icon">
            <Gift />
          </div>
          <span>VOTRE SOLDE</span>
          <div className="loyalty-points">
            <strong>{points.toLocaleString('fr-FR')}</strong>
            <span>points disponibles</span>
          </div>
          <p>{points >= 100 ? 'Votre palier fidélité (100+ pts) est actif.' : 'Cumulez 100 points pour activer la remise fidélité.'}</p>
        </Panel>
        <Panel>
          <PanelHeading title="Vos avantages" subtitle="Seuils du programme StayFlow" />
          <div className="benefit-list">
            <div>
              <strong>Tarif fidélité</strong>
              <span>À partir de 100 points</span>
              <Badge tone={points >= 100 ? 'success' : 'neutral'}>{points >= 100 ? 'Actif' : 'À débloquer'}</Badge>
            </div>
            <div>
              <strong>Accueil prioritaire</strong>
              <span>À partir de 1 000 points</span>
              <Badge tone={points >= 1000 ? 'success' : 'neutral'}>{points >= 1000 ? 'Actif' : 'À débloquer'}</Badge>
            </div>
          </div>
        </Panel>
      </div>
    </StateView>
  )
}

export function Profile() {
  const { data: profile, state, reload } = useClientProfile()
  const [prenom, setPrenom] = useState('')
  const [nom, setNom] = useState('')
  const [telephone, setTelephone] = useState('')
  const [pays, setPays] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    if (profile) {
      setPrenom(profile.prenom)
      setNom(profile.nom)
      setTelephone(profile.telephone)
      setPays(profile.pays)
    }
  }, [profile])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setSaving(true)
    try {
      await apiFetch('/client/profil', {
        method: 'PUT',
        body: JSON.stringify({ nom, prenom, telephone, pays })
      })
      showToast('Profil mis à jour.', 'success')
      reload()
    } finally {
      setSaving(false)
    }
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading eyebrow="VOTRE ESPACE PERSONNEL" title="Mon profil" description="Gérez vos informations personnelles." />
      <Panel className="form-panel">
        <PanelHeading title="Informations personnelles" subtitle={profile?.email || ''} />
        <form onSubmit={handleSubmit}>
          <div className="form-grid">
            <label>
              Prénom
              <input required value={prenom} onChange={e => setPrenom(e.target.value)} />
            </label>
            <label>
              Nom
              <input required value={nom} onChange={e => setNom(e.target.value)} />
            </label>
            <label>
              Adresse e-mail
              <input type="email" value={profile?.email || ''} disabled />
            </label>
            <label>
              Téléphone
              <input value={telephone} onChange={e => setTelephone(e.target.value)} />
            </label>
            <label>
              Pays
              <input value={pays} onChange={e => setPays(e.target.value)} />
            </label>
          </div>
          <div className="form-actions">
            <Button type="submit" disabled={saving}>
              {saving ? 'Enregistrement...' : 'Enregistrer les modifications'}
            </Button>
          </div>
        </form>
      </Panel>
    </StateView>
  )
}
