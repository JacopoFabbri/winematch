# WineMatch

Social del gusto e app di incontri: una scheda di vini, birre e amari, una pool di profili simili e diversi, chat,
follower ed eventi. Piano e stato: [docs/PIANO.md](docs/PIANO.md). Codici d'errore: [docs/ERRORI_UI.md](docs/ERRORI_UI.md).

## Struttura

| Cartella | Cosa |
|---|---|
| `src/WineMatch.AppHost` | Aspire: avvia tutto in locale (PostgreSQL, Keycloak, RabbitMQ, Mailpit, servizi, sito) |
| `src/WineMatch.ServiceDefaults` | Avvio comune dei servizi: log NLog, telemetria, health, errori con codice, messaggi RabbitMQ |
| `src/WineMatch.Api` | Gateway (BFF): login con Keycloak, cookie di sessione, API `api/v1`, ricerca città (OSM) |
| `src/WineMatch.Catalog` | Catalogo di vini, birre e amari (schema `catalog`): seed, import mensile da Open Food Facts e Wikidata, ricerca, proposte e importate da approvare |
| `src/WineMatch.Profiles` | Profili e schede gusti (schema `profiles`): classifiche, voti, note, annate, account di prova |
| `src/WineMatch.Discovery` | Pool (schema `discovery`): vettore dei gusti, card simili e diverse, filtri, profili già visti, like alle schede |
| `src/WineMatch.Chat` | Chat (schema `chat`): chat temporanee e definitive, chat di gruppo degli eventi, dispositivi e chiavi MLS, messaggi cifrati, scadenza a 30 giorni |
| `src/WineMatch.Notifications` | Notifiche (schema `notifications`): campanella, push del browser (Web Push/VAPID), email, preferenze |
| `src/WineMatch.Social` | Post di assaggio (schema `social`): foto, voto, annata, locale OSM, tag dei reciproci, like, commenti, feed |
| `src/WineMatch.Events` | Eventi (schema `events`): foto, date, città e luogo OSM, pubblici/privati, opzioni dell'organizzatore, inviti, risposte, commenti, eventi della pool |
| `src/WineMatch.Infra` | Codice condiviso con dipendenze pesanti: storage dei file (cartella locale o S3), riduzione delle immagini (SkiaSharp → WebP) |
| `web` | Sito Angular con `@jacopofabbri/ui-kit`, in 5 lingue (it, en, fr, de, es) |
| `deploy` | Immagine del sito (Caddy) |
| `tests` | Test xUnit |

## Sviluppo

Serve: .NET SDK 10, Node 22, Docker Desktop avviato, il certificato di sviluppo (`dotnet dev-certs https --trust`)
e, per un `npm install` senza cache, `NODE_AUTH_TOKEN` (PAT classic con solo `read:packages`) per la ui-kit.

```powershell
cd src/WineMatch.AppHost
dotnet run
```

- Sito: http://localhost:4300 (solo italiano in sviluppo; le altre lingue esistono nella build di produzione).
- Keycloak: https://localhost:8180, realm `WineMatch`. Utenti: `prova` e `prova2` (con accesso, profilo e scheda
  caricati all'avvio), `admin` (anche amministratore: approva le bevande proposte), `ospite` (senza verifica
  dell'età). La password è il parametro `test-user-password` nella dashboard di Aspire.
- PostgreSQL: un database `winematch`, uno schema per servizio; le migrazioni le applica ogni servizio all'avvio.
- RabbitMQ: exchange `winematch`; Profiles pubblica `ProfileChanged` a ogni modifica di profilo o scheda e Discovery
  aggiorna la pool (più un riallineamento periodico, `Discovery:SyncInterval`). Console di gestione nella dashboard.
- Il realm si importa solo se non esiste: dopo una modifica di `Realms/WineMatch-realm.json` va cancellato il volume
  `winematch-aspire-keycloak` (si perdono gli account creati a mano in sviluppo).
- Email di Keycloak (verifica, reset password) e delle notifiche: Mailpit, link nella dashboard.
- Chat: cifrate end-to-end con MLS (`ts-mls`) nel browser; il server vede solo testo cifrato. Ogni browser è un
  dispositivo con le sue chiavi (IndexedDB) e legge solo i messaggi arrivati dopo essere stato aggiunto. Le foto
  cifrate stanno in `%LOCALAPPDATA%/WineMatch/dev-files` (driver `Local` di `FileStorage`).
- Tempo reale: il gateway espone `GET /api/v1/events` (Server-Sent Events) alimentato da RabbitMQ.
- Push del browser: si attivano da *Notifiche → Impostazioni*; le chiavi VAPID le genera il servizio Notifications
  al primo avvio e le salva nel suo schema.
- Foto del profilo e dei post: le riceve il gateway, le riduce in WebP e le salva nella stessa cartella delle foto delle
  chat (`profile-photos/`, `post-photos/`); Profiles e Social salvano solo id e misure. All'avvio il gateway crea
  foto segnaposto e post d'esempio per `prova` e `prova2` (che si seguono a vicenda).
- Eventi: anche le loro foto le riceve il gateway (`event-photos/`); Events salva solo id e misure. L'import da un link
  legge solo l'anteprima Open Graph di Instagram e Facebook, mai indirizzi privati. Il seed crea un evento pubblico di
  `prova` e uno privato di `prova2`, ognuno con l'altro tra gli invitati (in "Inviti ricevuti").
- Scansione etichette (`/scan`): il testo lo legge il browser con `tesseract.js`; motore e modello inglese sono copiati
  da `node_modules` in `/ocr/` dalla build (`angular.json`, assets) e scaricati solo alla prima scansione. Al server
  arriva solo il testo (`POST /api/v1/drinks/label-matches`), mai la foto.

- Sicurezza: blocchi e segnalazioni in Profiles, applicati dal gateway; i moderatori (`admin`) gestiscono le
  segnalazioni da `/admin/reports`. La cancellazione dell'account (*Modifica profilo*) cancella i dati in tutti i
  servizi, i file e l'utente Keycloak, con il service account del client `winematch-web`.
- Verifica dell'età: in sviluppo il fornitore è finto (`AgeVerification__Provider=Development`) e dice sempre
  "maggiorenne": con `ospite` si prova il flusso da *Verifica l'età*.
- Su un volume Keycloak creato prima della fase 8 il service account va attivato una volta (oppure si cancella il
  volume `winematch-aspire-keycloak`):

  ```bash
  docker exec -it <container keycloak> bash
  cd /opt/keycloak/bin
  ./kcadm.sh config credentials --server http://localhost:8080 --realm master --user admin   # password: parametro keycloak-admin-password
  ID=$(./kcadm.sh get clients -r WineMatch -q clientId=winematch-web --fields id --format csv --noquotes)
  ./kcadm.sh update clients/$ID -r WineMatch -s serviceAccountsEnabled=true
  ./kcadm.sh add-roles -r WineMatch --uusername service-account-winematch-web --cclientid realm-management --rolename manage-users --rolename view-realm
  ```

Test: `dotnet test --solution WineMatch.slnx` e, in `web`, `npx ng test --watch=false`.

## Testi e lingue

I testi sono in italiano nel codice (`i18n`, `$localize`). Dopo averne aggiunti o cambiati:

```powershell
cd web
npm run i18n   # aggiorna src/locale/messages.json
```

poi si aggiornano `src/locale/messages.{en,fr,de,es}.json`: la build di produzione fallisce se manca una traduzione.

La lingua la sceglie il browser: un indirizzo senza prefisso (dopo il login, un link condiviso) va alla prima lingua di
`Accept-Language` che il sito parla, altrimenti all'italiano (`deploy/Caddyfile`). Nella pagina non c'è un selettore.

## Rilascio

`git tag vX.Y.Z && git push origin vX.Y.Z`: la Release pubblica `winematch-api`, `winematch-catalog`,
`winematch-profiles`, `winematch-discovery`, `winematch-chat`, `winematch-notifications`, `winematch-social`,
`winematch-events` e `winematch-web` su GHCR, Flux le porta nel cluster (`apps/winematch` del repository
`k8s-lab-01`). La prima messa in produzione, passo per passo: `docs/DEPLOY.md`.

## Account di prova in produzione

Si creano `prova` e `prova2` dalla console di Keycloak, già verificati (ruolo `winematch-user`), poi un admin carica
profilo e scheda una volta sola, con gli id Keycloak dei due account:

```http
POST /api/v1/admin/test-accounts
{ "provaUserId": "<id di prova>", "prova2UserId": "<id di prova2>" }
```

È idempotente: richiamarlo aggiunge solo ciò che manca e non cambia ciò che c'è.
