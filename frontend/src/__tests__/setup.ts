import '@testing-library/jest-dom'

// Polyfill ResizeObserver for jsdom (used by @radix-ui/react-slider)
global.ResizeObserver = class ResizeObserver {
  observe() {}
  unobserve() {}
  disconnect() {}
}
