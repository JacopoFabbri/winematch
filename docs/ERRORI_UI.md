# Codici d'errore

Ogni errore delle API è un ProblemDetails (RFC 9457) con l'estensione `code` (stabile) e `traceId`. Il frontend mostra
il testo a partire dal codice (`web/src/app/core/errors/error-messages.ts`), mai dal messaggio tecnico. Un codice non
cambia mai significato: una situazione nuova vuole un codice nuovo.

Sorgente dei codici: `src/WineMatch.ServiceDefaults/Errors/ErrorCodes.cs`.

| Codice | HTTP | Quando |
|---|---|---|
| `INTERNAL_ERROR` | 500 | Errore imprevisto (il dettaglio si vede solo in sviluppo) |
| `VALIDATION_FAILED` | 400 | Dati non validi |
| `UNAUTHENTICATED` | 401 | Nessuna sessione, o sessione scaduta |
| `FORBIDDEN` | 403 | Sessione senza il permesso richiesto (es. admin) |
| `NOT_FOUND` | 404 | Risorsa inesistente, o di un altro utente |
| `CONFLICT` | 409 | In conflitto con lo stato attuale |
| `RATE_LIMITED` | 429 | Troppe richieste; con `Retry-After` e `retryAfterSeconds` quando si conosce l'attesa. Il login è una navigazione: torna a `/login?error=RATE_LIMITED` |
| `SERVICE_UNAVAILABLE` | 503 | Un servizio interno non risponde |
| `CSRF_HEADER_MISSING` | 403 | Richiesta non GET senza l'header `X-CSRF: 1` |
| `LOGIN_FAILED` | — | Navigazione: il gateway torna a `/login?error=LOGIN_FAILED` se Keycloak segnala un errore |
| `LOGIN_UNAVAILABLE` | — | Navigazione: il gateway torna a `/login?error=LOGIN_UNAVAILABLE` se Keycloak non risponde (es. si sta riavviando) |
| `ACCOUNT_NO_ACCESS` | 403 | Account senza il ruolo `winematch-user`: manca la verifica dell'età |
| `ACCOUNT_SUSPENDED` | 403 | Account sospeso da un admin: nessun accesso, nemmeno rifacendo la dichiarazione 18+; restano logout, esportazione e cancellazione dell'account |
| `SUSPEND_SELF` | 400 | Un admin prova a sospendere sé stesso |
| `DRINK_NOT_FOUND` | 404 | Bevanda inesistente (per un utente, anche una non visibile: né approvata né importata completa, e non proposta da lui) |
| `DRINK_LABEL_NOT_FOUND` | 404 | Foto dell'etichetta inesistente, sostituita o di una bevanda che l'utente non vede |
| `DRINK_NOT_PENDING` | 409 | Proposta già approvata o rifiutata da un altro admin; oppure chi l'ha proposta carica la foto dell'etichetta dopo la revisione |
| `DRINK_CATEGORY_IN_USE` | 409 | L'admin cambia la categoria di una bevanda già in una scheda o in un post |
| `DRINK_NOT_APPROVED` | 409 | Si aggiunge alla scheda (o a un post) una bevanda non visibile: in attesa e incompleta, o rifiutata |
| `PROFILE_NOT_FOUND` | 404 | L'utente non ha ancora creato il profilo (il sito apre la creazione) |
| `TASTE_ENTRY_NOT_FOUND` | 404 | La bevanda non è nella scheda |
| `TASTE_ENTRY_EXISTS` | 409 | La bevanda è già nella scheda |
| `VINTAGE_NOT_FOUND` | 404 | L'annata non è nella bevanda della scheda |
| `PLACE_SEARCH_UNAVAILABLE` | 503 | La ricerca delle città (Photon, OpenStreetMap) non risponde |
| `CANNOT_LIKE_SELF` | 400 | Like alla propria scheda |
| `CHAT_SELF` | 400 | Chat con se stessi |
| `CONVERSATION_NOT_FOUND` | 404 | Chat inesistente, di altri, o scaduta senza risposta |
| `DEVICE_NOT_FOUND` | 404 | Dispositivo della chat inesistente o tolto (il browser si registra di nuovo) |
| `DEVICE_LIMIT_REACHED` | 409 | Troppi browser registrati per le chat: se ne toglie uno dalla pagina Chat |
| `CHAT_EPOCH_CONFLICT` | 409 | Messaggio MLS per un'epoca vecchia: il browser si allinea e riprova da solo (non si mostra) |
| `CHAT_FILE_NOT_FOUND` | 404 | Foto della chat inesistente |
| `CHAT_FILE_TOO_LARGE` | 413 | Foto cifrata oltre 8 MB |
| `STORAGE_UNAVAILABLE` | 503 | Lo storage dei file non risponde |
| `PUSH_UNAVAILABLE` | 503 | Il server non ha le chiavi push |
| `FOLLOW_SELF` | 400 | Follow a se stessi |
| `FOLLOW_REQUEST_NOT_FOUND` | 404 | Richiesta di follow da accettare inesistente o già ritirata |
| `PROFILE_PHOTO_NOT_FOUND` | 404 | Foto del profilo inesistente, o non visibile a chi la chiede (non follower) |
| `PROFILE_PHOTO_LIMIT_REACHED` | 409 | Già 6 foto nel profilo |
| `PHOTO_INVALID` | 400 | Il file non è un JPEG, PNG o WebP valido, o supera 50 megapixel |
| `PHOTO_TOO_LARGE` | 413 | Foto oltre 15 MB |
| `POST_NOT_FOUND` | 404 | Post inesistente o non visibile (né autore, né taggato, né follower accettato) |
| `POSTS_PRIVATE` | 403 | Lista dei post di un profilo che non si segue |
| `COMMENT_NOT_FOUND` | 404 | Commento inesistente, o da cancellare senza esserne autore né proprietario del post |
| `EVENT_NOT_FOUND` | 404 | Evento inesistente o non visibile (privato e non invitati), o da cambiare senza esserne l'organizzatore |
| `EVENT_PHOTO_LIMIT_REACHED` | 409 | L'evento ha già 6 foto |
| `EVENT_PHOTO_REQUIRED` | 409 | Si toglie l'ultima foto di un evento (ne serve almeno una) |
| `EVENT_INVITE_FORBIDDEN` | 403 | Invito a un evento privato senza esserne l'organizzatore o un invitato con l'opzione "gli invitati possono invitare" |
| `EVENT_ANSWERS_DISABLED` | 409 | Risposta a un evento in cui l'organizzatore non ha attivato le risposte |
| `EVENT_GUESTS_PRIVATE` | 403 | Lista degli invitati chiesta da chi non è l'organizzatore, con l'opzione "lista visibile" spenta o senza invito |
| `EVENT_GROUP_CHAT_DISABLED` | 409 | L'organizzatore apre la chat di gruppo di un evento con l'opzione "chat di gruppo" (o le risposte) spenta |
| `EVENT_IMPORT_HOST_NOT_ALLOWED` | 400 | Import da un link che non è di Instagram o Facebook |
| `BLOCK_SELF` | 400 | Blocco di se stessi |
| `REPORT_SELF` | 400 | Segnalazione di un proprio contenuto |
| `REPORT_NOT_FOUND` | 404 | Segnalazione inesistente (coda dei moderatori) |
| `REPORT_ALREADY_REVIEWED` | 409 | Segnalazione già gestita o archiviata |
| `REPORT_REMOVAL_UNSUPPORTED` | 409 | "Rimuovi" su un profilo o una chat: si gestiscono dalla console di Keycloak |
| `IDENTITY_UNAVAILABLE` | 503 | L'API admin di Keycloak è spenta o non risponde (cancellazione account, verifica dell'età) |
| `AGE_DECLARATION_NOT_FOUND` | 404 | L'account non ha ancora fatto l'autodichiarazione 18+ (o è stato creato dall'admin) |
| `MESSAGE_PROCESSING_FAILED` | — | Solo nei log: un messaggio RabbitMQ è finito nella coda degli scartati (DLQ) dopo i tentativi |

## Errori per campo

Con `VALIDATION_FAILED` l'estensione `problems: [{ key, code }]` elenca i campi non validi (`key` in camelCase).
Sorgente: `src/WineMatch.ServiceDefaults/Errors/FieldErrorCodes.cs`.

| Codice | Quando |
|---|---|
| `REQUIRED` | Campo obbligatorio vuoto |
| `TOO_SHORT` / `TOO_LONG` | Lunghezza fuori dai limiti |
| `INVALID_FORMAT` | Formato sbagliato (es. paese non di due lettere) |
| `OUT_OF_RANGE` | Numero o data fuori dall'intervallo (voto 1-100, età 18+, annata dal 1800 a oggi) |
| `DUPLICATE` | Valore già presente |
| `NOT_MUTUAL` | Tag di una persona senza follow reciproco (`taggedUserIds`) |

## Codici interni dell'import del catalogo

Non arrivano al browser: restano nella tabella `catalog.import_runs` e nei log del Catalog.

| Codice | Quando |
|---|---|
| `IMPORT_SOURCE_UNAVAILABLE` | La fonte (Open Food Facts, Wikidata, Commons) non risponde o risponde con un errore dopo i tentativi |
| `IMPORT_SOURCE_INVALID` | La risposta della fonte non è il JSON atteso |
| `IMPORT_FAILED` | Altro errore durante l'import |
