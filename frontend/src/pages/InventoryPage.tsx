import { useEffect, useState } from 'react'
import { LayoutGrid, List, SlidersHorizontal } from 'lucide-react'
import { getVehicles } from '../lib/api'
import { VehicleCard } from '../components/VehicleCard'
import { VehicleListRow } from '../components/VehicleListRow'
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
  const [viewMode, setViewMode] = useState<'grid' | 'list'>(
    () => (localStorage.getItem('the-block:viewMode') as 'grid' | 'list') ?? 'grid'
  )
  const [filterOpen, setFilterOpen] = useState(false)

  useEffect(() => {
    setLoading(true)
    setError(null)
    getVehicles(filters)
      .then(r => setResult(r))
      .catch(() => setError('Could not reach the API — is the backend running?'))
      .finally(() => setLoading(false))
  }, [filters])

  useEffect(() => {
    getVehicles({ pageSize: 200 })
      .then(all => {
        const unique = [...new Set(all.items.map(v => v.make))].sort()
        setMakes(unique)
      })
      .catch(() => {})
  }, [])

  const handleViewMode = (mode: 'grid' | 'list') => {
    setViewMode(mode)
    localStorage.setItem('the-block:viewMode', mode)
  }

  const totalPages = result ? Math.ceil(result.total / 20) : 0

  return (
    <div className="min-h-screen bg-white">
      <header className="border-b border-slate-200 px-4 sm:px-8 py-5">
        <h1 className="text-2xl font-bold tracking-tight text-slate-900">The Block</h1>
        <p className="text-sm text-slate-500 mt-0.5">Vehicle Auction</p>
      </header>

      <div className="px-4 sm:px-8 py-6">
        <div className="flex flex-col sm:flex-row gap-3 mb-6">
          <input
            type="text"
            placeholder="Search make, model, VIN…"
            className="flex-1 border border-slate-200 rounded-lg px-4 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-slate-300"
            value={filters.search ?? ''}
            onChange={e => setFilters(f => ({ ...f, search: e.target.value || undefined, page: 1 }))}
          />
          <div className="flex gap-2 sm:gap-3">
            {/* Filter button — mobile only */}
            <button
              className="md:hidden flex items-center gap-2 border border-slate-200 rounded-lg px-3 py-2 text-sm text-slate-600 hover:border-slate-400 transition-colors"
              onClick={() => setFilterOpen(true)}
              aria-label="Open filters"
            >
              <SlidersHorizontal size={15} />
              Filters
            </button>
            <select
              className="flex-1 sm:flex-none border border-slate-200 rounded-lg px-3 py-2 text-sm focus:outline-none"
              value={filters.sort ?? 'newestBid'}
              onChange={e => setFilters(f => ({ ...f, sort: e.target.value, page: 1 }))}>
              {SORT_OPTIONS.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
            </select>
            <div className="flex gap-1 border border-slate-200 rounded-lg p-0.5">
              <button
                onClick={() => handleViewMode('grid')}
                className={`p-1.5 rounded transition-colors ${viewMode === 'grid' ? 'bg-slate-900 text-white' : 'text-slate-500 hover:text-slate-700'}`}
                title="Grid view"
                aria-label="Grid view"
              >
                <LayoutGrid size={16} />
              </button>
              <button
                onClick={() => handleViewMode('list')}
                className={`p-1.5 rounded transition-colors ${viewMode === 'list' ? 'bg-slate-900 text-white' : 'text-slate-500 hover:text-slate-700'}`}
                title="List view"
                aria-label="List view"
              >
                <List size={16} />
              </button>
            </div>
          </div>
        </div>

        <div className="flex gap-8">
          <FilterSidebar
            makes={makes}
            filters={filters}
            onChange={setFilters}
            mobileOpen={filterOpen}
            onMobileClose={() => setFilterOpen(false)}
          />

          <main className="flex-1 min-w-0">
            {loading ? (
              <p className="text-slate-400 text-sm">Loading…</p>
            ) : error ? (
              <p className="text-sm text-red-500">{error}</p>
            ) : (
              <>
                <p className="text-xs text-slate-400 mb-4">{result?.total} vehicles</p>

                {viewMode === 'grid' ? (
                  <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
                    {result?.items.map(v => <VehicleCard key={v.id} vehicle={v} />)}
                  </div>
                ) : (
                  <div className="flex flex-col gap-3">
                    {result?.items.map(v => <VehicleListRow key={v.id} vehicle={v} />)}
                  </div>
                )}

                {totalPages > 1 && (
                  <div className="flex flex-wrap gap-2 mt-8 justify-center">
                    {Array.from({ length: totalPages }, (_, i) => i + 1).map(p => (
                      <button key={p}
                        className={`min-w-[2rem] h-8 px-2 text-sm rounded ${(filters.page ?? 1) === p
                          ? 'bg-slate-900 text-white'
                          : 'border border-slate-200 text-slate-600 hover:border-slate-400'}`}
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
