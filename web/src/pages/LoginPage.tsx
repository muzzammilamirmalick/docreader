import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { ApiError } from '../api'
import { useAuth } from '../useAuth'

export default function LoginPage() {
  const { email: signedInAs, signIn, register } = useAuth()
  const navigate = useNavigate()
  const [mode, setMode] = useState<'signIn' | 'register'>('signIn')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  if (signedInAs) return <Navigate to="/" replace />

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      if (mode === 'signIn') await signIn(email, password)
      else await register(email, password)
      navigate('/')
    } catch (err) {
      if (err instanceof ApiError && err.status === 401) setError('Email or password is wrong.')
      else setError(err instanceof Error ? err.message : 'Something went wrong.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="page login">
      <div className="card">
        <h1>{mode === 'signIn' ? 'Sign in' : 'Create an account'}</h1>
        <p className="muted">Read invoices, receipts and bank statements, and catch numbers that do not add up.</p>

        <form className="form" onSubmit={submit}>
          <label className="field">
            <span>Email</span>
            <input type="email" required autoComplete="email" value={email} onChange={(e) => setEmail(e.target.value)} />
          </label>
          <label className="field">
            <span>Password</span>
            <input
              type="password"
              required
              minLength={8}
              autoComplete={mode === 'signIn' ? 'current-password' : 'new-password'}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </label>
          {mode === 'register' && (
            <p className="hint">At least 8 characters with an upper case letter, a number and a symbol.</p>
          )}
          {error && <p className="error" role="alert">{error}</p>}
          <button className="button" disabled={busy}>
            {mode === 'signIn' ? 'Sign in' : 'Create account'}
          </button>
        </form>

        <button className="button-link" onClick={() => setMode(mode === 'signIn' ? 'register' : 'signIn')}>
          {mode === 'signIn' ? 'New here? Create an account' : 'Already have an account? Sign in'}
        </button>
      </div>
    </div>
  )
}
