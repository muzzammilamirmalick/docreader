import { render, screen } from '@testing-library/react'
import { useState } from 'react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthState } from '../useAuth'
import LoginPage from './LoginPage'

const tryDemo = vi.fn()

// A small stand-in for AuthProvider: starting the demo signs the visitor in.
function FakeAuth({ children }: { children: React.ReactNode }) {
  const [email, setEmail] = useState<string | null>(null)
  const value: AuthState = {
    email,
    isDemo: email !== null,
    signIn: vi.fn(),
    register: vi.fn(),
    signOut: vi.fn(),
    tryDemo: async () => {
      tryDemo()
      setEmail('visitor@demo.docreader.local')
    },
  }
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

function renderPage() {
  render(
    <FakeAuth>
      <MemoryRouter initialEntries={['/login']}>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/documents" element={<p>History page</p>} />
        </Routes>
      </MemoryRouter>
    </FakeAuth>,
  )
}

describe('LoginPage', () => {
  it('shows what the app does, screenshots and the tech stack', () => {
    renderPage()

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Catch numbers that do not add up')
    expect(screen.getAllByRole('img')).toHaveLength(3)
    expect(screen.getByLabelText('Tech stack')).toHaveTextContent('ASP.NET Core')
  })

  it('starts the demo without a sign up and opens the history', async () => {
    renderPage()

    await userEvent.click(screen.getByRole('button', { name: 'Try the demo' }))

    expect(tryDemo).toHaveBeenCalled()
    expect(await screen.findByText('History page')).toBeInTheDocument()
  })
})
