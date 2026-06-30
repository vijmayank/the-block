import { useState } from 'react'
import { ChevronDown, ChevronRight, X } from 'lucide-react'
import { Slider } from './ui/slider'
import type { VehicleFilters } from '../types'

const FUEL_TYPES = ['Gasoline', 'Diesel', 'Electric', 'Hybrid', 'Plug-in Hybrid']
const PROVINCES = ['AB', 'BC', 'MB', 'NB', 'NL', 'NS', 'ON', 'PE', 'QC', 'SK', 'NT', 'NU', 'YT']
const BODY_STYLES = ['Sedan', 'SUV', 'Truck', 'Hatchback', 'Coupe']
const TITLE_STATUSES = ['clean', 'rebuilt', 'salvage', 'lien', 'missing']
const MAX_PRICE = 200000
const PRICE_STEP = 500

function CollapsibleSection({ title, children, defaultOpen = true }: {
  title: string; children: React.ReactNode; defaultOpen?: boolean
}) {
  const [open, setOpen] = useState(defaultOpen)
  return (
    <section>
      <button
        onClick={() => setOpen(o => !o)}
        className="flex items-center justify-between w-full text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3"
      >
        {title}
        {open ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
      </button>
      {open && children}
    </section>
  )
}

function toggle(arr: string[] | undefined, value: string): string[] | undefined {
  const current = arr ?? []
  const next = current.includes(value)
    ? current.filter(v => v !== value)
    : [...current, value]
  return next.length > 0 ? next : undefined
}

interface Props {
  makes: string[]
  filters: VehicleFilters
  onChange: (f: VehicleFilters) => void
  mobileOpen?: boolean
  onMobileClose?: () => void
}

export function FilterSidebar({ makes, filters, onChange, mobileOpen, onMobileClose }: Props) {
  const update = (patch: Partial<VehicleFilters>) => onChange({ ...filters, ...patch, page: 1 })

  const minPrice = filters.minPrice ?? 0
  const maxPrice = filters.maxPrice ?? MAX_PRICE

  const conditionLabel = (grade: number) => {
    if (grade >= 4) return 'Excellent'
    if (grade >= 3) return 'Good'
    if (grade >= 2) return 'Fair'
    return 'Poor'
  }

  const filterContent = (
    <div className="space-y-6">
      <CollapsibleSection title="Make">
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
      </CollapsibleSection>

      <CollapsibleSection title="Body Style">
        <div className="space-y-2">
          {BODY_STYLES.map(b => (
            <label key={b} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.bodyStyles?.includes(b) ?? false}
                onChange={() => update({ bodyStyles: toggle(filters.bodyStyles, b) })}
              />
              {b}
            </label>
          ))}
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Fuel Type">
        <div className="space-y-2">
          {FUEL_TYPES.map(f => (
            <label key={f} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.fuelTypes?.includes(f) ?? false}
                onChange={() => update({ fuelTypes: toggle(filters.fuelTypes, f) })}
              />
              {f}
            </label>
          ))}
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Province">
        <div className="space-y-2 max-h-48 overflow-y-auto pr-1">
          {PROVINCES.map(p => (
            <label key={p} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.provinces?.includes(p) ?? false}
                onChange={() => update({ provinces: toggle(filters.provinces, p) })}
              />
              {p}
            </label>
          ))}
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Price Range">
        <Slider
          min={0}
          max={MAX_PRICE}
          step={PRICE_STEP}
          value={[minPrice, maxPrice]}
          onValueChange={([min, max]: number[]) =>
            update({
              minPrice: min === 0 ? undefined : min,
              maxPrice: max === MAX_PRICE ? undefined : max,
            })
          }
          className="mb-3"
        />
        <div className="flex justify-between text-xs text-slate-500">
          <span>${minPrice.toLocaleString()}</span>
          <span>
            {maxPrice >= MAX_PRICE
              ? `$${MAX_PRICE.toLocaleString()}+`
              : `$${maxPrice.toLocaleString()}`}
          </span>
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Condition">
        <input
          type="range" min="1" max="5" step="0.5"
          value={filters.minGrade ?? 1}
          onChange={e => {
            const val = parseFloat(e.target.value)
            update({ minGrade: val === 1 ? undefined : val })
          }}
          className="w-full accent-slate-900"
        />
        <div className="flex justify-between text-xs text-slate-500 mt-1">
          <span>{conditionLabel(filters.minGrade ?? 1)}+</span>
          <span>{filters.minGrade ?? 1} / 5</span>
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Title Status">
        <div className="space-y-2">
          {TITLE_STATUSES.map(t => (
            <label key={t} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700 capitalize">
              <input type="checkbox" className="rounded"
                checked={filters.titleStatuses?.includes(t) ?? false}
                onChange={() => update({ titleStatuses: toggle(filters.titleStatuses, t) })}
              />
              {t}
            </label>
          ))}
        </div>
      </CollapsibleSection>
    </div>
  )

  return (
    <>
      {/* Desktop sidebar — hidden below md */}
      <aside className="hidden md:block w-60 flex-shrink-0">
        {filterContent}
      </aside>

      {/* Mobile drawer overlay */}
      {mobileOpen && (
        <div className="fixed inset-0 z-50 md:hidden">
          <div
            className="absolute inset-0 bg-black/40"
            onClick={onMobileClose}
            aria-hidden="true"
          />
          <div className="absolute inset-y-0 left-0 w-72 bg-white shadow-xl overflow-y-auto">
            <div className="flex items-center justify-between px-5 py-4 border-b border-slate-200">
              <span className="font-semibold text-slate-900">Filters</span>
              <button
                onClick={onMobileClose}
                className="text-slate-400 hover:text-slate-700 p-1"
                aria-label="Close filters"
              >
                <X size={18} />
              </button>
            </div>
            <div className="px-5 py-5">
              {filterContent}
            </div>
          </div>
        </div>
      )}
    </>
  )
}
