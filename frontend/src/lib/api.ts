import type { PagedResult, VehicleDetail, VehicleFilters, VehicleListItem, BidItem } from '../types'

const BASE = '/api'

export async function getVehicles(filters: VehicleFilters = {}): Promise<PagedResult<VehicleListItem>> {
  const params = new URLSearchParams()
  if (filters.search)     params.set('search', filters.search)
  if (filters.make)       params.set('make', filters.make)
  if (filters.bodyStyle)  params.set('bodyStyle', filters.bodyStyle)
  if (filters.minPrice != null) params.set('minPrice', String(filters.minPrice))
  if (filters.maxPrice != null) params.set('maxPrice', String(filters.maxPrice))
  if (filters.minGrade != null) params.set('minGrade', String(filters.minGrade))
  if (filters.titleStatus) params.set('titleStatus', filters.titleStatus)
  if (filters.sort)       params.set('sort', filters.sort)
  if (filters.page != null) params.set('page', String(filters.page))
  params.set('pageSize', String(filters.pageSize ?? 20))

  const res = await fetch(`${BASE}/vehicles?${params}`)
  if (!res.ok) throw new Error('Failed to fetch vehicles')
  return res.json()
}

export async function getVehicle(id: string): Promise<VehicleDetail> {
  const res = await fetch(`${BASE}/vehicles/${id}`)
  if (!res.ok) throw new Error('Vehicle not found')
  return res.json()
}

export async function placeBid(vehicleId: string, amount: number, bidderName: string): Promise<BidItem> {
  const res = await fetch(`${BASE}/vehicles/${vehicleId}/bids`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ amount, bidderName }),
  })
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: 'Bid failed' }))
    throw new Error(err.error ?? 'Bid failed')
  }
  return res.json()
}

export async function getVehicleBids(vehicleId: string): Promise<BidItem[]> {
  const res = await fetch(`${BASE}/vehicles/${vehicleId}/bids`)
  if (!res.ok) throw new Error('Failed to fetch bids')
  return res.json()
}
