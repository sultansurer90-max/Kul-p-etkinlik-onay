import { CheckCircle2, Clock, RotateCcw, XCircle, Ban, ShieldAlert } from 'lucide-react'

export function StatusBadge({ status, label }) {
  const config = {
    PendingReview: { cls: 'badge-pending', icon: Clock, fallback: 'İncelemede' },
    RevisionRequested: { cls: 'badge-revision', icon: RotateCcw, fallback: 'Revizyon İstendi' },
    Approved: { cls: 'badge-approved', icon: CheckCircle2, fallback: 'Onaylandı' },
    Rejected: { cls: 'badge-rejected', icon: XCircle, fallback: 'Reddedildi' },
    Cancelled: { cls: 'badge-cancelled', icon: Ban, fallback: 'İptal Edildi' },
  }

  const item = config[status] || config.PendingReview
  const Icon = item.icon

  return (
    <span className={`badge ${item.cls}`}>
      <Icon size={13} strokeWidth={2.2} />
      {label || item.fallback}
    </span>
  )
}

export function RoleBadge({ role, label }) {
  const clsMap = {
    ClubRepresentative: 'badge-role-club',
    Advisor: 'badge-role-advisor',
    SksOfficer: 'badge-role-sks',
  }
  const fallbackMap = {
    ClubRepresentative: 'Kulüp Temsilcisi',
    Advisor: 'Akademik Danışman',
    SksOfficer: 'SKS Yetkilisi',
  }

  return (
    <span className={`badge ${clsMap[role] || 'badge-role-club'}`}>
      {label || fallbackMap[role] || role}
    </span>
  )
}

export function SksThresholdBadge() {
  return (
    <span className="badge badge-sks" title="25.000 TL üzeri bütçeler SKS Yetkilisi onayı gerektirir">
      <ShieldAlert size={12} />
      SKS Onayı Gerekli
    </span>
  )
}
