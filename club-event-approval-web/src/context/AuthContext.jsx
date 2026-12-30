import { createContext, useCallback, useContext, useEffect, useState } from 'react'
import {
  apiClient,
  clearStoredAuth,
  getStoredToken,
  getStoredUser,
  registerUnauthorizedHandler,
  setStoredAuth,
} from '../api/client'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => getStoredUser())
  const [token, setToken] = useState(() => getStoredToken())
  const [loading, setLoading] = useState(() => Boolean(getStoredToken()))

  const logout = useCallback(() => {
    clearStoredAuth()
    setToken(null)
    setUser(null)
  }, [])

  useEffect(() => {
    registerUnauthorizedHandler(logout)
  }, [logout])

  useEffect(() => {
    let active = true
    const storedToken = getStoredToken()
    if (!storedToken) {
      setLoading(false)
      return
    }

    apiClient
      .get('/auth/me')
      .then((res) => {
        if (!active) return
        setUser(res.data)
        setStoredAuth(storedToken, res.data)
      })
      .catch(() => {
        if (!active) return
        logout()
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => {
      active = false
    }
  }, [logout])

  const login = useCallback(async (email, password) => {
    const res = await apiClient.post('/auth/login', { email, password })
    const { accessToken, user: profile } = res.data
    setStoredAuth(accessToken, profile)
    setToken(accessToken)
    setUser(profile)
    return profile
  }, [])

  const register = useCallback(async (payload) => {
    const res = await apiClient.post('/auth/register', payload)
    const { accessToken, user: profile } = res.data
    setStoredAuth(accessToken, profile)
    setToken(accessToken)
    setUser(profile)
    return profile
  }, [])

  return (
    <AuthContext.Provider value={{ user, token, loading, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider')
  return ctx
}
