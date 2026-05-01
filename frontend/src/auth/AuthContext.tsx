import React, { createContext, useContext, useMemo, useState } from 'react'

type AuthContextValue = {
  token: string | null
  setToken: (token: string | null) => void
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined)

const storageKey = 'taskmanager_token'

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [token, setTokenState] = useState<string | null>(() => {
    return localStorage.getItem(storageKey)
  })

  const setToken = (next: string | null) => {
    setTokenState(next)
    if (!next) localStorage.removeItem(storageKey)
    else localStorage.setItem(storageKey, next)
  }

  const value = useMemo<AuthContextValue>(
    () => ({
      token,
      setToken,
      logout: () => setToken(null),
    }),
    [token],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth deve ser usado dentro de AuthProvider')
  return ctx
}

