export const SKS_BUDGET_THRESHOLD = 25000

export const EVENT_CATEGORIES = [
  { value: 'Seminar', label: 'Seminer / Konferans' },
  { value: 'Workshop', label: 'Atölye / Eğitim' },
  { value: 'Concert', label: 'Konser / Sahne' },
  { value: 'Exhibition', label: 'Sergi / Tanıtım' },
  { value: 'SocialResponsibility', label: 'Sosyal Sorumluluk' },
  { value: 'Sports', label: 'Spor Etkinliği' },
  { value: 'Trip', label: 'Teknik / Kültür Gezisi' },
  { value: 'Other', label: 'Diğer' },
]

export const EVENT_STATUSES = [
  { value: 'PendingReview', label: 'İncelemede' },
  { value: 'RevisionRequested', label: 'Revizyon İstendi' },
  { value: 'Approved', label: 'Onaylandı' },
  { value: 'Rejected', label: 'Reddedildi' },
  { value: 'Cancelled', label: 'İptal Edildi' },
]

export const CAMPUS_VENUES = [
  'Mühendislik Konferans Salonu',
  'Kültür Merkezi Salon A',
  'Kültür Merkezi Salon B',
  'Bilgisayar Laboratuvarı B-204',
  'Açık Hava Amfi Tiyatro',
  'Merkez Kütüphane Fuaye',
  'Merkez Kampüs Meydanı',
  'Spor Kompleksi Kapalı Salon',
  'Tıp Fakültesi Büyük Amfi',
]

export const DEMO_ACCOUNTS = [
  {
    name: 'Ayşe Yılmaz',
    role: 'Kulüp Temsilcisi',
    club: 'Bilgisayar Kulübü',
    email: 'ayse.yilmaz@uni.edu.tr',
    password: 'Kulup123',
  },
  {
    name: 'Kerem Demir',
    role: 'Kulüp Temsilcisi',
    club: 'Müzik Topluluğu',
    email: 'kerem.demir@uni.edu.tr',
    password: 'Kulup123',
  },
  {
    name: 'Doç. Dr. Mehmet Kaya',
    role: 'Akademik Danışman',
    club: 'Bilgisayar Müh.',
    email: 'danisman@uni.edu.tr',
    password: 'Danisman123',
  },
  {
    name: 'Zeynep Arslan',
    role: 'SKS Yetkilisi',
    club: 'SKS Daire Bşk.',
    email: 'sks@uni.edu.tr',
    password: 'Sks12345',
  },
]

export const isFinalStatus = (status) =>
  status === 'Approved' || status === 'Rejected' || status === 'Cancelled'

export const formatCurrency = (amount) =>
  new Intl.NumberFormat('tr-TR', {
    style: 'currency',
    currency: 'TRY',
    maximumFractionDigits: 0,
  }).format(Number(amount || 0))

export const formatDateTime = (isoString) => {
  if (!isoString) return '-'
  const date = new Date(isoString)
  return new Intl.DateTimeFormat('tr-TR', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(date)
}

export const toLocalDateTimeInput = (isoString) => {
  if (!isoString) return ''
  const d = new Date(isoString)
  const pad = (n) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}

export const getInitials = (name) => {
  if (!name) return '?'
  const titles = new Set(['prof.', 'doç.', 'dr.', 'öğr.', 'gör.', 'arş.', 'uzm.'])
  const parts = name
    .trim()
    .split(/\s+/)
    .filter((p) => !titles.has(p.toLocaleLowerCase('tr-TR')))
  const source = parts.length >= 1 ? parts : name.trim().split(/\s+/)
  return source
    .slice(0, 2)
    .map((p) => p[0])
    .join('')
    .toLocaleUpperCase('tr-TR')
}
