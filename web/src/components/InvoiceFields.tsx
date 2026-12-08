import { toNumberOrNull } from '../format'
import type { InvoiceData, LineItem } from '../types'
import { CellInput, NumberField, TextField } from './Fields'

interface Props {
  invoice: InvoiceData
  onChange: (invoice: InvoiceData) => void
}

export default function InvoiceFields({ invoice, onChange }: Props) {
  function update(changes: Partial<InvoiceData>) {
    onChange({ ...invoice, ...changes })
  }

  function updateItem(index: number, changes: Partial<LineItem>) {
    const lineItems = invoice.lineItems.map((item, i) => (i === index ? { ...item, ...changes } : item))
    update({ lineItems })
  }

  function addItem() {
    update({ lineItems: [...invoice.lineItems, { description: '', quantity: null, unitPrice: null, amount: 0 }] })
  }

  function removeItem(index: number) {
    update({ lineItems: invoice.lineItems.filter((_, i) => i !== index) })
  }

  return (
    <div className="form">
      <div className="field-grid">
        <TextField label="Vendor" value={invoice.vendor} onChange={(vendor) => update({ vendor })} />
        <TextField label="Invoice number" value={invoice.invoiceNumber} onChange={(v) => update({ invoiceNumber: v || null })} />
        <TextField label="Date" type="date" value={invoice.date} onChange={(v) => update({ date: v || null })} />
      </div>

      <h3>Line items</h3>
      <table className="edit-table">
        <thead>
          <tr>
            <th className="col-wide">Description</th>
            <th className="num col-small">Qty</th>
            <th className="num">Unit price</th>
            <th className="num">Amount</th>
            <th aria-label="Actions" />
          </tr>
        </thead>
        <tbody>
          {invoice.lineItems.map((item, i) => (
            <tr key={i}>
              <td>
                <CellInput label={`Line ${i + 1} description`} value={item.description} onChange={(v) => updateItem(i, { description: v })} />
              </td>
              <td className="num">
                <CellInput label={`Line ${i + 1} quantity`} type="number" value={item.quantity} onChange={(v) => updateItem(i, { quantity: toNumberOrNull(v) })} />
              </td>
              <td className="num">
                <CellInput label={`Line ${i + 1} unit price`} type="number" value={item.unitPrice} onChange={(v) => updateItem(i, { unitPrice: toNumberOrNull(v) })} />
              </td>
              <td className="num">
                <CellInput label={`Line ${i + 1} amount`} type="number" value={item.amount} onChange={(v) => updateItem(i, { amount: toNumberOrNull(v) ?? 0 })} />
              </td>
              <td>
                <button type="button" className="button-link danger" onClick={() => removeItem(i)}>
                  Remove
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <button type="button" className="button-secondary small" onClick={addItem}>
        Add line
      </button>

      <div className="field-grid totals">
        <NumberField label="Subtotal" value={invoice.subtotal} onChange={(subtotal) => update({ subtotal })} />
        <NumberField label="Tax" value={invoice.tax} onChange={(tax) => update({ tax })} />
        <NumberField label="Total" value={invoice.total} onChange={(total) => update({ total })} />
      </div>
    </div>
  )
}
