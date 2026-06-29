import { renderHook, act } from '@testing-library/react'
import { vi } from 'vitest'

vi.mock('@microsoft/signalr', () => {
  const mockConnection = {
    on: vi.fn(),
    onreconnected: vi.fn(),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
    invoke: vi.fn().mockResolvedValue(undefined),
    state: 'Connected',
  }

  class MockHubConnectionBuilder {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    build() { return mockConnection }
  }

  return {
    HubConnectionBuilder: MockHubConnectionBuilder,
    HubConnectionState: { Connected: 'Connected' },
    __mockConnection: mockConnection,
  }
})

import { useGlobalBotFeed } from '../../hooks/useGlobalBotFeed'

test('joins GlobalBotFeed group on connect', async () => {
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useGlobalBotFeed(vi.fn()))
  await act(async () => {})

  expect(mockConn.invoke).toHaveBeenCalledWith('JoinGlobalBotFeed')
})

test('subscribes to BotBidPlaced event', async () => {
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useGlobalBotFeed(vi.fn()))

  expect(mockConn.on).toHaveBeenCalledWith('BotBidPlaced', expect.any(Function))
})
