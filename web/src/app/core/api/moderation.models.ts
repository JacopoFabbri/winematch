/** What can be reported: the content types the gateway accepts. */
export type ReportTarget = 'Profile' | 'ProfilePhoto' | 'Post' | 'PostComment' | 'Event' | 'EventComment' | 'Chat';

export const REPORT_REASONS = ['Spam', 'Harassment', 'Inappropriate', 'Underage', 'FakeProfile', 'Other'] as const;
export type ReportReason = (typeof REPORT_REASONS)[number];

export type ReportStatus = 'Open' | 'Dismissed' | 'ActionTaken';

/** The admin's decision: Remove deletes the content (as its author would), Resolve closes it after acting elsewhere. */
export type ReportDecision = 'Dismiss' | 'Remove' | 'Resolve';

/**
 * The content being reported, as the page that shows it knows it. `ownerId` is who wrote or posted it (for a chat,
 * the other user); `parentId` the post or event of a comment; `excerpt` the text as the reporter saw it; `evidence`
 * the decrypted messages of a chat (the server cannot read them).
 */
export interface ReportSubject {
  readonly targetType: ReportTarget;
  readonly targetId: string;
  readonly ownerId: string;
  readonly parentId?: string | null;
  readonly excerpt?: string | null;
  readonly evidence?: string | null;
}

export interface CreateReportRequest extends ReportSubject {
  readonly reason: ReportReason;
  readonly note: string | null;
}

export interface ReportCreated {
  readonly id: string;
  readonly status: ReportStatus;
}

export interface Report {
  readonly id: string;
  readonly reporterId: string;
  readonly reporterName: string | null;
  readonly targetType: ReportTarget;
  readonly targetId: string;
  readonly parentId: string | null;
  readonly ownerId: string;
  readonly ownerName: string | null;
  readonly reason: ReportReason;
  readonly note: string | null;
  readonly excerpt: string | null;
  readonly evidence: string | null;
  readonly status: ReportStatus;
  readonly createdAt: string;
  readonly reviewedAt: string | null;
}

export interface ReportPage {
  readonly items: readonly Report[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
}

/** Where the browser goes after the 18+ declaration: the login again (new role) or the home. */
export interface AgeVerificationResult {
  readonly redirectUrl: string;
}

export interface AgeDeclaration {
  readonly birthDate: string;
  readonly declaredAt: string;
}
