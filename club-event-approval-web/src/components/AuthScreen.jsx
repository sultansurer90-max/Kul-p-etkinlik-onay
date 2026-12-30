import { useState } from 'react'
import {
  CalendarCheck2,
  AlertCircle,
  MessageSquareText,
  ShieldCheck,
  Radio,
  ArrowRight,
} from 'lucide-react'
import { useAuth } from '../context/AuthContext'
import { extractApiError } from '../api/client'
import { DEMO_ACCOUNTS } from '../constants/domain'

export function AuthScreen() {
  const { login, register } = useAuth()
  const [mode, setMode] = useState('login')
  const [submitting, setSubmitting] = useState(false)
  const [errorMsg, setErrorMsg] = useState('')
  const [fieldErrors, setFieldErrors] = useState({})

  const [loginForm, setLoginForm] = useState({ email: '', password: '' })
  const [regForm, setRegForm] = useState({
    fullName: '',
    email: '',
    password: '',
    clubName: '',
    studentNumber: '',
    department: '',
  })

  const switchMode = (nextMode) => {
    setMode(nextMode)
    setErrorMsg('')
    setFieldErrors({})
  }

  const handleLogin = async (e) => {
    e.preventDefault()
    setErrorMsg('')
    setFieldErrors({})
    setSubmitting(true)
    try {
      await login(loginForm.email.trim(), loginForm.password)
    } catch (err) {
      const parsed = extractApiError(err)
      setErrorMsg(parsed.message)
      setFieldErrors(parsed.fieldErrors)
    } finally {
      setSubmitting(false)
    }
  }

  const handleRegister = async (e) => {
    e.preventDefault()
    setErrorMsg('')
    setFieldErrors({})
    setSubmitting(true)
    try {
      await register({
        fullName: regForm.fullName.trim(),
        email: regForm.email.trim(),
        password: regForm.password,
        clubName: regForm.clubName.trim(),
        studentNumber: regForm.studentNumber.trim() || null,
        department: regForm.department.trim() || null,
      })
    } catch (err) {
      const parsed = extractApiError(err)
      setErrorMsg(parsed.message)
      setFieldErrors(parsed.fieldErrors)
    } finally {
      setSubmitting(false)
    }
  }

  const handleDemoFill = async (account) => {
    setMode('login')
    setErrorMsg('')
    setFieldErrors({})
    setLoginForm({ email: account.email, password: account.password })
    setSubmitting(true)
    try {
      await login(account.email, account.password)
    } catch (err) {
      const parsed = extractApiError(err)
      setErrorMsg(parsed.message)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <section className="auth-hero">
        <div className="auth-brand">
          <div className="brand-mark">
            <CalendarCheck2 size={21} />
          </div>
          <div>
            <span className="brand-title">KulüpEtkinlik</span>
            <span className="brand-subtitle">Öğrenci Kulüpleri Etkinlik Onay Portalı</span>
          </div>
        </div>

        <div>
          <h1>Kulüp etkinlik başvurularını tek platformda yönetin.</h1>
          <p className="lead">
            Öğrenci kulüpleri etkinlik planlarını ve salon taleplerini gönderir; akademik danışmanlar ve
            SKS yetkilileri revizyon isteyerek onay, ret ve canlı yazışma sürecini yürütür.
          </p>

          <ul className="auth-features">
            <li>
              <div className="auth-feature-icon"><ShieldCheck size={16} /></div>
              <span>Mekan çakışma kontrolü ve 25.000 TL bütçe eşiği ile otomatik SKS onay kuralı</span>
            </li>
            <li>
              <div className="auth-feature-icon"><MessageSquareText size={16} /></div>
              <span>Her başvuru altında revizyon geçmişi ve rol bazlı inceleme yazışmaları</span>
            </li>
            <li>
              <div className="auth-feature-icon"><Radio size={16} /></div>
              <span>SignalR altyapısıyla sayfayı yenilemeden anlık durum ve mesaj bildirimleri</span>
            </li>
          </ul>
        </div>

        <div className="auth-hero-footer">
          AYZ201 Web Servisleri ve API Dönem Projesi · .NET 10 · PostgreSQL · SignalR · React
        </div>
      </section>

      <section className="auth-panel">
        <div className="auth-card">
          <div className="auth-tabs" role="tablist">
            <button
              id="tab-login"
              type="button"
              role="tab"
              aria-selected={mode === 'login'}
              className={`auth-tab ${mode === 'login' ? 'active' : ''}`}
              onClick={() => switchMode('login')}
            >
              Giriş Yap
            </button>
            <button
              id="tab-register"
              type="button"
              role="tab"
              aria-selected={mode === 'register'}
              className={`auth-tab ${mode === 'register' ? 'active' : ''}`}
              onClick={() => switchMode('register')}
            >
              Kulüp Kaydı
            </button>
          </div>

          {errorMsg && (
            <div className="alert alert-error" role="alert">
              <AlertCircle size={17} />
              <span>{errorMsg}</span>
            </div>
          )}

          {mode === 'login' ? (
            <form onSubmit={handleLogin} noValidate>
              <div className="form-group" style={{ marginBottom: 14 }}>
                <label className="form-label" htmlFor="login-email">E-posta Adresi</label>
                <input
                  id="login-email"
                  type="email"
                  className={`input ${fieldErrors.email ? 'error' : ''}`}
                  placeholder="ornek@uni.edu.tr"
                  value={loginForm.email}
                  onChange={(e) => setLoginForm({ ...loginForm, email: e.target.value })}
                  required
                />
                {fieldErrors.email && <span className="field-error">{fieldErrors.email}</span>}
              </div>

              <div className="form-group" style={{ marginBottom: 18 }}>
                <label className="form-label" htmlFor="login-password">Şifre</label>
                <input
                  id="login-password"
                  type="password"
                  className={`input ${fieldErrors.password ? 'error' : ''}`}
                  placeholder="••••••"
                  value={loginForm.password}
                  onChange={(e) => setLoginForm({ ...loginForm, password: e.target.value })}
                  required
                />
                {fieldErrors.password && <span className="field-error">{fieldErrors.password}</span>}
              </div>

              <button id="btn-login-submit" type="submit" className="btn btn-primary btn-block" disabled={submitting}>
                {submitting ? <span className="spinner spinner-sm" /> : null}
                Giriş Yap
                <ArrowRight size={16} />
              </button>
            </form>
          ) : (
            <form onSubmit={handleRegister} noValidate>
              <div className="form-group" style={{ marginBottom: 12 }}>
                <label className="form-label" htmlFor="reg-fullname">Ad Soyad</label>
                <input
                  id="reg-fullname"
                  type="text"
                  className={`input ${fieldErrors.fullName ? 'error' : ''}`}
                  placeholder="Örn. Deniz Aydın"
                  value={regForm.fullName}
                  onChange={(e) => setRegForm({ ...regForm, fullName: e.target.value })}
                  required
                />
                {fieldErrors.fullName && <span className="field-error">{fieldErrors.fullName}</span>}
              </div>

              <div className="form-group" style={{ marginBottom: 12 }}>
                <label className="form-label" htmlFor="reg-club">Öğrenci Kulübü Adı</label>
                <input
                  id="reg-club"
                  type="text"
                  className={`input ${fieldErrors.clubName ? 'error' : ''}`}
                  placeholder="Örn. Robotik ve Otomasyon Kulübü"
                  value={regForm.clubName}
                  onChange={(e) => setRegForm({ ...regForm, clubName: e.target.value })}
                  required
                />
                {fieldErrors.clubName && <span className="field-error">{fieldErrors.clubName}</span>}
              </div>

              <div className="form-grid" style={{ gap: 10, marginBottom: 12 }}>
                <div className="form-group">
                  <label className="form-label" htmlFor="reg-student-no">Öğrenci No</label>
                  <input
                    id="reg-student-no"
                    type="text"
                    className={`input ${fieldErrors.studentNumber ? 'error' : ''}`}
                    placeholder="2024101234"
                    value={regForm.studentNumber}
                    onChange={(e) => setRegForm({ ...regForm, studentNumber: e.target.value })}
                  />
                  {fieldErrors.studentNumber && <span className="field-error">{fieldErrors.studentNumber}</span>}
                </div>
                <div className="form-group">
                  <label className="form-label" htmlFor="reg-department">Bölüm</label>
                  <input
                    id="reg-department"
                    type="text"
                    className={`input ${fieldErrors.department ? 'error' : ''}`}
                    placeholder="Yazılım Müh."
                    value={regForm.department}
                    onChange={(e) => setRegForm({ ...regForm, department: e.target.value })}
                  />
                </div>
              </div>

              <div className="form-group" style={{ marginBottom: 12 }}>
                <label className="form-label" htmlFor="reg-email">E-posta Adresi</label>
                <input
                  id="reg-email"
                  type="email"
                  className={`input ${fieldErrors.email ? 'error' : ''}`}
                  placeholder="deniz.aydin@uni.edu.tr"
                  value={regForm.email}
                  onChange={(e) => setRegForm({ ...regForm, email: e.target.value })}
                  required
                />
                {fieldErrors.email && <span className="field-error">{fieldErrors.email}</span>}
              </div>

              <div className="form-group" style={{ marginBottom: 16 }}>
                <label className="form-label" htmlFor="reg-password">Şifre</label>
                <input
                  id="reg-password"
                  type="password"
                  className={`input ${fieldErrors.password ? 'error' : ''}`}
                  placeholder="En az 6 karakter, harf ve rakam"
                  value={regForm.password}
                  onChange={(e) => setRegForm({ ...regForm, password: e.target.value })}
                  required
                />
                {fieldErrors.password && <span className="field-error">{fieldErrors.password}</span>}
              </div>

              <p className="form-hint" style={{ marginBottom: 14 }}>
                Yeni kayıtlar otomatik olarak <strong>Kulüp Temsilcisi</strong> rolüyle açılır.
              </p>

              <button id="btn-register-submit" type="submit" className="btn btn-primary btn-block" disabled={submitting}>
                {submitting ? <span className="spinner spinner-sm" /> : null}
                Hesap Oluştur
              </button>
            </form>
          )}

          <div className="demo-box">
            <div className="demo-title">Hızlı Demo Girişi (Seed Hesaplar)</div>
            <div className="demo-grid">
              {DEMO_ACCOUNTS.map((acc) => (
                <button
                  key={acc.email}
                  type="button"
                  className="demo-btn"
                  disabled={submitting}
                  onClick={() => handleDemoFill(acc)}
                >
                  <strong>{acc.role}</strong>
                  <span>{acc.name} · {acc.club}</span>
                </button>
              ))}
            </div>
          </div>
        </div>
      </section>
    </div>
  )
}
