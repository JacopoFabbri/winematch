import { ReportReason, ReportStatus, ReportTarget } from '../api/moderation.models';

export const REPORT_REASON_LABELS: Readonly<Record<ReportReason, string>> = {
  Spam: $localize`:@@reportReason.spam:Spam o pubblicità`,
  Harassment: $localize`:@@reportReason.harassment:Molestie o insulti`,
  Inappropriate: $localize`:@@reportReason.inappropriate:Contenuto inappropriato`,
  Underage: $localize`:@@reportReason.underage:Persona minorenne`,
  FakeProfile: $localize`:@@reportReason.fakeProfile:Profilo falso`,
  Other: $localize`:@@reportReason.other:Altro`,
};

export const REPORT_TARGET_LABELS: Readonly<Record<ReportTarget, string>> = {
  Profile: $localize`:@@reportTarget.profile:Profilo`,
  ProfilePhoto: $localize`:@@reportTarget.profilePhoto:Foto del profilo`,
  Post: $localize`:@@reportTarget.post:Post`,
  PostComment: $localize`:@@reportTarget.postComment:Commento a un post`,
  Event: $localize`:@@reportTarget.event:Evento`,
  EventComment: $localize`:@@reportTarget.eventComment:Commento a un evento`,
  Chat: $localize`:@@reportTarget.chat:Chat`,
};

export const REPORT_STATUS_LABELS: Readonly<Record<ReportStatus, string>> = {
  Open: $localize`:@@reportStatus.open:Da gestire`,
  Dismissed: $localize`:@@reportStatus.dismissed:Archiviate`,
  ActionTaken: $localize`:@@reportStatus.actionTaken:Gestite`,
};
