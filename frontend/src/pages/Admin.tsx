import { useEffect, useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Plus } from 'lucide-react'
import { useDashboard, usePricingRules, useRoomTypes, useUsers } from '../hooks/useData'
import { apiFetch } from '../lib/api'
import { formatDateFr, formatMad, toIsoDate } from '../lib/format'
import { resolveRoomTypeFallbackImage, resolveRoomTypeImage } from '../lib/roomImages'
import { showToast } from '../lib/toast'
import { Badge, Button, PageHeading, Panel, PanelHeading, SearchInput, StateView } from '../components/ui'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DateInput, FormCard, FormField, FormGrid, Input, NumberInput, Select, SubmitButton } from '../components/FormKit'
import type { RegleTarifaireDto, TypeChambreDto } from '../types'

const employeSchema = z.object({
  poste: z.string().trim().min(2, 'Le poste est obligatoire.'),
  role: z.enum(['Receptionniste', 'Admin']),
  email: z.string().email('Adresse e-mail invalide.'),
  motDePasse: z.string().min(6, 'Le mot de passe doit contenir au moins 6 caractères.')
})
type EmployeValues = z.infer<typeof employeSchema>

const roomTypeSchema = z.object({
  nom: z.string().trim().min(2, 'Le nom est obligatoire.'),
  description: z.string().trim().min(2, 'La description est obligatoire.'),
  capacite: z.coerce.number().int().min(1, 'Capacité minimale : 1 personne.'),
  prixBase: z.coerce.number().min(0, 'Le prix ne peut pas être négatif.'),
  equipements: z.string().trim()
})
type RoomTypeInput = z.input<typeof roomTypeSchema>
type RoomTypeValues = z.output<typeof roomTypeSchema>

const ruleSchema = z
  .object({
    typeChambreId: z.string().uuid('Veuillez choisir un type de chambre.'),
    nom: z.string().trim().min(2, 'Le nom de la règle est obligatoire.'),
    type: z.enum(['Saisonniere', 'WeekEnd', 'DerniereMinute', 'Fidelite']),
    coefficient: z.coerce.number().positive('Le coefficient doit être supérieur à zéro.'),
    dateDebut: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Date de début invalide (jj/mm/aaaa).'),
    dateFin: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Date de fin invalide (jj/mm/aaaa).')
  })
  .refine(r => r.dateFin > r.dateDebut, {
    path: ['dateFin'],
    message: 'La date de fin doit être postérieure à la date de début.'
  })
type RuleInput = z.input<typeof ruleSchema>
type RuleValues = z.output<typeof ruleSchema>

export function Users() {
  const { data, state, reload } = useUsers()
  const [query, setQuery] = useState('')
  const [pendingToggle, setPendingToggle] = useState<{
    kind: 'client' | 'employe'
    id: string
    label: string
    estActif: boolean
  } | null>(null)
  const [busy, setBusy] = useState(false)

  const form = useForm<EmployeValues>({
    resolver: zodResolver(employeSchema),
    defaultValues: { poste: '', role: 'Receptionniste', email: '', motDePasse: '' }
  })

  const handleCreateEmploye = async (values: EmployeValues) => {
    await apiFetch('/gestion/employes', {
      method: 'POST',
      body: JSON.stringify({
        ...values,
        dateEmbauche: toIsoDate(new Date())
      })
    })
    showToast(`Employé ${values.email} créé.`, 'success')
    form.reset({ poste: '', role: 'Receptionniste', email: '', motDePasse: '' })
    reload()
  }

  const confirmToggle = async () => {
    if (!pendingToggle) return
    setBusy(true)
    try {
      const segment = pendingToggle.kind === 'client' ? 'clients' : 'employes'
      const action = pendingToggle.estActif ? 'desactiver' : 'activer'
      await apiFetch(`/gestion/${segment}/${pendingToggle.id}/${action}`, { method: 'POST' })
      showToast(
        `${pendingToggle.kind === 'client' ? 'Client' : 'Employé'} ${pendingToggle.estActif ? 'désactivé' : 'activé'}.`,
        'success'
      )
      setPendingToggle(null)
      reload()
    } finally {
      setBusy(false)
    }
  }

  const q = query.toLowerCase()
  const filteredEmployes = data.employes.filter(e => (e.email + ' ' + e.poste).toLowerCase().includes(q))
  const filteredClients = data.clients.filter(c => (c.email + ' ' + c.nom + ' ' + c.prenom).toLowerCase().includes(q))

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="Utilisateurs"
        description="Gérez les employés et les comptes clients (activation/désactivation uniquement)."
      />

      <FormCard title="Créer un employé" subtitle="Compte back-office (Admin ou Réceptionniste)">
        <form onSubmit={form.handleSubmit(handleCreateEmploye)} noValidate>
          <FormGrid columns={2}>
            <FormField label="Poste" htmlFor="emp-poste" required error={form.formState.errors.poste?.message}>
              <Input id="emp-poste" placeholder="Réceptionniste" hasError={!!form.formState.errors.poste} {...form.register('poste')} />
            </FormField>
            <FormField label="Rôle" htmlFor="emp-role" required error={form.formState.errors.role?.message}>
              <Select id="emp-role" hasError={!!form.formState.errors.role} {...form.register('role')}>
                <option value="Receptionniste">Receptionniste</option>
                <option value="Admin">Admin</option>
              </Select>
            </FormField>
            <FormField label="Adresse e-mail" htmlFor="emp-email" required error={form.formState.errors.email?.message}>
              <Input id="emp-email" type="email" hasError={!!form.formState.errors.email} {...form.register('email')} />
            </FormField>
            <FormField label="Mot de passe" htmlFor="emp-pwd" required error={form.formState.errors.motDePasse?.message}>
              <Input id="emp-pwd" type="password" hasError={!!form.formState.errors.motDePasse} {...form.register('motDePasse')} />
            </FormField>
          </FormGrid>
          <div className="form-actions">
            <SubmitButton loading={form.formState.isSubmitting}>
              <Plus size={15} /> Créer l’employé
            </SubmitButton>
          </div>
        </form>
      </FormCard>

      <Panel>
        <PanelHeading title="Employés & Clients" subtitle="Recherche par nom, poste ou e-mail" />
        <div className="table-tools">
          <SearchInput value={query} onChange={setQuery} placeholder="Rechercher un utilisateur..." />
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>NOM / POSTE</th>
                <th>ADRESSE E-MAIL</th>
                <th>RÔLE</th>
                <th>STATUT</th>
                <th>POINTS</th>
                <th>ACTION</th>
              </tr>
            </thead>
            <tbody>
              {filteredEmployes.map(e => (
                <tr key={e.id}>
                  <td>
                    <strong>{e.poste}</strong>
                  </td>
                  <td>{e.email}</td>
                  <td>{e.role}</td>
                  <td>
                    <Badge tone={e.estActif ? 'success' : 'danger'}>{e.estActif ? 'Actif' : 'Inactif'}</Badge>
                  </td>
                  <td>—</td>
                  <td>
                    <Button
                      variant="ghost"
                      onClick={() =>
                        setPendingToggle({ kind: 'employe', id: e.id, label: e.email, estActif: e.estActif })
                      }
                    >
                      {e.estActif ? 'Désactiver' : 'Activer'}
                    </Button>
                  </td>
                </tr>
              ))}
              {filteredClients.map(c => (
                <tr key={c.id}>
                  <td>
                    <strong>
                      {c.prenom} {c.nom}
                    </strong>
                  </td>
                  <td>{c.email}</td>
                  <td>Client</td>
                  <td>
                    <Badge tone={c.estActif ? 'success' : 'danger'}>{c.estActif ? 'Actif' : 'Inactif'}</Badge>
                  </td>
                  <td>{c.pointsFidelite.toLocaleString('fr-FR')}</td>
                  <td>
                    <Button
                      variant="ghost"
                      onClick={() =>
                        setPendingToggle({
                          kind: 'client',
                          id: c.id,
                          label: `${c.prenom} ${c.nom}`,
                          estActif: c.estActif
                        })
                      }
                    >
                      {c.estActif ? 'Désactiver' : 'Activer'}
                    </Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Panel>

      <ConfirmDialog
        open={!!pendingToggle}
        title={pendingToggle?.estActif ? 'Désactiver ce compte ?' : 'Réactiver ce compte ?'}
        message={
          pendingToggle
            ? `Confirmez-vous la ${pendingToggle.estActif ? 'désactivation' : 'réactivation'} du compte « ${pendingToggle.label} » ?`
            : ''
        }
        confirmLabel={pendingToggle?.estActif ? 'Désactiver' : 'Activer'}
        danger={!!pendingToggle?.estActif}
        loading={busy}
        onConfirm={confirmToggle}
        onCancel={() => setPendingToggle(null)}
      />
    </StateView>
  )
}

export function RoomTypes() {
  const { data, state, reload } = useRoomTypes()
  const [pendingDelete, setPendingDelete] = useState<TypeChambreDto | null>(null)
  const [busy, setBusy] = useState(false)

  const form = useForm<RoomTypeInput, unknown, RoomTypeValues>({
    resolver: zodResolver(roomTypeSchema),
    defaultValues: { nom: '', description: '', capacite: 2, prixBase: 120, equipements: 'WiFi, TV' }
  })

  const handleCreate = async (values: RoomTypeValues) => {
    await apiFetch('/gestion/types-chambre', {
      method: 'POST',
      body: JSON.stringify(values)
    })
    showToast(`Type « ${values.nom} » créé.`, 'success')
    form.reset({ nom: '', description: '', capacite: 2, prixBase: 120, equipements: 'WiFi, TV' })
    reload()
  }

  const handleDelete = async () => {
    if (!pendingDelete) return
    setBusy(true)
    try {
      await apiFetch(`/gestion/types-chambre/${pendingDelete.id}`, {
        method: 'DELETE',
        silentError: true
      })
      showToast(`Type « ${pendingDelete.nom} » supprimé.`, 'success')
      setPendingDelete(null)
      reload()
    } catch (err) {
      const status = (err as { status?: number })?.status
      const message =
        status === 409 || status === 500
          ? `Impossible de supprimer « ${pendingDelete.nom} » : ce type de chambre est actuellement utilisé.`
          : err instanceof Error
            ? err.message
            : 'Suppression impossible.'
      showToast(message, 'error')
      setPendingDelete(null)
    } finally {
      setBusy(false)
    }
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="Types de chambres"
        description="Configurez vos catégories et tarifs de base."
      />

      <FormCard title="Ajouter un type de chambre" subtitle="Définissez la capacité, le tarif de base et les équipements.">
        <form onSubmit={form.handleSubmit(handleCreate)} noValidate>
          <FormGrid columns={3}>
            <FormField label="Nom" htmlFor="type-nom" required error={form.formState.errors.nom?.message}>
              <Input id="type-nom" placeholder="Ex. Deluxe" hasError={!!form.formState.errors.nom} {...form.register('nom')} />
            </FormField>
            <FormField label="Capacité" htmlFor="type-cap" required error={form.formState.errors.capacite?.message}>
              <NumberInput id="type-cap" min={1} hasError={!!form.formState.errors.capacite} {...form.register('capacite')} />
            </FormField>
            <FormField label="Prix de base (MAD)" htmlFor="type-prix" required error={form.formState.errors.prixBase?.message}>
              <NumberInput
                id="type-prix"
                min={0}
                step="0.01"
                hasError={!!form.formState.errors.prixBase}
                {...form.register('prixBase')}
              />
            </FormField>
            <FormField label="Description" htmlFor="type-desc" required error={form.formState.errors.description?.message}>
              <Input id="type-desc" placeholder="Vue jardin, lumineuse..." hasError={!!form.formState.errors.description} {...form.register('description')} />
            </FormField>
            <FormField label="Équipements" htmlFor="type-eq">
              <Input id="type-eq" placeholder="WiFi, TV, Climatisation" {...form.register('equipements')} />
            </FormField>
          </FormGrid>
          <div className="form-actions">
            <SubmitButton loading={form.formState.isSubmitting}>
              <Plus size={15} /> Ajouter un type
            </SubmitButton>
          </div>
        </form>
      </FormCard>

      <div className="type-grid">
        {data.map((room, i) => (
          <Panel key={room.id} className="type-card">
            <img
              src={resolveRoomTypeImage(room.images, room.nom, i)}
              alt={room.nom}
              onError={e => {
                const fb = resolveRoomTypeFallbackImage(room.nom, i)
                if (!e.currentTarget.src.endsWith(fb)) e.currentTarget.src = fb
              }}
            />
            <div>
              <div className="type-title">
                <h2>{room.nom}</h2>
                <Badge tone="success">Actif</Badge>
              </div>
              <p>{room.description}</p>
              <div className="type-details">
                <span>
                  {room.capacite} personnes · {room.equipements}
                </span>
                <strong>
                  {formatMad(room.prixBase)} <small>/ nuit</small>
                </strong>
              </div>
              <div className="row-actions" style={{ marginTop: 12 }}>
                <Button variant="ghost" onClick={() => setPendingDelete(room)}>
                  Supprimer
                </Button>
              </div>
            </div>
          </Panel>
        ))}
      </div>

      <ConfirmDialog
        open={!!pendingDelete}
        title="Supprimer ce type de chambre ?"
        message={
          pendingDelete
            ? `Confirmez-vous la suppression de « ${pendingDelete.nom} » ? La suppression est refusée si des chambres y sont rattachées.`
            : ''
        }
        confirmLabel="Supprimer"
        loading={busy}
        onConfirm={handleDelete}
        onCancel={() => setPendingDelete(null)}
      />
    </StateView>
  )
}

export function Pricing() {
  const { data, state, reload } = usePricingRules()
  const { data: types } = useRoomTypes()
  const [pendingDelete, setPendingDelete] = useState<RegleTarifaireDto | null>(null)
  const [busy, setBusy] = useState(false)

  const today = new Date()
  const nextMonth = new Date(today)
  nextMonth.setMonth(nextMonth.getMonth() + 1)

  const form = useForm<RuleInput, unknown, RuleValues>({
    resolver: zodResolver(ruleSchema),
    defaultValues: {
      typeChambreId: '',
      nom: '',
      type: 'Saisonniere',
      coefficient: 1.2,
      dateDebut: toIsoDate(today),
      dateFin: toIsoDate(nextMonth)
    }
  })

  useEffect(() => {
    if (types[0] && !form.getValues('typeChambreId')) {
      form.setValue('typeChambreId', types[0].id)
    }
  }, [types, form])

  const handleCreate = async (values: RuleValues) => {
    await apiFetch(`/gestion/types-chambre/${values.typeChambreId}/regles`, {
      method: 'POST',
      body: JSON.stringify({
        nom: values.nom,
        type: values.type,
        coefficient: values.coefficient,
        dateDebut: values.dateDebut,
        dateFin: values.dateFin
      })
    })
    showToast(`Règle « ${values.nom} » ajoutée.`, 'success')
    form.reset({
      typeChambreId: values.typeChambreId,
      nom: '',
      type: 'Saisonniere',
      coefficient: 1.2,
      dateDebut: values.dateDebut,
      dateFin: values.dateFin
    })
    reload()
  }

  const handleDelete = async () => {
    if (!pendingDelete) return
    setBusy(true)
    try {
      await apiFetch(`/gestion/regles/${pendingDelete.id}`, { method: 'DELETE' })
      showToast(`Règle « ${pendingDelete.nom} » supprimée.`, 'success')
      setPendingDelete(null)
      reload()
    } catch {
      setPendingDelete(null)
    } finally {
      setBusy(false)
    }
  }

  return (
    <StateView state={state === 'empty' ? 'ready' : state} onRetry={reload}>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="Tarification"
        description="Définissez les règles cumulatives par type de chambre."
      />

      <FormCard title="Nouvelle règle tarifaire" subtitle="Dates au format jj/mm/aaaa (envoyées en ISO 8601 à l’API).">
        <form onSubmit={form.handleSubmit(handleCreate)} noValidate>
          <FormGrid columns={3}>
            <FormField label="Type de chambre" htmlFor="rule-type-chambre" required error={form.formState.errors.typeChambreId?.message}>
              <Select id="rule-type-chambre" hasError={!!form.formState.errors.typeChambreId} {...form.register('typeChambreId')}>
                <option value="">Sélectionner un type</option>
                {types.map(t => (
                  <option key={t.id} value={t.id}>
                    {t.nom}
                  </option>
                ))}
              </Select>
            </FormField>
            <FormField label="Nom de la règle" htmlFor="rule-nom" required error={form.formState.errors.nom?.message}>
              <Input id="rule-nom" placeholder="Ex. Haute Saison" hasError={!!form.formState.errors.nom} {...form.register('nom')} />
            </FormField>
            <FormField label="Catégorie" htmlFor="rule-cat" required error={form.formState.errors.type?.message}>
              <Select id="rule-cat" hasError={!!form.formState.errors.type} {...form.register('type')}>
                <option value="Saisonniere">Saisonniere</option>
                <option value="WeekEnd">WeekEnd</option>
                <option value="DerniereMinute">DerniereMinute</option>
                <option value="Fidelite">Fidelite</option>
              </Select>
            </FormField>
            <FormField label="Coefficient" htmlFor="rule-coef" required error={form.formState.errors.coefficient?.message}>
              <NumberInput
                id="rule-coef"
                step="0.01"
                min={0.01}
                hasError={!!form.formState.errors.coefficient}
                {...form.register('coefficient')}
              />
            </FormField>
            <FormField label="Date de début" htmlFor="rule-debut" required error={form.formState.errors.dateDebut?.message}>
              <Controller
                control={form.control}
                name="dateDebut"
                render={({ field }) => (
                  <DateInput
                    id="rule-debut"
                    value={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                    hasError={!!form.formState.errors.dateDebut}
                  />
                )}
              />
            </FormField>
            <FormField label="Date de fin" htmlFor="rule-fin" required error={form.formState.errors.dateFin?.message}>
              <Controller
                control={form.control}
                name="dateFin"
                render={({ field }) => (
                  <DateInput
                    id="rule-fin"
                    value={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                    hasError={!!form.formState.errors.dateFin}
                  />
                )}
              />
            </FormField>
          </FormGrid>
          <div className="form-actions">
            <SubmitButton loading={form.formState.isSubmitting}>
              <Plus size={15} /> Ajouter la règle
            </SubmitButton>
          </div>
        </form>
      </FormCard>

      <Panel>
        <PanelHeading title="Règles tarifaires" subtitle={`${data.length} règle(s) configurée(s)`} />
        {data.length === 0 ? (
          <div className="inline-empty">Aucune règle tarifaire configurée.</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>RÈGLE</th>
                  <th>TYPE CHAMBRE</th>
                  <th>CATÉGORIE</th>
                  <th>PÉRIODE</th>
                  <th>COEFFICIENT</th>
                  <th>ACTION</th>
                </tr>
              </thead>
              <tbody>
                {data.map(rule => (
                  <tr key={rule.id}>
                    <td>
                      <strong>{rule.nom}</strong>
                    </td>
                    <td>{types.find(t => t.id === rule.typeChambreId)?.nom || rule.typeChambreId.slice(0, 8)}</td>
                    <td>{rule.type}</td>
                    <td>
                      {formatDateFr(rule.dateDebut)} → {formatDateFr(rule.dateFin)}
                    </td>
                    <td>× {rule.coefficient}</td>
                    <td>
                      <Button variant="ghost" onClick={() => setPendingDelete(rule)}>
                        Supprimer
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Panel>

      <ConfirmDialog
        open={!!pendingDelete}
        title="Supprimer cette règle tarifaire ?"
        message={pendingDelete ? `Confirmez-vous la suppression de la règle « ${pendingDelete.nom} » ?` : ''}
        confirmLabel="Supprimer"
        loading={busy}
        onConfirm={handleDelete}
        onCancel={() => setPendingDelete(null)}
      />
    </StateView>
  )
}

export function Reports() {
  const { data, state, reload } = useDashboard()
  const { kpi } = data

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading eyebrow="PERFORMANCE" title="Rapports" description="Indicateurs consolidés de l’établissement." />
      <div className="mini-stats">
        <Panel>
          <span>Revenu total validé</span>
          <strong>{formatMad(kpi.chiffreAffairesValide)}</strong>
          <small>Paiements validés</small>
        </Panel>
        <Panel>
          <span>Taux d’occupation</span>
          <strong>{kpi.tauxOccupationPourcent.toLocaleString('fr-FR')} %</strong>
          <small>
            {kpi.chambresOccupees} / {kpi.chambresTotales - kpi.chambresHorsService} actives
          </small>
        </Panel>
        <Panel>
          <span>Alertes non lues</span>
          <strong>{kpi.alertesNonLues}</strong>
          <small>À traiter</small>
        </Panel>
      </div>
    </StateView>
  )
}
