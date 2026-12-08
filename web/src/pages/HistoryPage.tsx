import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, historyQuery } from '../api'
import { formatDate, formatMoney, typeLabels } from '../format'
import type { DocumentSummary, DocumentType, HistoryFilters } from '../types'

export default function HistoryPage() {
  const navigate = useNavigate()
  const [filters, setFilters] = useState<HistoryFilters>({ search: '', type: '', flaggedOnly: false })
  const [documents, setDocuments] = useState<DocumentSummary[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  // Wait a moment after typing so we do not send a request for every key.
  useEffect(() => {
    const timer = setTimeout(() => {
      api.listDocuments(filters).then(setDocuments).catch((err) => setError(err.message))
    }, 250)
    return () => clearTimeout(timer)
  }, [filters])

  return (
    <div className="page">
      <div className="page-header">
        <h1>History</h1>
        <a className="button-secondary" href={`/api/documents/export.csv?${historyQuery(filters)}`}>
          Export CSV
        </a>
      </div>

      <div className="filters">
        <input
          type="search"
          placeholder="Search by file, vendor, bank or invoice number"
          aria-label="Search"
          value={filters.search}
          onChange={(e) => setFilters({ ...filters, search: e.target.value })}
        />
        <select
          aria-label="Type"
          value={filters.type}
          onChange={(e) => setFilters({ ...filters, type: e.target.value as DocumentType | '' })}
        >
          <option value="">All types</option>
          <option value="invoice">Invoices</option>
          <option value="receipt">Receipts</option>
          <option value="bankStatement">Bank statements</option>
        </select>
        <label className="checkbox">
          <input
            type="checkbox"
            checked={filters.flaggedOnly}
            onChange={(e) => setFilters({ ...filters, flaggedOnly: e.target.checked })}
          />
          Only flagged
        </label>
      </div>

      {error && <p className="error">{error}</p>}
      {documents === null && !error && <p className="muted">Loading...</p>}
      {documents?.length === 0 && (
        <p className="empty-state">
          No documents yet. <Link to="/">Upload one</Link> to get started.
        </p>
      )}

      {documents && documents.length > 0 && (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>File</th>
                <th>Type</th>
                <th>Vendor or bank</th>
                <th>Date</th>
                <th className="num">Total</th>
                <th className="num">Flags</th>
                <th>Uploaded</th>
              </tr>
            </thead>
            <tbody>
              {documents.map((d) => (
                <tr key={d.id} onClick={() => navigate(`/documents/${d.id}`)} className="clickable">
                  <td>
                    <Link to={`/documents/${d.id}`} onClick={(e) => e.stopPropagation()}>{d.fileName}</Link>
                  </td>
                  <td>{typeLabels[d.type]}</td>
                  <td>{d.label}</td>
                  <td>{formatDate(d.documentDate)}</td>
                  <td className="num">{formatMoney(d.total)}</td>
                  <td className="num">
                    <span className={`count ${d.flagCount > 0 ? 'has-flags' : ''}`}>{d.flagCount}</span>
                  </td>
                  <td className="muted">{formatDate(d.uploadedAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
