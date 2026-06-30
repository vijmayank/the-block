import { useEffect, useState } from 'react'
import { useParams, Link } from 'react-router-dom'
import { getVehicle, getVehicleBids, placeBid } from '../lib/api'
import { useBidHub } from '../hooks/useBidHub'
import { ImageCarousel } from '../components/ImageCarousel'
import { BidPanel } from '../components/BidPanel'
import { BidFeed } from '../components/BidFeed'
import type { VehicleDetail, BidItem, BidPlacedEvent } from '../types'

export function VehicleDetailPage() {
  const { id } = useParams<{ id: string }>()
  const [vehicle, setVehicle] = useState<VehicleDetail | null>(null)
  const [bids, setBids] = useState<BidItem[]>([])
  const [loading, setLoading] = useState(true)
  const [bidLoading, setBidLoading] = useState(false)
  const [bidError, setBidError] = useState<string | null>(null)

  useEffect(() => {
    if (!id) return
    Promise.all([getVehicle(id), getVehicleBids(id)]).then(([v, b]) => {
      setVehicle(v)
      setBids(b)
    }).finally(() => setLoading(false))
  }, [id])

  useBidHub(id!, (evt: BidPlacedEvent) => {
    setVehicle(v => v ? { ...v, currentBidAmount: evt.amount, bidCount: evt.bidCount } : v)
    setBids(prev => [
      { id: evt.bidId, amount: evt.amount, bidderName: evt.bidderName, isBot: evt.isBot, placedAt: evt.placedAt },
      ...prev
    ].slice(0, 20))
  })

  const handleBid = async (amount: number, bidderName: string) => {
    if (!id) return
    setBidLoading(true)
    setBidError(null)
    try {
      await placeBid(id, amount, bidderName)
    } catch (e: any) {
      setBidError(e.message)
    } finally {
      setBidLoading(false)
    }
  }

  if (loading) return <div className="p-8 text-slate-400">Loading…</div>
  if (!vehicle) return <div className="p-8 text-slate-400">Vehicle not found.</div>

  // Combine primary image + additional images into a single ordered array
  const images = [vehicle.imageUrl, ...vehicle.placeholderImages].filter(Boolean) as string[]
  const damageNotes: string[] = Array.isArray(vehicle.damageNotes) ? vehicle.damageNotes : []
  const reserveNotMet = vehicle.reservePrice != null && vehicle.currentBidAmount < vehicle.reservePrice

  return (
    <div className="min-h-screen bg-white">
      <header className="border-b border-slate-200 px-4 sm:px-8 py-4 flex items-center gap-4">
        <Link to="/" className="text-sm text-slate-500 hover:text-slate-900">← Back</Link>
        <h1 className="font-bold text-slate-900">{vehicle.year} {vehicle.make} {vehicle.model}</h1>
      </header>

      <div className="max-w-6xl mx-auto px-4 sm:px-8 py-6 sm:py-8 flex flex-col lg:flex-row gap-8">
        <div className="flex-1 space-y-8 min-w-0">
          <ImageCarousel images={images} alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`} />

          <section>
            <h2 className="text-lg font-semibold text-slate-900 mb-4">Specifications</h2>
            <dl className="grid grid-cols-1 sm:grid-cols-2 gap-x-6 gap-y-3 text-sm">
              {[
                ['Year', vehicle.year], ['VIN', vehicle.vin],
                ['Odometer', `${vehicle.odometerKm.toLocaleString()} km`],
                ['Engine', vehicle.engine], ['Transmission', vehicle.transmission],
                ['Drivetrain', vehicle.drivetrain], ['Fuel', vehicle.fuelType],
                ['Exterior', vehicle.exteriorColor], ['Interior', vehicle.interiorColor],
                ['Body', vehicle.bodyStyle], ['Title', vehicle.titleStatus],
                ['Location', `${vehicle.city}, ${vehicle.province}`],
                ['Lot', vehicle.lot], ['Dealer', vehicle.sellingDealership],
              ].filter(([, v]) => v).map(([label, value]) => (
                <div key={label as string}>
                  <dt className="text-slate-500">{label}</dt>
                  <dd className="text-slate-900 font-medium capitalize">{String(value)}</dd>
                </div>
              ))}
            </dl>
          </section>

          <section>
            <h2 className="text-lg font-semibold text-slate-900 mb-2">Condition</h2>
            <div className="flex items-center gap-3 mb-3">
              <div className="flex gap-1">
                {[1,2,3,4,5].map(n => (
                  <div key={n} className={`h-2 w-8 rounded-full ${n <= vehicle.conditionGrade ? 'bg-slate-900' : 'bg-slate-200'}`} />
                ))}
              </div>
              <span className="text-sm text-slate-600">{vehicle.conditionGrade} / 5</span>
            </div>
            {vehicle.conditionReport && <p className="text-sm text-slate-600 leading-relaxed">{vehicle.conditionReport}</p>}
            {damageNotes.length > 0 && (
              <div className="flex flex-wrap gap-2 mt-3">
                {damageNotes.map((note, i) => (
                  <span key={i} className="text-xs bg-amber-50 text-amber-700 border border-amber-200 px-3 py-1 rounded-full">{note}</span>
                ))}
              </div>
            )}
          </section>
        </div>

        <div className="w-full lg:w-80 lg:flex-shrink-0 space-y-4 lg:sticky lg:top-6 lg:self-start">
          {reserveNotMet && (
            <div className="bg-amber-50 border border-amber-200 rounded-lg px-4 py-2.5 text-sm text-amber-700 text-center">
              Reserve not met · Reserve: ${vehicle.reservePrice!.toLocaleString()}
            </div>
          )}
          <BidPanel
            currentBid={vehicle.currentBidAmount}
            bidCount={vehicle.bidCount}
            auctionEnd={vehicle.auctionEnd}
            onBid={handleBid}
            loading={bidLoading}
            error={bidError}
          />
          <div>
            <h3 className="text-sm font-semibold text-slate-700 mb-3">Live Bid Feed</h3>
            <BidFeed bids={bids} />
          </div>
        </div>
      </div>
    </div>
  )
}
