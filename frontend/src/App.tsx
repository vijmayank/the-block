import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { InventoryPage } from './pages/InventoryPage'

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<InventoryPage />} />
        <Route path="/vehicles/:id" element={<div>Detail coming in Phase 5</div>} />
      </Routes>
    </BrowserRouter>
  )
}
