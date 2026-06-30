import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { VehicleListItem } from '../types'

interface Props { vehicle: VehicleListItem }

export function VehicleListRow({ vehicle }: Props) {
  const [imgFailed, setImgFailed] = useState(false)
  const timeLeft = getTimeLeft(vehicle.auctionEnd)
  const gradeColor = vehicle.conditionGrade >= 4 ? 'bg-green-500'
    : vehicle.conditionGrade >= 3 ? 'bg-yellow-500' : 'bg-red-500'
  const reserveNotMet = vehicle.reservePrice != null && vehicle.currentBidAmount < vehicle.reservePrice

  return (
    <Link to={`/vehicles/${vehicle.id}`}
      className="group flex gap-4 rounded-xl overflow-hidden shadow-sm hover:shadow-md transition-shadow bg-white border border-slate-200 p-3">

      {/* Image */}
      <div className="relative w-24 h-20 sm:w-40 sm:h-28 flex-shrink-0 rounded-lg overflow-hidden bg-slate-100">
        {vehicle.imageUrl && !imgFailed
          ? <img src={vehicle.imageUrl} alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`}
              className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300"
              onError={() => setImgFailed(true)} />
          : <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-slate-200 to-slate-400">
              <span className="text-slate-600 font-medium text-xs text-center px-2">
                {vehicle.year} {vehicle.make} {vehicle.model}
              </span>
            </div>
        }
        {vehicle.imageCount > 1 && (
          <span className="absolute bottom-1.5 right-1.5 bg-black/60 text-white text-xs px-1.5 py-0.5 rounded-full">
            📷 {vehicle.imageCount}
          </span>
        )}
      </div>

      {/* Details */}
      <div className="flex-1 min-w-0 py-1 space-y-1.5">
        <div className="flex items-start justify-between gap-2">
          <h3 className="font-semibold text-slate-900 leading-tight text-sm">
            {vehicle.year} {vehicle.make} {vehicle.model}
            {vehicle.trim && <span className="text-slate-500 font-normal"> {vehicle.trim}</span>}
          </h3>
          <span className={`inline-block w-2.5 h-2.5 rounded-full mt-0.5 flex-shrink-0 ${gradeColor}`}
            title={`Grade ${vehicle.conditionGrade}`} />
        </div>

        <p className="text-lg sm:text-xl font-bold text-slate-900">${vehicle.currentBidAmount.toLocaleString()}</p>

        <div className="flex items-center gap-2 flex-wrap">
          <span className="text-xs text-slate-500">{vehicle.bidCount} bid{vehicle.bidCount !== 1 ? 's' : ''}</span>
          <span className="text-xs text-slate-400">·</span>
          <span className="text-xs bg-slate-100 text-slate-600 px-2 py-0.5 rounded-full">{vehicle.province}</span>
          {vehicle.bodyStyle && (
            <span className="text-xs text-slate-400">{vehicle.bodyStyle}</span>
          )}
          {vehicle.titleStatus !== 'clean' && (
            <span className="text-xs bg-amber-100 text-amber-700 px-2 py-0.5 rounded-full capitalize">
              {vehicle.titleStatus}
            </span>
          )}
          {reserveNotMet && (
            <span className="text-xs bg-amber-100 text-amber-700 border border-amber-200 px-2 py-0.5 rounded-full">
              Reserve Not Met
            </span>
          )}
        </div>

        <p className="text-xs text-slate-400">{timeLeft}</p>
      </div>
    </Link>
  )
}

function getTimeLeft(auctionEnd: string): string {
  const ms = new Date(auctionEnd).getTime() - Date.now()
  if (ms <= 0) return 'Ended'
  const h = Math.floor(ms / 3600000)
  if (h < 24) return `${h}h left`
  const d = Math.floor(h / 24)
  return `${d}d left`
}
