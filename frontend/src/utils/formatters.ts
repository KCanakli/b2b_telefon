const tryFormatter = new Intl.NumberFormat('tr-TR', {
  style: 'currency',
  currency: 'TRY',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2
});

const dateFormatter = new Intl.DateTimeFormat('tr-TR', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit'
});

export function formatCurrencyTRY(value: number): string {
  return tryFormatter.format(value);
}

export function formatDateTR(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return dateFormatter.format(date);
}

export interface StatusTone {
  color: string;
  bg: string;
}

const STATUS_TONES: Record<number, StatusTone> = {
  1: { color: '#2563eb', bg: 'rgba(37, 99, 235, 0.14)' }, // Yeni Sipariş
  2: { color: '#d97706', bg: 'rgba(217, 119, 6, 0.15)' }, // Onay Bekliyor
  3: { color: '#0d9488', bg: 'rgba(13, 148, 136, 0.15)' }, // Onaylandı
  4: { color: '#7c3aed', bg: 'rgba(124, 58, 237, 0.15)' }, // Hazırlanıyor
  5: { color: '#0284c7', bg: 'rgba(2, 132, 199, 0.15)' }, // Kargoya Verildi
  6: { color: '#16a34a', bg: 'rgba(22, 163, 74, 0.15)' }, // Tamamlandı
  7: { color: '#dc2626', bg: 'rgba(220, 38, 38, 0.15)' } // İptal Edildi
};

export function getOrderStatusTone(statusCode: number): StatusTone {
  return STATUS_TONES[statusCode] ?? { color: '#64748b', bg: 'rgba(100, 116, 139, 0.15)' };
}
