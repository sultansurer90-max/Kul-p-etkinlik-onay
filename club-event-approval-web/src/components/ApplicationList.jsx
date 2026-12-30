import { useCallback, useEffect, useState } from 'react'
import {
  Search,
  Plus,
  ChevronLeft,
  ChevronRight,
  MapPin,
  Users,
  MessageSquare,
  Calendar,
  FileSearch,
  RefreshCw,
} from 'lucide-react'
import { apiClient, extractApiError } from '../api/client'
import { EVENT_CATEGORIES, EVENT_STATUSES, formatCurrency, formatDateTime } from '../constants/domain'
import { StatusBadge, SksThresholdBadge } from './StatusBadge'

const PAGE_SIZE = 5

export function ApplicationList({ user, onOpenDetail, onCreateNew, signalRConnected, refreshSignal }) {
  const [paged, setPaged] = useState({
    items: [],
    pageNumber: 1,
    pageSize: PAGE_SIZE,
    totalCount: 0,
    totalPages: 0,
    hasPreviousPage: false,
    hasNextPage: false,
  })
  const [stats, setStats] = useState({
    total: 0,
    pendingReview: 0,
    revisionRequested: 0,
    approved: 0,
    rejected: 0,
    cancelled: 0,
  })
  const [pageNumber, setPageNumber] = useState(1)
  const [statusFilter, setStatusFilter] = useState('')
  const [categoryFilter, setCategoryFilter] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const [searchQuery, setSearchQuery] = useState('')
  const [loading, setLoading] = useState(true)
  const [errorMsg, setErrorMsg] = useState('')

  const fetchData = useCallback(async () => {
    setLoading(true)
    setErrorMsg('')
    try {
      const params = {
        pageNumber,
        pageSize: PAGE_SIZE,
      }
      if (statusFilter) params.status = statusFilter
      if (categoryFilter) params.category = categoryFilter
      if (searchQuery) params.search = searchQuery

      const [listRes, statsRes] = await Promise.all([
        apiClient.get('/applications', { params }),
        apiClient.get('/applications/stats'),
      ])
      setPaged(listRes.data)
      setStats(statsRes.data)
    } catch (err) {
      setErrorMsg(extractApiError(err).message)
    } finally {
      setLoading(false)
    }
  }, [pageNumber, statusFilter, categoryFilter, searchQuery])

  useEffect(() => {
    fetchData()
  }, [fetchData, refreshSignal])

  // Debounced search
  useEffect(() => {
    const timer = setTimeout(() => {
      setSearchQuery(searchInput.trim())
      setPageNumber(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [searchInput])

  const handleStatusCardClick = (value) => {
    setStatusFilter((prev) => (prev === value ? '' : value))
    setPageNumber(1)
  }

  const isClubRep = user.role === 'ClubRepresentative'

  return (
    <div>
      <div className="page-header">
        <div>
          <h1>{isClubRep ? 'Kulüp Etkinlik Başvurularım' : 'Etkinlik Başvuru Yönetimi'}</h1>
          <p>
            {isClubRep
              ? 'Yalnızca kendi oluşturduğunuz etkinlik başvuruları görüntülenir ve canlı takip edilir.'
              : 'Tüm öğrenci kulüplerinin etkinlik başvurularını inceleyebilir, revizyon isteyebilir ve karara bağlayabilirsiniz.'}
          </p>
        </div>

        <div className="page-header-actions">
          <div className={`live-indicator ${signalRConnected ? 'connected' : ''}`}>
            <span className="live-dot" />
            {signalRConnected ? 'Canlı Bağlantı Aktif' : 'Bağlanıyor...'}
          </div>
          <button type="button" className="btn btn-secondary btn-sm" onClick={fetchData} disabled={loading}>
            <RefreshCw size={14} />
            Yenile
          </button>
          {isClubRep && (
            <button id="btn-new-application" type="button" className="btn btn-primary" onClick={onCreateNew}>
              <Plus size={16} />
              Yeni Başvuru
            </button>
          )}
        </div>
      </div>

      {/* Durum Özeti Kartları */}
      <div className="stats-grid">
        <button
          type="button"
          className={`stat-card ${statusFilter === '' ? 'active' : ''}`}
          onClick={() => handleStatusCardClick('')}
        >
          <span className="stat-label">Toplam Başvuru</span>
          <span className="stat-value">{stats.total}</span>
        </button>
        <button
          type="button"
          className={`stat-card ${statusFilter === 'PendingReview' ? 'active' : ''}`}
          onClick={() => handleStatusCardClick('PendingReview')}
        >
          <span className="stat-label">İncelemede</span>
          <span className="stat-value" style={{ color: '#1d4ed8' }}>{stats.pendingReview}</span>
        </button>
        <button
          type="button"
          className={`stat-card ${statusFilter === 'RevisionRequested' ? 'active' : ''}`}
          onClick={() => handleStatusCardClick('RevisionRequested')}
        >
          <span className="stat-label">Revizyon Bekleyen</span>
          <span className="stat-value" style={{ color: '#b45309' }}>{stats.revisionRequested}</span>
        </button>
        <button
          type="button"
          className={`stat-card ${statusFilter === 'Approved' ? 'active' : ''}`}
          onClick={() => handleStatusCardClick('Approved')}
        >
          <span className="stat-label">Onaylandı</span>
          <span className="stat-value" style={{ color: '#15803d' }}>{stats.approved}</span>
        </button>
        <button
          type="button"
          className={`stat-card ${statusFilter === 'Rejected' ? 'active' : ''}`}
          onClick={() => handleStatusCardClick('Rejected')}
        >
          <span className="stat-label">Reddedildi</span>
          <span className="stat-value" style={{ color: '#be123c' }}>{stats.rejected}</span>
        </button>
      </div>

      {errorMsg && (
        <div className="alert alert-error" role="alert">
          <span>{errorMsg}</span>
        </div>
      )}

      <div className="card">
        <div className="filters-bar">
          <div className="search-wrap">
            <Search size={16} />
            <input
              id="search-applications"
              type="text"
              className="input"
              placeholder="Başvuru kodu, etkinlik adı, kulüp veya mekan ara..."
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
            />
          </div>

          <select
            id="filter-status"
            className="select"
            style={{ width: 'auto', minWidth: 170 }}
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value)
              setPageNumber(1)
            }}
          >
            <option value="">Tüm Durumlar</option>
            {EVENT_STATUSES.map((s) => (
              <option key={s.value} value={s.value}>{s.label}</option>
            ))}
          </select>

          <select
            id="filter-category"
            className="select"
            style={{ width: 'auto', minWidth: 185 }}
            value={categoryFilter}
            onChange={(e) => {
              setCategoryFilter(e.target.value)
              setPageNumber(1)
            }}
          >
            <option value="">Tüm Kategoriler</option>
            {EVENT_CATEGORIES.map((c) => (
              <option key={c.value} value={c.value}>{c.label}</option>
            ))}
          </select>
        </div>

        <div className="table-wrap">
          {loading ? (
            <div className="empty-state">
              <div className="spinner" style={{ margin: '0 auto 12px' }} />
              <p>Başvurular yükleniyor...</p>
            </div>
          ) : paged.items.length === 0 ? (
            <div className="empty-state">
              <FileSearch size={36} />
              <h3>Görüntülenecek başvuru bulunamadı</h3>
              <p>Arama veya filtre kriterlerinizi değiştirmeyi deneyin.</p>
            </div>
          ) : (
            <table className="data-table">
              <thead>
                <tr>
                  <th>Başvuru & Etkinlik</th>
                  <th>Tarih & Mekan</th>
                  <th>Katılımcı / Bütçe</th>
                  <th>Durum</th>
                  <th style={{ textAlign: 'right' }}>Yazışma</th>
                </tr>
              </thead>
              <tbody>
                {paged.items.map((item) => (
                  <tr key={item.id} onClick={() => onOpenDetail(item.id)}>
                    <td>
                      <span className="row-title">{item.title}</span>
                      <div className="row-sub">
                        <span className="mono" style={{ fontWeight: 600, color: '#0f2438' }}>
                          {item.applicationCode}
                        </span>
                        <span>•</span>
                        <span>{item.clubName}</span>
                      </div>
                      <div className="row-meta-tags">
                        <span className="mini-tag">{item.categoryLabel}</span>
                        {item.requiresSponsorship && <span className="mini-tag">Sponsorlu</span>}
                        {item.revisionCount > 0 && <span className="mini-tag">Rev #{item.revisionCount}</span>}
                        {item.requiresSksApproval && <SksThresholdBadge />}
                      </div>
                    </td>
                    <td>
                      <div className="row-sub" style={{ color: 'var(--text-primary)', fontWeight: 500 }}>
                        <Calendar size={13} />
                        {formatDateTime(item.startDateTime)}
                      </div>
                      <div className="row-sub" style={{ marginTop: 4 }}>
                        <MapPin size={13} />
                        {item.venue}
                      </div>
                    </td>
                    <td>
                      <div className="mono" style={{ fontWeight: 600 }}>
                        {formatCurrency(item.estimatedBudget)}
                      </div>
                      <div className="row-sub" style={{ marginTop: 3 }}>
                        <Users size={13} />
                        {item.expectedAttendees} kişi
                      </div>
                    </td>
                    <td>
                      <StatusBadge status={item.status} label={item.statusLabel} />
                    </td>
                    <td style={{ textAlign: 'right' }}>
                      <span className="mini-tag" style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                        <MessageSquare size={12} />
                        {item.reviewCount}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>

        {/* Sayfalama Çubuğu */}
        <div className="pagination-bar">
          <span>
            Toplam <strong>{paged.totalCount}</strong> kayıt · Sayfa{' '}
            <strong>{paged.totalPages === 0 ? 0 : paged.pageNumber}</strong> /{' '}
            <strong>{paged.totalPages}</strong> (Sayfa başına {paged.pageSize})
          </span>

          <div className="pagination-controls">
            <button
              id="btn-prev-page"
              type="button"
              className="page-btn"
              disabled={!paged.hasPreviousPage || loading}
              onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
            >
              <ChevronLeft size={15} />
              Önceki
            </button>

            {Array.from({ length: paged.totalPages }, (_, idx) => idx + 1).map((p) => (
              <button
                key={p}
                type="button"
                className={`page-btn ${p === paged.pageNumber ? 'active' : ''}`}
                disabled={loading}
                onClick={() => setPageNumber(p)}
              >
                {p}
              </button>
            ))}

            <button
              id="btn-next-page"
              type="button"
              className="page-btn"
              disabled={!paged.hasNextPage || loading}
              onClick={() => setPageNumber((p) => p + 1)}
            >
              Sonraki
              <ChevronRight size={15} />
            </button>
          </div>
        </div>
      </div>
    </div>
  )
}
