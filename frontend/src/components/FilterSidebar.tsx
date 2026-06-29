import type { VehicleFilters } from '../types'

const BODY_STYLES = ['Sedan', 'SUV', 'Truck', 'Hatchback', 'Coupe']
const TITLE_STATUSES = ['clean', 'rebuilt', 'salvage']

interface Props {
  makes: string[]
  filters: VehicleFilters
  onChange: (f: VehicleFilters) => void
}

function toggle(arr: string[] | undefined, value: string): string[] | undefined {
  const current = arr ?? []
  const next = current.includes(value)
    ? current.filter(v => v !== value)
    : [...current, value]
  return next.length > 0 ? next : undefined
}

export function FilterSidebar({ makes, filters, onChange }: Props) {
  const update = (patch: Partial<VehicleFilters>) => onChange({ ...filters, ...patch, page: 1 })

  return (
    <aside className="w-60 flex-shrink-0 space-y-6">
      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Make</h3>
        <div className="space-y-2">
          {makes.map(m => (
            <label key={m} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.makes?.includes(m) ?? false}
                onChange={() => update({ makes: toggle(filters.makes, m) })}
              />
              {m}
            </label>
          ))}
        </div>
      </section>

      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Body Style</h3>
        <div className="flex flex-wrap gap-2">
          {BODY_STYLES.map(b => (
            <button key={b}
              className={`text-xs px-3 py-1 rounded-full border transition-colors ${
                filters.bodyStyles?.includes(b) ? 'bg-slate-900 text-white border-slate-900' : 'border-slate-200 text-slate-600 hover:border-slate-400'
              }`}
              onClick={() => update({ bodyStyles: toggle(filters.bodyStyles, b) })}>
              {b}
            </button>
          ))}
        </div>
      </section>

      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Title Status</h3>
        <div className="flex flex-wrap gap-2">
          {TITLE_STATUSES.map(t => (
            <button key={t}
              className={`text-xs px-3 py-1 rounded-full border capitalize transition-colors ${
                filters.titleStatuses?.includes(t) ? 'bg-slate-900 text-white border-slate-900' : 'border-slate-200 text-slate-600 hover:border-slate-400'
              }`}
              onClick={() => update({ titleStatuses: toggle(filters.titleStatuses, t) })}>
              {t}
            </button>
          ))}
        </div>
      </section>

      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Min Grade</h3>
        <input type="range" min="1" max="5" step="0.5"
          value={filters.minGrade ?? 1}
          onChange={e => update({ minGrade: parseFloat(e.target.value) === 1 ? undefined : parseFloat(e.target.value) })}
          className="w-full" />
        <p className="text-xs text-slate-500 mt-1">{filters.minGrade ?? 1}+ / 5</p>
      </section>
    </aside>
  )
}
