import { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Plus, QrCode } from 'lucide-react'
import { useAlerts, usePayments, usePlanning, useReservations, useRooms, useRoomTypes } from '../hooks/useData'
import { apiDownloadBlob, apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { formatDateFr, formatDateTimeFr, formatMad, toIsoDate } from '../lib/format'
import { showToast } from '../lib/toast'
import { Button, PageHeading, Panel, PanelHeading, SearchInput, StateView, statusBadge } from '../components/ui'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DateInput, FormCard, FormField, FormGrid, Input, NumberInput, Select, SubmitButton } from '../components/FormKit'
import type { ChambreDto, PaiementListeDto, ReservationResumeDto } from '../types'

const qrSchema = z.object({
  jetonQr: z.string().trim().min(1, 'Veuillez coller un jeton QR signé.')
})
type QrValues = z.infer<typeof qrSchema>

const roomSchema = z.object({
  numero: z.string().trim().min(1, 'Le numéro de chambre est obligatoire.'),
  etage: z.coerce.number().int().min(0, 'L’étage ne peut pas être négatif.'),
  typeChambreId: z.string().uuid('Veuillez choisir un type de chambre.')
})
type RoomInput = z.input<typeof roomSchema>
type RoomValues = z.output<typeof roomSchema>

const paymentSchema = z.object({
  reservationId: z.string().uuid('Veuillez sélectionner une réservation.'),
  montant: z.coerce.number().positive('Le montant doit être supérieur à zéro.'),
  mode: z.enum(['Carte', 'Especes', 'Virement'])
})
type PaymentInput = z.input<typeof paymentSchema>
type PaymentValues = z.output<typeof paymentSchema>

export function Reservations() {
  const { data, state, reload } = useReservations()
  const [query, setQuery] = useState('')
  const [filter, setFilter] = useState('Tous les statuts')
  const [busyId, setBusyId] = useState<string | null>(null)
  const [pendingCancel, setPendingCancel] = useState<ReservationResumeDto | null>(null)
  const navigate = useNavigate()

  const qrForm = useForm<QrValues>({
    resolver: zodResolver(qrSchema),
    defaultValues: { jetonQr: '' }
  })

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
      setPendingCancel(null)
      reload()
    } finally {
      setBusyId(null)
    }
  }

  const handleQrCheckIn = async (values: QrValues) => {
    const res = await apiFetch<{ reservationId: string }>('/sejour/check-in-qr', {
      method: 'POST',
      body: JSON.stringify({ jetonQr: values.jetonQr })
    })
    showToast(`Check-in QR validé (${res.reservationId.slice(0, 8)}).`, 'success')
    qrForm.reset()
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

      <FormCard title="Check-in par scan QR" subtitle="Validez le jeton signé du bon de réservation.">
        <form onSubmit={qrForm.handleSubmit(handleQrCheckIn)} noValidate>
          <FormGrid columns={2}>
            <FormField label="Jeton QR signé" htmlFor="staff-qr-input" required error={qrForm.formState.errors.jetonQr?.message}>
              <Input
                id="staff-qr-input"
                placeholder="Coller le jeton QR signé..."
                hasError={!!qrForm.formState.errors.jetonQr}
                {...qrForm.register('jetonQr')}
              />
            </FormField>
            <div className="form-actions form-actions-start" style={{ marginTop: 22 }}>
              <SubmitButton loading={qrForm.formState.isSubmitting} loadingText="Validation...">
                <QrCode size={15} /> Valider Check-in QR
              </SubmitButton>
            </div>
          </FormGrid>
        </form>
      </FormCard>

      <Panel>
        <PanelHeading title="Toutes les réservations" subtitle={`${filtered.length} réservation(s) affichée(s)`} />
        <div className="table-tools">
          <SearchInput value={query} onChange={setQuery} placeholder="Rechercher par référence..." />
          <Select aria-label="Filtrer par statut" value={filter} onChange={e => setFilter(e.target.value)} style={{ maxWidth: 220 }}>
            <option>Tous les statuts</option>
            <option value="EnAttente">En attente</option>
            <option value="Confirmee">Confirmée</option>
            <option value="CheckIn">En séjour</option>
            <option value="Terminee">Terminée</option>
            <option value="Annulee">Annulée</option>
          </Select>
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
              {filtered.map(r => {
                const canPay = r.statut !== 'Annulee' && r.soldeRestant > 0
                const canCheckOut = r.statut === 'CheckIn' && r.soldeRestant <= 0
                return (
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
                    <td>
                      <div className="row-actions">
                        {r.statut === 'EnAttente' && (
                          <Button
                            variant="secondary"
                            disabled={busyId === r.id}
                            onClick={() => runAction(r.id, 'confirmer', 'Réservation confirmée.')}
                          >
                            Confirmer
                          </Button>
                        )}
                        {r.statut === 'Confirmee' && (
                          <Button
                            variant="secondary"
                            disabled={busyId === r.id}
                            onClick={() => runAction(r.id, 'check-in', 'Check-in effectué.')}
                          >
                            Check-in
                          </Button>
                        )}
                        {canPay && (
                          <Button
                            variant="secondary"
                            onClick={() => navigate(`/staff/paiements?reservationId=${r.id}`)}
                          >
                            Encaisser
                          </Button>
                        )}
                        {r.statut === 'CheckIn' && (
                          <Button
                            variant="secondary"
                            disabled={busyId === r.id || !canCheckOut}
                            onClick={() => runAction(r.id, 'check-out', 'Check-out effectué.')}
                          >
                            Check-out
                          </Button>
                        )}
                        {(r.statut === 'EnAttente' || r.statut === 'Confirmee') && (
                          <Button variant="ghost" disabled={busyId === r.id} onClick={() => setPendingCancel(r)}>
                            Annuler
                          </Button>
                        )}
                        <Button
                          variant="ghost"
                          onClick={() => apiDownloadBlob(`/reservations/${r.id}/bon`, `${r.reference}.pdf`)}
                        >
                          PDF
                        </Button>
                      </div>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </Panel>

      <ConfirmDialog
        open={!!pendingCancel}
        title="Annuler la réservation ?"
        message={
          pendingCancel
            ? `La réservation ${pendingCancel.reference} sera annulée et ses nuits seront libérées.`
            : ''
        }
        confirmLabel="Annuler la réservation"
        loading={!!busyId}
        onConfirm={() => pendingCancel && runAction(pendingCancel.id, 'annuler', 'Réservation annulée.')}
        onCancel={() => setPendingCancel(null)}
      />
    </StateView>
  )
}

export function Rooms() {
  const { data, state, reload } = useRooms()
  const { data: types } = useRoomTypes()
  const { user } = useAuth()
  const [filter, setFilter] = useState('Toutes')
  const [pendingStatus, setPendingStatus] = useState<{ room: ChambreDto; action: 'disponible' | 'hors-service' } | null>(null)
  const [busy, setBusy] = useState(false)

  const form = useForm<RoomInput, unknown, RoomValues>({
    resolver: zodResolver(roomSchema),
    defaultValues: { numero: '', etage: 1, typeChambreId: '' }
  })

  useEffect(() => {
    if (types[0] && !form.getValues('typeChambreId')) {
      form.setValue('typeChambreId', types[0].id)
    }
  }, [types, form])

  const filtered = data.filter(r => filter === 'Toutes' || r.statut === filter)

  const handleCreate = async (values: RoomValues) => {
    await apiFetch('/gestion/chambres', {
      method: 'POST',
      body: JSON.stringify(values)
    })
    showToast(`Chambre ${values.numero} ajoutée.`, 'success')
    form.reset({ numero: '', etage: 1, typeChambreId: values.typeChambreId })
    reload()
  }

  const confirmStatusChange = async () => {
    if (!pendingStatus) return
    setBusy(true)
    try {
      await apiFetch(`/gestion/chambres/${pendingStatus.room.id}/${pendingStatus.action}`, { method: 'POST' })
      showToast('Statut de la chambre mis à jour.', 'success')
      setPendingStatus(null)
      reload()
    } finally {
      setBusy(false)
    }
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="VOTRE ÉTABLISSEMENT"
        title="Chambres"
        description="Vue d’ensemble de vos chambres et de leur statut."
      />

      {user?.role === 'Admin' && (
        <FormCard title="Ajouter une chambre" subtitle="Réservé à l’administrateur">
          <form onSubmit={form.handleSubmit(handleCreate)} noValidate>
            <FormGrid columns={3}>
              <FormField label="Numéro" htmlFor="room-num" required error={form.formState.errors.numero?.message}>
                <Input id="room-num" placeholder="Ex. 401" hasError={!!form.formState.errors.numero} {...form.register('numero')} />
              </FormField>
              <FormField label="Étage" htmlFor="room-floor" required error={form.formState.errors.etage?.message}>
                <NumberInput id="room-floor" min={0} hasError={!!form.formState.errors.etage} {...form.register('etage')} />
              </FormField>
              <FormField label="Type de chambre" htmlFor="room-type" required error={form.formState.errors.typeChambreId?.message}>
                <Select id="room-type" hasError={!!form.formState.errors.typeChambreId} {...form.register('typeChambreId')}>
                  <option value="">Sélectionner un type</option>
                  {types.map(t => (
                    <option key={t.id} value={t.id}>
                      {t.nom}
                    </option>
                  ))}
                </Select>
              </FormField>
            </FormGrid>
            <div className="form-actions">
              <SubmitButton loading={form.formState.isSubmitting}>
                <Plus size={15} /> Ajouter la chambre
              </SubmitButton>
            </div>
          </form>
        </FormCard>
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
                  <div className="row-actions" style={{ marginTop: 10 }}>
                    {(room.statut === 'Nettoyage' || room.statut === 'HorsService') && (
                      <Button variant="secondary" onClick={() => setPendingStatus({ room, action: 'disponible' })}>
                        Disponible
                      </Button>
                    )}
                    {room.statut !== 'Occupee' && room.statut !== 'HorsService' && (
                      <Button variant="ghost" onClick={() => setPendingStatus({ room, action: 'hors-service' })}>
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

      <ConfirmDialog
        open={!!pendingStatus}
        title={pendingStatus?.action === 'hors-service' ? 'Mettre la chambre hors service ?' : 'Remettre en disponible ?'}
        message={
          pendingStatus
            ? `Confirmez-vous le changement de statut de la chambre ${pendingStatus.room.numero} ?`
            : ''
        }
        confirmLabel="Confirmer"
        danger={pendingStatus?.action === 'hors-service'}
        loading={busy}
        onConfirm={confirmStatusChange}
        onCancel={() => setPendingStatus(null)}
      />
    </StateView>
  )
}

export function Planning() {
  const [debut, setDebut] = useState(() => toIsoDate(new Date()))
  const finDate = new Date(debut)
  finDate.setDate(finDate.getDate() + 7)
  const fin = toIsoDate(finDate)

  const { data, state, reload } = usePlanning(debut, fin)
  const { user } = useAuth()

  const days = Array.from({ length: 7 }, (_, i) => {
    const d = new Date(debut)
    d.setDate(d.getDate() + i)
    return {
      iso: toIsoDate(d),
      label: d.toLocaleDateString('fr-FR', { weekday: 'short', day: '2-digit', month: '2-digit' })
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
          <div style={{ width: 190 }}>
            <FormField label="Semaine à partir du" htmlFor="planning-start">
              <DateInput id="planning-start" value={debut} onChange={v => v && setDebut(v)} />
            </FormField>
          </div>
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
                  const clickable = user?.role === 'Admin' && etat !== 'Reservee'
                  return (
                    <div
                      className={`planning-cell ${clickable ? 'planning-cell-clickable' : ''}`}
                      key={day.iso}
                      onClick={() => clickable && toggleBlock(room.chambreId, day.iso, etat === 'Bloquee')}
                      title={clickable ? 'Cliquer pour bloquer/débloquer' : etat}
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
  const { data: reservations, reload: reloadRes } = useReservations()
  const { user } = useAuth()
  const [params] = useSearchParams()
  const preselectedId = params.get('reservationId') || ''
  const [pendingRefund, setPendingRefund] = useState<PaiementListeDto | null>(null)
  const [busy, setBusy] = useState(false)

  const openReservations = reservations.filter(r => r.statut !== 'Annulee' && r.soldeRestant > 0)

  const form = useForm<PaymentInput, unknown, PaymentValues>({
    resolver: zodResolver(paymentSchema),
    defaultValues: { reservationId: preselectedId, montant: 100, mode: 'Carte' }
  })

  useEffect(() => {
    const selected = preselectedId
      ? openReservations.find(r => r.id === preselectedId)
      : openReservations[0]
    if (selected) {
      form.setValue('reservationId', selected.id)
      form.setValue('montant', selected.soldeRestant)
    }
  }, [preselectedId, reservations, form])

  const handlePay = async (values: PaymentValues) => {
    const res = await apiFetch<{ soldeRestant: number }>(`/reservations/${values.reservationId}/paiements`, {
      method: 'POST',
      body: JSON.stringify({ montant: values.montant, mode: values.mode })
    })
    showToast(`Paiement enregistré. Solde restant : ${formatMad(res.soldeRestant)}.`, 'success')
    form.reset({ reservationId: '', montant: 0, mode: values.mode })
    reload()
    reloadRes()
  }

  const handleRefund = async () => {
    if (!pendingRefund) return
    setBusy(true)
    try {
      await apiFetch(`/paiements/${pendingRefund.id}/rembourser`, { method: 'POST' })
      showToast('Paiement remboursé.', 'success')
      setPendingRefund(null)
      reload()
      reloadRes()
    } finally {
      setBusy(false)
    }
  }

  return (
    <StateView state={state === 'empty' ? 'ready' : state} onRetry={reload}>
      <PageHeading eyebrow="SUIVI FINANCIER" title="Paiements" description="Enregistrez les règlements et remboursements." />

      <FormCard title="Enregistrer un paiement" subtitle="Réservations avec solde restant positif">
        <form onSubmit={form.handleSubmit(handlePay)} noValidate>
          <FormGrid columns={3}>
            <FormField label="Réservation" htmlFor="pay-res" required error={form.formState.errors.reservationId?.message}>
              <Select
                id="pay-res"
                hasError={!!form.formState.errors.reservationId}
                disabled={openReservations.length === 0}
                {...form.register('reservationId')}
              >
                {openReservations.length === 0 ? (
                  <option value="">Aucune réservation à encaisser</option>
                ) : (
                  openReservations.map(r => (
                    <option key={r.id} value={r.id}>
                      {r.reference} (solde : {formatMad(r.soldeRestant)})
                    </option>
                  ))
                )}
              </Select>
            </FormField>
            <FormField label="Montant (MAD)" htmlFor="pay-amount" required error={form.formState.errors.montant?.message}>
              <NumberInput
                id="pay-amount"
                step="0.01"
                min={0.01}
                hasError={!!form.formState.errors.montant}
                {...form.register('montant')}
              />
            </FormField>
            <FormField label="Mode de paiement" htmlFor="pay-mode" required error={form.formState.errors.mode?.message}>
              <Select id="pay-mode" hasError={!!form.formState.errors.mode} {...form.register('mode')}>
                <option value="Carte">Carte</option>
                <option value="Especes">Espèces</option>
                <option value="Virement">Virement</option>
              </Select>
            </FormField>
          </FormGrid>
          <div className="form-actions">
            <SubmitButton loading={form.formState.isSubmitting} disabled={openReservations.length === 0}>
              Encaisser le paiement
            </SubmitButton>
          </div>
        </form>
      </FormCard>

      <Panel>
        <PanelHeading title="Transactions" subtitle={`${data.length} paiement(s)`} />
        {data.length === 0 ? (
          <div className="inline-empty">Aucun paiement enregistré.</div>
        ) : (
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
                        <Button variant="ghost" onClick={() => setPendingRefund(p)}>
                          Rembourser
                        </Button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Panel>

      <ConfirmDialog
        open={!!pendingRefund}
        title="Rembourser ce paiement ?"
        message={
          pendingRefund
            ? `Confirmez-vous le remboursement de ${formatMad(pendingRefund.montant)} pour ${pendingRefund.reservationReference} ?`
            : ''
        }
        confirmLabel="Rembourser"
        loading={busy}
        onConfirm={handleRefund}
        onCancel={() => setPendingRefund(null)}
      />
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
