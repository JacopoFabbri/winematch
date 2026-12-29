# WineMatch — piano per chiudere gli open point

> **Stato (29/12/2026):** 1.3 fatto, 1.4 in Report-Only, parte tecnica di 1.2 fatta. Raccolta di tutti gli open point di `PIANO.md` (fasi 4-10) e di quelli emersi dopo, divisi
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

### 2.1 Codice di sicurezza delle chat — P2
Un server disonesto potrebbe aggiungere un proprio browser a una chat.
- **A ★** Codice di sicurezza (impronta delle chiavi dei dispositivi del gruppo MLS) da confrontare a voce o con un QR, con avviso quando cambia.
- **B** Solo un avviso "nuovo dispositivo" in chat: meno sicuro, più semplice.
- **C** Lasciare così, dichiarato nella privacy.

### 2.2 Metadati delle chat in chiaro — P3
Chi scrive a chi e quando, letture, "sta scrivendo…".
- **A ★** Opzione utente per spegnere conferme di lettura e "sta scrivendo…" (il resto serve al server).
- **B** Lasciare così, dichiarato.

### 2.3 Segnalazioni — P2
Proprietario ed estratto vengono dal browser di chi segnala; nessuna notifica all'autore; nessuna sospensione dall'app.
- **A ★** Il gateway legge proprietario ed estratto dal servizio proprietario (non dal browser); notifica all'autore quando un contenuto viene rimosso; pulsante "sospendi account" per l'admin (ruolo tolto in Keycloak con il service account).
- **B** Solo la verifica lato server; sospensione sempre dalla console Keycloak.

### 2.4 Ritardi delle cache (blocchi 30 s, foto 1 min) — P3
- **A ★** Lasciare: con una replica del gateway il ritardo è al più quello indicato.
- **B** Invalidazione con un evento RabbitMQ (`UserBlocked`, `FollowEnded`) al gateway: ritardo quasi zero.

### 2.5 Cosa il blocco non nasconde — P3
Schede in elenchi già caricati, eventi pubblici, commenti, tag già fatti.
- **A ★** Nascondere anche commenti e tag della persona bloccata (filtro nel Social); gli eventi pubblici restano.
- **B** Lasciare così.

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

### 4.1 Avatar nei commenti, tag ed eventi — P2
Oggi iniziali (l'avatar è una foto personale).
- **A ★** Lasciare le iniziali (prudente).
- **B** Avatar visibile a tutti come scelta dell'utente nel profilo ("il mio avatar è pubblico").

### 4.2 Tag dopo la fine del follow — P3
- **A ★** Il tag resta; il taggato può togliersi dal post.
- **B** Il tag sparisce quando finisce il follow.

### 4.3 Liste follower/seguiti degli altri — P3
- **A ★** Restano nascoste (solo i numeri).
- **B** Visibili ai follower accettati.

### 4.4 Chat di gruppo degli eventi — P2
L'opzione si salva ma la chat non c'è.
- **A ★** Gruppo MLS dei partecipanti "Partecipo", aperto dall'organizzatore.
- **B** Togliere l'opzione finché non serve.

### 4.5 Inoltro di un evento solo a chi segui — P3
- **A ★** Aggiungere la ricerca per nome.
- **B** Lasciare così.

### 4.6 Eventi d'esempio che invecchiano — P3
- **A ★** Il seed sposta le date degli eventi d'esempio passati a 2-3 settimane dopo, a ogni avvio.

### 4.7 Import da Instagram/Facebook — P3
Spesso le pagine rispondono solo a utenti autenticati.
- **A ★** Lasciare (si compila a mano); messaggio chiaro quando non si trova nulla.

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
3. **Dopo il lancio:** 2.1, 2.3, ~~3.1~~, 4.4, ~~5.2~~, ~~5.3~~.
4. **Quando serve:** tutto il resto (P3).
