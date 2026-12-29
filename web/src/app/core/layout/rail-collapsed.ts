/** Where the browser remembers that the user collapsed the rail to its icons. */
const RAIL_COLLAPSED_KEY = 'wm-rail-collapsed';

export function storedRailCollapsed(): boolean {
  try {
    return localStorage.getItem(RAIL_COLLAPSED_KEY) === 'true';
  } catch {
    return false;
  }
}

export function storeRailCollapsed(collapsed: boolean): void {
  try {
    if (collapsed) {
      localStorage.setItem(RAIL_COLLAPSED_KEY, 'true');
    } else {
      localStorage.removeItem(RAIL_COLLAPSED_KEY);
    }
  } catch {
    // Storage refused (private mode, quota): the choice lasts until the page closes.
  }
}
