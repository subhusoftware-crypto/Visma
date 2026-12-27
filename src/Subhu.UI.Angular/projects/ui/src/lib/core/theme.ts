/** The meaning of a message. */
export type SubhuSeverity = 'info' | 'success' | 'warning' | 'error';

/** The visual weight of a button. Use one primary button per view. */
export type SubhuButtonKind = 'secondary' | 'primary' | 'subtle' | 'danger';

/** How much space controls take. */
export type SubhuDensity = 'comfortable' | 'compact';

/** The colors of every component, as CSS colors. */
export interface SubhuPalette {
  isDark: boolean;
  background: string;
  surface: string;
  text: string;
  textMuted: string;
  border: string;
  borderStrong: string;
  accent: string;
  accentHover: string;
  accentSubtle: string;
  onAccent: string;
  disabledSurface: string;
  disabledText: string;
  info: string;
  success: string;
  warning: string;
  error: string;
}

/** The built-in light palette. Copy it to change single colors: `{ ...subhuLight, accent: '#6A3FA0' }`. */
export const subhuLight: SubhuPalette = {
  isDark: false,
  background: '#F5F7F8',
  surface: '#FFFFFF',
  text: '#17252B',
  textMuted: '#52636B',
  border: '#D3DCE0',
  borderStrong: '#76878F',
  accent: '#0F6B7A',
  accentHover: '#0B5461',
  accentSubtle: '#DCEFF2',
  onAccent: '#FFFFFF',
  disabledSurface: '#EBEFF1',
  disabledText: '#7A8990',
  info: '#1F66B5',
  success: '#1E7B4A',
  warning: '#8A5A00',
  error: '#B3261E',
};

/** The built-in dark palette. */
export const subhuDark: SubhuPalette = {
  isDark: true,
  background: '#10181B',
  surface: '#182327',
  text: '#E6EEF0',
  textMuted: '#A3B3B9',
  border: '#2E3E44',
  borderStrong: '#72868E',
  accent: '#5CC4D4',
  accentHover: '#82D4E1',
  accentSubtle: '#1F4249',
  onAccent: '#0B1A1D',
  disabledSurface: '#202C31',
  disabledText: '#7D8F96',
  info: '#8CBEF5',
  success: '#6FD39B',
  warning: '#F0BE5C',
  error: '#FF9A8F',
};

const metrics: Record<SubhuDensity, Record<string, string>> = {
  comfortable: { 'control-height': '32px', padding: '10px', radius: '4px', spacing: '8px' },
  compact: { 'control-height': '26px', padding: '8px', radius: '3px', spacing: '6px' },
};

/** Returns the CSS properties of a palette and density. */
export function subhuThemeStyles(palette: SubhuPalette, density: SubhuDensity): Record<string, string> {
  const { isDark, ...colors } = palette;
  const styles: Record<string, string> = { 'color-scheme': isDark ? 'dark' : 'light' };
  for (const [name, value] of Object.entries({ ...colors, ...metrics[density] })) {
    styles['--vui-' + name.replace(/[A-Z]/g, (letter) => '-' + letter.toLowerCase())] = value;
  }

  return styles;
}
