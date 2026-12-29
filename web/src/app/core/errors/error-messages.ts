import { HttpErrorResponse } from '@angular/common/http';

/**
 * User-facing texts for the stable error codes of the backend (see docs/ERRORI_UI.md).
 * The backend never sends texts for the user: the UI always translates from the code.
 */
const MESSAGES: Readonly<Record<string, string>> = {
  INTERNAL_ERROR: $localize`:@@error.INTERNAL_ERROR:Si è verificato un errore imprevisto. Riprova più tardi.`,
  VALIDATION_FAILED: $localize`:@@error.VALIDATION_FAILED:Alcuni dati non sono validi.`,
  UNAUTHENTICATED: $localize`:@@error.UNAUTHENTICATED:La sessione è scaduta. Accedi di nuovo.`,
  FORBIDDEN: $localize`:@@error.FORBIDDEN:Non hai i permessi per questa operazione.`,
  NOT_FOUND: $localize`:@@error.NOT_FOUND:Elemento non trovato.`,
  CONFLICT: $localize`:@@error.CONFLICT:L'operazione è in conflitto con lo stato attuale.`,
  RATE_LIMITED: $localize`:@@error.RATE_LIMITED:Troppe richieste. Riprova tra poco.`,
  SERVICE_UNAVAILABLE: $localize`:@@error.SERVICE_UNAVAILABLE:Il servizio non è raggiungibile. Riprova più tardi.`,
  CSRF_HEADER_MISSING: $localize`:@@error.CSRF_HEADER_MISSING:Richiesta non valida. Ricarica la pagina.`,
  LOGIN_FAILED: $localize`:@@error.LOGIN_FAILED:Accesso non riuscito. Riprova.`,
  LOGIN_UNAVAILABLE: $localize`:@@error.LOGIN_UNAVAILABLE:Il servizio di accesso non risponde. Riprova tra qualche istante.`,
  ACCOUNT_NO_ACCESS: $localize`:@@error.ACCOUNT_NO_ACCESS:Per usare WineMatch serve la verifica della maggiore età.`,
  ACCOUNT_SUSPENDED: $localize`:@@error.ACCOUNT_SUSPENDED:Il tuo account è sospeso.`,
  SUSPEND_SELF: $localize`:@@error.SUSPEND_SELF:Non puoi sospendere il tuo account.`,
  DRINK_NOT_FOUND: $localize`:@@error.DRINK_NOT_FOUND:Bevanda non trovata.`,
  DRINK_NOT_PENDING: $localize`:@@error.DRINK_NOT_PENDING:Questa proposta è già stata valutata.`,
  DRINK_CATEGORY_IN_USE: $localize`:@@error.DRINK_CATEGORY_IN_USE:Questa bevanda è già in una scheda o in un post: la categoria non si può più cambiare.`,
  DRINK_NOT_APPROVED: $localize`:@@error.DRINK_NOT_APPROVED:La bevanda è ancora in attesa di approvazione.`,
  DRINK_LABEL_NOT_FOUND: $localize`:@@error.DRINK_LABEL_NOT_FOUND:Foto dell'etichetta non trovata.`,
  PROFILE_NOT_FOUND: $localize`:@@error.PROFILE_NOT_FOUND:Profilo non trovato.`,
  TASTE_ENTRY_NOT_FOUND: $localize`:@@error.TASTE_ENTRY_NOT_FOUND:La bevanda non è nella scheda.`,
  TASTE_ENTRY_EXISTS: $localize`:@@error.TASTE_ENTRY_EXISTS:La bevanda è già nella tua scheda.`,
  VINTAGE_NOT_FOUND: $localize`:@@error.VINTAGE_NOT_FOUND:Annata non trovata.`,
  PLACE_SEARCH_UNAVAILABLE: $localize`:@@error.PLACE_SEARCH_UNAVAILABLE:La ricerca delle città non risponde. Riprova tra poco.`,
  CHAT_SELF: $localize`:@@error.CHAT_SELF:Non puoi scrivere a te stesso.`,
  CONVERSATION_NOT_FOUND: $localize`:@@error.CONVERSATION_NOT_FOUND:Chat non trovata: forse è scaduta senza risposta.`,
  DEVICE_NOT_FOUND: $localize`:@@error.DEVICE_NOT_FOUND:Questo browser non è più collegato alle tue chat. Ricarica la pagina.`,
  DEVICE_LIMIT_REACHED: $localize`:@@error.DEVICE_LIMIT_REACHED:Troppi browser collegati alle chat: togline uno dalla pagina Chat.`,
  CHAT_EPOCH_CONFLICT: $localize`:@@error.CHAT_EPOCH_CONFLICT:La chat è cambiata mentre scrivevi. Riprova.`,
  CHAT_FILE_NOT_FOUND: $localize`:@@error.CHAT_FILE_NOT_FOUND:Foto non trovata.`,
  CHAT_FILE_TOO_LARGE: $localize`:@@error.CHAT_FILE_TOO_LARGE:La foto è troppo grande.`,
  STORAGE_UNAVAILABLE: $localize`:@@error.STORAGE_UNAVAILABLE:L'archivio delle foto non risponde. Riprova più tardi.`,
  PUSH_UNAVAILABLE: $localize`:@@error.PUSH_UNAVAILABLE:Le notifiche push non sono disponibili su questo server.`,
  CANNOT_LIKE_SELF: $localize`:@@error.CANNOT_LIKE_SELF:Non puoi mettere mi piace alla tua scheda.`,
  FOLLOW_SELF: $localize`:@@error.FOLLOW_SELF:Non puoi seguire te stesso.`,
  FOLLOW_REQUEST_NOT_FOUND: $localize`:@@error.FOLLOW_REQUEST_NOT_FOUND:La richiesta non c'è più.`,
  PROFILE_PHOTO_NOT_FOUND: $localize`:@@error.PROFILE_PHOTO_NOT_FOUND:Foto non trovata.`,
  PROFILE_PHOTO_LIMIT_REACHED: $localize`:@@error.PROFILE_PHOTO_LIMIT_REACHED:Hai già 6 foto: eliminane una per aggiungerne un'altra.`,
  PHOTO_INVALID: $localize`:@@error.PHOTO_INVALID:Il file non è un'immagine valida (JPEG, PNG o WebP).`,
  PHOTO_TOO_LARGE: $localize`:@@error.PHOTO_TOO_LARGE:La foto è troppo grande (massimo 15 MB).`,
  POST_NOT_FOUND: $localize`:@@error.POST_NOT_FOUND:Post non trovato.`,
  POSTS_PRIVATE: $localize`:@@error.POSTS_PRIVATE:I post sono visibili solo ai follower accettati.`,
  EVENT_NOT_FOUND: $localize`:@@error.EVENT_NOT_FOUND:Evento non trovato: forse è stato eliminato o è privato.`,
  EVENT_PHOTO_LIMIT_REACHED: $localize`:@@error.EVENT_PHOTO_LIMIT_REACHED:Un evento può avere al massimo 6 foto.`,
  EVENT_PHOTO_REQUIRED: $localize`:@@error.EVENT_PHOTO_REQUIRED:Un evento deve avere almeno una foto.`,
  EVENT_INVITE_FORBIDDEN: $localize`:@@error.EVENT_INVITE_FORBIDDEN:Non puoi invitare altre persone a questo evento.`,
  EVENT_GROUP_CHAT_DISABLED: $localize`:@@error.EVENT_GROUP_CHAT_DISABLED:La chat di gruppo di questo evento è spenta: accendila dalle opzioni dell'evento.`,
  EVENT_ANSWERS_DISABLED: $localize`:@@error.EVENT_ANSWERS_DISABLED:L'organizzatore non ha attivato le risposte per questo evento.`,
  EVENT_GUESTS_PRIVATE: $localize`:@@error.EVENT_GUESTS_PRIVATE:La lista degli invitati è visibile solo all'organizzatore.`,
  EVENT_IMPORT_HOST_NOT_ALLOWED: $localize`:@@error.EVENT_IMPORT_HOST_NOT_ALLOWED:Si possono importare solo link di Instagram o Facebook.`,
  COMMENT_NOT_FOUND: $localize`:@@error.COMMENT_NOT_FOUND:Commento non trovato.`,
  BLOCK_SELF: $localize`:@@error.BLOCK_SELF:Non puoi bloccare te stesso.`,
  REPORT_SELF: $localize`:@@error.REPORT_SELF:Non puoi segnalare un tuo contenuto.`,
  REPORT_NOT_FOUND: $localize`:@@error.REPORT_NOT_FOUND:Segnalazione non trovata.`,
  REPORT_ALREADY_REVIEWED: $localize`:@@error.REPORT_ALREADY_REVIEWED:Questa segnalazione è già stata gestita.`,
  REPORT_REMOVAL_UNSUPPORTED: $localize`:@@error.REPORT_REMOVAL_UNSUPPORTED:Questo contenuto non si può rimuovere da qui: gestiscilo dalla console di Keycloak o archivia la segnalazione.`,
  IDENTITY_UNAVAILABLE: $localize`:@@error.IDENTITY_UNAVAILABLE:Il servizio degli account non risponde. Riprova più tardi.`,
  AGE_DECLARATION_NOT_FOUND: $localize`:@@error.AGE_DECLARATION_NOT_FOUND:Non hai ancora dichiarato la tua età.`,
};

/** Texts of the per-field codes of a VALIDATION_FAILED (`problems: [{ key, code }]`). */
const FIELD_MESSAGES: Readonly<Record<string, string>> = {
  REQUIRED: $localize`:@@field.REQUIRED:Campo obbligatorio.`,
  TOO_SHORT: $localize`:@@field.TOO_SHORT:Troppo corto.`,
  TOO_LONG: $localize`:@@field.TOO_LONG:Troppo lungo.`,
  INVALID_FORMAT: $localize`:@@field.INVALID_FORMAT:Valore non valido.`,
  OUT_OF_RANGE: $localize`:@@field.OUT_OF_RANGE:Valore fuori dall'intervallo consentito.`,
  DUPLICATE: $localize`:@@field.DUPLICATE:Valore già presente.`,
  NOT_MUTUAL: $localize`:@@field.NOT_MUTUAL:Puoi taggare solo chi segui e ti segue.`,
};

const FALLBACK = MESSAGES['INTERNAL_ERROR'];

/** The text of a code; unknown codes get the generic message. */
export function errorMessage(code: string | null | undefined): string {
  return (code && MESSAGES[code]) || FALLBACK;
}

/** The text of a failed API call, from the `code` of its ProblemDetails. */
export function errorMessageOf(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status === 0) {
    return MESSAGES['SERVICE_UNAVAILABLE'];
  }

  const body = error instanceof HttpErrorResponse ? (error.error as { code?: unknown } | null) : null;
  return errorMessage(typeof body?.code === 'string' ? body.code : null);
}

/** Per-field texts of a failed call: `{ birthDate: 'Valore fuori…' }`; empty when the error has no `problems`. */
export function fieldErrorsOf(error: unknown): Readonly<Record<string, string>> {
  const body = error instanceof HttpErrorResponse ? (error.error as { problems?: unknown } | null) : null;
  const problems = Array.isArray(body?.problems) ? (body.problems as { key?: unknown; code?: unknown }[]) : [];
  const result: Record<string, string> = {};
  for (const problem of problems) {
    if (typeof problem.key === 'string' && typeof problem.code === 'string') {
      result[problem.key] = FIELD_MESSAGES[problem.code] ?? FIELD_MESSAGES['INVALID_FORMAT'];
    }
  }
  return result;
}
