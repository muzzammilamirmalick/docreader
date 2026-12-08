import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../api'
import type { DocumentDetail } from '../types'
import ReviewPage from './ReviewPage'

vi.mock('../api', () => ({
  api: { getDocument: vi.fn(), updateData: vi.fn(), deleteDocument: vi.fn() },
}))

const invoice: DocumentDetail = {
  id: 3,
  fileName: 'maplewood-invoice.pdf',
  contentType: 'application/pdf',
  uploadedAt: '2026-03-15T10:00:00Z',
  hasFile: false,
  flags: [],
  data: {
    type: 'invoice',
    statement: null,
    invoice: {
      vendor: 'Maplewood Paper Co.',
      date: '2026-03-14',
      invoiceNumber: 'MW-1042',
      lineItems: [{ description: 'Printer paper', quantity: 10, unitPrice: 10, amount: 100 }],
      subtotal: 100,
      tax: 13,
      total: 113,
    },
  },
}

function renderPage() {
  render(
    <MemoryRouter initialEntries={['/documents/3']}>
      <Routes>
        <Route path="/documents/:id" element={<ReviewPage />} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('ReviewPage', () => {
  beforeEach(() => {
    vi.mocked(api.getDocument).mockResolvedValue(invoice)
    vi.mocked(api.updateData).mockReset()
  })

  it('shows the extracted fields next to the document', async () => {
    renderPage()

    expect(await screen.findByLabelText('Vendor')).toHaveValue('Maplewood Paper Co.')
    expect(screen.getByLabelText('Invoice number')).toHaveValue('MW-1042')
    expect(screen.getByLabelText('Total')).toHaveValue(113)
    expect(screen.getByRole('region', { name: 'Original document' })).toHaveTextContent('not kept')
  })

  it('says so when every check passes', async () => {
    renderPage()

    expect(await screen.findByText('All checks passed.')).toBeInTheDocument()
  })

  it('shows expected, found and difference for each flag', async () => {
    vi.mocked(api.getDocument).mockResolvedValue({
      ...invoice,
      flags: [
        { check: 'total', severity: 'error', message: 'Subtotal plus tax does not equal the total.', expected: 113, found: 131, difference: 18 },
      ],
    })
    renderPage()

    const flag = await screen.findByText('Subtotal plus tax does not equal the total.')
    const item = flag.closest('li')!
    expect(item).toHaveTextContent('Error')
    expect(item).toHaveTextContent('$113.00')
    expect(item).toHaveTextContent('$131.00')
    expect(item).toHaveTextContent('$18.00')
  })

  it('saves an edit and shows the new flags from the re-check', async () => {
    vi.mocked(api.updateData).mockImplementation(async (_id, data) => ({
      ...invoice,
      data,
      flags: [{ check: 'total', severity: 'error', message: 'Subtotal plus tax does not equal the total.', expected: 113, found: 150, difference: 37 }],
    }))
    renderPage()

    const save = await screen.findByRole('button', { name: 'Save and re-check' })
    expect(save).toBeDisabled()

    const total = screen.getByLabelText('Total')
    await userEvent.clear(total)
    await userEvent.type(total, '150')
    await userEvent.click(save)

    expect(api.updateData).toHaveBeenCalledWith(3, expect.objectContaining({
      invoice: expect.objectContaining({ total: 150 }),
    }))
    expect(await screen.findByText('Subtotal plus tax does not equal the total.')).toBeInTheDocument()
  })

  it('can add a line item', async () => {
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'Add line' }))

    expect(screen.getByLabelText('Line 2 description')).toBeInTheDocument()
  })
})
