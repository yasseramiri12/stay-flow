import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { ArrowRight, CalendarDays, Download, Gift, MapPin, Sparkles, XCircle } from 'lucide-react'
import { useClientProfile, useMyReservations } from '../hooks/useData'
import { apiDownloadBlob, apiFetch } from '../lib/api'
import { withBasePath } from '../lib/basePath'
import { formatDateFr, formatMad, nightsBetween } from '../lib/format'
import { showToast } from '../lib/toast'
import { Badge, Button, PageHeading, Panel, PanelHeading, StateView, statusBadge } from '../components/ui'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { FormCard, FormField, FormGrid, Input, SubmitButton } from '../components/FormKit'
import type { ReservationResumeDto } from '../types'

const profileSchema = z.object({
  prenom: z.string().trim().min(1, 'Le prénom est obligatoire.'),
  nom: z.string().trim().min(1, 'Le nom est obligatoire.'),
  telephone: z.string().trim(),
  pays: z.string().trim()
})
type ProfileValues = z.infer<typeof profileSchema>

export function ClientHome() {
  const { data: reservations, state, reload } = useMyReservations()
  const { data: profile } = useClientProfile()
  const [busyId, setBusyId] = useState<string | null>(null)
  const [pendingCancel, setPendingCancel] = useState<ReservationResumeDto | null>(null)

  const upcoming = reservations.find(r => r.statut === 'Confirmee' || r.statut === 'EnAttente' || r.statut === 'CheckIn')

  const handleCancel = async () => {
    if (!pendingCancel) return
    setBusyId(pendingCancel.id)
    try {
      await apiFetch(`/reservations/${pendingCancel.id}/annuler`, { method: 'POST' })
      showToast(`Réservation ${pendingCancel.reference} annulée.`, 'success')
      setPendingCancel(null)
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
            <img src={withBasePath('/hotel-suite.png')} alt="Suite de Maison Étoile" />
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
              <div className="row-actions">
                <Button
                  variant="secondary"
                  onClick={() => apiDownloadBlob(`/reservations/${upcoming.id}/bon`, `${upcoming.reference}.pdf`)}
                >
                  <Download size={15} /> Bon PDF
                </Button>
                {(upcoming.statut === 'EnAttente' || upcoming.statut === 'Confirmee') && (
                  <Button variant="ghost" disabled={busyId === upcoming.id} onClick={() => setPendingCancel(upcoming)}>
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
            <CalendarDays size={19} aria-hidden="true" />
            <div>
              <strong>{r.reference}</strong>
              <small>
                Du {formatDateFr(r.dateArrivee)} au {formatDateFr(r.dateDepart)} ·{' '}
                {nightsBetween(r.dateArrivee, r.dateDepart)} nuit(s)
              </small>
            </div>
            {statusBadge(r.statut)}
            <strong>{formatMad(r.montantTotal)}</strong>
            <div className="row-actions">
              <Button
                variant="secondary"
                onClick={() => apiDownloadBlob(`/reservations/${r.id}/bon`, `${r.reference}.pdf`)}
              >
                <Download size={14} /> PDF
              </Button>
              {(r.statut === 'EnAttente' || r.statut === 'Confirmee') && (
                <Button variant="ghost" disabled={busyId === r.id} onClick={() => setPendingCancel(r)}>
                  Annuler
                </Button>
              )}
            </div>
          </div>
        ))}
      </Panel>

      <ConfirmDialog
        open={!!pendingCancel}
        title="Annuler cette réservation ?"
        message={
          pendingCancel
            ? `Confirmez-vous l’annulation de la réservation ${pendingCancel.reference} ? Cette action est irréversible.`
            : ''
        }
        confirmLabel="Oui, annuler"
        loading={!!busyId}
        onConfirm={handleCancel}
        onCancel={() => setPendingCancel(null)}
      />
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
  const form = useForm<ProfileValues>({
    resolver: zodResolver(profileSchema),
    defaultValues: { prenom: '', nom: '', telephone: '', pays: '' }
  })

  useEffect(() => {
    if (profile) {
      form.reset({
        prenom: profile.prenom,
        nom: profile.nom,
        telephone: profile.telephone,
        pays: profile.pays
      })
    }
  }, [profile, form])

  const onSubmit = async (values: ProfileValues) => {
    await apiFetch('/client/profil', {
      method: 'PUT',
      body: JSON.stringify(values)
    })
    showToast('Profil mis à jour.', 'success')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading eyebrow="VOTRE ESPACE PERSONNEL" title="Mon profil" description="Gérez vos informations personnelles." />
      <FormCard title="Informations personnelles" subtitle={profile?.email || ''} className="form-panel">
        <form onSubmit={form.handleSubmit(onSubmit)} noValidate>
          <FormGrid columns={2}>
            <FormField label="Prénom" htmlFor="prof-prenom" required error={form.formState.errors.prenom?.message}>
              <Input id="prof-prenom" hasError={!!form.formState.errors.prenom} {...form.register('prenom')} />
            </FormField>
            <FormField label="Nom" htmlFor="prof-nom" required error={form.formState.errors.nom?.message}>
              <Input id="prof-nom" hasError={!!form.formState.errors.nom} {...form.register('nom')} />
            </FormField>
            <FormField label="Adresse e-mail" htmlFor="prof-email">
              <Input id="prof-email" type="email" value={profile?.email || ''} disabled />
            </FormField>
            <FormField label="Téléphone" htmlFor="prof-tel">
              <Input id="prof-tel" {...form.register('telephone')} />
            </FormField>
            <FormField label="Pays" htmlFor="prof-pays">
              <Input id="prof-pays" {...form.register('pays')} />
            </FormField>
          </FormGrid>
          <div className="form-actions">
            <SubmitButton loading={form.formState.isSubmitting}>Enregistrer les modifications</SubmitButton>
          </div>
        </form>
      </FormCard>
    </StateView>
  )
}
