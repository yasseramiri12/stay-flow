import { useState } from 'react'
import { Plus } from 'lucide-react'
import { useDashboard, usePricingRules, useRoomTypes, useUsers } from '../hooks/useData'
import { apiFetch } from '../lib/api'
import { formatDateFr, formatMad } from '../lib/format'
import { showToast } from '../lib/toast'
import { Badge, Button, PageHeading, Panel, PanelHeading, SearchInput, StateView } from '../components/ui'
import type { TypeRegle } from '../types'

export function Users() {
  const { data, state, reload } = useUsers()
  const [query, setQuery] = useState('')
  const [poste, setPoste] = useState('')
  const [role, setRole] = useState<'Receptionniste' | 'Admin'>('Receptionniste')
  const [email, setEmail] = useState('')
  const [motDePasse, setMotDePasse] = useState('')

  const handleCreateEmploye = async (e: React.FormEvent) => {
    e.preventDefault()
    await apiFetch('/gestion/employes', {
      method: 'POST',
      body: JSON.stringify({
        poste,
        role,
        dateEmbauche: new Date().toISOString().slice(0, 10),
        email,
        motDePasse
      })
    })
    showToast(`Employé ${email} créé.`, 'success')
    setPoste('')
    setEmail('')
    setMotDePasse('')
    reload()
  }

  const toggleClient = async (id: string, estActif: boolean) => {
    await apiFetch(`/gestion/clients/${id}/${estActif ? 'desactiver' : 'activer'}`, { method: 'POST' })
    showToast(estActif ? 'Client désactivé.' : 'Client activé.', 'success')
    reload()
  }

  const toggleEmploye = async (id: string, estActif: boolean) => {
    await apiFetch(`/gestion/employes/${id}/${estActif ? 'desactiver' : 'activer'}`, { method: 'POST' })
    showToast(estActif ? 'Employé désactivé.' : 'Employé activé.', 'success')
    reload()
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

      <Panel>
        <PanelHeading title="Créer un employé" subtitle="Compte back-office (Admin ou Réceptionniste)" />
        <form onSubmit={handleCreateEmploye} style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'flex-end' }}>
          <label>
            Poste
            <input required value={poste} onChange={e => setPoste(e.target.value)} placeholder="Réceptionniste" />
          </label>
          <label>
            Rôle
            <select value={role} onChange={e => setRole(e.target.value as 'Receptionniste' | 'Admin')}>
              <option value="Receptionniste">Receptionniste</option>
              <option value="Admin">Admin</option>
            </select>
          </label>
          <label>
            E-mail
            <input type="email" required value={email} onChange={e => setEmail(e.target.value)} />
          </label>
          <label>
            Mot de passe
            <input type="password" minLength={6} required value={motDePasse} onChange={e => setMotDePasse(e.target.value)} />
          </label>
          <Button type="submit">
            <Plus size={15} /> Créer employé
          </Button>
        </form>
      </Panel>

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
                    <Button variant="ghost" onClick={() => toggleEmploye(e.id, e.estActif)}>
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
                    <Button variant="ghost" onClick={() => toggleClient(c.id, c.estActif)}>
                      {c.estActif ? 'Désactiver' : 'Activer'}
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

export function RoomTypes() {
  const { data, state, reload } = useRoomTypes()
  const [nom, setNom] = useState('')
  const [description, setDescription] = useState('')
  const [capacite, setCapacite] = useState(2)
  const [prixBase, setPrixBase] = useState(120)
  const [equipements, setEquipements] = useState('WiFi, TV')

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault()
    await apiFetch('/gestion/types-chambre', {
      method: 'POST',
      body: JSON.stringify({ nom, description, capacite, prixBase, equipements })
    })
    showToast(`Type '${nom}' créé.`, 'success')
    setNom('')
    setDescription('')
    reload()
  }

  const handleDelete = async (id: string) => {
    await apiFetch(`/gestion/types-chambre/${id}`, { method: 'DELETE' })
    showToast('Type supprimé.', 'success')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="Types de chambres"
        description="Configurez vos catégories et tarifs de base."
      />

      <Panel>
        <PanelHeading title="Ajouter un type de chambre" />
        <form onSubmit={handleCreate} style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'flex-end' }}>
          <label>
            Nom
            <input required value={nom} onChange={e => setNom(e.target.value)} />
          </label>
          <label>
            Description
            <input required value={description} onChange={e => setDescription(e.target.value)} />
          </label>
          <label>
            Capacité
            <input type="number" min={1} required value={capacite} onChange={e => setCapacite(Number(e.target.value))} />
          </label>
          <label>
            Prix base (MAD)
            <input type="number" min={0} step="0.01" required value={prixBase} onChange={e => setPrixBase(Number(e.target.value))} />
          </label>
          <label>
            Équipements
            <input value={equipements} onChange={e => setEquipements(e.target.value)} />
          </label>
          <Button type="submit">
            <Plus size={15} /> Ajouter un type
          </Button>
        </form>
      </Panel>

      <div className="type-grid">
        {data.map(room => (
          <Panel key={room.id} className="type-card">
            <img src={room.images[0] || '/hotel-suite.png'} alt={room.nom} />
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
              <div style={{ marginTop: 10 }}>
                <Button variant="ghost" onClick={() => handleDelete(room.id)}>
                  Supprimer
                </Button>
              </div>
            </div>
          </Panel>
        ))}
      </div>
    </StateView>
  )
}

export function Pricing() {
  const { data, state, reload } = usePricingRules()
  const { data: types } = useRoomTypes()
  const [typeId, setTypeId] = useState('')
  const [nom, setNom] = useState('')
  const [typeRegle, setTypeRegle] = useState<TypeRegle>('Saisonniere')
  const [coefficient, setCoefficient] = useState(1.2)
  const [dateDebut, setDateDebut] = useState('')
  const [dateFin, setDateFin] = useState('')

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault()
    const targetType = typeId || types[0]?.id
    if (!targetType) return
    await apiFetch(`/gestion/types-chambre/${targetType}/regles`, {
      method: 'POST',
      body: JSON.stringify({ nom, type: typeRegle, coefficient, dateDebut, dateFin })
    })
    showToast(`Règle '${nom}' ajoutée.`, 'success')
    setNom('')
    reload()
  }

  const handleDelete = async (id: string) => {
    await apiFetch(`/gestion/regles/${id}`, { method: 'DELETE' })
    showToast('Règle supprimée.', 'success')
    reload()
  }

  return (
    <StateView state={state} onRetry={reload}>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="Tarification"
        description="Définissez les règles cumulatives par type de chambre."
      />

      <Panel>
        <PanelHeading title="Nouvelle règle tarifaire" />
        <form onSubmit={handleCreate} style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'flex-end' }}>
          <label>
            Type de chambre
            <select value={typeId || types[0]?.id || ''} onChange={e => setTypeId(e.target.value)}>
              {types.map(t => (
                <option key={t.id} value={t.id}>
                  {t.nom}
                </option>
              ))}
            </select>
          </label>
          <label>
            Nom
            <input required value={nom} onChange={e => setNom(e.target.value)} />
          </label>
          <label>
            Type
            <select value={typeRegle} onChange={e => setTypeRegle(e.target.value as TypeRegle)}>
              <option value="Saisonniere">Saisonniere</option>
              <option value="WeekEnd">WeekEnd</option>
              <option value="DerniereMinute">DerniereMinute</option>
              <option value="Fidelite">Fidelite</option>
            </select>
          </label>
          <label>
            Coefficient
            <input
              type="number"
              step="0.01"
              min={0.01}
              required
              value={coefficient}
              onChange={e => setCoefficient(Number(e.target.value))}
            />
          </label>
          <label>
            Début
            <input type="date" required value={dateDebut} onChange={e => setDateDebut(e.target.value)} />
          </label>
          <label>
            Fin
            <input type="date" required value={dateFin} onChange={e => setDateFin(e.target.value)} />
          </label>
          <Button type="submit">
            <Plus size={15} /> Ajouter
          </Button>
        </form>
      </Panel>

      <Panel>
        <PanelHeading title="Règles tarifaires" subtitle={`${data.length} règle(s) configurée(s)`} />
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
                    <Button variant="ghost" onClick={() => handleDelete(rule.id)}>
                      Supprimer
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
