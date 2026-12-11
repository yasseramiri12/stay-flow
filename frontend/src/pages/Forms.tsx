import { useEffect, useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Button, PageHeading, Panel, PanelHeading, statusBadge } from '../components/ui'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DateInput, FormCard, FormField, FormGrid, Input, NumberInput, Select, SubmitButton } from '../components/FormKit'
import { apiDownloadBlob, apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { formatDateFr, formatMad, toIsoDate } from '../lib/format'
import { showToast } from '../lib/toast'
import type { AuthUser, ClientDto, ReservationDetailDto, ReservationResultatDto, TypeChambreDto } from '../types'

const loginSchema = z.object({
  email: z.string().email('Veuillez saisir une adresse e-mail valide.'),
  motDePasse: z.string().min(1, 'Veuillez saisir votre mot de passe.')
})
type LoginValues = z.infer<typeof loginSchema>

const registerSchema = z.object({
  nom: z.string().trim().min(1, 'Le nom est obligatoire.'),
  prenom: z.string().trim().min(1, 'Le prénom est obligatoire.'),
  email: z.string().email('Veuillez saisir une adresse e-mail valide.'),
  motDePasse: z.string().min(6, 'Le mot de passe doit contenir au moins 6 caractères.'),
  telephone: z.string().trim(),
  pays: z.string().trim()
})
type RegisterValues = z.infer<typeof registerSchema>

const staffReservationSchema = z
  .object({
    clientId: z.string().uuid('Veuillez sélectionner un client valide.'),
    typeChambreId: z.string().uuid('Veuillez sélectionner un type de chambre.'),
    dateArrivee: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Date d’arrivée invalide (jj/mm/aaaa).'),
    dateDepart: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Date de départ invalide (jj/mm/aaaa).'),
    nbPersonnes: z.coerce.number().int().min(1, 'Au moins 1 personne.').max(10, 'Maximum 10 personnes.')
  })
  .refine(d => d.dateDepart > d.dateArrivee, {
    path: ['dateDepart'],
    message: 'La date de départ doit être après la date d’arrivée.'
  })
type StaffReservationInput = z.input<typeof staffReservationSchema>
type StaffReservationValues = z.output<typeof staffReservationSchema>

export function Login({ initialMode = 'login' }: { initialMode?: 'login' | 'register' }) {
  const [mode, setMode] = useState<'login' | 'register'>(initialMode)
  const { setSession } = useAuth()
  const navigate = useNavigate()

  const loginForm = useForm<LoginValues>({ resolver: zodResolver(loginSchema) })
  const registerForm = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: { nom: '', prenom: '', email: '', motDePasse: '', telephone: '', pays: 'Maroc' }
  })

  const onLogin = async (values: LoginValues) => {
    const auth = await apiFetch<AuthUser>('/auth/login', {
      method: 'POST',
      skipAuthRedirect: true,
      body: JSON.stringify(values)
    })
    setSession(auth)
    loginForm.reset()
    showToast(`Bienvenue ${auth.nomComplet || auth.email}.`, 'success')
    navigate(auth.role === 'Client' ? '/client' : '/staff')
  }

  const onRegister = async (values: RegisterValues) => {
    const auth = await apiFetch<AuthUser>('/auth/register', {
      method: 'POST',
      skipAuthRedirect: true,
      body: JSON.stringify(values)
    })
    setSession(auth)
    registerForm.reset()
    showToast('Compte client créé avec succès.', 'success')
    navigate('/client')
  }

  return (
    <main className="public-page booking-page">
      <div className="public-page-heading">
        <span className="eyebrow">VOTRE ESPACE PERSONNEL</span>
        <h1>
          {mode === 'login' ? (
            <>
              Heureux de vous <em>retrouver.</em>
            </>
          ) : (
            <>
              Créer votre <em>compte.</em>
            </>
          )}
        </h1>
        <p>
          {mode === 'login'
            ? 'Connectez-vous avec votre compte client ou personnel.'
            : 'Inscrivez-vous pour réserver en ligne.'}
        </p>
        <div className="tabs auth-tabs">
          <button type="button" className={mode === 'login' ? 'selected' : ''} onClick={() => setMode('login')}>
            Connexion
          </button>
          <button type="button" className={mode === 'register' ? 'selected' : ''} onClick={() => setMode('register')}>
            Créer un compte client
          </button>
        </div>
      </div>

      <FormCard className="auth-card">
        {mode === 'login' ? (
          <form onSubmit={loginForm.handleSubmit(onLogin)} noValidate>
            <FormGrid columns={1}>
              <FormField label="Adresse e-mail" htmlFor="login-email" required error={loginForm.formState.errors.email?.message}>
                <Input
                  id="login-email"
                  type="email"
                  autoComplete="email"
                  hasError={!!loginForm.formState.errors.email}
                  {...loginForm.register('email')}
                />
              </FormField>
              <FormField
                label="Mot de passe"
                htmlFor="login-password"
                required
                error={loginForm.formState.errors.motDePasse?.message}
              >
                <Input
                  id="login-password"
                  type="password"
                  autoComplete="current-password"
                  hasError={!!loginForm.formState.errors.motDePasse}
                  {...loginForm.register('motDePasse')}
                />
              </FormField>
            </FormGrid>
            <div className="form-actions">
              <SubmitButton loading={loginForm.formState.isSubmitting} loadingText="Connexion...">
                Se connecter
              </SubmitButton>
            </div>
          </form>
        ) : (
          <form onSubmit={registerForm.handleSubmit(onRegister)} noValidate>
            <FormGrid columns={2}>
              <FormField label="Prénom" htmlFor="reg-prenom" required error={registerForm.formState.errors.prenom?.message}>
                <Input id="reg-prenom" hasError={!!registerForm.formState.errors.prenom} {...registerForm.register('prenom')} />
              </FormField>
              <FormField label="Nom" htmlFor="reg-nom" required error={registerForm.formState.errors.nom?.message}>
                <Input id="reg-nom" hasError={!!registerForm.formState.errors.nom} {...registerForm.register('nom')} />
              </FormField>
              <FormField label="Adresse e-mail" htmlFor="reg-email" required error={registerForm.formState.errors.email?.message}>
                <Input
                  id="reg-email"
                  type="email"
                  autoComplete="email"
                  hasError={!!registerForm.formState.errors.email}
                  {...registerForm.register('email')}
                />
              </FormField>
              <FormField
                label="Mot de passe"
                htmlFor="reg-password"
                required
                error={registerForm.formState.errors.motDePasse?.message}
              >
                <Input
                  id="reg-password"
                  type="password"
                  autoComplete="new-password"
                  hasError={!!registerForm.formState.errors.motDePasse}
                  {...registerForm.register('motDePasse')}
                />
              </FormField>
              <FormField label="Téléphone" htmlFor="reg-tel">
                <Input id="reg-tel" {...registerForm.register('telephone')} />
              </FormField>
              <FormField label="Pays" htmlFor="reg-pays">
                <Input id="reg-pays" {...registerForm.register('pays')} />
              </FormField>
            </FormGrid>
            <div className="form-actions">
              <SubmitButton loading={registerForm.formState.isSubmitting} loadingText="Création...">
                Créer mon compte
              </SubmitButton>
            </div>
          </form>
        )}
      </FormCard>
    </main>
  )
}

export function ReservationForm() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { user } = useAuth()
  const [detail, setDetail] = useState<ReservationDetailDto | null>(null)
  const [types, setTypes] = useState<TypeChambreDto[]>([])
  const [clients, setClients] = useState<ClientDto[]>([])
  const [busy, setBusy] = useState(false)
  const [confirmCancel, setConfirmCancel] = useState(false)

  const today = new Date()
  const tomorrow = new Date(today)
  tomorrow.setDate(tomorrow.getDate() + 1)

  const form = useForm<StaffReservationInput, unknown, StaffReservationValues>({
    resolver: zodResolver(staffReservationSchema),
    defaultValues: {
      clientId: '',
      typeChambreId: '',
      dateArrivee: toIsoDate(today),
      dateDepart: toIsoDate(tomorrow),
      nbPersonnes: 2
    }
  })

  const loadDetail = async (resId: string) => {
    const d = await apiFetch<ReservationDetailDto>(`/reservations/${resId}`)
    setDetail(d)
  }

  useEffect(() => {
    if (id) {
      loadDetail(id).catch(() => {})
    } else {
      apiFetch<TypeChambreDto[]>('/types-chambre').then(t => {
        setTypes(t)
        if (t[0]) form.setValue('typeChambreId', t[0].id)
      })
      // /gestion/clients est réservé à Admin ; ne pas l'appeler pour Réceptionniste (évite 403)
      if (user?.role === 'Admin') {
        apiFetch<ClientDto[]>('/gestion/clients', { silentError: true, skipAuthRedirect: true })
          .then(c => {
            setClients(c)
            if (c[0]) form.setValue('clientId', c[0].id)
          })
          .catch(() => {})
      }
    }
  }, [id, user?.role, form])

  const handleCreate = async (values: StaffReservationValues) => {
    const res = await apiFetch<ReservationResultatDto>('/reservations', {
      method: 'POST',
      body: JSON.stringify(values)
    })
    form.reset()
    showToast(`Réservation ${res.reference} créée (chambre ${res.numeroChambre}).`, 'success')
    navigate(`/staff/reservations/${res.reservationId}`)
  }

  const runAction = async (action: string, label: string) => {
    if (!detail) return
    setBusy(true)
    try {
      await apiFetch(`/reservations/${detail.id}/${action}`, { method: 'POST' })
      showToast(label, 'success')
      await loadDetail(detail.id)
    } finally {
      setBusy(false)
      setConfirmCancel(false)
    }
  }

  if (id && detail) {
    const canConfirm = detail.statut === 'EnAttente'
    const canCheckIn = detail.statut === 'Confirmee'
    const canCheckOut = detail.statut === 'CheckIn' && detail.soldeRestant <= 0
    const canCancel = detail.statut === 'EnAttente' || detail.statut === 'Confirmee'
    const canPay = detail.statut !== 'Annulee' && detail.soldeRestant > 0

    return (
      <>
        <PageHeading
          eyebrow="DÉTAIL RÉSERVATION"
          title={`Réservation ${detail.reference}`}
          description={`Du ${formatDateFr(detail.dateArrivee)} au ${formatDateFr(detail.dateDepart)} · ${detail.nbPersonnes} pers.`}
          action={statusBadge(detail.statut)}
        />
        <Panel>
          <PanelHeading
            title="Synthèse & Actions"
            subtitle={`Total : ${formatMad(detail.montantTotal)} · Solde restant : ${formatMad(detail.soldeRestant)}`}
          />
          <div className="form-card-body">
            <div className="form-actions form-actions-start" style={{ marginTop: 0 }}>
              {canConfirm && (
                <Button variant="secondary" disabled={busy} onClick={() => runAction('confirmer', 'Réservation confirmée.')}>
                  Confirmer
                </Button>
              )}
              {canCheckIn && (
                <Button variant="secondary" disabled={busy} onClick={() => runAction('check-in', 'Check-in effectué.')}>
                  Check-in
                </Button>
              )}
              {canPay && (
                <Button variant="secondary" onClick={() => navigate(`/staff/paiements?reservationId=${detail.id}`)}>
                  Encaisser ({formatMad(detail.soldeRestant)})
                </Button>
              )}
              {detail.statut === 'CheckIn' && (
                <Button
                  variant="secondary"
                  disabled={busy || !canCheckOut}
                  onClick={() => runAction('check-out', 'Check-out effectué.')}
                >
                  Check-out{detail.soldeRestant > 0 ? ' (solde dû)' : ''}
                </Button>
              )}
              {canCancel && (
                <Button variant="ghost" disabled={busy} onClick={() => setConfirmCancel(true)}>
                  Annuler
                </Button>
              )}
              <Button onClick={() => apiDownloadBlob(`/reservations/${detail.id}/bon`, `${detail.reference}.pdf`)}>
                Télécharger le bon PDF
              </Button>
              <Link to="/staff/reservations" className="button button-ghost">
                Retour
              </Link>
            </div>
          </div>
        </Panel>

        <ConfirmDialog
          open={confirmCancel}
          title="Annuler la réservation ?"
          message={`La réservation ${detail.reference} sera annulée et les nuits associées seront libérées.`}
          confirmLabel="Annuler la réservation"
          loading={busy}
          onConfirm={() => runAction('annuler', 'Réservation annulée.')}
          onCancel={() => setConfirmCancel(false)}
        />
      </>
    )
  }

  return (
    <>
      <PageHeading
        eyebrow="RÉSERVATIONS"
        title="Nouvelle réservation"
        description="Créez une réservation pour un client existant."
      />
      <FormCard title="Détails du séjour" subtitle="Les champs marqués * sont obligatoires.">
        <form onSubmit={form.handleSubmit(handleCreate)} noValidate>
          <FormGrid columns={2}>
            <FormField label="Client" htmlFor="res-client" required error={form.formState.errors.clientId?.message}>
              {clients.length > 0 ? (
                <Select id="res-client" hasError={!!form.formState.errors.clientId} {...form.register('clientId')}>
                  <option value="">Sélectionner un client</option>
                  {clients.map(c => (
                    <option key={c.id} value={c.id}>
                      {c.prenom} {c.nom} ({c.email})
                    </option>
                  ))}
                </Select>
              ) : (
                <Input
                  id="res-client"
                  placeholder="Identifiant client (UUID)"
                  hasError={!!form.formState.errors.clientId}
                  {...form.register('clientId')}
                />
              )}
            </FormField>

            <FormField label="Type de chambre" htmlFor="res-type" required error={form.formState.errors.typeChambreId?.message}>
              <Select id="res-type" hasError={!!form.formState.errors.typeChambreId} {...form.register('typeChambreId')}>
                {types.map(t => (
                  <option key={t.id} value={t.id}>
                    {t.nom} · {formatMad(t.prixBase)} / nuit (max {t.capacite})
                  </option>
                ))}
              </Select>
            </FormField>

            <FormField label="Date d’arrivée" htmlFor="res-arr" required error={form.formState.errors.dateArrivee?.message}>
              <Controller
                control={form.control}
                name="dateArrivee"
                render={({ field }) => (
                  <DateInput
                    id="res-arr"
                    value={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                    hasError={!!form.formState.errors.dateArrivee}
                  />
                )}
              />
            </FormField>

            <FormField label="Date de départ" htmlFor="res-dep" required error={form.formState.errors.dateDepart?.message}>
              <Controller
                control={form.control}
                name="dateDepart"
                render={({ field }) => (
                  <DateInput
                    id="res-dep"
                    value={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                    hasError={!!form.formState.errors.dateDepart}
                  />
                )}
              />
            </FormField>

            <FormField label="Voyageurs" htmlFor="res-pers" required error={form.formState.errors.nbPersonnes?.message}>
              <NumberInput
                id="res-pers"
                min={1}
                max={10}
                hasError={!!form.formState.errors.nbPersonnes}
                {...form.register('nbPersonnes')}
              />
            </FormField>
          </FormGrid>

          <div className="form-actions">
            <Link to="/staff/reservations" className="button button-secondary">
              Annuler
            </Link>
            <SubmitButton loading={form.formState.isSubmitting}>Enregistrer la réservation</SubmitButton>
          </div>
        </form>
      </FormCard>
    </>
  )
}
