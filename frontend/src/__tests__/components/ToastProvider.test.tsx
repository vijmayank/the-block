import { renderHook, act } from '@testing-library/react'
import { vi } from 'vitest'
import React from 'react'
import { ToastProvider, useToast } from '../../components/ToastProvider'

const wrapper = ({ children }: { children: React.ReactNode }) => (
  <ToastProvider>{children}</ToastProvider>
)

test('addToast adds a toast to the list', () => {
  const { result } = renderHook(() => useToast(), { wrapper })
  act(() => result.current.addToast('hello', 'bot'))
  expect(result.current.toasts).toHaveLength(1)
  expect(result.current.toasts[0].message).toBe('hello')
})

test('toast auto-dismisses after 4 seconds', async () => {
  vi.useFakeTimers()
  const { result } = renderHook(() => useToast(), { wrapper })

  act(() => result.current.addToast('bye', 'info'))
  expect(result.current.toasts).toHaveLength(1)

  act(() => { vi.advanceTimersByTime(4000) })
  expect(result.current.toasts).toHaveLength(0)

  vi.useRealTimers()
})
