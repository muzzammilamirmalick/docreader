import { useEffect, useState, type ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { api } from './api'
import { AuthContext, useAuth } from './useAuth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [email, setEmail] = useState<string | null | undefined>(undefined)

  // Ask the server once whether the login cookie is still valid.
  useEffect(() => {
    api.me().then((me) => setEmail(me.email)).catch(() => setEmail(null))
  }, [])

  async function signIn(newEmail: string, password: string) {
    await api.login(newEmail, password)
    setEmail(newEmail)
  }

  async function register(newEmail: string, password: string) {
    await api.register(newEmail, password)
    await signIn(newEmail, password)
  }

  async function signOut() {
    await api.logout()
    setEmail(null)
  }

  return (
    <AuthContext.Provider value={{ email, signIn, register, signOut }}>{children}</AuthContext.Provider>
  )
}

export function RequireAuth({ children }: { children: ReactNode }) {
  const { email } = useAuth()
  if (email === undefined) return <p className="muted page">Loading...</p>
  if (email === null) return <Navigate to="/login" replace />
  return children
}
