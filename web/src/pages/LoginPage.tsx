import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { ApiError } from '../api'
import { useAuth } from '../useAuth'

const SCREENSHOTS = [
  { src: '/screenshots/review.png', caption: 'Original next to the extracted fields, with flags' },
  { src: '/screenshots/history.png', caption: 'Every document, searchable, with flag counts' },
  { src: '/screenshots/spending.png', caption: 'Spending by category from bank statements' },
]

const STACK = ['ASP.NET Core', 'C#', 'EF Core', 'Azure SQL', 'Claude API', 'PdfPig', 'React', 'TypeScript', 'xUnit', 'Vitest']

export default function LoginPage() {
  const { email: signedInAs, isDemo, signIn, register, tryDemo } = useAuth()
  const navigate = useNavigate()
  const [mode, setMode] = useState<'signIn' | 'register'>('signIn')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [demoError, setDemoError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  // Demo visitors land on the history, where the sample data is easiest to see.
  if (signedInAs) return <Navigate to={isDemo ? '/documents' : '/'} replace />

  async function startDemo() {
    setBusy(true)
    setDemoError(null)
    try {
      await tryDemo()
    } catch (err) {
      setDemoError(err instanceof Error ? err.message : 'Could not start the demo.')
      setBusy(false)
    }
  }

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
    <div className="landing">
      <section className="hero">
        <h1>Read financial documents. Catch numbers that do not add up.</h1>
        <p className="hero-text">
          DocReader turns invoices, receipts and bank statements into clean data, then flags totals,
          taxes and balances that do not match.
        </p>
        <button className="button button-large" onClick={startDemo} disabled={busy}>
          Try the demo
        </button>
        <p className="muted">No sign up. Sample data is ready to explore, and demo data is reset every night.</p>
        {demoError && <p className="error" role="alert">{demoError}</p>}
      </section>

      <section className="shots" aria-label="Screenshots">
        {SCREENSHOTS.map((shot) => (
          <figure key={shot.src}>
            <img src={shot.src} alt={shot.caption} loading="lazy" />
            <figcaption>{shot.caption}</figcaption>
          </figure>
        ))}
      </section>

      <section className="stack" aria-label="Tech stack">
        {STACK.map((tech) => (
          <span key={tech} className="chip">{tech}</span>
        ))}
      </section>

      <section className="page login">
        <div className="card">
          <h2>{mode === 'signIn' ? 'Sign in' : 'Create an account'}</h2>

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
      </section>
    </div>
  )
}
