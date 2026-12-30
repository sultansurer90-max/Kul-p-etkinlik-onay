import { useCallback, useEffect, useRef, useState } from 'react'
import {
  ArrowLeft,
  Calendar,
  MapPin,
  Users,
  Wallet,
  Building2,
  Send,
  CheckCircle2,
  RotateCcw,
  XCircle,
  Ban,
  Edit3,
  AlertCircle,
  ShieldAlert,
  Volume2,
  Handshake,
} from 'lucide-react'
import { apiClient, extractApiError } from '../api/client'
import { formatCurrency, formatDateTime, isFinalStatus } from '../constants/domain'
import { RoleBadge, StatusBadge, SksThresholdBadge } from './StatusBadge'

function getReviewEntryClass(entryType) {
  switch (entryType) {
    case 'RevisionRequest': return 'entry-revision-request'
    case 'ApprovalNote': return 'entry-approval'
    case 'RejectionNote': return 'entry-rejection'
    case 'RevisionSubmitted': return 'entry-revision-submitted'
    case 'StatusChange': return 'entry-status'
    default: return ''
  }
}

export function ApplicationDetail({
  applicationId,
  user,
  hubConnection,
  signalRConnected,
  onBack,
  onEditRevision,
  onToast,
}) {
  const [detail, setDetail] = useState(null)
  const [loading, setLoading] = useState(true)
  const [errorMsg, setErrorMsg] = useState('')

  const [messageText, setMessageText] = useState('')
  const [sendingMessage, setSendingMessage] = useState(false)

  const [decisionNote, setDecisionNote] = useState('')
  const [changingStatus, setChangingStatus] = useState(false)
  const [actionError, setActionError] = useState('')

  const timelineEndRef = useRef(null)

  const loadDetail = useCallback(async () => {
    setLoading(true)
    setErrorMsg('')
    try {
      const res = await apiClient.get(`/applications/${applicationId}`)
      setDetail(res.data)
    } catch (err) {
      setErrorMsg(extractApiError(err).message)
    } finally {
      setLoading(false)
    }
  }, [applicationId])

  useEffect(() => {
    loadDetail()
  }, [loadDetail])

  // SignalR kayıt bazlı odaya (application-{id}) katılma ve canlı olayları dinleme
  useEffect(() => {
    if (!hubConnection || !signalRConnected) return

    let active = true
    hubConnection.invoke('JoinApplicationRoom', applicationId).catch(() => {})

    const handleReviewAdded = (review) => {
      if (!active || review.eventApplicationId !== applicationId) return
      setDetail((prev) => {
        if (!prev) return prev
        if (prev.reviews.some((r) => r.id === review.id)) return prev
        return {
          ...prev,
          reviewCount: prev.reviewCount + 1,
          reviews: [...prev.reviews, review],
        }
      })
      if (review.authorUserId !== user.id) {
        onToast(`${review.authorName}: yeni ${review.entryTypeLabel.toLowerCase()}`, 'info')
      }
    }

    const handleStatusChanged = (payload) => {
      if (!active || payload.applicationId !== applicationId) return
      setDetail((prev) => {
        if (!prev) return prev
        return {
          ...prev,
          status: payload.newStatus,
          statusLabel: payload.newStatusLabel,
          decisionNote: payload.decisionNote,
          lastReviewedByName: payload.lastReviewedByName,
          updatedAt: payload.updatedAt,
        }
      })
    }

    const handleApplicationUpdated = (updatedDetail) => {
      if (!active || updatedDetail.id !== applicationId) return
      setDetail(updatedDetail)
    }

    hubConnection.on('ReviewAdded', handleReviewAdded)
    hubConnection.on('StatusChanged', handleStatusChanged)
    hubConnection.on('ApplicationUpdated', handleApplicationUpdated)

    return () => {
      active = false
      hubConnection.off('ReviewAdded', handleReviewAdded)
      hubConnection.off('StatusChanged', handleStatusChanged)
      hubConnection.off('ApplicationUpdated', handleApplicationUpdated)
      hubConnection.invoke('LeaveApplicationRoom', applicationId).catch(() => {})
    }
  }, [hubConnection, signalRConnected, applicationId, user.id, onToast])

  useEffect(() => {
    if (timelineEndRef.current) {
      timelineEndRef.current.scrollIntoView({ behavior: 'smooth', block: 'end' })
    }
  }, [detail?.reviews?.length])

  const handleSendMessage = async (e) => {
    e.preventDefault()
    if (!messageText.trim()) return
    setActionError('')
    setSendingMessage(true)
    try {
      const res = await apiClient.post(`/applications/${applicationId}/reviews`, {
        message: messageText.trim(),
      })
      setMessageText('')
      // Optimistic dedupe append (SignalR ile de aynı kayıt gelir)
      setDetail((prev) => {
        if (!prev || prev.reviews.some((r) => r.id === res.data.id)) return prev
        return {
          ...prev,
          reviewCount: prev.reviewCount + 1,
          reviews: [...prev.reviews, res.data],
        }
      })
    } catch (err) {
      setActionError(extractApiError(err).message)
    } finally {
      setSendingMessage(false)
    }
  }

  const handleStatusChange = async (newStatus) => {
    setActionError('')
    setChangingStatus(true)
    try {
      const res = await apiClient.patch(`/applications/${applicationId}/status`, {
        newStatus,
        decisionNote: decisionNote.trim(),
      })
      setDetail(res.data)
      setDecisionNote('')
      onToast(`Başvuru durumu "${res.data.statusLabel}" olarak güncellendi.`, 'success')
    } catch (err) {
      setActionError(extractApiError(err).message)
    } finally {
      setChangingStatus(false)
    }
  }

  if (loading) {
    return (
      <div className="empty-state">
        <div className="spinner" style={{ margin: '0 auto 12px' }} />
        <p>Başvuru detayları yükleniyor...</p>
      </div>
    )
  }

  if (errorMsg || !detail) {
    return (
      <div>
        <button type="button" className="btn btn-ghost btn-sm" onClick={onBack} style={{ marginBottom: 14, paddingLeft: 0 }}>
          <ArrowLeft size={16} />
          Listeye Dön
        </button>
        <div className="alert alert-error" role="alert">
          <AlertCircle size={18} />
          <span>{errorMsg || 'Başvuru bulunamadı.'}</span>
        </div>
      </div>
    )
  }

  const closed = isFinalStatus(detail.status)
  const isClubRep = user.role === 'ClubRepresentative'
  const isReviewer = user.role === 'Advisor' || user.role === 'SksOfficer'
  const advisorBlockedByBudget = user.role === 'Advisor' && detail.requiresSksApproval

  return (
    <div>
      <div className="page-header">
        <div>
          <button type="button" className="btn btn-ghost btn-sm" onClick={onBack} style={{ marginBottom: 8, paddingLeft: 0 }}>
            <ArrowLeft size={16} />
            Başvuru Listesine Dön
          </button>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
            <h1>{detail.title}</h1>
            <StatusBadge status={detail.status} label={detail.statusLabel} />
            {detail.requiresSksApproval && <SksThresholdBadge />}
          </div>
          <p style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <span className="mono" style={{ fontWeight: 600, color: 'var(--text-primary)' }}>
              {detail.applicationCode}
            </span>
            <span>•</span>
            <span>{detail.clubName}</span>
            <span>•</span>
            <span>{detail.categoryLabel}</span>
            {detail.revisionCount > 0 && (
              <>
                <span>•</span>
                <span>{detail.revisionCount} kez revize edildi</span>
              </>
            )}
          </p>
        </div>

        <div className="page-header-actions">
          <div className={`live-indicator ${signalRConnected ? 'connected' : ''}`}>
            <span className="live-dot" />
            {signalRConnected ? 'Oda Canlı Dinleniyor' : 'Bağlantı Kuruluyor...'}
          </div>
        </div>
      </div>

      {actionError && (
        <div className="alert alert-error" role="alert">
          <AlertCircle size={18} />
          <span>{actionError}</span>
        </div>
      )}

      <div className="detail-grid">
        {/* Sol Sütun: Başvuru Özeti ve İşlem Paneli */}
        <div className="card">
          <div className="card-header">
            <h2>Etkinlik ve Başvuru Bilgileri</h2>
            <span className="mini-tag">Oluşturulma: {formatDateTime(detail.createdAt)}</span>
          </div>

          <div className="card-body">
            <div className="detail-meta-grid">
              <div className="meta-tile">
                <div className="meta-tile-label"><MapPin size={13} /> Mekan / Salon</div>
                <div className="meta-tile-value">{detail.venue}</div>
              </div>
              <div className="meta-tile">
                <div className="meta-tile-label"><Calendar size={13} /> Başlangıç — Bitiş</div>
                <div className="meta-tile-value" style={{ fontSize: 13 }}>
                  {formatDateTime(detail.startDateTime)}
                  <br />
                  <span style={{ color: 'var(--text-muted)', fontWeight: 500 }}>
                    {formatDateTime(detail.endDateTime)}
                  </span>
                </div>
              </div>
              <div className="meta-tile">
                <div className="meta-tile-label"><Users size={13} /> Tahmini Katılımcı</div>
                <div className="meta-tile-value">{detail.expectedAttendees} kişi</div>
              </div>
              <div className="meta-tile">
                <div className="meta-tile-label"><Wallet size={13} /> Tahmini Bütçe</div>
                <div className="meta-tile-value mono">{formatCurrency(detail.estimatedBudget)}</div>
              </div>
              <div className="meta-tile">
                <div className="meta-tile-label"><Building2 size={13} /> Başvuru Sahibi</div>
                <div className="meta-tile-value" style={{ fontSize: 13.5 }}>
                  {detail.applicantName}
                  {detail.applicantStudentNumber && (
                    <span className="mono" style={{ display: 'block', fontSize: 11.5, color: 'var(--text-muted)', fontWeight: 500 }}>
                      No: {detail.applicantStudentNumber}
                    </span>
                  )}
                </div>
              </div>
              <div className="meta-tile">
                <div className="meta-tile-label">Ek Gereksinimler</div>
                <div className="meta-tile-value" style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                  <span className="mini-tag" style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                    <Handshake size={12} />
                    {detail.requiresSponsorship ? 'Dış Sponsorluk Var' : 'Sponsorluk Yok'}
                  </span>
                  <span className="mini-tag" style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                    <Volume2 size={12} />
                    {detail.requiresAudioVisual ? 'Ses / Görüntü Gerekli' : 'Ekipman Yok'}
                  </span>
                </div>
              </div>
            </div>

            <div className="section-label">Etkinlik Açıklaması ve Programı</div>
            <div className="description-box">{detail.description}</div>

            {detail.decisionNote && (
              <div
                className={`alert ${
                  detail.status === 'Approved'
                    ? 'alert-success'
                    : detail.status === 'Rejected'
                      ? 'alert-error'
                      : 'alert-warning'
                }`}
                style={{ marginTop: 18, marginBottom: 0 }}
              >
                <AlertCircle size={17} />
                <div>
                  <strong>
                    Son Karar / Gerekçe Notu
                    {detail.lastReviewedByName ? ` (${detail.lastReviewedByName})` : ''}:
                  </strong>
                  <div style={{ marginTop: 4 }}>{detail.decisionNote}</div>
                </div>
              </div>
            )}

            {/* Rol Bazlı Aksiyon Paneli */}
            <div className="action-panel">
              {closed ? (
                <div className="alert alert-info" style={{ marginBottom: 0 }}>
                  <AlertCircle size={16} />
                  <span>
                    Bu başvuru <strong>{detail.statusLabel}</strong> nihai durumuna ulaştığı için artık
                    düzenlenemez, durumu değiştirilemez ve yeni yazışma eklenemez.
                  </span>
                </div>
              ) : isReviewer ? (
                <div>
                  <div className="section-label">Değerlendirme ve Karar İşlemi ({user.roleLabel})</div>

                  {advisorBlockedByBudget && (
                    <div className="alert alert-warning">
                      <ShieldAlert size={17} />
                      <span>
                        Bu etkinliğin bütçesi 25.000 TL üzerindedir. Akademik Danışman olarak revizyon
                        isteyebilir veya reddedebilirsiniz; <strong>nihai onay yalnızca SKS Yetkilisi</strong>{' '}
                        tarafından verilebilir.
                      </span>
                    </div>
                  )}

                  {detail.status === 'RevisionRequested' && (
                    <div className="alert alert-info">
                      <AlertCircle size={16} />
                      <span>
                        Bu başvuru için revizyon bekleniyor. Kulüp düzenleme yapıp yeniden gönderene kadar
                        onay verilemez.
                      </span>
                    </div>
                  )}

                  <div className="form-group">
                    <label className="form-label" htmlFor="decision-note">
                      Karar / Revizyon Gerekçesi
                    </label>
                    <textarea
                      id="decision-note"
                      className="textarea"
                      rows={3}
                      placeholder="Onay notu, istenen revizyon maddeleri veya ret gerekçesini yazınız (Revizyon/Ret için en az 10 karakter zorunludur)..."
                      value={decisionNote}
                      onChange={(e) => setDecisionNote(e.target.value)}
                    />
                  </div>

                  <div className="action-buttons">
                    <button
                      id="btn-approve"
                      type="button"
                      className="btn btn-success"
                      disabled={changingStatus || detail.status === 'RevisionRequested' || advisorBlockedByBudget}
                      onClick={() => handleStatusChange('Approved')}
                    >
                      <CheckCircle2 size={15} />
                      Onayla
                    </button>
                    <button
                      id="btn-request-revision"
                      type="button"
                      className="btn btn-warning"
                      disabled={changingStatus || detail.status === 'RevisionRequested'}
                      onClick={() => handleStatusChange('RevisionRequested')}
                    >
                      <RotateCcw size={15} />
                      Revizyon İste
                    </button>
                    <button
                      id="btn-reject"
                      type="button"
                      className="btn btn-danger"
                      disabled={changingStatus}
                      onClick={() => handleStatusChange('Rejected')}
                    >
                      <XCircle size={15} />
                      Reddet
                    </button>
                  </div>
                </div>
              ) : isClubRep ? (
                <div>
                  <div className="section-label">Kulüp İşlemleri</div>

                  {detail.status === 'RevisionRequested' && (
                    <div style={{ marginBottom: 14 }}>
                      <button
                        id="btn-edit-revision"
                        type="button"
                        className="btn btn-primary"
                        onClick={() => onEditRevision(detail)}
                      >
                        <Edit3 size={15} />
                        Revizyonu Düzenle ve Yeniden Gönder
                      </button>
                    </div>
                  )}

                  <div className="form-group">
                    <label className="form-label" htmlFor="cancel-note">İptal Gerekçesi (İptal edilecekse zorunlu)</label>
                    <input
                      id="cancel-note"
                      type="text"
                      className="input"
                      placeholder="Örn. Etkinlik ileri bir döneme ertelendi."
                      value={decisionNote}
                      onChange={(e) => setDecisionNote(e.target.value)}
                    />
                  </div>

                  <div className="action-buttons">
                    <button
                      id="btn-cancel-application"
                      type="button"
                      className="btn btn-secondary"
                      disabled={changingStatus}
                      onClick={() => handleStatusChange('Cancelled')}
                    >
                      <Ban size={15} />
                      Başvuruyu İptal Et
                    </button>
                  </div>
                </div>
              ) : null}
            </div>
          </div>
        </div>

        {/* Sağ Sütun: Canlı Yazışma ve İnceleme Geçmişi (1-N SignalR Akışı) */}
        <div className="card timeline-card">
          <div className="card-header">
            <h2>Canlı Yazışma & İnceleme Geçmişi</h2>
            <span className="mini-tag">{detail.reviews.length} kayıt</span>
          </div>

          <div className="timeline-list">
            {detail.reviews.map((rev) => (
              <article key={rev.id} className={`review-item ${getReviewEntryClass(rev.entryType)}`}>
                <div className="review-header">
                  <div className="review-author">
                    <span>{rev.authorName}</span>
                    <RoleBadge role={rev.authorRole} label={rev.authorRoleLabel} />
                    {rev.entryType !== 'Message' && (
                      <span className="mini-tag" style={{ fontWeight: 600 }}>{rev.entryTypeLabel}</span>
                    )}
                  </div>
                  <span className="review-time">{formatDateTime(rev.createdAt)}</span>
                </div>
                <p className="review-message">{rev.message}</p>
              </article>
            ))}
            <div ref={timelineEndRef} />
          </div>

          <div className="review-composer">
            {closed ? (
              <p className="form-hint" style={{ textAlign: 'center' }}>
                Başvuru kapatıldığı için yazışma akışı salt okunurdur.
              </p>
            ) : (
              <form onSubmit={handleSendMessage}>
                <label className="form-label" htmlFor="review-message-input" style={{ display: 'block', marginBottom: 6 }}>
                  Yeni Yazışma / İnceleme Notu
                </label>
                <div className="composer-row">
                  <textarea
                    id="review-message-input"
                    className="textarea"
                    placeholder="Mesajınızı yazın (en az 3 karakter)... Sayfayı yenilemeden karşı tarafa iletilir."
                    value={messageText}
                    onChange={(e) => setMessageText(e.target.value)}
                  />
                  <button
                    id="btn-send-review"
                    type="submit"
                    className="btn btn-primary"
                    disabled={sendingMessage || messageText.trim().length < 3}
                    style={{ height: 54 }}
                  >
                    {sendingMessage ? <span className="spinner spinner-sm" /> : <Send size={16} />}
                    Gönder
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      </div>
    </div>
  )
}
