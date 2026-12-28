import { checkThemeContrast } from '@jacopofabbri/ui-kit';
import { DARK_PALETTE, LIGHT_PALETTE } from './palette';

describe('theme contrast (WCAG AA)', () => {
  it('light theme passes every pair', () => {
    expect(checkThemeContrast(LIGHT_PALETTE)).toEqual([]);
  });

  it('dark theme passes every pair', () => {
    expect(checkThemeContrast(DARK_PALETTE)).toEqual([]);
  });
});
