import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { CalendarDays, Plus, QrCode } from 'lucide-react'
import { useAlerts, usePayments, usePlanning, useReservations, useRooms, useRoomTypes } from '../hooks/useData'
import { apiDownloadBlob, apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { formatDateFr, formatDateTimeFr, formatMad } from '../lib/format'
import { showToast } from '../lib/toast'
import { Button, PageHeading, Panel, PanelHeading, SearchInput, StateView, statusBadge } from '../components/ui'
import type { ModePaiement } from '../types'

export function Reservations() {
  const { data, state, reload } = useReservations()
  const [query, setQuery] = useState('')
  const [filter, setFilter] = useState('Tous les statuts')
  const [qrToken, setQrToken] = useState('')
  const [busyId, setBusyId] = useState<string | null>(null)
  const navigate = useNavigate()

  const filtered = data.filter(
    r =>
      (r.reference + ' ' + r.id + ' ' + r.statut).toLowerCase().includes(query.toLowerCase()) &&
      (filter === 'Tous les statuts' || r.statut === filter)
  )

  const runAction = async (id: string, action: string, label: string) => {
    setBusyId(id)
    try {
      await apiFetch(`/reservations/${id}/${action}`, { method: 'POST' })
      showToast(label, 'success')
      reload()
    } finally {
      setBusyId(null)
    }
  }

  const handleQrCheckIn = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!qrToken.trim()) return
    const res = await apiFetch<{ reservationId: string }>('/sejour/check-in-qr', {
      method: 'POST',
      body: JSON.stringify({ jetonQr: qrToken.trim() })
    })
    showToast(`Check-in QR validé (${res.reservationId.slice(0, 8)}).`, 'success')
    setQrToken('')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="GESTION DES SÉJOURS"
        title="Réservations"
        description="Confirmez, encaissez et gérez les arrivées et départs."
        action={
          <Button onClick={() => navigate('/staff/reservations/nouvelle')}>
            <Plus size={16} /> Nouvelle réservation
          </Button>
        }
      />

      <Panel>
        <PanelHeading title="Check-in par scan QR" subtitle="Validez le jeton signé du bon de réservation." />
        <form onSubmit={handleQrCheckIn} style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
          <input
            style={{ flex: 1, minWidth: 260 }}
            placeholder="Coller le jeton QR signé..."
            value={qrToken}
            onChange={e => setQrToken(e.target.value)}
          />
          <Button type="submit">
            <QrCode size={15} /> Valider Check-in QR
          </Button>
        </form>
      </Panel>

      <Panel>
        <PanelHeading title="Toutes les réservations" subtitle={`${filtered.length} réservation(s) affichée(s)`} />
        <div className="table-tools">
          <SearchInput value={query} onChange={setQuery} placeholder="Rechercher par référence..." />
          <select className="select" value={filter} onChange={e => setFilter(e.target.value)}>
            <option>Tous les statuts</option>
            <option value="EnAttente">En attente</option>
            <option value="Confirmee">Confirmée</option>
            <option value="CheckIn">En séjour</option>
            <option value="Terminee">Terminée</option>
            <option value="Annulee">Annulée</option>
          </select>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>RÉFÉRENCE</th>
                <th>ARRIVÉE</th>
                <th>DÉPART</th>
                <th>STATUT</th>
                <th>TOTAL</th>
                <th>SOLDE</th>
                <th>ACTIONS</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map(r => (
                <tr key={r.id}>
                  <td>
                    <button className="text-link" onClick={() => navigate(`/staff/reservations/${r.id}`)}>
                      {r.reference}
                    </button>
                  </td>
                  <td>{formatDateFr(r.dateArrivee)}</td>
                  <td>{formatDateFr(r.dateDepart)}</td>
                  <td>{statusBadge(r.statut)}</td>
                  <td>
                    <strong>{formatMad(r.montantTotal)}</strong>
                  </td>
                  <td>{formatMad(r.soldeRestant)}</td>
                  <td style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                    {r.statut === 'EnAttente' && (
                      <Button variant="secondary" disabled={busyId === r.id} onClick={() => runAction(r.id, 'confirmer', 'Réservation confirmée.')}>
                        Confirmer
                      </Button>
                    )}
                    {r.statut === 'Confirmee' && (
                      <Button variant="secondary" disabled={busyId === r.id} onClick={() => runAction(r.id, 'check-in', 'Check-in effectué.')}>
                        Check-in
                      </Button>
                    )}
                    {r.statut === 'CheckIn' && (
                      <Button variant="secondary" disabled={busyId === r.id} onClick={() => runAction(r.id, 'check-out', 'Check-out effectué.')}>
                        Check-out
                      </Button>
                    )}
                    {(r.statut === 'EnAttente' || r.statut === 'Confirmee') && (
                      <Button variant="ghost" disabled={busyId === r.id} onClick={() => runAction(r.id, 'annuler', 'Réservation annulée.')}>
                        Annuler
                      </Button>
                    )}
                    <Button variant="ghost" onClick={() => apiDownloadBlob(`/reservations/${r.id}/bon`, `${r.reference}.pdf`)}>
                      PDF
                    </Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Panel>
    </StateView>
  )
}

export function Rooms() {
  const { data, state, reload } = useRooms()
  const { data: types } = useRoomTypes()
  const { user } = useAuth()
  const [filter, setFilter] = useState('Toutes')
  const [numero, setNumero] = useState('')
  const [etage, setEtage] = useState(1)
  const [typeId, setTypeId] = useState('')

  const filtered = data.filter(r => filter === 'Toutes' || r.statut === filter)

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault()
    const chosenType = typeId || types[0]?.id
    if (!chosenType) return
    await apiFetch('/gestion/chambres', {
      method: 'POST',
      body: JSON.stringify({ numero, etage, typeChambreId: chosenType })
    })
    showToast(`Chambre ${numero} ajoutée.`, 'success')
    setNumero('')
    reload()
  }

  const changeStatus = async (id: string, action: 'disponible' | 'hors-service') => {
    await apiFetch(`/gestion/chambres/${id}/${action}`, { method: 'POST' })
    showToast('Statut de la chambre mis à jour.', 'success')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="VOTRE ÉTABLISSEMENT"
        title="Chambres"
        description="Vue d’ensemble de vos chambres et de leur statut."
      />

      {user?.role === 'Admin' && (
        <Panel>
          <PanelHeading title="Ajouter une chambre" subtitle="Réservé à l’administrateur" />
          <form onSubmit={handleCreate} style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'flex-end' }}>
            <label>
              Numéro
              <input required value={numero} onChange={e => setNumero(e.target.value)} placeholder="Ex. 401" />
            </label>
            <label>
              Étage
              <input type="number" min={0} required value={etage} onChange={e => setEtage(Number(e.target.value))} />
            </label>
            <label>
              Type
              <select value={typeId || types[0]?.id || ''} onChange={e => setTypeId(e.target.value)}>
                {types.map(t => (
                  <option key={t.id} value={t.id}>
                    {t.nom}
                  </option>
                ))}
              </select>
            </label>
            <Button type="submit">
              <Plus size={15} /> Ajouter
            </Button>
          </form>
        </Panel>
      )}

      <Panel>
        <PanelHeading title="Toutes les chambres" subtitle={`${filtered.length} chambre(s)`} />
        <div className="tabs">
          {[
            ['Toutes', 'Toutes'],
            ['Disponibles', 'Disponible'],
            ['Occupées', 'Occupee'],
            ['Nettoyage', 'Nettoyage'],
            ['Hors service', 'HorsService']
          ].map(([label, value]) => (
            <button className={filter === value ? 'selected' : ''} onClick={() => setFilter(value)} key={value}>
              {label}
            </button>
          ))}
        </div>
        <div className="room-grid">
          {filtered.map(room => {
            const typeName = types.find(t => t.id === room.typeChambreId)?.nom || 'Chambre'
            return (
              <div className="room-tile" key={room.id}>
                <div>
                  <strong>{room.numero}</strong>
                </div>
                <p>{typeName}</p>
                <small>Étage {room.etage}</small>
                {statusBadge(room.statut)}
                {user?.role === 'Admin' && (
                  <div style={{ display: 'flex', gap: 6, marginTop: 8 }}>
                    {(room.statut === 'Nettoyage' || room.statut === 'HorsService') && (
                      <Button variant="secondary" onClick={() => changeStatus(room.id, 'disponible')}>
                        Disponible
                      </Button>
                    )}
                    {room.statut !== 'Occupee' && room.statut !== 'HorsService' && (
                      <Button variant="ghost" onClick={() => changeStatus(room.id, 'hors-service')}>
                        Hors service
                      </Button>
                    )}
                  </div>
                )}
              </div>
            )
          })}
        </div>
      </Panel>
    </StateView>
  )
}

export function Planning() {
  const today = new Date()
  const [debut, setDebut] = useState(today.toISOString().slice(0, 10))
  const finDate = new Date(debut)
  finDate.setDate(finDate.getDate() + 7)
  const fin = finDate.toISOString().slice(0, 10)

  const { data, state, reload } = usePlanning(debut, fin)
  const { user } = useAuth()

  const days = Array.from({ length: 7 }, (_, i) => {
    const d = new Date(debut)
    d.setDate(d.getDate() + i)
    return {
      iso: d.toISOString().slice(0, 10),
      label: d.toLocaleDateString('fr-FR', { weekday: 'short', day: 'numeric' })
    }
  })

  const toggleBlock = async (chambreId: string, dateIso: string, isBlocked: boolean) => {
    if (user?.role !== 'Admin') return
    await apiFetch(`/gestion/chambres/${chambreId}/${isBlocked ? 'debloquer-nuit' : 'bloquer-nuit'}`, {
      method: 'POST',
      body: JSON.stringify({ date: dateIso })
    })
    showToast(isBlocked ? 'Nuit débloquée.' : 'Nuit bloquée.', 'success')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="VUE CALENDRIER"
        title="Planning des chambres"
        description="Occupation réelle sur 7 nuits."
        action={
          <label style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <CalendarDays size={16} />
            <input type="date" value={debut} onChange={e => setDebut(e.target.value)} />
          </label>
        }
      />
      <Panel>
        <PanelHeading
          title="Disponibilités"
          subtitle={`Du ${formatDateFr(debut)} au ${formatDateFr(fin)}`}
          action={
            <div className="legend-inline">
              <span>
                <i /> Réservée
              </span>
              <span>
                <i /> Bloquée
              </span>
            </div>
          }
        />
        <div className="planning-wrap">
          <div className="planning-grid">
            <div className="planning-label">CHAMBRE</div>
            {days.map(day => (
              <div className="planning-day" key={day.iso}>
                {day.label}
              </div>
            ))}
            {data.map(room => (
              <div className="planning-row" key={room.chambreId}>
                <div className="planning-label">
                  <strong>{room.numero}</strong>
                  <small>Étage {room.etage}</small>
                </div>
                {days.map(day => {
                  const nuit = room.nuits.find(n => n.date.slice(0, 10) === day.iso)
                  const etat = nuit?.etat || 'Libre'
                  return (
                    <div
                      className="planning-cell"
                      key={day.iso}
                      onClick={() => {
                        if (user?.role === 'Admin' && etat !== 'Reservee') {
                          toggleBlock(room.chambreId, day.iso, etat === 'Bloquee')
                        }
                      }}
                      title={user?.role === 'Admin' && etat !== 'Reservee' ? 'Cliquer pour bloquer/débloquer' : etat}
                    >
                      {etat !== 'Libre' && (
                        <span className={etat === 'Bloquee' ? 'blocked' : 'booked'}>
                          {etat === 'Reservee' ? 'Réservée' : 'Bloquée'}
                        </span>
                      )}
                    </div>
                  )
                })}
              </div>
            ))}
          </div>
        </div>
      </Panel>
    </StateView>
  )
}

export function Payments() {
  const { data, state, reload } = usePayments()
  const { data: reservations } = useReservations()
  const { user } = useAuth()

  const [reservationId, setReservationId] = useState('')
  const [montant, setMontant] = useState(100)
  const [mode, setMode] = useState<ModePaiement>('Carte')

  const openReservations = reservations.filter(r => r.statut !== 'Annulee' && r.soldeRestant > 0)

  const handlePay = async (e: React.FormEvent) => {
    e.preventDefault()
    const targetId = reservationId || openReservations[0]?.id
    if (!targetId) return
    const res = await apiFetch<{ soldeRestant: number }>(`/reservations/${targetId}/paiements`, {
      method: 'POST',
      body: JSON.stringify({ montant, mode })
    })
    showToast(`Paiement enregistré. Solde restant : ${formatMad(res.soldeRestant)}.`, 'success')
    reload()
  }

  const handleRefund = async (paiementId: string) => {
    await apiFetch(`/paiements/${paiementId}/rembourser`, { method: 'POST' })
    showToast('Paiement remboursé.', 'success')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload} emptyText="Aucun paiement enregistré.">
      <PageHeading eyebrow="SUIVI FINANCIER" title="Paiements" description="Enregistrez les règlements et remboursements." />

      <Panel>
        <PanelHeading title="Enregistrer un paiement" subtitle="Réservations avec solde restant > 0" />
        <form onSubmit={handlePay} style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'flex-end' }}>
          <label>
            Réservation
            <select value={reservationId || openReservations[0]?.id || ''} onChange={e => setReservationId(e.target.value)}>
              {openReservations.map(r => (
                <option key={r.id} value={r.id}>
                  {r.reference} (solde : {formatMad(r.soldeRestant)})
                </option>
              ))}
            </select>
          </label>
          <label>
            Montant (MAD)
            <input type="number" step="0.01" min={0.01} value={montant} onChange={e => setMontant(Number(e.target.value))} />
          </label>
          <label>
            Mode
            <select value={mode} onChange={e => setMode(e.target.value as ModePaiement)}>
              <option value="Carte">Carte</option>
              <option value="Especes">Espèces</option>
              <option value="Virement">Virement</option>
            </select>
          </label>
          <Button type="submit" disabled={openReservations.length === 0}>
            Encaisser
          </Button>
        </form>
      </Panel>

      <Panel>
        <PanelHeading title="Transactions" subtitle={`${data.length} paiement(s)`} />
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>RÉFÉRENCE</th>
                <th>DATE</th>
                <th>MODE</th>
                <th>STATUT</th>
                <th>MONTANT</th>
                <th>ACTIONS</th>
              </tr>
            </thead>
            <tbody>
              {data.map(p => (
                <tr key={p.id}>
                  <td>
                    <strong>{p.reservationReference}</strong>
                  </td>
                  <td>{formatDateTimeFr(p.datePaiement)}</td>
                  <td>{p.modePaiement}</td>
                  <td>{statusBadge(p.statut)}</td>
                  <td>
                    <strong>{formatMad(p.montant)}</strong>
                  </td>
                  <td>
                    {user?.role === 'Admin' && p.statut === 'Valide' && (
                      <Button variant="ghost" onClick={() => handleRefund(p.id)}>
                        Rembourser
                      </Button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Panel>
    </StateView>
  )
}

export function Alerts() {
  const { data, state, reload } = useAlerts(false)

  const markRead = async (id: string) => {
    await apiFetch(`/alertes/${id}/lue`, { method: 'POST' })
    showToast('Alerte marquée comme lue.', 'success')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload} emptyText="Aucune alerte disponible.">
      <PageHeading eyebrow="CENTRE DE NOTIFICATIONS" title="Alertes" description="Alertes générées par le système." />
      <Panel>
        <PanelHeading title="Notifications" subtitle={`${data.filter(a => !a.estLue).length} non lue(s)`} />
        <div className="alert-list">
          {data.map(a => (
            <button key={a.id} onClick={() => !a.estLue && markRead(a.id)}>
              <span className={`alert-bullet ${a.severite}`} />
              <span>
                <strong>{a.type}</strong>
                <small>{a.message}</small>
              </span>
              <time>{formatDateTimeFr(a.dateCreation)}</time>
              {!a.estLue && <i />}
            </button>
          ))}
        </div>
      </Panel>
    </StateView>
  )
}
