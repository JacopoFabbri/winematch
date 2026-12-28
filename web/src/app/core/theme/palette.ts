import { DEFAULT_DARK_PALETTE, DEFAULT_LIGHT_PALETTE, ThemePalette } from '@jacopofabbri/ui-kit';

// Colours of the two themes, for the contrast test (contrast.spec.ts). The CSS source is src/styles/_tokens.scss:
// change a colour in both places (the test runner cannot read SCSS). Status colours are the library defaults.

export const LIGHT_PALETTE: ThemePalette = {
  ...DEFAULT_LIGHT_PALETTE,
  bg: '#f8f4f1',
  surface: '#ffffff',
  surface2: '#f1eae5',
  text: '#1d1416',
  muted: '#5e5054',
  primary: '#8a1c3c',
  primaryText: '#ffffff',
};

export const DARK_PALETTE: ThemePalette = {
  ...DEFAULT_DARK_PALETTE,
  bg: '#120c0e',
  surface: '#1c1416',
  surface2: '#261b1e',
  text: '#f1e9eb',
  muted: '#b3a3a8',
  primary: '#e8869f',
  primaryText: '#120c0e',
};

/** Bar colour of mobile browsers: the --ui-bg of each theme. */
export const THEME_COLORS = { light: LIGHT_PALETTE.bg, dark: DARK_PALETTE.bg };
