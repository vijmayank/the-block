import { useState } from 'react'

interface Props {
  currentBid: number
  bidCount: number
  auctionEnd: string
  onBid: (amount: number, bidderName: string) => void
  loading: boolean
  error: string | null
}

export function BidPanel({ currentBid, bidCount, auctionEnd, onBid, loading, error }: Props) {
  const [amount, setAmount] = useState(currentBid + 100)
  const [name, setName] = useState('')

  const isValid = amount > currentBid && name.trim().length > 0
  const timeLeft = getTimeLeft(auctionEnd)

  return (
    <div className="bg-white border border-slate-200 rounded-xl p-6 space-y-4">
      <div>
        <p className="text-xs text-slate-500 uppercase tracking-wider">Current Bid</p>
        <p className="text-4xl font-bold text-slate-900">${currentBid.toLocaleString()}</p>
        <p className="text-sm text-slate-500 mt-1">{bidCount} bid{bidCount !== 1 ? 's' : ''} · {timeLeft}</p>
      </div>

      <div className="space-y-3">
        <input
          type="text"
          placeholder="Your name"
          className="w-full border border-slate-200 rounded-lg px-4 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-slate-300"
          value={name}
          onChange={e => setName(e.target.value)}
        />
        <input
          type="number"
          placeholder="Amount"
          className="w-full border border-slate-200 rounded-lg px-4 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-slate-300"
          value={amount}
          onChange={e => setAmount(Number(e.target.value))}
        />
        {error && <p className="text-sm text-red-600">{error}</p>}
        <button
          disabled={!isValid || loading}
          onClick={() => onBid(amount, name.trim())}
          className="w-full bg-slate-900 text-white py-3 rounded-lg text-sm font-medium hover:bg-slate-700 disabled:opacity-40 disabled:cursor-not-allowed transition-colors">
          {loading ? 'Placing bid…' : 'Place Bid'}
        </button>
      </div>
    </div>
  )
}

function getTimeLeft(end: string): string {
  const ms = new Date(end).getTime() - Date.now()
  if (ms <= 0) return 'Ended'
  const h = Math.floor(ms / 3600000)
  if (h < 24) return `${h}h left`
  return `${Math.floor(h / 24)}d left`
}
