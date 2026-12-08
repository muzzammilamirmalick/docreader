import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api } from '../api'
import DocumentViewer from '../components/DocumentViewer'
import FlagList from '../components/FlagList'
import InvoiceFields from '../components/InvoiceFields'
import StatementFields from '../components/StatementFields'
import { typeLabels } from '../format'
import type { DocumentData, DocumentDetail } from '../types'

export default function ReviewPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const [document, setDocument] = useState<DocumentDetail | null>(null)
  const [draft, setDraft] = useState<DocumentData | null>(null)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    api
      .getDocument(id)
      .then((loaded) => {
        setDocument(loaded)
        setDraft(loaded.data)
      })
      .catch((err) => setError(err.message))
  }, [id])

  // Saves the edits, and the server runs every check again on the new values.
  async function save() {
    if (!draft) return
    setSaving(true)
    setError(null)
    try {
      const updated = await api.updateData(id, draft)
      setDocument(updated)
      setDraft(updated.data)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not save.')
    } finally {
      setSaving(false)
    }
  }

  async function remove() {
    if (!window.confirm('Delete this document and its extracted data?')) return
    await api.deleteDocument(id)
    navigate('/documents')
  }

  if (error && !document) return <p className="page error">{error}</p>
  if (!document || !draft) return <p className="page muted">Loading...</p>

  const changed = JSON.stringify(draft) !== JSON.stringify(document.data)

  return (
    <div className="page wide">
      <div className="page-header">
        <div>
          <p className="eyebrow">{typeLabels[draft.type]}</p>
          <h1>{document.fileName}</h1>
        </div>
        <div className="actions">
          <a className="button-secondary" href={`/api/documents/${id}/export.csv`}>Export CSV</a>
          {draft.statement && <Link className="button-secondary" to={`/spending?documentId=${id}`}>Spending</Link>}
          <button className="button-link danger" onClick={remove}>Delete</button>
        </div>
      </div>

      <div className="review">
        <section className="review-left" aria-label="Original document">
          <DocumentViewer document={document} />
        </section>

        <section className="review-right" aria-label="Extracted fields">
          <FlagList flags={document.flags} />

          <div className="card">
            {draft.invoice && (
              <InvoiceFields invoice={draft.invoice} onChange={(invoice) => setDraft({ ...draft, invoice })} />
            )}
            {draft.statement && (
              <StatementFields statement={draft.statement} onChange={(statement) => setDraft({ ...draft, statement })} />
            )}
          </div>

          <div className="save-bar">
            {error && <p className="error" role="alert">{error}</p>}
            <button className="button" onClick={save} disabled={!changed || saving}>
              {saving ? 'Checking...' : 'Save and re-check'}
            </button>
            {changed && !saving && <span className="muted">You have unsaved changes.</span>}
          </div>
        </section>
      </div>
    </div>
  )
}
