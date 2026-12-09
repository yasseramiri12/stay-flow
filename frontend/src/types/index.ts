export type StatutReservation = 'EnAttente' | 'Confirmee' | 'CheckIn' | 'Terminee' | 'Annulee'
export type StatutChambre = 'Disponible' | 'Occupee' | 'Nettoyage' | 'HorsService'
export type EtatNuit = 'Libre' | 'Reservee' | 'Bloquee'
export type StatutPaiement = 'EnAttente' | 'Valide' | 'Rembourse'
export type ModePaiement = 'Especes' | 'Carte' | 'Virement'
export type TypeRegle = 'Saisonniere' | 'WeekEnd' | 'DerniereMinute' | 'Fidelite'
export type TypeAlerte = 'ImpayeEnRetard' | 'ArriveeDemain' | 'Surreservation' | 'ChambreANettoyer'
export type Severite = 'Info' | 'Avertissement' | 'Critique'
export type Role = 'Admin' | 'Receptionniste' | 'Client'

export interface AuthUser {
  utilisateurId: string
  email: string
  role: Role
  nomComplet: string
  token: string
  expireLeUtc: string
}

export interface TypeChambreDto {
  id: string
  nom: string
  description: string
  capacite: number
  prixBase: number
  equipements: string
  images: string[]
}

export interface DisponibiliteTypeDto {
  typeChambreId: string
  nom: string
  description: string
  capacite: number
  prixBase: number
  equipements: string
  nbChambresDisponibles: number
  prixEstimeSejour: number
  images: string[]
}

export interface ReservationResultatDto {
  reservationId: string
  reference: string
  montantTotal: number
  numeroChambre: string
}

export interface ReservationResumeDto {
  id: string
  reference: string
  dateArrivee: string
  dateDepart: string
  nbPersonnes: number
  statut: StatutReservation
  montantTotal: number
  soldeRestant: number
  clientId: string
}

export interface NuitReservationDto {
  id: string
  date: string
  etat: EtatNuit
  prixApplique: number
  chambreId: string
  numeroChambre?: string | null
}

export interface PaiementDto {
  id: string
  montant: number
  modePaiement: ModePaiement
  statut: StatutPaiement
  datePaiement: string
}

export interface ReservationDetailDto {
  id: string
  reference: string
  dateArrivee: string
  dateDepart: string
  nbPersonnes: number
  statut: StatutReservation
  montantTotal: number
  soldeRestant: number
  clientId: string
  employeId?: string | null
  nuits: NuitReservationDto[]
  paiements: PaiementDto[]
}

export interface PaiementListeDto {
  id: string
  reservationId: string
  reservationReference: string
  montant: number
  modePaiement: ModePaiement
  statut: StatutPaiement
  datePaiement: string
}

export interface ChambreDto {
  id: string
  numero: string
  etage: number
  statut: StatutChambre
  typeChambreId: string
}

export interface PlanningNuitDto {
  id: string
  date: string
  etat: EtatNuit
  prixApplique: number
  chambreId: string
  reservationId?: string | null
}

export interface PlanningChambreDto {
  chambreId: string
  numero: string
  etage: number
  statut: StatutChambre
  typeChambreId: string
  nuits: PlanningNuitDto[]
}

export interface RegleTarifaireDto {
  id: string
  nom: string
  type: TypeRegle
  coefficient: number
  dateDebut: string
  dateFin: string
  typeChambreId: string
}

export interface ClientDto {
  id: string
  email: string
  estActif: boolean
  nom: string
  prenom: string
  telephone: string
  pays: string
  pointsFidelite: number
}

export interface EmployeDto {
  id: string
  email: string
  estActif: boolean
  poste: string
  role: 'Admin' | 'Receptionniste'
  dateEmbauche: string
}

export interface AlerteDto {
  id: string
  type: TypeAlerte
  message: string
  severite: Severite
  estLue: boolean
  dateCreation: string
  reservationId: string
}

export interface TableauDeBordDto {
  chambresTotales: number
  chambresDisponibles: number
  chambresOccupees: number
  chambresNettoyage: number
  chambresHorsService: number
  tauxOccupationPourcent: number
  chiffreAffairesValide: number
  arriveesAujourdhui: number
  alertesNonLues: number
}

export type PreviewState = 'ready' | 'loading' | 'empty' | 'error'
export interface PageData<T> {
  state: PreviewState
  data: T
  error?: string
  reload: () => void
}
