import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import UploadPage from './UploadPage'

// These tests use the real api module and fake the network instead,
// so the error message path from server to screen is covered end to end.
function respondWith(status: number, body: unknown) {
  vi.stubGlobal('fetch', vi.fn(async () => new Response(JSON.stringify(body), { status })))
}

async function uploadPdf() {
  render(
    <MemoryRouter>
      <UploadPage />
    </MemoryRouter>,
  )
  const file = new File(['%PDF-'], 'scan.pdf', { type: 'application/pdf' })
  await userEvent.upload(screen.getByTestId('file-input'), file)
}

describe('UploadPage errors', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('shows the message the server sends when a document cannot be read', async () => {
    respondWith(422, { detail: 'We could not read this document reliably.' })

    await uploadPdf()

    expect(await screen.findByRole('alert')).toHaveTextContent('could not read this document')
  })

  it('explains the rate limit in plain words', async () => {
    respondWith(429, {})

    await uploadPdf()

    expect(await screen.findByRole('alert')).toHaveTextContent('Too many requests')
  })
})
