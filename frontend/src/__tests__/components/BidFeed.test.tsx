import { render, screen } from '@testing-library/react'
import { BidFeed } from '../../components/BidFeed'
import type { BidItem } from '../../types'

const bids: BidItem[] = [
  { id: 2, amount: 5200, bidderName: 'BotAlpha', isBot: true,  placedAt: new Date().toISOString() },
  { id: 1, amount: 5000, bidderName: 'Alice',    isBot: false, placedAt: new Date(Date.now() - 60000).toISOString() },
]

test('renders all bids', () => {
  render(<BidFeed bids={bids} />)
  expect(screen.getByText(/BotAlpha/)).toBeInTheDocument()
  expect(screen.getByText(/Alice/)).toBeInTheDocument()
})

test('shows bot indicator for bot bids', () => {
  render(<BidFeed bids={bids} />)
  expect(screen.getByTitle('AI bidder')).toBeInTheDocument()
})

test('renders empty state when no bids', () => {
  render(<BidFeed bids={[]} />)
  expect(screen.getByText(/no bids yet/i)).toBeInTheDocument()
})
