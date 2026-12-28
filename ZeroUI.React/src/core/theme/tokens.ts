export interface ZeroThemePalette {
  name: string;
  isDark: boolean;
  background: string;
  surface: string;
  card: string;
  border: string;
  textPrimary: string;
  textSecondary: string;
  textMuted: string;
  primary: string;
  primaryHover: string;
  hover: string;
  success: string;
  danger: string;
  warning: string;
  radius: number;

  // Wave 2 semantic tokens (parity with ZeroUI.Core.Theme.ZeroTokens).
  // Declared optional so that existing custom palettes remain source-compatible.
  bgInput?: string;
  bgActive?: string;
  bgDisabled?: string;
  borderSubtle?: string;
  borderFocus?: string;
  secondaryAccent?: string;
  info?: string;
  onPrimary?: string;
  onSuccess?: string;
  onWarning?: string;
  onDanger?: string;
  onInfo?: string;
  surfaceElevated?: string;
  focusRing?: string;
  divider?: string;
  /** CSS `#RRGGBBAA` form of the ZeroUI.Core ARGB value. */
  overlayBackdrop?: string;
  selectionBackground?: string;
  selectionForeground?: string;
  scrollThumb?: string;
  scrollThumbHover?: string;
  scrollTrack?: string;
}

export const darkTheme: ZeroThemePalette = {
  name: 'Dark Enterprise',
  isDark: true,
  background: '#0F172A', // Slate 900
  surface: '#1E293B',    // Slate 800
  card: '#1E293B',
  border: '#334155',     // Slate 700
  textPrimary: '#F8FAFC',
  textSecondary: '#94A3B8',
  textMuted: '#64748B',
  primary: '#0EA5E9',    // Sky 500
  primaryHover: '#0284C7',
  hover: 'rgba(255, 255, 255, 0.06)',
  success: '#10B981',    // Emerald 500
  danger: '#EF4444',     // Red 500
  warning: '#F59E0B',    // Amber 500
  radius: 6,
  bgInput: '#1D2034',
  bgActive: '#32385C',
  bgDisabled: '#151824',
  borderSubtle: '#23273C',
  borderFocus: '#818CF8',
  secondaryAccent: '#A78BFA',
  info: '#89DCEB',
  onPrimary: '#0F172A',
  onSuccess: '#0F172A',
  onWarning: '#0F172A',
  onDanger: '#0F172A',
  onInfo: '#0F172A',
  surfaceElevated: '#22253A',
  focusRing: '#818CF8',
  divider: '#23273C',
  overlayBackdrop: '#0B0D1680', // ARGB #800B0D16
  selectionBackground: '#1E3A8A',
  selectionForeground: '#FFFFFF',
  scrollThumb: '#334155',
  scrollThumbHover: '#64748B',
  scrollTrack: 'transparent',
};

export const lightTheme: ZeroThemePalette = {
  name: 'Light Enterprise',
  isDark: false,
  background: '#F8FAFC', // Slate 50
  surface: '#FFFFFF',
  card: '#FFFFFF',
  border: '#E2E8F0',     // Slate 200
  textPrimary: '#0F172A',
  textSecondary: '#475569',
  textMuted: '#94A3B8',
  primary: '#0284C7',    // Sky 600
  primaryHover: '#0369A1',
  hover: 'rgba(0, 0, 0, 0.04)',
  success: '#059669',    // Emerald 600
  danger: '#DC2626',     // Red 600
  warning: '#D97706',    // Amber 600
  radius: 6,
  bgInput: '#F1F3F9',
  bgActive: '#D9E2F5',
  bgDisabled: '#E2E8F0',
  borderSubtle: '#EAEFF8',
  borderFocus: '#4F46E5',
  secondaryAccent: '#7C3AED',
  info: '#0369A1',
  onPrimary: '#FFFFFF',
  onSuccess: '#0F172A',
  onWarning: '#0F172A',
  onDanger: '#FFFFFF',
  onInfo: '#FFFFFF',
  surfaceElevated: '#FFFFFF',
  focusRing: '#4F46E5',
  divider: '#E2E8F0',
  overlayBackdrop: '#0F172A66', // ARGB #660F172A
  selectionBackground: '#DBEAFE',
  selectionForeground: '#1E3A8A',
  scrollThumb: '#CBD5E1',
  scrollThumbHover: '#94A3B8',
  scrollTrack: 'transparent',
};
