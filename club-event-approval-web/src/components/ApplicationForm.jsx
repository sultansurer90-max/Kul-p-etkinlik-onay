import { useState } from 'react'
import { ArrowLeft, AlertCircle, ShieldAlert, Send, Save } from 'lucide-react'
import { apiClient, extractApiError } from '../api/client'
import {
  CAMPUS_VENUES,
  EVENT_CATEGORIES,
  SKS_BUDGET_THRESHOLD,
  toLocalDateTimeInput,
} from '../constants/domain'

function getDefaultDates() {
  const start = new Date()
  start.setDate(start.getDate() + 4)
  start.setHours(14, 0, 0, 0)
  const end = new Date(start.getTime() + 2 * 60 * 60 * 1000)
  return {
    start: toLocalDateTimeInput(start.toISOString()),
    end: toLocalDateTimeInput(end.toISOString()),
  }
}

export function ApplicationForm({ user, initialData = null, onCancel, onSuccess }) {
  const isEdit = Boolean(initialData)
  const defaults = getDefaultDates()

  const [form, setForm] = useState({
    title: initialData?.title || '',
    clubName: initialData?.clubName || user?.clubName || '',
    category: initialData?.category || 'Seminar',
    description: initialData?.description || '',
    venue: initialData?.venue || '',
    startDateTime: initialData ? toLocalDateTimeInput(initialData.startDateTime) : defaults.start,
    endDateTime: initialData ? toLocalDateTimeInput(initialData.endDateTime) : defaults.end,
    expectedAttendees: initialData?.expectedAttendees ?? 50,
    estimatedBudget: initialData?.estimatedBudget ?? 2500,
    requiresSponsorship: initialData?.requiresSponsorship ?? false,
    requiresAudioVisual: initialData?.requiresAudioVisual ?? true,
    revisionSummary: '',
  })

  const [submitting, setSubmitting] = useState(false)
  const [errorMsg, setErrorMsg] = useState('')
  const [fieldErrors, setFieldErrors] = useState({})

  const handleChange = (field, value) => {
    setForm((prev) => ({ ...prev, [field]: value }))
    if (fieldErrors[field]) {
      setFieldErrors((prev) => ({ ...prev, [field]: '' }))
    }
  }

  const handleSubmit = async (e) => {
    e.preventDefault()
    setErrorMsg('')
    setFieldErrors({})
    setSubmitting(true)

    try {
      const payload = {
        title: form.title.trim(),
        clubName: form.clubName.trim(),
        category: form.category,
        description: form.description.trim(),
        venue: form.venue.trim(),
        startDateTime: new Date(form.startDateTime).toISOString(),
        endDateTime: new Date(form.endDateTime).toISOString(),
        expectedAttendees: Number(form.expectedAttendees),
        estimatedBudget: Number(form.estimatedBudget),
        requiresSponsorship: Boolean(form.requiresSponsorship),
        requiresAudioVisual: Boolean(form.requiresAudioVisual),
      }

      let response
      if (isEdit) {
        response = await apiClient.put(`/applications/${initialData.id}`, {
          ...payload,
          revisionSummary: form.revisionSummary.trim() || null,
        })
      } else {
        response = await apiClient.post('/applications', payload)
      }

      onSuccess(response.data, isEdit)
    } catch (err) {
      const parsed = extractApiError(err)
      setErrorMsg(parsed.message)
      setFieldErrors(parsed.fieldErrors)
    } finally {
      setSubmitting(false)
    }
  }

  const needsSks = Number(form.estimatedBudget) > SKS_BUDGET_THRESHOLD
  const sponsorshipLongDescHint =
    form.requiresSponsorship && Number(form.expectedAttendees) > 150 && form.description.trim().length < 60

  return (
    <div>
      <div className="page-header">
        <div>
          <button type="button" className="btn btn-ghost btn-sm" onClick={onCancel} style={{ marginBottom: 8, paddingLeft: 0 }}>
            <ArrowLeft size={16} />
            Geri Dön
          </button>
          <h1>{isEdit ? `Revizyon Düzenle: ${initialData.applicationCode}` : 'Yeni Etkinlik Başvurusu'}</h1>
          <p>
            {isEdit
              ? 'Danışman veya SKS tarafından istenen değişiklikleri tamamlayıp başvuruyu tekrar incelemeye gönderin.'
              : 'Etkinlik bilgilerini eksiksiz doldurun. Mekan çakışması ve bütçe eşiği otomatik kontrol edilir.'}
          </p>
        </div>
      </div>

      {isEdit && initialData.decisionNote && (
        <div className="alert alert-warning">
          <AlertCircle size={18} />
          <div>
            <strong>İstenen Revizyon Notu:</strong>
            <div style={{ marginTop: 4 }}>{initialData.decisionNote}</div>
          </div>
        </div>
      )}

      {errorMsg && (
        <div className="alert alert-error" role="alert">
          <AlertCircle size={18} />
          <span>{errorMsg}</span>
        </div>
      )}

      <form className="card" onSubmit={handleSubmit} noValidate>
        <div className="card-header">
          <h2>Etkinlik Detayları</h2>
          {needsSks && (
            <span className="badge badge-sks">
              <ShieldAlert size={13} />
              25.000 TL üzeri — SKS Onayı Gerekir
            </span>
          )}
        </div>

        <div className="card-body">
          <div className="form-grid">
            <div className="form-group full">
              <label className="form-label" htmlFor="app-title">Etkinlik Başlığı *</label>
              <input
                id="app-title"
                type="text"
                className={`input ${fieldErrors.title ? 'error' : ''}`}
                placeholder="Örn. Bahar Dönemi Kariyer ve Yazılım Zirvesi"
                value={form.title}
                onChange={(e) => handleChange('title', e.target.value)}
                required
              />
              {fieldErrors.title && <span className="field-error">{fieldErrors.title}</span>}
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="app-club">Düzenleyen Kulüp *</label>
              <input
                id="app-club"
                type="text"
                className={`input ${fieldErrors.clubName ? 'error' : ''}`}
                value={form.clubName}
                onChange={(e) => handleChange('clubName', e.target.value)}
                required
              />
              {fieldErrors.clubName && <span className="field-error">{fieldErrors.clubName}</span>}
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="app-category">Kategori *</label>
              <select
                id="app-category"
                className={`select ${fieldErrors.category ? 'error' : ''}`}
                value={form.category}
                onChange={(e) => handleChange('category', e.target.value)}
              >
                {EVENT_CATEGORIES.map((c) => (
                  <option key={c.value} value={c.value}>{c.label}</option>
                ))}
              </select>
              {fieldErrors.category && <span className="field-error">{fieldErrors.category}</span>}
            </div>

            <div className="form-group full">
              <label className="form-label" htmlFor="app-venue">Talep Edilen Mekan / Salon *</label>
              <input
                id="app-venue"
                type="text"
                list="campus-venues-list"
                className={`input ${fieldErrors.venue ? 'error' : ''}`}
                placeholder="Örn. Mühendislik Konferans Salonu"
                value={form.venue}
                onChange={(e) => handleChange('venue', e.target.value)}
                required
              />
              <datalist id="campus-venues-list">
                {CAMPUS_VENUES.map((v) => (
                  <option key={v} value={v} />
                ))}
              </datalist>
              <span className="form-hint">Aynı mekanda tarihleri kesişen başka bir onaylı/incelemede etkinlik varsa başvuru reddedilir.</span>
              {fieldErrors.venue && <span className="field-error">{fieldErrors.venue}</span>}
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="app-start">Başlangıç Tarih ve Saati *</label>
              <input
                id="app-start"
                type="datetime-local"
                className={`input ${fieldErrors.startDateTime ? 'error' : ''}`}
                value={form.startDateTime}
                onChange={(e) => handleChange('startDateTime', e.target.value)}
                required
              />
              {fieldErrors.startDateTime && <span className="field-error">{fieldErrors.startDateTime}</span>}
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="app-end">Bitiş Tarih ve Saati *</label>
              <input
                id="app-end"
                type="datetime-local"
                className={`input ${fieldErrors.endDateTime ? 'error' : ''}`}
                value={form.endDateTime}
                onChange={(e) => handleChange('endDateTime', e.target.value)}
                required
              />
              {fieldErrors.endDateTime && <span className="field-error">{fieldErrors.endDateTime}</span>}
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="app-attendees">Tahmini Katılımcı Sayısı *</label>
              <input
                id="app-attendees"
                type="number"
                min={5}
                max={2000}
                className={`input ${fieldErrors.expectedAttendees ? 'error' : ''}`}
                value={form.expectedAttendees}
                onChange={(e) => handleChange('expectedAttendees', e.target.value)}
                required
              />
              <span className="form-hint">5 ile 2000 kişi arasında olmalıdır.</span>
              {fieldErrors.expectedAttendees && <span className="field-error">{fieldErrors.expectedAttendees}</span>}
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="app-budget">Tahmini Bütçe (TL) *</label>
              <input
                id="app-budget"
                type="number"
                min={0}
                max={500000}
                step="100"
                className={`input ${fieldErrors.estimatedBudget ? 'error' : ''}`}
                value={form.estimatedBudget}
                onChange={(e) => handleChange('estimatedBudget', e.target.value)}
                required
              />
              <span className="form-hint">25.000 TL üzeri bütçelerde yalnızca SKS Yetkilisi nihai onay verebilir.</span>
              {fieldErrors.estimatedBudget && <span className="field-error">{fieldErrors.estimatedBudget}</span>}
            </div>

            <div className="form-group full">
              <label className="form-label" htmlFor="app-description">Etkinlik Amacı, Programı ve İçeriği *</label>
              <textarea
                id="app-description"
                className={`textarea ${fieldErrors.description ? 'error' : ''}`}
                rows={4}
                placeholder="Etkinliğin amacı, konuşmacıları, program akışı ve öğrencilere katkısı hakkında bilgi verin (en az 20 karakter)..."
                value={form.description}
                onChange={(e) => handleChange('description', e.target.value)}
                required
              />
              <span className="form-hint">
                {form.description.trim().length} / 2000 karakter
                {sponsorshipLongDescHint ? ' — Sponsorlu ve 150+ katılımcılı etkinlik için en az 60 karakter gereklidir.' : ''}
              </span>
              {fieldErrors.description && <span className="field-error">{fieldErrors.description}</span>}
            </div>

            <div className="form-group full">
              <div className="checkbox-row">
                <label className="checkbox-label">
                  <input
                    type="checkbox"
                    checked={form.requiresSponsorship}
                    onChange={(e) => handleChange('requiresSponsorship', e.target.checked)}
                  />
                  <span>
                    <strong>Dış Sponsorluk / Firma Desteği Var</strong>
                    <small>150+ katılımcıda açıklamada en az 60 karakter detay gerekir.</small>
                  </span>
                </label>

                <label className="checkbox-label">
                  <input
                    type="checkbox"
                    checked={form.requiresAudioVisual}
                    onChange={(e) => handleChange('requiresAudioVisual', e.target.checked)}
                  />
                  <span>
                    <strong>Ses / Görüntü Ekipmanı Gerekli</strong>
                    <small>Mikrofon, projeksiyon veya sahne teknik desteği talebi.</small>
                  </span>
                </label>
              </div>
            </div>

            {isEdit && (
              <div className="form-group full">
                <label className="form-label" htmlFor="app-rev-summary">Revizyon Özeti (İsteğe Bağlı)</label>
                <input
                  id="app-rev-summary"
                  type="text"
                  className="input"
                  placeholder="Örn. Eğitmen özgeçmişi ve güncel bütçe dağılımı açıklamaya eklendi."
                  value={form.revisionSummary}
                  onChange={(e) => handleChange('revisionSummary', e.target.value)}
                />
              </div>
            )}
          </div>

          <div className="form-actions">
            <button type="button" className="btn btn-secondary" onClick={onCancel} disabled={submitting}>
              Vazgeç
            </button>
            <button id="btn-submit-application" type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? <span className="spinner spinner-sm" /> : isEdit ? <Save size={16} /> : <Send size={16} />}
              {isEdit ? 'Revizyonu Kaydet ve Yeniden Gönder' : 'Başvuruyu Gönder'}
            </button>
          </div>
        </div>
      </form>
    </div>
  )
}
