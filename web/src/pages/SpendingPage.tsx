import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../api'
import SpendingChart from '../components/SpendingChart'
import { formatDate, formatMoney } from '../format'
import type { DocumentSummary, SpendingItem } from '../types'

// Small but real amounts show as "<1%" instead of a misleading "0%".
function sharePercent(part: number, whole: number): string {
  const percent = Math.round((part / whole) * 100)
  return percent === 0 && part > 0 ? '<1%' : `${percent}%`
}

export default function SpendingPage() {
  const [params, setParams] = useSearchParams()
  const selectedId = params.get('documentId') ?? ''
  const [statements, setStatements] = useState<DocumentSummary[]>([])
  const [items, setItems] = useState<SpendingItem[] | null>(null)

  useEffect(() => {
    api.listDocuments({ search: '', type: 'bankStatement', flaggedOnly: false }).then(setStatements)
  }, [])

  useEffect(() => {
    api.getSpending(selectedId ? Number(selectedId) : undefined).then(setItems)
  }, [selectedId])

  const total = items?.reduce((sum, item) => sum + item.total, 0) ?? 0

  return (
    <div className="page">
      <div className="page-header">
        <h1>Spending</h1>
        <select
          aria-label="Statement"
          value={selectedId}
          onChange={(e) => setParams(e.target.value ? { documentId: e.target.value } : {})}
        >
          <option value="">All statements</option>
          {statements.map((s) => (
            <option key={s.id} value={s.id}>
              {s.label} ({formatDate(s.documentDate)})
            </option>
          ))}
        </select>
      </div>

      {items?.length === 0 && (
        <p className="empty-state">
          No spending to show yet. <Link to="/">Upload a bank statement</Link> to see it by category.
        </p>
      )}

      {items && items.length > 0 && (
        <div className="spending">
          <div className="card">
            <p className="eyebrow">Money out</p>
            <p className="hero-number">{formatMoney(total)}</p>
            <SpendingChart items={items} />
          </div>

          <div className="card">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Category</th>
                  <th className="num">Spent</th>
                  <th className="num">Share</th>
                </tr>
              </thead>
              <tbody>
                {items.map((item) => (
                  <tr key={item.category}>
                    <td>{item.category}</td>
                    <td className="num">{formatMoney(item.total)}</td>
                    <td className="num muted">{sharePercent(item.total, total)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            <p className="hint">
              Categories come from simple keyword rules first. Only descriptions that no rule matches are
              sent to the model.
            </p>
          </div>
        </div>
      )}
    </div>
  )
}
