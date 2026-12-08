import { NavLink, useNavigate } from 'react-router-dom'
import { useAuth } from '../useAuth'

export default function NavBar() {
  const { email, isDemo, signOut } = useAuth()
  const navigate = useNavigate()

  async function handleSignOut() {
    await signOut()
    navigate('/login')
  }

  return (
    <header className="navbar">
      <div className="navbar-inner">
        <NavLink to="/" className="brand">
          <img src="/favicon.svg" alt="" width={22} height={22} />
          DocReader
        </NavLink>

        {email && (
          <>
            <nav className="nav-links">
              <NavLink to="/" end>Upload</NavLink>
              <NavLink to="/documents">History</NavLink>
              <NavLink to="/spending">Spending</NavLink>
              <NavLink to="/settings">Settings</NavLink>
            </nav>
            <div className="nav-user">
              {isDemo ? (
                <span className="demo-badge" title="This account and its data are deleted every night">
                  Demo account
                </span>
              ) : (
                <span className="muted">{email}</span>
              )}
              <button className="button-link" onClick={handleSignOut}>Sign out</button>
            </div>
          </>
        )}
      </div>
    </header>
  )
}
