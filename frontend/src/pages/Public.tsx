import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { ArrowLeft, ArrowRight, Check, Coffee, MapPin, UsersRound, Wifi } from 'lucide-react'
import { useAvailability, useRoomTypes } from '../hooks/useData'
import { apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { formatDateFr, formatMad, nightsBetween, toIsoDate } from '../lib/format'
import { resolveRoomTypeFallbackImage, resolveRoomTypeImage } from '../lib/roomImages'
import { showToast } from '../lib/toast'
import { Button, StateView } from '../components/ui'
import { DateInput, FormCard, FormField, FormGrid, Input, Select, SubmitButton } from '../components/FormKit'
import type { AuthUser, ReservationResultatDto } from '../types'

function defaultDates() {
  const arr = new Date()
  arr.setDate(arr.getDate() + 1)
  const dep = new Date(arr)
  dep.setDate(dep.getDate() + 2)
  return { arrivee: toIsoDate(arr), depart: toIsoDate(dep) }
}

const guestBookingSchema = z.object({
  prenom: z.string().trim().min(1, 'Le prénom est obligatoire.'),
  nom: z.string().trim().min(1, 'Le nom est obligatoire.'),
  email: z.string().email('Adresse e-mail invalide.'),
  motDePasse: z.string().min(6, 'Le mot de passe doit contenir au moins 6 caractères.'),
  telephone: z.string().trim(),
  pays: z.string().trim()
})
type GuestBookingValues = z.infer<typeof guestBookingSchema>

export function Home() {
  const navigate = useNavigate()
  const def = defaultDates()
  const [arrivee, setArrivee] = useState(def.arrivee)
  const [depart, setDepart] = useState(def.depart)
  const [personnes, setPersonnes] = useState(2)
  const { data: roomTypes, state } = useRoomTypes()

  return (
    <>
      <section className="hero">
        <div className="hero-image" />
        <div className="hero-overlay" />
        <div className="hero-content">
          <div className="hero-eyebrow">
            <span /> MAISON ÉTOILE · STAYFLOW
          </div>
          <h1>
            Le temps de
            <br />
            <em>se retrouver.</em>
          </h1>
          <p>
            Une adresse singulière, des instants précieux.
            <br />
            Réservez votre séjour en ligne en toute simplicité.
          </p>
          <Link to="/chambres" className="hero-link">
            Découvrir la maison <ArrowRight size={17} />
          </Link>
        </div>
        <div className="hero-index">
          01 <span /> 03
        </div>
      </section>

      <div className="booking-bar">
        <div className="booking-intro">
          <span>VOTRE PROCHAIN SÉJOUR</span>
          <strong>Disponibilités en direct.</strong>
        </div>
        <FormField label="Arrivée" htmlFor="home-arrivee">
          <DateInput id="home-arrivee" value={arrivee} onChange={setArrivee} ariaLabel="Date d’arrivée" />
        </FormField>
        <FormField label="Départ" htmlFor="home-depart">
          <DateInput id="home-depart" value={depart} onChange={setDepart} ariaLabel="Date de départ" />
        </FormField>
        <FormField label="Voyageurs" htmlFor="home-voyageurs">
          <Select id="home-voyageurs" value={personnes} onChange={e => setPersonnes(Number(e.target.value))}>
            <option value={1}>1 voyageur</option>
            <option value={2}>2 voyageurs</option>
            <option value={3}>3 voyageurs</option>
            <option value={4}>4 voyageurs</option>
          </Select>
        </FormField>
        <Button onClick={() => navigate(`/chambres?arrivee=${arrivee}&depart=${depart}&personnes=${personnes}`)}>
          Voir les disponibilités <ArrowRight size={16} />
        </Button>
      </div>

      <section className="intro-section" id="experience">
        <div className="intro-kicker">
          L’ESPRIT MAISON ÉTOILE <span>—</span> STAYFLOW
        </div>
        <div>
          <h2>
            Un séjour pensé
            <br />
            <em>pour vous.</em>
          </h2>
          <p>
            Consultez nos catégories de chambres, vérifiez la disponibilité en temps réel et obtenez votre bon de
            réservation PDF signé dès confirmation.
          </p>
          <Link to="/chambres" className="underlined-link">
            Découvrir nos chambres <ArrowRight size={16} />
          </Link>
        </div>
      </section>

      <section className="public-rooms" id="chambres">
        <div className="section-top">
          <div>
            <span className="eyebrow">DES LIEUX À VIVRE</span>
            <h2>Une chambre à votre image.</h2>
          </div>
          <Link to="/chambres" className="underlined-link">
            Toutes nos chambres <ArrowRight size={16} />
          </Link>
        </div>
        <StateView state={state} emptyText="Aucun type de chambre configuré.">
          <div className="public-room-grid">
            {roomTypes.map((room, i) => (
              <Link to={`/chambres/${room.id}`} className="public-room" key={room.id}>
                <div className={`public-room-image image-${i % 3}`}>
                  <img
                    src={resolveRoomTypeImage(room.images, room.nom, i)}
                    alt={room.nom}
                    onError={e => {
                      const fb = resolveRoomTypeFallbackImage(room.nom, i)
                      if (!e.currentTarget.src.endsWith(fb)) e.currentTarget.src = fb
                    }}
                  />
                  <span>0{i + 1}</span>
                </div>
                <div className="room-card-info">
                  <div>
                    <h3>{room.nom}</h3>
                    <p>Jusqu’à {room.capacite} personnes</p>
                  </div>
                  <div>
                    À partir de <strong>{formatMad(room.prixBase)}</strong>
                    <small> / nuit</small>
                  </div>
                </div>
              </Link>
            ))}
          </div>
        </StateView>
      </section>
    </>
  )
}

export function SearchRooms() {
  const [params, setParams] = useSearchParams()
  const def = defaultDates()
  const arrivee = params.get('arrivee') || def.arrivee
  const depart = params.get('depart') || def.depart
  const personnes = Number(params.get('personnes') || 2)

  const [formArr, setFormArr] = useState(arrivee)
  const [formDep, setFormDep] = useState(depart)
  const [formPers, setFormPers] = useState(personnes)
  const [dateError, setDateError] = useState('')

  const { data: dispos, state, reload } = useAvailability(arrivee, depart, personnes)

  const onSearch = (e: React.FormEvent) => {
    e.preventDefault()
    if (!formArr || !formDep || formDep <= formArr) {
      setDateError('La date de départ doit être postérieure à la date d’arrivée.')
      return
    }
    setDateError('')
    setParams({ arrivee: formArr, depart: formDep, personnes: String(formPers) })
  }

  return (
    <main className="public-page">
      <div className="public-page-heading">
        <span className="eyebrow">VOTRE SÉJOUR COMMENCE ICI</span>
        <h1>
          Trouvez votre <em>parenthèse.</em>
        </h1>
        <p>Disponibilités et tarifs calculés pour vos dates.</p>
      </div>
      <form className="search-booking" onSubmit={onSearch} noValidate>
        <FormField label="Arrivée" htmlFor="search-arrivee">
          <DateInput id="search-arrivee" value={formArr} onChange={setFormArr} hasError={!!dateError} />
        </FormField>
        <FormField label="Départ" htmlFor="search-depart" error={dateError}>
          <DateInput id="search-depart" value={formDep} onChange={setFormDep} hasError={!!dateError} />
        </FormField>
        <FormField label="Voyageurs" htmlFor="search-pers">
          <Select id="search-pers" value={formPers} onChange={e => setFormPers(Number(e.target.value))}>
            <option value={1}>1 voyageur</option>
            <option value={2}>2 voyageurs</option>
            <option value={3}>3 voyageurs</option>
            <option value={4}>4 voyageurs</option>
          </Select>
        </FormField>
        <Button type="submit">
          Rechercher <ArrowRight size={16} />
        </Button>
      </form>
      <div className="section-top">
        <div>
          <span className="eyebrow">NOS CHAMBRES & SUITES</span>
          <h2>Un lieu rien que pour vous.</h2>
        </div>
        <span>{dispos.reduce((acc, d) => acc + d.nbChambresDisponibles, 0)} chambre(s) disponible(s)</span>
      </div>
      <StateView state={state} onRetry={reload} emptyText="Aucune chambre disponible pour ces dates et ce nombre de voyageurs.">
        <div className="public-room-grid">
          {dispos.map((room, i) => (
            <Link
              to={`/chambres/${room.typeChambreId}?arrivee=${arrivee}&depart=${depart}&personnes=${personnes}`}
              className="public-room"
              key={room.typeChambreId}
            >
              <div className={`public-room-image image-${i % 3}`}>
                <img
                  src={resolveRoomTypeImage(room.images, room.nom, i)}
                  alt={room.nom}
                  onError={e => {
                    const fb = resolveRoomTypeFallbackImage(room.nom, i)
                    if (!e.currentTarget.src.endsWith(fb)) e.currentTarget.src = fb
                  }}
                />
                <span>{room.nbChambresDisponibles} dispo</span>
              </div>
              <div className="room-card-info">
                <div>
                  <h3>{room.nom}</h3>
                  <p>
                    Jusqu’à {room.capacite} pers. · {room.equipements}
                  </p>
                </div>
                <div>
                  Séjour estimé <strong>{formatMad(room.prixEstimeSejour)}</strong>
                  <small> ({formatMad(room.prixBase)} / nuit base)</small>
                </div>
              </div>
            </Link>
          ))}
        </div>
      </StateView>
    </main>
  )
}

export function RoomDetail() {
  const { data: roomTypes, state } = useRoomTypes()
  const { id } = useParams()
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const def = defaultDates()
  const [arrivee, setArrivee] = useState(params.get('arrivee') || def.arrivee)
  const [depart, setDepart] = useState(params.get('depart') || def.depart)
  const [personnes, setPersonnes] = useState(Number(params.get('personnes') || 2))
  const [dateErr, setDateErr] = useState('')

  const idx = roomTypes.findIndex(r => r.id === id)
  const room = idx >= 0 ? roomTypes[idx] : roomTypes[0]

  const goBook = () => {
    if (!room) return
    if (!arrivee || !depart || depart <= arrivee) {
      setDateErr('Le départ doit être après l’arrivée.')
      return
    }
    setDateErr('')
    navigate(`/reservation/${room.id}?arrivee=${arrivee}&depart=${depart}&personnes=${personnes}`)
  }

  return (
    <main className="public-page detail-page">
      <Link className="back-link" to="/chambres">
        <ArrowLeft size={15} /> Toutes les chambres
      </Link>
      <StateView state={state} emptyText="Type de chambre introuvable.">
        {room && (
          <div className="detail-grid">
            <div>
              <img
                className="detail-image"
                src={resolveRoomTypeImage(room.images, room.nom, Math.max(idx, 0))}
                alt={room.nom}
                onError={e => {
                  const fb = resolveRoomTypeFallbackImage(room.nom, Math.max(idx, 0))
                  if (!e.currentTarget.src.endsWith(fb)) e.currentTarget.src = fb
                }}
              />
              <span className="eyebrow">UN ESPACE À VOUS</span>
              <h1>{room.nom}</h1>
              <p>{room.description}</p>
              <div className="amenities">
                <span>
                  <UsersRound size={18} /> {room.capacite} personnes
                </span>
                <span>
                  <Wifi size={18} /> {room.equipements || 'Wi-Fi inclus'}
                </span>
                <span>
                  <Coffee size={18} /> Service hôtelier
                </span>
                <span>
                  <MapPin size={18} /> Maison Étoile
                </span>
              </div>
            </div>
            <aside className="booking-card">
              <span>À PARTIR DE</span>
              <h2>
                {formatMad(room.prixBase)} <small>/ nuit</small>
              </h2>
              <FormField label="Arrivée" htmlFor="detail-arrivee">
                <DateInput id="detail-arrivee" value={arrivee} onChange={setArrivee} hasError={!!dateErr} />
              </FormField>
              <FormField label="Départ" htmlFor="detail-depart" error={dateErr}>
                <DateInput id="detail-depart" value={depart} onChange={setDepart} hasError={!!dateErr} />
              </FormField>
              <FormField label="Voyageurs" htmlFor="detail-pers">
                <Select id="detail-pers" value={personnes} onChange={e => setPersonnes(Number(e.target.value))}>
                  {Array.from({ length: room.capacite }, (_, n) => n + 1).map(n => (
                    <option key={n} value={n}>
                      {n} voyageur{n > 1 ? 's' : ''}
                    </option>
                  ))}
                </Select>
              </FormField>
              <Button onClick={goBook}>
                Réserver cette chambre <ArrowRight size={16} />
              </Button>
            </aside>
          </div>
        )}
      </StateView>
    </main>
  )
}

export function Booking() {
  const { data: roomTypes, state } = useRoomTypes()
  const { id } = useParams()
  const [params] = useSearchParams()
  const { user, setSession } = useAuth()
  const def = defaultDates()
  const arrivee = params.get('arrivee') || def.arrivee
  const depart = params.get('depart') || def.depart
  const personnes = Number(params.get('personnes') || 2)
  const room = roomTypes.find(r => r.id === id) || roomTypes[0]

  const [submitting, setSubmitting] = useState(false)
  const [resultat, setResultat] = useState<ReservationResultatDto | null>(null)
  const nuits = nightsBetween(arrivee, depart)

  const guestForm = useForm<GuestBookingValues>({
    resolver: zodResolver(guestBookingSchema),
    defaultValues: { prenom: '', nom: '', email: '', motDePasse: '', telephone: '', pays: 'Maroc' }
  })

  const bookForAuthenticatedClient = async () => {
    if (!room || !user) return
    setSubmitting(true)
    try {
      const res = await apiFetch<ReservationResultatDto>('/reservations', {
        method: 'POST',
        body: JSON.stringify({
          clientId: user.utilisateurId,
          typeChambreId: room.id,
          dateArrivee: arrivee,
          dateDepart: depart,
          nbPersonnes: personnes
        })
      })
      setResultat(res)
      showToast(`Réservation ${res.reference} créée.`, 'success')
    } finally {
      setSubmitting(false)
    }
  }

  const onGuestSubmit = async (values: GuestBookingValues) => {
    if (!room) return
    setSubmitting(true)
    try {
      const registered = await apiFetch<AuthUser>('/auth/register', {
        method: 'POST',
        body: JSON.stringify(values)
      })
      setSession(registered)
      const res = await apiFetch<ReservationResultatDto>('/reservations', {
        method: 'POST',
        body: JSON.stringify({
          clientId: registered.utilisateurId,
          typeChambreId: room.id,
          dateArrivee: arrivee,
          dateDepart: depart,
          nbPersonnes: personnes
        })
      })
      setResultat(res)
      guestForm.reset()
      showToast(`Réservation ${res.reference} créée.`, 'success')
    } finally {
      setSubmitting(false)
    }
  }

  const isStaff = user && user.role !== 'Client'

  return (
    <main className="public-page booking-page">
      {room && (
        <Link className="back-link" to={`/chambres/${room.id}`}>
          <ArrowLeft size={15} /> Retour à la chambre
        </Link>
      )}
      <div className="public-page-heading">
        <span className="eyebrow">VOTRE SÉJOUR À MAISON ÉTOILE</span>
        <h1>
          Presque <em>chez vous.</em>
        </h1>
        <p>
          Du {formatDateFr(arrivee)} au {formatDateFr(depart)} ({nuits} nuit{nuits > 1 ? 's' : ''}) · {personnes}{' '}
          personne{personnes > 1 ? 's' : ''}
        </p>
      </div>

      <StateView state={state}>
        {room && (
          <div className="detail-grid">
            <FormCard
              title={resultat ? 'Confirmation' : user ? 'Confirmer votre réservation' : 'Créer votre compte & réserver'}
              subtitle={
                resultat
                  ? undefined
                  : user
                    ? `Connecté en tant que ${user.nomComplet || user.email} (${user.role}).`
                    : 'Un compte client est requis pour suivre vos réservations et télécharger votre bon PDF.'
              }
            >
              {resultat ? (
                <div className="success-message">
                  <span>
                    <Check />
                  </span>
                  <h2>Réservation enregistrée : {resultat.reference}</h2>
                  <p>
                    Chambre attribuée : {resultat.numeroChambre} · Montant total :{' '}
                    <strong>{formatMad(resultat.montantTotal)}</strong>
                  </p>
                  <Link to="/client" className="button button-primary">
                    Voir mes réservations
                  </Link>
                </div>
              ) : isStaff ? (
                <div>
                  <p>
                    Vous êtes connecté avec un compte personnel ({user.role}). Utilisez l’espace staff pour créer une
                    réservation au nom d’un client.
                  </p>
                  <div className="form-actions form-actions-start">
                    <Link to="/staff/reservations/nouvelle" className="button button-primary">
                      Nouvelle réservation (Staff) <ArrowRight size={15} />
                    </Link>
                  </div>
                </div>
              ) : user ? (
                <div className="form-actions form-actions-start">
                  <Button disabled={submitting} onClick={bookForAuthenticatedClient}>
                    {submitting ? 'Enregistrement...' : 'Confirmer la réservation'} <ArrowRight size={16} />
                  </Button>
                </div>
              ) : (
                <form onSubmit={guestForm.handleSubmit(onGuestSubmit)} noValidate>
                  <FormGrid columns={2}>
                    <FormField label="Prénom" htmlFor="bk-prenom" required error={guestForm.formState.errors.prenom?.message}>
                      <Input id="bk-prenom" hasError={!!guestForm.formState.errors.prenom} {...guestForm.register('prenom')} />
                    </FormField>
                    <FormField label="Nom" htmlFor="bk-nom" required error={guestForm.formState.errors.nom?.message}>
                      <Input id="bk-nom" hasError={!!guestForm.formState.errors.nom} {...guestForm.register('nom')} />
                    </FormField>
                    <FormField label="Adresse e-mail" htmlFor="bk-email" required error={guestForm.formState.errors.email?.message}>
                      <Input id="bk-email" type="email" hasError={!!guestForm.formState.errors.email} {...guestForm.register('email')} />
                    </FormField>
                    <FormField
                      label="Mot de passe (6+ car.)"
                      htmlFor="bk-pwd"
                      required
                      error={guestForm.formState.errors.motDePasse?.message}
                    >
                      <Input
                        id="bk-pwd"
                        type="password"
                        hasError={!!guestForm.formState.errors.motDePasse}
                        {...guestForm.register('motDePasse')}
                      />
                    </FormField>
                    <FormField label="Téléphone" htmlFor="bk-tel">
                      <Input id="bk-tel" {...guestForm.register('telephone')} />
                    </FormField>
                    <FormField label="Pays" htmlFor="bk-pays">
                      <Input id="bk-pays" {...guestForm.register('pays')} />
                    </FormField>
                  </FormGrid>
                  <div className="form-actions">
                    <SubmitButton loading={submitting}>
                      Confirmer la réservation <ArrowRight size={16} />
                    </SubmitButton>
                  </div>
                </form>
              )}
            </FormCard>

            <aside className="booking-card">
              <span>VOTRE SÉJOUR</span>
              <h2>{room.nom}</h2>
              <p>
                {personnes} voyageur{personnes > 1 ? 's' : ''} · {nuits} nuit{nuits > 1 ? 's' : ''}
              </p>
              <div className="booking-total">
                <span>Tarif de base indicatif</span>
                <strong>{formatMad(room.prixBase * nuits)}</strong>
              </div>
              <small>Le montant final (règles saisonnières / week-end / fidélité) est calculé par le serveur.</small>
            </aside>
          </div>
        )}
      </StateView>
    </main>
  )
}
