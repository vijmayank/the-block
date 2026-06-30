import type { BidItem } from '../types'

interface Props { bids: BidItem[] }

export function BidFeed({ bids }: Props) {
  if (bids.length === 0) return <p className="text-sm text-slate-400">No bids yet — be the first!</p>

  return (
    <ul className="space-y-2 max-h-64 overflow-y-auto pr-1">
      {bids.map(b => (
        <li key={b.id} className="flex items-center justify-between text-sm py-2 border-b border-slate-100 last:border-0">
          <span className="flex items-center gap-1.5 text-slate-700 font-medium min-w-0 truncate">
            {b.isBot && <span title="AI bidder" className="text-slate-400 text-xs flex-shrink-0">🤖</span>}
            {b.bidderName}
          </span>
          <span className="font-semibold text-slate-900">${b.amount.toLocaleString()}</span>
          <span className="text-xs text-slate-400">{relativeTime(b.placedAt)}</span>
        </li>
      ))}
    </ul>
  )
}

function relativeTime(iso: string): string {
  const s = Math.floor((Date.now() - new Date(iso).getTime()) / 1000)
  if (s < 60) return 'just now'
  if (s < 3600) return `${Math.floor(s / 60)}m ago`
  return `${Math.floor(s / 3600)}h ago`
}
