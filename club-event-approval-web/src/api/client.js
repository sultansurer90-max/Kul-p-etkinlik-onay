import axios from 'axios'

const TOKEN_KEY = 'kulup_etkinlik_token'
const USER_KEY = 'kulup_etkinlik_user'

export const getStoredToken = () => localStorage.getItem(TOKEN_KEY)
export const setStoredAuth = (token, user) => {
  localStorage.setItem(TOKEN_KEY, token)
  localStorage.setItem(USER_KEY, JSON.stringify(user))
}
export const getStoredUser = () => {
  try {
    const raw = localStorage.getItem(USER_KEY)
    return raw ? JSON.parse(raw) : null
  } catch {
    return null
  }
}
export const clearStoredAuth = () => {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
}

let onUnauthorizedCallback = null
export const registerUnauthorizedHandler = (cb) => {
  onUnauthorizedCallback = cb
}

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || '/api',
  headers: {
    'Content-Type': 'application/json',
  },
})

// Her isteğe otomatik JWT ekleyen request interceptor
apiClient.interceptors.request.use((config) => {
  const token = getStoredToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// Yetkisiz (401) yanıtlarını merkezi yakalayan response interceptor
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    const status = error.response?.status
    const url = error.config?.url || ''
    if (status === 401 && !url.includes('/auth/login') && !url.includes('/auth/register')) {
      clearStoredAuth()
      if (onUnauthorizedCallback) {
        onUnauthorizedCallback()
      }
    }
    return Promise.reject(error)
  }
)

export const extractApiError = (error) => {
  const data = error.response?.data
  if (!data) {
    return {
      message: error.message || 'Sunucuya bağlanılamadı. Lütfen API servisinin çalıştığını doğrulayın.',
      fieldErrors: {},
    }
  }

  const fieldErrors = {}
  if (data.errors && typeof data.errors === 'object') {
    for (const [key, value] of Object.entries(data.errors)) {
      const normalizedKey = key.charAt(0).toLowerCase() + key.slice(1)
      fieldErrors[normalizedKey] = Array.isArray(value) ? value[0] : String(value)
    }
  }

  return {
    message: data.message || 'İşlem sırasında bir hata oluştu.',
    fieldErrors,
  }
}
