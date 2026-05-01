import { useMemo } from 'react'
import './App.css'
import { AuthProvider, useAuth } from './auth/AuthContext'
import { LoginPage } from './pages/LoginPage'
import { TasksPage } from './pages/TasksPage'
import { ThemeProvider, useTheme } from './theme/ThemeContext'

function getEmailFromJwt(token: string): string | null {
  try {
    const parts = token.split('.')
    if (parts.length < 2) return null
    const payload = parts[1]
    const normalized = payload.replace(/-/g, '+').replace(/_/g, '/')
    const padded = normalized.padEnd(normalized.length + ((4 - (normalized.length % 4)) % 4), '=')
    const json = atob(padded)
    const data = JSON.parse(json) as { email?: string }
    return typeof data.email === 'string' ? data.email : null
  } catch {
    return null
  }
}

function AppInner() {
  const auth = useAuth()
  const theme = useTheme()

  const content = useMemo(() => {
    if (!auth.token) return <LoginPage />
    return <TasksPage />
  }, [auth.token])

  const userEmail = useMemo(() => {
    if (!auth.token) return null
    return getEmailFromJwt(auth.token)
  }, [auth.token])

  return (
    <div className="boardShell">
      <header className="boardTop">
        <div>
          <h1 className="boardTitle">Board</h1>
          {userEmail ? (
            <div className="boardSubtitle">{userEmail}</div>
          ) : null}
        </div>

        <div className="boardTopRight">
          <button className="boardSelect" type="button">
            This Week <span aria-hidden="true">▾</span>
          </button>
          <button
            className="boardIconBtn"
            type="button"
            onClick={theme.toggleTheme}
            title="Toggle theme"
          >
            {theme.theme === 'dark' ? '☀' : '☾'}
          </button>
          {auth.token ? (
            <button className="boardIconBtn" type="button" onClick={auth.logout} title="Logout">
              ⎋
            </button>
          ) : null}
        </div>
      </header>

      {content}
    </div>
  )
}

export default function App() {
  return (
    <ThemeProvider>
      <AuthProvider>
        <AppInner />
      </AuthProvider>
    </ThemeProvider>
  )
}
