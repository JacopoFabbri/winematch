/** Mirrors `CurrentUserResult` of the gateway (`GET /api/v1/auth/me`). */
export interface CurrentUser {
  readonly authenticated: boolean;
  /** False for an account without the WineMatch role: the age check (18+) is not done yet. */
  readonly hasAccess: boolean;
  /** Suspended by an admin: no access, and no 18+ declaration opens it. */
  readonly suspended: boolean;
  readonly userId: string | null;
  readonly username: string | null;
  readonly displayName: string | null;
  readonly email: string | null;
  readonly roles: readonly string[];
}

/** Mirrors `LogoutResult` of the gateway (`POST /api/v1/auth/logout`). */
export interface LogoutResult {
  readonly logoutUrl: string;
}

export const ANONYMOUS_USER: CurrentUser = {
  authenticated: false,
  hasAccess: false,
  suspended: false,
  userId: null,
  username: null,
  displayName: null,
  email: null,
  roles: [],
};

/** Realm role, mirrors `WineMatchRoles.Admin`. Only used to show or hide features: the gateway enforces it. */
export const ADMIN_ROLE = 'winematch-admin';
