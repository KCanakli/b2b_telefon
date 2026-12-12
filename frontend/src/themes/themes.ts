export type ThemeKey =
  | 'corporate-navy'
  | 'modern-minimal'
  | 'dark-executive'
  | 'warm-commerce'
  | 'tech-cyan';

export interface ThemeMeta {
  key: ThemeKey;
  name: string;
  subtitle: string;
  previewPrimary: string;
  previewBg: string;
  previewSurface: string;
  previewSidebar: string;
  isDark: boolean;
  styleTag: string;
  layoutHint: string;
}

export const THEMES: ThemeMeta[] = [
  {
    key: 'corporate-navy',
    name: 'Kurumsal Lacivert',
    subtitle: 'Koyu lacivert menü, keskin net kurumsal B2B görünüm',
    previewPrimary: '#1E3A8A',
    previewBg: '#F1F5F9',
    previewSurface: '#FFFFFF',
    previewSidebar: '#0F1F4B',
    isDark: false,
    styleTag: 'Koyu Menü • 8px',
    layoutHint: 'Lacivert Menü • 8px Köşe'
  },
  {
    key: 'modern-minimal',
    name: 'Modern Minimal',
    subtitle: 'Ferah beyaz yüzeyler, geniş yuvarlatılmış kartlar, zümrüt vurgu',
    previewPrimary: '#059669',
    previewBg: '#F8FAFC',
    previewSurface: '#FFFFFF',
    previewSidebar: '#FFFFFF',
    isDark: false,
    styleTag: 'Ferah • 16px Köşe',
    layoutHint: 'Yumuşak Gölge • 16px Köşe'
  },
  {
    key: 'dark-executive',
    name: 'Koyu Yönetici',
    subtitle: 'Obsidyen karanlık mod, yüksek kontrast elektrik indigo',
    previewPrimary: '#6366F1',
    previewBg: '#090D16',
    previewSurface: '#111827',
    previewSidebar: '#0B1120',
    isDark: true,
    styleTag: 'Karanlık • 10px',
    layoutHint: 'Obsidyen Mod • 10px Köşe'
  },
  {
    key: 'warm-commerce',
    name: 'Sıcak Ticaret',
    subtitle: 'Sıcak krem zemin, tam hap butonlar ve katalog odaklı vurgu',
    previewPrimary: '#EA580C',
    previewBg: '#FFF9F2',
    previewSurface: '#FFFFFF',
    previewSidebar: '#FFF3E6',
    isDark: false,
    styleTag: 'Hap Buton • Sıcak',
    layoutHint: 'Hap Butonlar • 16px Kart'
  },
  {
    key: 'tech-cyan',
    name: 'Teknoloji & Mobil',
    subtitle: 'Nokta dokulu teknik zemin, keskin 4px hatlar ve kompakt tablo',
    previewPrimary: '#06B6D4',
    previewBg: '#070D18',
    previewSurface: '#0F1A2B',
    previewSidebar: '#09111E',
    isDark: true,
    styleTag: 'Teknik 4px • Kompakt',
    layoutHint: 'Keskin 4px • Teknik Mod'
  }
];
