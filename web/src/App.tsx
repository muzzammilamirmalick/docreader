import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { RequireAuth } from './auth'
import NavBar from './components/NavBar'
import HistoryPage from './pages/HistoryPage'
import LoginPage from './pages/LoginPage'
import ReviewPage from './pages/ReviewPage'
import SettingsPage from './pages/SettingsPage'
import UploadPage from './pages/UploadPage'

// The chart library is large, so only load it when someone opens the spending page.
const SpendingPage = lazy(() => import('./pages/SpendingPage'))

export default function App() {
  return (
    <>
      <NavBar />
      <main>
        <Suspense fallback={<p className="page muted">Loading...</p>}>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/" element={<RequireAuth><UploadPage /></RequireAuth>} />
            <Route path="/documents" element={<RequireAuth><HistoryPage /></RequireAuth>} />
            <Route path="/documents/:id" element={<RequireAuth><ReviewPage /></RequireAuth>} />
            <Route path="/spending" element={<RequireAuth><SpendingPage /></RequireAuth>} />
            <Route path="/settings" element={<RequireAuth><SettingsPage /></RequireAuth>} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </Suspense>
      </main>
    </>
  )
}
