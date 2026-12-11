import { useCallback, useEffect, useState } from 'react'
import { apiFetch } from '../lib/api'
import type {
  AlerteDto,
  ChambreDto,
  ClientDto,
  DisponibiliteTypeDto,
  EmployeDto,
  PageData,
  PaiementListeDto,
  PlanningChambreDto,
  PreviewState,
  RegleTarifaireDto,
  ReservationResumeDto,
  TableauDeBordDto,
  TypeChambreDto
} from '../types'

function useApiQuery<T>(
  fetcher: () => Promise<T>,
  initialData: T,
  isEmpty: (data: T) => boolean,
  deps: unknown[] = []
): PageData<T> {
  const [data, setData] = useState<T>(initialData)
  const [state, setState] = useState<PreviewState>('loading')
  const [error, setError] = useState<string | undefined>()
  const [tick, setTick] = useState(0)

  const reload = useCallback(() => setTick(t => t + 1), [])

  useEffect(() => {
    let active = true
    setState('loading')
    setError(undefined)

    fetcher()
      .then(res => {
        if (!active) return
        setData(res)
        setState(isEmpty(res) ? 'empty' : 'ready')
      })
      .catch(err => {
        if (!active) return
        setError(err instanceof Error ? err.message : 'Erreur de chargement')
        setState('error')
      })

    return () => {
      active = false
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [tick, ...deps])

  return { state, data, error, reload }
}

export function useRoomTypes(): PageData<TypeChambreDto[]> {
  return useApiQuery(
    () => apiFetch<TypeChambreDto[]>('/types-chambre'),
    [],
    d => d.length === 0
  )
}

export function useAvailability(arrivee: string, depart: string, personnes: number, pointsFidelite = 0): PageData<DisponibiliteTypeDto[]> {
  return useApiQuery(
    () => {
      if (!arrivee || !depart) return Promise.resolve([])
      const q = new URLSearchParams({
        arrivee,
        depart,
        personnes: String(personnes),
        pointsFidelite: String(pointsFidelite)
      })
      return apiFetch<DisponibiliteTypeDto[]>(`/disponibilites?${q.toString()}`)
    },
    [],
    d => d.length === 0,
    [arrivee, depart, personnes, pointsFidelite]
  )
}

export function useReservations(): PageData<ReservationResumeDto[]> {
  return useApiQuery(
    () => apiFetch<ReservationResumeDto[]>('/reservations'),
    [],
    d => d.length === 0
  )
}

export function useMyReservations(): PageData<ReservationResumeDto[]> {
  return useApiQuery(
    () => apiFetch<ReservationResumeDto[]>('/reservations/mes'),
    [],
    d => d.length === 0
  )
}

export function useClientProfile(): PageData<ClientDto | null> {
  return useApiQuery(
    () => apiFetch<ClientDto>('/client/profil'),
    null,
    d => d === null
  )
}

export function useRooms(): PageData<ChambreDto[]> {
  return useApiQuery(
    () => apiFetch<ChambreDto[]>('/gestion/chambres', { skipAuthRedirect: true }),
    [],
    d => d.length === 0
  )
}

export function usePlanning(debut: string, fin: string): PageData<PlanningChambreDto[]> {
  return useApiQuery(
    () => {
      const q = new URLSearchParams({ debut, fin })
      return apiFetch<PlanningChambreDto[]>(`/planning?${q.toString()}`)
    },
    [],
    d => d.length === 0,
    [debut, fin]
  )
}

export function usePayments(): PageData<PaiementListeDto[]> {
  return useApiQuery(
    async () => {
      try {
        return await apiFetch<PaiementListeDto[]>('/gestion/paiements', {
          silentError: true,
          skipAuthRedirect: true
        })
      } catch {
        return []
      }
    },
    [],
    d => d.length === 0
  )
}

export function useAlerts(nonLuesSeulement = false): PageData<AlerteDto[]> {
  return useApiQuery(
    () => apiFetch<AlerteDto[]>(`/alertes?nonLuesSeulement=${nonLuesSeulement}`),
    [],
    d => d.length === 0,
    [nonLuesSeulement]
  )
}

export function usePricingRules(): PageData<RegleTarifaireDto[]> {
  return useApiQuery(
    () => apiFetch<RegleTarifaireDto[]>('/gestion/regles'),
    [],
    d => d.length === 0
  )
}

export function useUsers(): PageData<{ clients: ClientDto[]; employes: EmployeDto[] }> {
  return useApiQuery(
    async () => {
      const [clients, employes] = await Promise.all([
        apiFetch<ClientDto[]>('/gestion/clients'),
        apiFetch<EmployeDto[]>('/gestion/employes')
      ])
      return { clients, employes }
    },
    { clients: [], employes: [] },
    d => d.clients.length === 0 && d.employes.length === 0
  )
}

const EMPTY_KPI: TableauDeBordDto = {
  chambresTotales: 0,
  chambresDisponibles: 0,
  chambresOccupees: 0,
  chambresNettoyage: 0,
  chambresHorsService: 0,
  tauxOccupationPourcent: 0,
  chiffreAffairesValide: 0,
  arriveesAujourdhui: 0,
  alertesNonLues: 0
}

export function useDashboard(): PageData<{
  kpi: TableauDeBordDto
  reservations: ReservationResumeDto[]
  alertes: AlerteDto[]
}> {
  return useApiQuery(
    async () => {
      const [kpi, reservations, alertes] = await Promise.all([
        apiFetch<TableauDeBordDto>('/gestion/tableau-de-bord', {
          silentError: true,
          skipAuthRedirect: true
        }).catch(() => EMPTY_KPI),
        apiFetch<ReservationResumeDto[]>('/reservations'),
        apiFetch<AlerteDto[]>('/alertes?nonLuesSeulement=true')
      ])
      return { kpi, reservations, alertes }
    },
    {
      kpi: EMPTY_KPI,
      reservations: [],
      alertes: []
    },
    () => false
  )
}
