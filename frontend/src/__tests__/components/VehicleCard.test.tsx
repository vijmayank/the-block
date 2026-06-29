import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { VehicleCard } from '../../components/VehicleCard'
import type { VehicleListItem } from '../../types'

const vehicle: VehicleListItem = {
  id: 'v1', year: 2021, make: 'Toyota', model: 'Camry', trim: 'SE',
  bodyStyle: 'Sedan', exteriorColor: 'Silver', conditionGrade: 3.5,
  titleStatus: 'clean', city: 'Toronto', province: 'Ontario',
  currentBidAmount: 15000, bidCount: 5,
  auctionEnd: new Date(Date.now() + 86400000).toISOString(),
  imageUrl: 'https://example.com/car.jpg',
  imageCount: 1,
  placeholderImages: [],
}

const wrap = (ui: React.ReactElement) =>
  render(<MemoryRouter>{ui}</MemoryRouter>)

test('renders year make model', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText(/2021 Toyota Camry/)).toBeInTheDocument()
})

test('renders current bid amount', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText(/15,000/)).toBeInTheDocument()
})

test('renders bid count', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText(/5 bid/)).toBeInTheDocument()
})

test('renders province badge', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText('Ontario')).toBeInTheDocument()
})

test('links to vehicle detail page', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByRole('link')).toHaveAttribute('href', '/vehicles/v1')
})
