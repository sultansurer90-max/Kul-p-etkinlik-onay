import { useCallback, useEffect, useRef, useState } from 'react'
import { CalendarCheck2, ListChecks, PlusCircle, LogOut, Bell, BookOpen } from 'lucide-react'
import { useAuth } from './context/AuthContext'
import { createEventHubConnection } from './api/signalr'
import { getInitials } from './constants/domain'
import { AuthScreen } from './components/AuthScreen'
import { ApplicationList } from './components/ApplicationList'
import { ApplicationForm } from './components/ApplicationForm'
import { ApplicationDetail } from './components/ApplicationDetail'

export default function App() {
  const { user, token, loading, logout } = useAuth()
  const [view, setView] = useState('list') // 'list' | 'create' | 'edit' | 'detail'
  const [selectedId, setSelectedId] = useState(null)
  const [editingApp, setEditingApp] = useState(null)
  const [signalRConnected, setSignalRConnected] = useState(false)
  const [refreshSignal, setRefreshSignal] = useState(0)
  const [toasts, setToasts] = useState([])
  const hubRef = useRef(null)
  const [hubInstance, setHubInstance] = useState(null)

  const pushToast = useCallback((message, type = 'info') => {
    const id = `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`
    setToasts((prev) => [...prev.slice(-3), { id, message, type }])
    setTimeout(() => {
      setToasts((prev) => prev.filter((t) => t.id !== id))
    }, 4500)
  }, [])

  // Kullanıcı çıkış yaptığında veya hesap değiştiğinde önceki görünümü sıfırla
  useEffect(() => {
    setView('list')
    setSelectedId(null)
    setEditingApp(null)
  }, [user?.id])

  // Oturum açıkken SignalR Hub bağlantısını başlat ve dashboard grubuna katıl
  useEffect(() => {
    if (!token || !user) {
      if (hubRef.current) {
        hubRef.current.stop().catch(() => {})
        hubRef.current = null
      }
      setHubInstance(null)
      setSignalRConnected(false)
      return
    }

    const connection = createEventHubConnection()
    hubRef.current = connection
    setHubInstance(connection)

    connection.on('ApplicationCreated', (summary) => {
      setRefreshSignal((s) => s + 1)
      pushToast(`Yeni başvuru: ${summary.applicationCode} — ${summary.title}`, 'info')
    })

    connection.on('StatusChanged', (payload) => {
      setRefreshSignal((s) => s + 1)
      pushToast(`${payload.applicationCode} durumu değişti: ${payload.newStatusLabel}`, 'warning')
    })

    connection.on('ApplicationUpdated', (detail) => {
      setRefreshSignal((s) => s + 1)
      pushToast(`${detail.applicationCode} revizyonu güncellenip gönderildi.`, 'info')
    })

    connection.onreconnected(() => {
      setSignalRConnected(true)
      connection.invoke('JoinDashboard').catch(() => {})
    })

    connection.onreconnecting(() => setSignalRConnected(false))
    connection.onclose(() => setSignalRConnected(false))

    connection
      .start()
      .then(() => {
        setSignalRConnected(true)
        return connection.invoke('JoinDashboard')
      })
      .catch(() => {
        setSignalRConnected(false)
      })

    return () => {
      connection.stop().catch(() => {})
    }
  }, [token, user, pushToast])

  const handleLogout = useCallback(() => {
    setView('list')
    setSelectedId(null)
    setEditingApp(null)
    logout()
  }, [logout])

  if (loading) {
    return (
      <div className="app-loading">
        <div className="spinner" />
        <span>Oturum kontrol ediliyor...</span>
      </div>
    )
  }

  if (!user) {
    return <AuthScreen />
  }

  const openDetail = (id) => {
    setSelectedId(id)
    setEditingApp(null)
    setView('detail')
  }

  const openList = () => {
    setSelectedId(null)
    setEditingApp(null)
    setView('list')
    setRefreshSignal((s) => s + 1)
  }

  const openCreate = () => {
    setEditingApp(null)
    setView('create')
  }

  const openEditRevision = (appDetail) => {
    setEditingApp(appDetail)
    setView('edit')
  }

  const handleFormSuccess = (saved, wasEdit) => {
    pushToast(
      wasEdit
        ? `${saved.applicationCode} revizyonu gönderildi.`
        : `${saved.applicationCode} başvurusu oluşturuldu.`,
      'success'
    )
    setSelectedId(saved.id)
    setEditingApp(null)
    setView('detail')
  }

  const isClubRep = user.role === 'ClubRepresentative'

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="topbar-inner">
          <button type="button" className="brand" onClick={openList}>
            <div className="brand-mark">
              <CalendarCheck2 size={20} />
            </div>
            <div>
              <span className="brand-title">KulüpEtkinlik</span>
              <span className="brand-subtitle">Öğrenci Kulübü Etkinlik Onay Sistemi</span>
            </div>
          </button>

          <nav className="topbar-nav" aria-label="Ana menü">
            <button
              type="button"
              className={`nav-link ${view === 'list' || view === 'detail' ? 'active' : ''}`}
              onClick={openList}
            >
              <ListChecks size={15} />
              Başvurular
            </button>
            {isClubRep && (
              <button
                type="button"
                className={`nav-link ${view === 'create' ? 'active' : ''}`}
                onClick={openCreate}
              >
                <PlusCircle size={15} />
                Yeni Başvuru
              </button>
            )}
            <a className="nav-link" href="/scalar/v1" target="_blank" rel="noreferrer">
              <BookOpen size={15} />
              API (Scalar)
            </a>
          </nav>

          <div className="topbar-right">
            <div className="user-chip">
              <div className="user-avatar">{getInitials(user.fullName)}</div>
              <div className="user-meta">
                <span className="user-name">{user.fullName}</span>
                <span className="user-role">{user.roleLabel}</span>
              </div>
            </div>
            <button id="btn-logout" type="button" className="btn-logout" onClick={handleLogout}>
              <LogOut size={14} />
              Çıkış
            </button>
          </div>
        </div>
      </header>

      <main className="main-container">
        {view === 'list' && (
          <ApplicationList
            user={user}
            onOpenDetail={openDetail}
            onCreateNew={openCreate}
            signalRConnected={signalRConnected}
            refreshSignal={refreshSignal}
          />
        )}

        {view === 'create' && (
          <ApplicationForm
            user={user}
            onCancel={openList}
            onSuccess={handleFormSuccess}
          />
        )}

        {view === 'edit' && editingApp && (
          <ApplicationForm
            user={user}
            initialData={editingApp}
            onCancel={() => openDetail(editingApp.id)}
            onSuccess={handleFormSuccess}
          />
        )}

        {view === 'detail' && selectedId && (
          <ApplicationDetail
            applicationId={selectedId}
            user={user}
            hubConnection={hubInstance}
            signalRConnected={signalRConnected}
            onBack={openList}
            onEditRevision={openEditRevision}
            onToast={pushToast}
          />
        )}
      </main>

      <footer className="footer">
        <div className="footer-inner">
          <span>KulüpEtkinlik · AYZ201 Web Servisleri ve API Dönem Projesi</span>
          <span>.NET 10 · Scalar · PostgreSQL + EF Core · FluentValidation · Serilog · SignalR · React</span>
        </div>
      </footer>

      {toasts.length > 0 && (
        <div className="toast-container" aria-live="polite">
          {toasts.map((t) => (
            <div key={t.id} className={`toast toast-${t.type}`}>
              <Bell size={15} style={{ marginTop: 2, flexShrink: 0 }} />
              <span>{t.message}</span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
