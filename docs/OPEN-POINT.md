# WineMatch — piano per chiudere gli open point

> **Stato (29/12/2026):** sezioni 2 e 4 chiuse e sezione 3 decisa (opzione A per tutti i punti; nella 3 restano aperti 3.2 e 3.7), 1.3 fatto, 1.4 in Report-Only, parte tecnica di 1.2 fatta. Raccolta di tutti gli open point di `PIANO.md` (fasi 4-10) e di quelli emersi dopo, divisi
> per tema. Per ognuno: le opzioni e quella consigliata (**★**). Le decisioni spettano all'utente: niente si
> implementa finché non è scelto. Dopo la scelta, il punto si sposta in `PIANO.md` come fatto o come regola.

Legenda della priorità: **P1** prima di aprire il sito al pubblico, **P2** presto, **P3** quando serve.

## 1. Lancio pubblico (bloccano l'apertura)

### ~~1.1 Fornitore della verifica 18+~~ → ✅ autodichiarazione (29/12/2026)
Scelta dell'utente: solo autodichiarazione (opzione C), con la data di nascita (almeno 18 anni) e la spunta
"Dichiaro di essere maggiorenne", registrate in Profiles con data e ora. SPID/CIE (B) non si fa: richiederebbe
l'accreditamento come fornitore di servizi o un aggregatore a pagamento. Il fornitore esterno e il suo flusso sono
stati tolti dal codice. Se un giorno si aggiunge SPID/CIE: segno "età verificata" sul profilo (scelta dell'utente).
- **A ★** Fornitore a doppio anonimato già usato in Italia per le regole AGCOM (es. app di identità digitale o
  verifica con documento + selfie di un fornitore europeo): l'app riceve solo "maggiorenne sì/no". Costo per verifica.
- **B** SPID/CIE con solo l'attributo dell'età: gratis o quasi, ma solo per residenti in Italia (il sito è in 5 lingue).
- **C** Autodichiarazione con data di nascita: zero costi, nessuna garanzia; non rispetta la regola decisa.

Da decidere: fornitore, budget per verifica, paesi coperti. Poi: client vero, pagina privacy, test end-to-end.

### 1.2 Privacy policy completa — P1 (scelta: A)
Fatto il 29/12/2026 (parte tecnica, compresa l'autodichiarazione 18+): Brevo e Photon di komoot citati per nome, diritto di scaricare i dati.
**Da te:** titolare e contatto, luogo dei server (da confermare: il datacenter Contabo del VPS), base giuridica.
- **A ★** La completi tu con i dati del titolare; io preparo le sezioni tecniche (dati, durate, fornitori, fonti del catalogo).
- **B** Generatore a pagamento (iubenda o simili) collegato dalla pagina.

### ~~1.3 Esportazione dei dati (portabilità GDPR)~~ → ✅ fatta (29/12/2026, opzione A)
`GET api/v1/account/export` (anche senza verifica 18+): ZIP con `profile.json`, `posts.json`, `events.json`,
`chats.json` (solo metadati: il contenuto è cifrato), `pool.json`, `notifications.json`, `catalog-proposals.json` e
`photos/` (profilo, post, eventi). Ogni servizio espone `GET internal/<area>/users/{userId}/export`. Bottone "Scarica i
miei dati" in "Modifica profilo". Le chiavi delle iscrizioni push restano fuori.
- **A** Endpoint `GET api/v1/me/export` orchestrato dal gateway (come la cancellazione): un JSON per servizio più le foto in uno ZIP. Le chat cifrate restano fuori (il server non le legge): lo si dice.
- **B** Richiesta via email evasa a mano dall'admin, con un tempo massimo di 30 giorni.

### 1.4 Content-Security-Policy — P1 (in Report-Only dal 29/12/2026)
Caddy (`deploy/Caddyfile`) manda `Content-Security-Policy-Report-Only` con `report-uri /api/v1/csp-reports`; il gateway
scrive ogni violazione nel log (`CSP violation: <direttiva> blocked <origine/percorso> on <pagina>`, senza query né
dati dell'utente). La build non mette più CSS critico inline (`inlineCritical: false`), che avrebbe richiesto un
gestore `onload` inline. Il web non carica nulla da altre origini (niente tile OSM).
**Da fare:** dopo qualche giorno di uso vero, cercare in Grafana `CSP violation`; se non ci sono violazioni del sito,
passare l'intestazione a `Content-Security-Policy` (una riga nel Caddyfile) e togliere il commento in
`apps/winematch/ingress.yaml` di `k8s-lab-01`.
- **A ★ (scelta)** CSP prima in `Report-Only` per qualche giorno, poi bloccante: `default-src 'self'`, `worker-src 'self'`,
  `script-src 'self' 'wasm-unsafe-eval'` (OCR e MLS), `img-src 'self' data: blob:`, tile OSM, `connect-src 'self'`.
- **B** Subito bloccante: più rapido, rischia di rompere OCR, push o chat finché non si prova tutto.

### ~~1.5 Foto senza backup~~ → ✅ tutto in locale (29/12/2026)
Scelta dell'utente: per ora tutti i file restano sul volume locale `api-files`, niente su R2 (né driver S3 né copia
notturna). Conseguenza accettata: se il nodo muore, le foto degli utenti e gli allegati delle chat si perdono. Il
driver S3 resta in `Infra/Storage`, spento (`FileStorage__Driver=Local`).
Anche il database `winematch` è fuori dal backup notturno su R2; restano gli account, nel backup condiviso di Keycloak.

### ~~1.6 Verifica visiva della navigazione nuova~~ → ✅ fatta (29/12/2026)
Build vera con un gateway finto (utente con accesso, admin, 3 vini), screenshot con Edge headless in emulazione
telefono (390×844) e PC (1440×900): barra in basso, foglio "Altro", rail. Corretto: le pagine toccavano i bordi
(`main` senza margini). Resta da guardare in produzione con un account vero.

## 2. Sicurezza e moderazione

Scelta dell'utente (29/12/2026): **opzione A per tutti i cinque punti**. Le parti sotto "da confermare" sono default
scelti durante lo sviluppo, reversibili.

### ~~2.1 Codice di sicurezza delle chat~~ → ✅ fatto (29/12/2026, opzione A)
Pulsante "Codice di sicurezza" nella chat: 60 cifre (12 gruppi da 5) e un QR, calcolati nel browser dalle chiavi di firma
di tutti i dispositivi del gruppo MLS (SHA-512, `core/chat/safety-code.ts`), uguali dai due lati. Si confronta a voce, o
fotografando il QR dell'altro (la foto resta nel browser); se coincide la chat è "Verificata". Quando il codice cambia
compare un avviso che resta finché non si tocca "Ho capito" o si rifà il confronto, e la verifica decade.
Limiti: il primo codice visto su un browser è preso per buono finché non lo si confronta; un server disonesto potrebbe
anche servire un JavaScript modificato, e da quello il codice non protegge.
**Da confermare:**
- il codice cambia (con l'avviso) anche quando si aggiunge o si toglie un **proprio** browser;
- l'avviso **non blocca l'invio**: un messaggio spedito prima di vederlo arriva anche al dispositivo nuovo. Alternativa:
  nelle chat verificate chiedere conferma prima del primo invio dopo un cambio (come Signal).

Il QR è un'immagine generata nell'app (`uqr`, lettura con `jsqr`); se serve altrove diventa un `ui-qr-code` della `ui-kit`.

### ~~2.2 Metadati delle chat in chiaro~~ → ✅ fatto (29/12/2026, opzione A)
Due interruttori nella pagina Chat, per tutte le chat: "Conferme di lettura" e "«Sta scrivendo…»", accesi di default
(tabella `preferences` di Chat, `GET`/`PUT api/v1/chat/preferences`). Con "sta scrivendo…" spento il browser non manda
nulla. L'ora di lettura il server la salva comunque (serve ai "da leggere") ma non la mostra a nessun altro, nemmeno
nell'esportazione dei dati dell'altra persona. Chi scrive a chi e quando resta visibile al server: è scritto nella privacy.
**Da confermare:** vale nei due sensi (chi le spegne non vede quelle degli altri, come in Signal e WhatsApp).

### ~~2.3 Segnalazioni~~ → ✅ fatto (29/12/2026, opzione A)
- **Proprietario ed estratto** li legge il gateway dal servizio proprietario; il browser manda solo tipo e id (e, per le
  chat, i messaggi decifrati: non verificabili, l'admin lo vede scritto).
- **Notifica all'autore** quando un admin rimuove un contenuto (`ContentRemoved`: in app, push, email, 5 lingue, con
  le stesse preferenze delle altre); dice il tipo di contenuto, non il motivo né chi ha segnalato.
- **"Sospendi l'account"** e "Riattiva l'account" in `/admin/reports`. Oltre a togliere il ruolo in Keycloak si salva la
  sospensione in Profiles (tabella `suspensions`): il solo ruolo non bastava, perché resta nel cookie di sessione e una
  nuova dichiarazione 18+ lo ridarebbe. Chi è sospeso vede "Account sospeso" e può solo uscire o eliminare l'account (l'esportazione dei dati resta aperta nell'API).
- Corretto insieme: la rimozione di un commento da parte dell'admin falliva in silenzio se l'autore non vedeva più il post.

**Da confermare:**
- i contenuti e la scheda nella pool di chi è sospeso **restano visibili** (si rimuovono con le segnalazioni);
- se Profiles non risponde, il controllo della sospensione **lascia passare** (e lo scrive nel log) invece di chiudere il sito a tutti;
- con più repliche del gateway una sospensione arriva alle altre in al più 30 s;
- eliminando l'account si cancella anche la sospensione: la stessa persona può registrarsi di nuovo.

Le segnalazioni aperte prima di questa versione conservano proprietario ed estratto mandati dal browser.

### ~~2.4 Ritardi delle cache (blocchi 30 s, foto 1 min)~~ → ✅ si lascia così (29/12/2026, opzione A)
Con una replica del gateway il ritardo è al più quello indicato. Da riaprire se si aggiungono repliche: invalidazione con
un evento RabbitMQ (`UserBlocked`, `FollowEnded`).

### ~~2.5 Cosa il blocco non nasconde~~ → ✅ fatto (29/12/2026, opzione A)
Commenti e tag nei post spariscono tra due persone bloccate, nei due sensi (filtro nel Social, conteggi compresi); un tag
non apre più il post se autore e taggato si sono bloccati. Gli eventi pubblici restano.
**Da confermare:** i commenti agli **eventi** e i like non sono filtrati; gli altri utenti continuano a vedere i commenti
di una persona bloccata dall'autore del post.

## 3. Catalogo

Scelta dell'utente (29/12/2026): opzione A per tutti i punti. Le parti "da confermare" sono default scelti durante lo
sviluppo, reversibili.

### ~~3.1 Modifica prima dell'approvazione~~ → ✅ fatta (29/12/2026, opzione A)
"Correggi" nella coda `/admin/drinks`: nome, produttore, categoria e paese, solo finché la bevanda è in revisione
(`PUT api/v1/admin/drinks/{id}`). La categoria di una bevanda già in una scheda o in un post non cambia
(`DRINK_CATEGORY_IN_USE`): schede e post la salvano. Non c'è un avviso se il nome corretto è uguale a quello di
un'altra voce: il doppione va rifiutato a mano.
**Da confermare:** stile, regione e gradazione non si correggono (non erano nell'opzione scelta); una voce già approvata non
si corregge più.

### 3.2 Amari scarsi e nomi rumorosi — P3 (scelta: A)
Fatto il 29/12/2026: 38 amari in più nel seed, 57 in tutto (gradazione vuota, da completare se serve). Il seed salta una bevanda che
un import ha già portato con lo stesso nome e produttore. Il nome originale di una voce importata e corretta resta in
`catalog.drinks."ImportedName"`.
**Da controllare (utente):** nomi e produttori dei 38 amari, scritti da Claude senza una fonte (`Seed/drinks.json`).
**Da fare:** dopo un po' di correzioni vere, leggere le coppie e ricavarne le regole di pulizia (`OffProduct.CleanName`):
`select "ImportedName", "Name", "Producer" from catalog.drinks where "ImportedName" is not null;`

### ~~3.3 Cancellazione per fine licenza di una fonte~~ → ✅ fatta (29/12/2026, opzione A)
`POST api/v1/admin/drinks/sources/{OpenFoodFacts|Wikidata}/removal` con `{ "confirmation": "REMOVE <fonte>" }`: solo API,
nessun pulsante. Istruzioni e limiti in `DEPLOY.md` (sezione 10).
**Da confermare:** "non usata" segue i conteggi di schede e post, vecchi al più di un giorno se un messaggio si perde; le voci
usate restano con nome e produttore della fonte, senza la foto.

### ~~3.4 Rifiuto di una voce già usata~~ → ✅ resta com'è (29/12/2026, opzione A)
Una voce rifiutata resta nelle schede e nei post dove è stata aggiunta.

### ~~3.5 Cache del controllo di visibilità delle foto~~ → ✅ fatta (29/12/2026, opzione A)
Un minuto nel gateway, solo per le bevande visibili a tutti e una volta per tutti gli utenti (il browser di ognuno tiene
già le proprie copie). Una bevanda rifiutata può mostrare la foto ancora per un minuto.

### ~~3.6 Riconoscimento delle etichette sul server~~ → ✅ resta nel browser (29/12/2026, opzione A)
Se le scansioni falliscono spesso, si riapre: modello di visione sul server dietro `POST api/v1/drinks/label-scan`, con
costo per scansione e riga nella privacy.

### ~~3.8 Velocità di copia delle foto delle etichette~~ → ✅ in produzione (29/12/2026, opzione A)
`LabelImages__FetchEvery=00:01:00` nel Deployment `api` di `k8s-lab-01` (`apps/winematch/services.yaml`): al più
≈3.000 foto l'ora invece di 300, meno se la fonte risponde lentamente. Applicato da Flux alle 22:24 (commit `9fad64a`):
in quel momento 3.246 foto salvate, 17.878 in coda, nessuna fallita.

### ~~3.9 Popolarità esterna su due scale diverse~~ → ✅ resta com'è (29/12/2026, opzione A)
Da riguardare con l'ordine del catalogo dopo i primi mesi di uso.

### 3.7 `RemoveAllResilienceHandlers` sperimentale — P3 (scelta: A)
Si toglie la soppressione quando l'API diventa stabile: controllo a ogni aggiornamento di .NET.

## 4. Social ed eventi

Scelta dell'utente (29/12/2026): opzione A per tutti i punti. Le parti "da confermare" sono default scelti durante lo
sviluppo, reversibili.

### ~~4.1 Avatar nei commenti, tag ed eventi~~ → ✅ restano le iniziali (29/12/2026, opzione A)

### ~~4.2 Tag dopo la fine del follow~~ → ✅ fatto (29/12/2026, opzione A)
Il tag resta; chi è taggato ha "Togliti dal post" nella pagina del post (`DELETE api/v1/posts/{id}/tags/me`). Sparisce
anche la sua notifica del tag; se vedeva il post solo grazie al tag, non lo vede più.
**Da confermare:** l'autore non viene avvisato.

### ~~4.3 Liste follower/seguiti degli altri~~ → ✅ restano nascoste (29/12/2026, opzione A)

### ~~4.4 Chat di gruppo degli eventi~~ → ✅ fatta (29/12/2026, opzione A)
Un gruppo MLS per evento. Con l'opzione accesa (servono anche le risposte) l'organizzatore la apre dalla pagina
dell'evento (`POST api/v1/events/{id}/chat`); chi risponde "Partecipo" entra, chi cambia risposta esce. Chat conserva le
persone che Events indica: il gateway le allinea a ogni risposta (`EventAnswered`), a ogni modifica dell'evento e quando
si apre la pagina dell'evento. Le chiavi le cambia il primo browser di un partecipante che apre la chat: chi è uscito
non riceve più nulla dal server già da subito. Chi entra legge solo da quel momento.
**Da confermare:**
- al massimo 50 persone, organizzatore compreso (`Chat__MaxEventParticipants`, fino a 200): oltre, "al completo", e il
  posto libero va al primo che ha risposto. La chat a due non cambia;
- nessuna email né push per i messaggi del gruppo: solo il conteggio dei non letti;
- niente "Letto", codice di sicurezza e avvisi nel gruppo: cambierebbero a ogni entrata o uscita;
- spegnere l'opzione (o le risposte) nasconde la chat senza cancellarla; eliminare l'evento, o l'account
  dell'organizzatore, la cancella. La chat resta dopo la fine dell'evento;
- tra persone bloccate il gruppo resta visibile e il browser nasconde i messaggi dell'altro, nei due sensi;
- la segnalazione parte dal messaggio e riguarda chi l'ha scritto;
- con l'account cancellato di un partecipante spariscono dal server i suoi messaggi e le sue foto; chi li aveva già letti
  li conserva nel suo browser.

### ~~4.5 Inoltro di un evento solo a chi segui~~ → ✅ ricerca per nome (29/12/2026, opzione A)
In "Invita qualcuno": prima le persone che segui, poi "Cerca una persona per nome" (`GET api/v1/profiles/search?q=`),
da 2 lettere, al più 20 risultati con nome e città.
**Da confermare:** ogni profilo si trova per nome, tranne chi è bloccato (nei due sensi) o sospeso; non c'è
un'opzione per non farsi trovare e la pagina privacy non ne parla ancora.

### ~~4.6 Eventi d'esempio che invecchiano~~ → ✅ fatto (29/12/2026, opzione A)
Il seed sposta avanti di 2-3 settimane le date degli eventi d'esempio passati; il resto dell'evento, risposte e
commenti compresi, non cambia. Vale a ogni avvio dove gli account di prova sono configurati; in produzione, quando si
richiama l'endpoint admin del seed.

### ~~4.7 Import da Instagram/Facebook~~ → ✅ resta a mano (29/12/2026, opzione A)
Quando il link non dà nulla, il modulo spiega perché e cosa fare; il link resta nell'evento.

## 5. Infrastruttura

### 5.1 Una replica per servizio — P3
- **A ★** Lasciare una replica finché il traffico non lo chiede; se serve, prima uno storage condiviso per i file (oggi
  locali, 1.5) e una coda per istanza per gli eventi live.

### ~~5.7 Limiti di richieste nel gateway~~ → ✅ fatti (29/12/2026, opzione A)
Rate limiter di ASP.NET Core, numeri in Options (`RateLimits__*`), contatori in memoria (una replica):

| Limite | Conta per | Valore |
|---|---|---|
| Tetto generale di `/api` (admin e health esclusi) | rete (IPv4 o /64 IPv6) | 1200 al minuto |
| Caricamenti (foto di profilo, post, eventi, etichette, allegati) | utente | 30 al minuto |
| Esportazione dei dati | utente | 5 all'ora |
| Ricerca di città e locali | utente | 60 al minuto |
| Ricerca di persone per nome | utente | 30 al minuto |
| Report CSP | rete | 60 al minuto |

Oltre: 429 `RATE_LIMITED` con `Retry-After` e `retryAfterSeconds`; il login torna a `/login?error=RATE_LIMITED`. I
valori sono scelti da Claude, da correggere con l'uso vero.

### ~~5.2 Istanza di Photon~~ → ✅ limite e cache (29/12/2026, opzione A)
Resta l'istanza pubblica di komoot. Limite per utente (5.7) e cache di 24 ore anche per i locali (prima solo le città),
con la posizione arrotondata a circa 1 km. Istanza propria solo se komoot limita.

### ~~5.3 Tema di login~~ → ✅ attivo in produzione (29/12/2026, opzione A)
Marchio WineMatch (calice, colori, privacy, "con il tuo account WineMatch", testi in 5 lingue) in
`paco-keycloak-theme` 0.1.4 (29/12/2026). Il realm `WineMatch` usa il tema `paco`, scelto
nella console.

### ~~5.4 Email~~ → ✅ resta com'è (29/12/2026, opzione A)
Stesso account Brevo e mittente `no-reply@pacoaccess.com` finché non c'è un dominio WineMatch.

### ~~5.5 Spazio del volume~~ → ✅ controllo mensile (29/12/2026)
Niente R2 (1.5): una volta al mese si controlla lo spazio del nodo, comandi in `DEPLOY.md` (sezione 9).

### 5.6 Token npm locale — P2 (piccolo)
Nell'ambiente di Claude `NODE_AUTH_TOKEN` non è impostato (npm risponde 401).
- **A ★** Variabile d'ambiente utente di Windows con il PAT `read:packages`, così ogni terminale la vede. La imposta
  l'utente (il token non passa da Claude): `$s = Read-Host -AsSecureString` (incolla il PAT, non si vede), poi
  `[Environment]::SetEnvironmentVariable('NODE_AUTH_TOKEN', [Net.NetworkCredential]::new('', $s).Password, 'User')`, poi
  riaprire VS Code.

## 6. Libreria `ui-kit`

### ~~6.1 Drag & drop della classifica~~ → ✅ `ui-kit` 0.18.0 (29/12/2026)
`UiDragList` non andava bene (trascina verso un'altra parte della pagina, non riordina): nuova lista riordinabile
`ol[uiSortableList]` con `li[uiSortableItem]` e `ui-sortable-handle` (Angular CDK). Nella scheda si trascina la
maniglia; ↑/↓ restano per la tastiera.

### 6.2 Slider simili/diversi — P3
- **A ★** `UiSlider` nella `ui-kit` (minor), poi sostituire l'`input[type=range]`.

### 6.3 Messaggi della chat e galleria — P3
- **A ★** Componenti `ui-message` (bolla con ora e stato) e galleria con azioni nella `ui-kit`, quando si rimette mano a chat e profilo.

## Ordine proposto

1. **Subito:** ~~1.6~~, ~~6.1~~ fatti; 5.6 da fare a mano (vedi sopra).
2. **Prima del lancio:** ~~1.3~~ fatto; 1.4 in Report-Only (resta il passaggio a bloccante); ~~1.1~~ fatto; 1.2 aspetta i dati
   del titolare; ~~1.5~~ deciso (file in locale); ~~5.7~~ fatto.
3. **Dopo il lancio:** 2.1, 2.3, ~~3.1~~, ~~4.4~~, ~~5.2~~, ~~5.3~~.
4. **Quando serve:** tutto il resto (P3).
