import { toNumberOrNull } from '../format'
import type { StatementData, Transaction } from '../types'
import { CATEGORIES } from '../categories'
import { CellInput, NumberField, TextField } from './Fields'

interface Props {
  statement: StatementData
  onChange: (statement: StatementData) => void
}

export default function StatementFields({ statement, onChange }: Props) {
  function update(changes: Partial<StatementData>) {
    onChange({ ...statement, ...changes })
  }

  function updateRow(index: number, changes: Partial<Transaction>) {
    const transactions = statement.transactions.map((t, i) => (i === index ? { ...t, ...changes } : t))
    update({ transactions })
  }

  function addRow() {
    const date = statement.periodEnd ?? new Date().toISOString().slice(0, 10)
    update({ transactions: [...statement.transactions, { date, description: '', amount: 0, category: 'Other' }] })
  }

  function removeRow(index: number) {
    update({ transactions: statement.transactions.filter((_, i) => i !== index) })
  }

  return (
    <div className="form">
      <div className="field-grid">
        <TextField label="Bank" value={statement.bankName} onChange={(bankName) => update({ bankName })} />
        <TextField label="Period start" type="date" value={statement.periodStart} onChange={(v) => update({ periodStart: v || null })} />
        <TextField label="Period end" type="date" value={statement.periodEnd} onChange={(v) => update({ periodEnd: v || null })} />
        <NumberField label="Opening balance" value={statement.openingBalance} onChange={(v) => update({ openingBalance: v ?? 0 })} />
        <NumberField label="Closing balance" value={statement.closingBalance} onChange={(v) => update({ closingBalance: v ?? 0 })} />
      </div>

      <h3>Transactions</h3>
      <p className="hint">Money in is positive, money out is negative.</p>
      <table className="edit-table">
        <thead>
          <tr>
            <th>Date</th>
            <th className="col-wide">Description</th>
            <th>Category</th>
            <th className="num">Amount</th>
            <th aria-label="Actions" />
          </tr>
        </thead>
        <tbody>
          {statement.transactions.map((t, i) => (
            <tr key={i}>
              <td>
                <CellInput label={`Row ${i + 1} date`} type="date" value={t.date} onChange={(v) => updateRow(i, { date: v })} />
              </td>
              <td>
                <CellInput label={`Row ${i + 1} description`} value={t.description} onChange={(v) => updateRow(i, { description: v })} />
              </td>
              <td>
                <select
                  aria-label={`Row ${i + 1} category`}
                  value={t.category ?? 'Other'}
                  onChange={(e) => updateRow(i, { category: e.target.value })}
                >
                  {CATEGORIES.map((c) => (
                    <option key={c}>{c}</option>
                  ))}
                </select>
              </td>
              <td className="num">
                <CellInput label={`Row ${i + 1} amount`} type="number" value={t.amount} onChange={(v) => updateRow(i, { amount: toNumberOrNull(v) ?? 0 })} />
              </td>
              <td>
                <button type="button" className="button-link danger" onClick={() => removeRow(i)}>
                  Remove
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <button type="button" className="button-secondary small" onClick={addRow}>
        Add transaction
      </button>
    </div>
  )
}
