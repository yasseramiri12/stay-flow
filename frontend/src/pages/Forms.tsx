import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Button, PageHeading, Panel, PanelHeading, statusBadge } from '../components/ui'
import { apiDownloadBlob, apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { formatDateFr, formatMad } from '../lib/format'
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
  telephone: z.string(),
  pays: z.string()
})
type RegisterValues = z.infer<typeof registerSchema>

export function Login({ initialMode = 'login' }: { initialMode?: 'login' | 'register' }) {
  const [mode, setMode] = useState<'login' | 'register'>(initialMode)
  const { setSession } = useAuth()
  const navigate = useNavigate()

  const loginForm = useForm<LoginValues>({ resolver: zodResolver(loginSchema) })
  const registerForm = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: { telephone: '', pays: 'Maroc' }
  })

  const onLogin = async (values: LoginValues) => {
    const auth = await apiFetch<AuthUser>('/auth/login', {
      method: 'POST',
      body: JSON.stringify(values)
    })
    setSession(auth)
    showToast(`Bienvenue ${auth.nomComplet || auth.email}.`, 'success')
    navigate(auth.role === 'Client' ? '/client' : '/staff')
  }

  const onRegister = async (values: RegisterValues) => {
    const auth = await apiFetch<AuthUser>('/auth/register', {
      method: 'POST',
      body: JSON.stringify(values)
    })
    setSession(auth)
    showToast('Compte client créé avec succès.', 'success')
    navigate('/client')
  }

  return (
    <main className="public-page booking-page">
      <div className="public-page-heading">
        <span className="eyebrow">VOTRE ESPACE PERSONNEL</span>
        <h1>{mode === 'login' ? <>Heureux de vous <em>retrouver.</em></> : <>Créer votre <em>compte.</em></>}</h1>
        <p>{mode === 'login' ? 'Connectez-vous avec votre compte client ou personnel.' : 'Inscrivez-vous pour réserver en ligne.'}</p>
        <div className="tabs" style={{ marginTop: 14 }}>
          <button type="button" className={mode === 'login' ? 'selected' : ''} onClick={() => setMode('login')}>
            Connexion
          </button>
          <button type="button" className={mode === 'register' ? 'selected' : ''} onClick={() => setMode('register')}>
            Créer un compte client
          </button>
        </div>
      </div>

      <Panel className="form-panel">
        {mode === 'login' ? (
          <form onSubmit={loginForm.handleSubmit(onLogin)}>
            <div className="form-grid">
              <label>
                Adresse e-mail
                <input type="email" {...loginForm.register('email')} aria-invalid={!!loginForm.formState.errors.email} />
                <small role="alert">{loginForm.formState.errors.email?.message}</small>
              </label>
              <label>
                Mot de passe
                <input
                  type="password"
                  {...loginForm.register('motDePasse')}
                  aria-invalid={!!loginForm.formState.errors.motDePasse}
                />
                <small role="alert">{loginForm.formState.errors.motDePasse?.message}</small>
              </label>
            </div>
            <div className="form-actions">
              <Button type="submit" disabled={loginForm.formState.isSubmitting}>
                {loginForm.formState.isSubmitting ? 'Connexion...' : 'Se connecter'}
              </Button>
            </div>
          </form>
        ) : (
          <form onSubmit={registerForm.handleSubmit(onRegister)}>
            <div className="form-grid">
              <label>
                Prénom *
                <input {...registerForm.register('prenom')} />
                <small role="alert">{registerForm.formState.errors.prenom?.message}</small>
              </label>
              <label>
                Nom *
                <input {...registerForm.register('nom')} />
                <small role="alert">{registerForm.formState.errors.nom?.message}</small>
              </label>
              <label>
                Adresse e-mail *
                <input type="email" {...registerForm.register('email')} />
                <small role="alert">{registerForm.formState.errors.email?.message}</small>
              </label>
              <label>
                Mot de passe *
                <input type="password" {...registerForm.register('motDePasse')} />
                <small role="alert">{registerForm.formState.errors.motDePasse?.message}</small>
              </label>
              <label>
                Téléphone
                <input {...registerForm.register('telephone')} />
              </label>
              <label>
                Pays
                <input {...registerForm.register('pays')} />
              </label>
            </div>
            <div className="form-actions">
              <Button type="submit" disabled={registerForm.formState.isSubmitting}>
                {registerForm.formState.isSubmitting ? 'Création...' : 'Créer mon compte'}
              </Button>
            </div>
          </form>
        )}
      </Panel>
    </main>
  )
}

export function ReservationForm() {
  const { id } = useParams()
  const navigate = useNavigate()
  const [detail, setDetail] = useState<ReservationDetailDto | null>(null)
  const [types, setTypes] = useState<TypeChambreDto[]>([])
  const [clients, setClients] = useState<ClientDto[]>([])
  const [clientId, setClientId] = useState('')
  const [typeChambreId, setTypeChambreId] = useState('')
  const [dateArrivee, setDateArrivee] = useState('')
  const [dateDepart, setDateDepart] = useState('')
  const [nbPersonnes, setNbPersonnes] = useState(2)
  const [busy, setBusy] = useState(false)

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
        if (t[0]) setTypeChambreId(t[0].id)
      })
      apiFetch<ClientDto[]>('/gestion/clients', { silentError: true })
        .then(c => {
          setClients(c)
          if (c[0]) setClientId(c[0].id)
        })
        .catch(() => {})
    }
  }, [id])

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault()
    setBusy(true)
    try {
      const res = await apiFetch<ReservationResultatDto>('/reservations', {
        method: 'POST',
        body: JSON.stringify({ clientId, typeChambreId, dateArrivee, dateDepart, nbPersonnes })
      })
      showToast(`Réservation ${res.reference} créée (chambre ${res.numeroChambre}).`, 'success')
      navigate(`/staff/reservations/${res.reservationId}`)
    } finally {
      setBusy(false)
    }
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
    }
  }

  if (id && detail) {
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
          <div className="form-actions" style={{ justifyContent: 'flex-start', flexWrap: 'wrap', gap: 10 }}>
            <Button variant="secondary" disabled={busy} onClick={() => runAction('confirmer', 'Réservation confirmée.')}>
              Confirmer
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => runAction('check-in', 'Check-in effectué.')}>
              Check-in
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => runAction('check-out', 'Check-out effectué.')}>
              Check-out
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => runAction('annuler', 'Réservation annulée.')}>
              Annuler
            </Button>
            <Button
              onClick={() => apiDownloadBlob(`/reservations/${detail.id}/bon`, `${detail.reference}.pdf`)}
            >
              Télécharger le bon PDF
            </Button>
            <Link to="/staff/reservations" className="button button-ghost">
              Retour
            </Link>
          </div>
        </Panel>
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
      <Panel className="form-panel">
        <PanelHeading title="Détails du séjour" subtitle="Tous les champs requis sont validés par l’API." />
        <form onSubmit={handleCreate}>
          <div className="form-grid">
            <label>
              Client *
              {clients.length > 0 ? (
                <select required value={clientId} onChange={e => setClientId(e.target.value)}>
                  {clients.map(c => (
                    <option key={c.id} value={c.id}>
                      {c.prenom} {c.nom} ({c.email})
                    </option>
                  ))}
                </select>
              ) : (
                <input required placeholder="ID Client (Guid)" value={clientId} onChange={e => setClientId(e.target.value)} />
              )}
            </label>
            <label>
              Type de chambre *
              <select required value={typeChambreId} onChange={e => setTypeChambreId(e.target.value)}>
                {types.map(t => (
                  <option key={t.id} value={t.id}>
                    {t.nom} · {formatMad(t.prixBase)} / nuit (max {t.capacite})
                  </option>
                ))}
              </select>
            </label>
            <label>
              Date d’arrivée *
              <input type="date" required value={dateArrivee} onChange={e => setDateArrivee(e.target.value)} />
            </label>
            <label>
              Date de départ *
              <input type="date" required value={dateDepart} onChange={e => setDateDepart(e.target.value)} />
            </label>
            <label>
              Voyageurs *
              <input
                type="number"
                min={1}
                max={10}
                required
                value={nbPersonnes}
                onChange={e => setNbPersonnes(Number(e.target.value))}
              />
            </label>
          </div>
          <div className="form-actions">
            <Link to="/staff/reservations" className="button button-secondary">
              Annuler
            </Link>
            <Button type="submit" disabled={busy}>
              {busy ? 'Enregistrement...' : 'Enregistrer la réservation'}
            </Button>
          </div>
        </form>
      </Panel>
    </>
  )
}
