import { useEffect, useState, type ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { api } from './api'
import { AuthContext, useAuth } from './useAuth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [email, setEmail] = useState<string | null | undefined>(undefined)
  const [isDemo, setIsDemo] = useState(false)

  // Ask the server once whether the login cookie is still valid.
  useEffect(() => {
    api
      .me()
      .then((me) => {
        setEmail(me.email)
        setIsDemo(me.isDemo)
      })
      .catch(() => setEmail(null))
  }, [])

  async function signIn(newEmail: string, password: string) {
    await api.login(newEmail, password)
    setEmail(newEmail)
    setIsDemo(false)
  }

  // The server makes a fresh demo account with sample data and signs us in.
  async function tryDemo() {
    const demo = await api.startDemo()
    setEmail(demo.email)
    setIsDemo(true)
  }

  async function register(newEmail: string, password: string) {
    await api.register(newEmail, password)
    await signIn(newEmail, password)
  }

  async function signOut() {
    await api.logout()
    setEmail(null)
    setIsDemo(false)
  }

  return (
    <AuthContext.Provider value={{ email, isDemo, signIn, register, tryDemo, signOut }}>{children}</AuthContext.Provider>
  )
}

export function RequireAuth({ children }: { children: ReactNode }) {
  const { email } = useAuth()
  if (email === undefined) return <p className="muted page">Loading...</p>
  if (email === null) return <Navigate to="/login" replace />
  return children
}
