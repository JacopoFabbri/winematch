/** Which unread count an entry shows, if any. */
export type NavCount = 'chats' | 'notifications' | null;

/** An entry of the app's navigation: the rail on wide screens, the tab bar or the "Altro" sheet on phones. */
export interface NavLink {
  readonly path: string;
  readonly icon: string;
  /** The name in the rail and in the "Altro" sheet. */
  readonly label: string;
  /** The name under the icon of the tab bar, where room is short. */
  readonly short: string;
  readonly count: NavCount;
}

const SCHEDA: NavLink = {
  path: '/',
  icon: 'glass',
  label: $localize`:@@nav.myCard:La mia scheda`,
  short: $localize`:@@nav.myCardShort:Scheda`,
  count: null,
};
const FEED: NavLink = { path: '/feed', icon: 'list', label: $localize`:@@nav.feed:Feed`, short: $localize`:@@nav.feed:Feed`, count: null };
const POOL: NavLink = { path: '/pool', icon: 'users', label: $localize`:@@nav.pool:Pool`, short: $localize`:@@nav.pool:Pool`, count: null };
const SCAN: NavLink = { path: '/scan', icon: 'camera', label: $localize`:@@nav.scan:Scansiona`, short: $localize`:@@nav.scan:Scansiona`, count: null };
const CATALOG: NavLink = {
  path: '/catalog',
  icon: 'search',
  label: $localize`:@@nav.catalog:Catalogo`,
  short: $localize`:@@nav.catalog:Catalogo`,
  count: null,
};
const CHATS: NavLink = { path: '/chats', icon: 'chat', label: $localize`:@@nav.chats:Chat`, short: $localize`:@@nav.chats:Chat`, count: 'chats' };
const EVENTS: NavLink = { path: '/events', icon: 'calendar', label: $localize`:@@nav.events:Eventi`, short: $localize`:@@nav.events:Eventi`, count: null };
const LIKES: NavLink = {
  path: '/likes',
  icon: 'heart',
  label: $localize`:@@nav.likes:Like ricevuti`,
  short: $localize`:@@nav.likes:Like ricevuti`,
  count: null,
};
const NOTIFICATIONS: NavLink = {
  path: '/notifications',
  icon: 'bell',
  label: $localize`:@@nav.notifications:Notifiche`,
  short: $localize`:@@nav.notifications:Notifiche`,
  count: 'notifications',
};

/** The rail, in order: the tab bar's sections first, then the others. */
export const MAIN_LINKS: readonly NavLink[] = [FEED, POOL, SCAN, CHATS, SCHEDA, CATALOG, EVENTS, LIKES, NOTIFICATIONS];

/** The tab bar of phones (decided with the product owner): the five sections used most. */
export const TAB_LINKS: readonly NavLink[] = [FEED, POOL, SCAN, CHATS, SCHEDA];

/** The "Altro" sheet of phones: what the tab bar leaves out. */
export const MORE_LINKS: readonly NavLink[] = [CATALOG, EVENTS, LIKES, NOTIFICATIONS];

/** Administration, only for admins: in the rail and in the "Altro" sheet. */
export const ADMIN_LINKS: readonly NavLink[] = [
  { path: '/admin/drinks', icon: 'check', label: $localize`:@@nav.adminDrinks:Approvazioni`, short: '', count: null },
  { path: '/admin/reports', icon: 'alert', label: $localize`:@@nav.adminReports:Segnalazioni`, short: '', count: null },
];
