import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { login } from '../lib/api'

export function LoginPage() {
  const auth = useAuth()
  const [email, setEmail] = useState('demo@demo.com')
  const [password, setPassword] = useState('Demo123!')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const onSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setError(null)
    setLoading(true)
    try {
      const token = await login(email, password)
      auth.setToken(token)
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
    } finally {
      setLoading(false)
    }
  }

  return (
    <div
      style={{
        minHeight: 'calc(100svh - 120px)',
        display: 'grid',
        placeItems: 'center',
        padding: '18px 0',
      }}
    >
      <div className="formCard" style={{ maxWidth: 460, width: '100%' }}>
        <h2 style={{ marginBottom: 6 }}>Sign in</h2>
        <p style={{ color: 'var(--muted)', marginBottom: 14 }}>
          Use the seeded demo credentials to access the board.
        </p>

        <form onSubmit={onSubmit}>
          <div className="field">
            <div className="fieldLabel">Email</div>
            <input
              className="input"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              autoComplete="email"
            />
          </div>

          <div className="field">
            <div className="fieldLabel">Password</div>
            <input
              className="input"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              type="password"
              autoComplete="current-password"
            />
          </div>

          {error ? <div className="errorBox">{error}</div> : null}

          <div style={{ display: 'flex', gap: 10, marginTop: 12 }}>
            <button className="button buttonPrimary" type="submit" disabled={loading}>
              {loading ? 'Signing in…' : 'Sign in'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}

