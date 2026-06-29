import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { InventoryPage } from './pages/InventoryPage'
import { VehicleDetailPage } from './pages/VehicleDetailPage'
import { ToastProvider, useToast } from './components/ToastProvider'
import { useGlobalBotFeed } from './hooks/useGlobalBotFeed'
import type { BidPlacedEvent } from './types'

function AppRoutes() {
  const { addToast } = useToast()

  useGlobalBotFeed((evt: BidPlacedEvent) => {
    addToast(
      `🤖 ${evt.bidderName} bid $${evt.amount.toLocaleString()} on ${evt.vehicleName}`,
      'bot'
    )
  })

  return (
    <Routes>
      <Route path="/" element={<InventoryPage />} />
      <Route path="/vehicles/:id" element={<VehicleDetailPage />} />
    </Routes>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <ToastProvider>
        <AppRoutes />
      </ToastProvider>
    </BrowserRouter>
  )
}
