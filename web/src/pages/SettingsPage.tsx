import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../api'
import { toNumberOrNull } from '../format'

export default function SettingsPage() {
  const [limit, setLimit] = useState('')
  const [message, setMessage] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    api.getSettings().then((s) => setLimit(String(s.transactionLimit)))
  }, [])

  async function save(event: FormEvent) {
    event.preventDefault()
    setMessage(null)
    setError(null)

    const value = toNumberOrNull(limit)
    if (value === null || value <= 0) {
      setError('Enter an amount greater than zero.')
      return
    }

    try {
      await api.saveSettings(value)
      setMessage('Saved. New uploads and re-checks will use this limit.')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not save.')
    }
  }

  return (
    <div className="page narrow">
      <h1>Settings</h1>
      <form className="card form" onSubmit={save}>
        <label className="field">
          <span>Large transaction limit (CAD)</span>
          <input type="number" min="1" step="0.01" value={limit} onChange={(e) => setLimit(e.target.value)} />
        </label>
        <p className="hint">Any single transaction or invoice total above this amount gets a warning.</p>
        <button className="button">Save</button>
        {message && <p className="success" role="status">{message}</p>}
        {error && <p className="error" role="alert">{error}</p>}
      </form>
    </div>
  )
}
