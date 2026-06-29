import { useEffect, useState } from 'react'
import { getVehicles } from '../lib/api'
import { VehicleCard } from '../components/VehicleCard'
import { FilterSidebar } from '../components/FilterSidebar'
import type { PagedResult, VehicleFilters, VehicleListItem } from '../types'

const SORT_OPTIONS = [
  { value: 'newestBid', label: 'Most Active' },
  { value: 'priceAsc',  label: 'Price ↑' },
  { value: 'priceDesc', label: 'Price ↓' },
  { value: 'gradeDesc', label: 'Best Condition' },
]

export function InventoryPage() {
  const [result, setResult] = useState<PagedResult<VehicleListItem> | null>(null)
  const [filters, setFilters] = useState<VehicleFilters>({ page: 1 })
  const [makes, setMakes] = useState<string[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  // Primary effect: re-runs on filter change
  useEffect(() => {
    setLoading(true)
    setError(null)
    getVehicles(filters)
      .then(r => setResult(r))
      .catch(() => setError('Could not reach the API — is the backend running?'))
      .finally(() => setLoading(false))
  }, [filters])

  // Makes list: fetched once on mount
  useEffect(() => {
    getVehicles({ pageSize: 200 })
      .then(all => {
        const unique = [...new Set(all.items.map(v => v.make))].sort()
        setMakes(unique)
      })
      .catch(() => {/* sidebar stays empty on error */})
  }, [])

  const totalPages = result ? Math.ceil(result.total / 20) : 0

  return (
    <div className="min-h-screen bg-white">
      <header className="border-b border-slate-200 px-8 py-5">
        <h1 className="text-2xl font-bold tracking-tight text-slate-900">The Block</h1>
        <p className="text-sm text-slate-500 mt-0.5">Vehicle Auction</p>
      </header>

      <div className="px-8 py-6">
        <div className="flex gap-4 mb-6 items-center">
          <input
            type="text"
            placeholder="Search make, model, VIN…"
            className="flex-1 border border-slate-200 rounded-lg px-4 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-slate-300"
            value={filters.search ?? ''}
            onChange={e => setFilters(f => ({ ...f, search: e.target.value || undefined, page: 1 }))}
          />
          <select
            className="border border-slate-200 rounded-lg px-3 py-2 text-sm focus:outline-none"
            value={filters.sort ?? 'newestBid'}
            onChange={e => setFilters(f => ({ ...f, sort: e.target.value, page: 1 }))}>
            {SORT_OPTIONS.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
          </select>
        </div>

        <div className="flex gap-8">
          <FilterSidebar makes={makes} filters={filters} onChange={setFilters} />

          <main className="flex-1">
            {loading ? (
              <p className="text-slate-400 text-sm">Loading…</p>
            ) : error ? (
              <p className="text-sm text-red-500">{error}</p>
            ) : (
              <>
                <p className="text-xs text-slate-400 mb-4">{result?.total} vehicles</p>
                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
                  {result?.items.map(v => <VehicleCard key={v.id} vehicle={v} />)}
                </div>

                {totalPages > 1 && (
                  <div className="flex gap-2 mt-8 justify-center">
                    {Array.from({ length: totalPages }, (_, i) => i + 1).map(p => (
                      <button key={p}
                        className={`w-8 h-8 text-sm rounded ${(filters.page ?? 1) === p ? 'bg-slate-900 text-white' : 'border border-slate-200 text-slate-600 hover:border-slate-400'}`}
                        onClick={() => setFilters(f => ({ ...f, page: p }))}>
                        {p}
                      </button>
                    ))}
                  </div>
                )}
              </>
            )}
          </main>
        </div>
      </div>
    </div>
  )
}
