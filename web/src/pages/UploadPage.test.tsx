import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../api'
import UploadPage from './UploadPage'

vi.mock('../api', () => ({
  api: { uploadDocument: vi.fn(), listSamples: vi.fn(), fetchSample: vi.fn() },
}))

// jsdom does not create object URLs, so give it a simple one.
URL.createObjectURL = vi.fn(() => 'blob:test')

function renderPage() {
  render(
    <MemoryRouter initialEntries={['/']}>
      <Routes>
        <Route path="/" element={<UploadPage />} />
        <Route path="/documents/:id" element={<p>Review page</p>} />
      </Routes>
    </MemoryRouter>,
  )
}

function makeFile(name: string, type: string, size = 1000) {
  const file = new File(['x'], name, { type })
  Object.defineProperty(file, 'size', { value: size })
  return file
}

describe('UploadPage', () => {
  beforeEach(() => {
    vi.mocked(api.uploadDocument).mockReset()
    vi.mocked(api.listSamples).mockResolvedValue([
      { fileName: 'bluefin-cafe-receipt.png', description: 'Clean cafe receipt (image).' },
    ])
  })

  it('uploads a PDF and opens the review screen', async () => {
    vi.mocked(api.uploadDocument).mockResolvedValue({ id: 7 } as never)
    renderPage()

    await userEvent.upload(screen.getByTestId('file-input'), makeFile('invoice.pdf', 'application/pdf'))

    expect(api.uploadDocument).toHaveBeenCalledWith(expect.any(File), false)
    expect(await screen.findByText('Review page')).toBeInTheDocument()
  })

  it('sends the keep file choice', async () => {
    vi.mocked(api.uploadDocument).mockResolvedValue({ id: 1 } as never)
    renderPage()

    await userEvent.click(screen.getByLabelText(/keep the original file/i))
    await userEvent.upload(screen.getByTestId('file-input'), makeFile('receipt.png', 'image/png'))

    expect(api.uploadDocument).toHaveBeenCalledWith(expect.any(File), true)
  })

  it('rejects files that are not PDF, PNG or JPG', async () => {
    renderPage()

    await userEvent.upload(screen.getByTestId('file-input'), makeFile('notes.txt', 'text/plain'), {
      applyAccept: false,
    })

    expect(screen.getByRole('alert')).toHaveTextContent('Only PDF, PNG and JPG')
    expect(api.uploadDocument).not.toHaveBeenCalled()
  })

  it('rejects files over 10 MB', async () => {
    renderPage()

    await userEvent.upload(screen.getByTestId('file-input'), makeFile('big.pdf', 'application/pdf', 11 * 1024 * 1024))

    expect(screen.getByRole('alert')).toHaveTextContent('larger than 10 MB')
    expect(api.uploadDocument).not.toHaveBeenCalled()
  })

  it('uploads a sample with one click', async () => {
    vi.mocked(api.fetchSample).mockResolvedValue(makeFile('bluefin-cafe-receipt.png', 'image/png'))
    vi.mocked(api.uploadDocument).mockResolvedValue({ id: 9 } as never)
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'bluefin-cafe-receipt.png' }))

    expect(api.fetchSample).toHaveBeenCalledWith('bluefin-cafe-receipt.png')
    expect(await screen.findByText('Review page')).toBeInTheDocument()
  })
})
