import { renderHook, act } from '@testing-library/react'
import { vi } from 'vitest'

vi.mock('@microsoft/signalr', () => {
  const mockConnection = {
    on: vi.fn(),
    off: vi.fn(),
    onreconnected: vi.fn(),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
    invoke: vi.fn().mockResolvedValue(undefined),
    state: 'Connected',
  }

  class MockHubConnectionBuilder {
    withUrl() {
      return this
    }
    withAutomaticReconnect() {
      return this
    }
    build() {
      return mockConnection
    }
  }

  return {
    HubConnectionBuilder: MockHubConnectionBuilder,
    HubConnectionState: { Connected: 'Connected' },
    __mockConnection: mockConnection,
  }
})

import { useBidHub } from '../../hooks/useBidHub'
import type { BidPlacedEvent } from '../../types'

test('calls onBid when BidPlaced event fires', async () => {
  const onBid = vi.fn()
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useBidHub('vehicle-1', onBid))

  const handler = mockConn.on.mock.calls.find(([name]: [string]) => name === 'BidPlaced')?.[1]
  const evt: BidPlacedEvent = {
    vehicleId: 'vehicle-1', bidId: 1, amount: 5500,
    bidderName: 'Alice', isBot: false, bidCount: 3,
    placedAt: new Date().toISOString(),
  }
  act(() => handler(evt))

  expect(onBid).toHaveBeenCalledWith(evt)
})

test('joins vehicle group on mount', async () => {
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useBidHub('vehicle-1', vi.fn()))

  await act(async () => {})
  expect(mockConn.invoke).toHaveBeenCalledWith('JoinVehicleGroup', 'vehicle-1')
})
