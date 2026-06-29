import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { InventoryPage } from './pages/InventoryPage'
import { VehicleDetailPage } from './pages/VehicleDetailPage'

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<InventoryPage />} />
        <Route path="/vehicles/:id" element={<VehicleDetailPage />} />
      </Routes>
    </BrowserRouter>
  )
}
