import { render, screen, fireEvent } from '@testing-library/react'
import { BidPanel } from '../../components/BidPanel'

const baseProps = {
  currentBid: 5000,
  bidCount: 3,
  auctionEnd: new Date(Date.now() + 86400000).toISOString(),
  onBid: vi.fn(),
  loading: false,
  error: null,
}

test('renders current bid amount', () => {
  render(<BidPanel {...baseProps} />)
  expect(screen.getByText(/5,000/)).toBeInTheDocument()
})

test('submit disabled when amount not greater than current bid', () => {
  render(<BidPanel {...baseProps} />)
  const amountInput = screen.getByPlaceholderText(/amount/i)
  fireEvent.change(amountInput, { target: { value: '4999' } })
  expect(screen.getByRole('button', { name: /place bid/i })).toBeDisabled()
})

test('submit disabled when bidder name is empty', () => {
  render(<BidPanel {...baseProps} />)
  expect(screen.getByRole('button', { name: /place bid/i })).toBeDisabled()
})

test('calls onBid with amount and name when form submitted', () => {
  const onBid = vi.fn()
  render(<BidPanel {...baseProps} onBid={onBid} />)
  fireEvent.change(screen.getByPlaceholderText(/your name/i), { target: { value: 'Alice' } })
  fireEvent.change(screen.getByPlaceholderText(/amount/i), { target: { value: '5200' } })
  fireEvent.click(screen.getByRole('button', { name: /place bid/i }))
  expect(onBid).toHaveBeenCalledWith(5200, 'Alice')
})

test('shows error message when error prop is set', () => {
  render(<BidPanel {...baseProps} error="Bid must be higher" />)
  expect(screen.getByText('Bid must be higher')).toBeInTheDocument()
})
