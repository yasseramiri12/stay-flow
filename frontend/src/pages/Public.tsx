import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { ArrowLeft, ArrowRight, Check, Coffee, MapPin, UsersRound, Wifi } from 'lucide-react'
import { useAvailability, useRoomTypes } from '../hooks/useData'
import { apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { formatDateFr, formatMad, nightsBetween } from '../lib/format'
import { showToast } from '../lib/toast'
import { Button, StateView } from '../components/ui'
import type { AuthUser, ReservationResultatDto } from '../types'

function defaultDates() {
  const today = new Date()
  const arr = new Date(today)
  arr.setDate(arr.getDate() + 1)
  const dep = new Date(arr)
  dep.setDate(dep.getDate() + 2)
  return {
    arrivee: arr.toISOString().slice(0, 10),
    depart: dep.toISOString().slice(0, 10)
  }
}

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
        <label>
          <span>ARRIVÉE</span>
          <input type="date" aria-label="Date d’arrivée" value={arrivee} onChange={e => setArrivee(e.target.value)} />
        </label>
        <label>
          <span>DÉPART</span>
          <input type="date" aria-label="Date de départ" value={depart} onChange={e => setDepart(e.target.value)} />
        </label>
        <label>
          <span>VOYAGEURS</span>
          <select aria-label="Voyageurs" value={personnes} onChange={e => setPersonnes(Number(e.target.value))}>
            <option value={1}>1 voyageur</option>
            <option value={2}>2 voyageurs</option>
            <option value={3}>3 voyageurs</option>
            <option value={4}>4 voyageurs</option>
          </select>
        </label>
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
                <div className={`public-room-image image-${i}`}>
                  <img src={room.images[0] || '/hotel-suite.png'} alt={room.nom} />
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

  const { data: dispos, state, reload } = useAvailability(arrivee, depart, personnes)

  const onSearch = (e: React.FormEvent) => {
    e.preventDefault()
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
      <form className="search-booking" onSubmit={onSearch}>
        <label>
          Arrivée
          <input type="date" value={formArr} onChange={e => setFormArr(e.target.value)} required />
        </label>
        <label>
          Départ
          <input type="date" value={formDep} onChange={e => setFormDep(e.target.value)} required />
        </label>
        <label>
          Voyageurs
          <select value={formPers} onChange={e => setFormPers(Number(e.target.value))}>
            <option value={1}>1 voyageur</option>
            <option value={2}>2 voyageurs</option>
            <option value={3}>3 voyageurs</option>
            <option value={4}>4 voyageurs</option>
          </select>
        </label>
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
              <div className={`public-room-image image-${i}`}>
                <img src={room.images[0] || '/hotel-suite.png'} alt={room.nom} />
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

  const room = roomTypes.find(r => r.id === id) || roomTypes[0]

  return (
    <main className="public-page detail-page">
      <Link className="back-link" to="/chambres">
        <ArrowLeft size={15} /> Toutes les chambres
      </Link>
      <StateView state={state} emptyText="Type de chambre introuvable.">
        {room && (
          <div className="detail-grid">
            <div>
              <img className="detail-image" src={room.images[0] || '/hotel-suite.png'} alt={room.nom} />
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
              <label>
                Arrivée
                <input type="date" value={arrivee} onChange={e => setArrivee(e.target.value)} />
              </label>
              <label>
                Départ
                <input type="date" value={depart} onChange={e => setDepart(e.target.value)} />
              </label>
              <label>
                Voyageurs
                <select value={personnes} onChange={e => setPersonnes(Number(e.target.value))}>
                  {Array.from({ length: room.capacite }, (_, idx) => idx + 1).map(n => (
                    <option key={n} value={n}>
                      {n} voyageur{n > 1 ? 's' : ''}
                    </option>
                  ))}
                </select>
              </label>
              <Button
                onClick={() =>
                  navigate(`/reservation/${room.id}?arrivee=${arrivee}&depart=${depart}&personnes=${personnes}`)
                }
              >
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

  const [nom, setNom] = useState('')
  const [prenom, setPrenom] = useState('')
  const [email, setEmail] = useState('')
  const [motDePasse, setMotDePasse] = useState('')
  const [telephone, setTelephone] = useState('')
  const [pays, setPays] = useState('Maroc')
  const [submitting, setSubmitting] = useState(false)
  const [resultat, setResultat] = useState<ReservationResultatDto | null>(null)

  const nuits = nightsBetween(arrivee, depart)

  const handleConfirmBooking = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!room) return
    setSubmitting(true)
    try {
      let clientId = user?.utilisateurId
      if (!user) {
        const registered = await apiFetch<AuthUser>('/auth/register', {
          method: 'POST',
          body: JSON.stringify({ nom, prenom, email, motDePasse, telephone, pays })
        })
        setSession(registered)
        clientId = registered.utilisateurId
      }

      const res = await apiFetch<ReservationResultatDto>('/reservations', {
        method: 'POST',
        body: JSON.stringify({
          clientId,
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
            <div className="booking-form">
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
              ) : (
                <form onSubmit={handleConfirmBooking}>
                  {user ? (
                    <>
                      <h2>Confirmer votre réservation</h2>
                      <p>
                        Connecté en tant que <strong>{user.nomComplet || user.email}</strong> ({user.role}).
                      </p>
                    </>
                  ) : (
                    <>
                      <h2>Créer votre compte & réserver</h2>
                      <p>Un compte client est requis pour suivre vos réservations et télécharger votre bon PDF.</p>
                      <div className="form-grid">
                        <label>
                          Prénom *
                          <input required value={prenom} onChange={e => setPrenom(e.target.value)} />
                        </label>
                        <label>
                          Nom *
                          <input required value={nom} onChange={e => setNom(e.target.value)} />
                        </label>
                        <label>
                          Adresse e-mail *
                          <input required type="email" value={email} onChange={e => setEmail(e.target.value)} />
                        </label>
                        <label>
                          Mot de passe (6+ car.) *
                          <input
                            required
                            minLength={6}
                            type="password"
                            value={motDePasse}
                            onChange={e => setMotDePasse(e.target.value)}
                          />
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
                    </>
                  )}
                  <div className="form-actions">
                    <Button type="submit" disabled={submitting}>
                      {submitting ? 'Enregistrement...' : 'Confirmer la réservation'} <ArrowRight size={16} />
                    </Button>
                  </div>
                </form>
              )}
            </div>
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
