# WineMatch — piano

> **Stato (29/12/2026):** Passo 0 e fasi 1-10 completati; in produzione la `1.2.2` su https://winematch.app.pacoaccess.com (navigazione con barra in basso sul telefono e rail sul PC, lingua dal browser, classifica riordinabile trascinando con `ui-kit` 0.18.0). Sul ramo, verso il lancio: **sezione Catalogo** per sfogliare le bevande (in ordine di popolarità: schede e post di WineMatch, poi Open Food Facts e Wikidata), **esportazione dei dati** (ZIP da "Modifica profilo"), **CSP in Report-Only** con i report nel log del gateway, privacy con i fornitori per nome, **codice di sicurezza delle chat**, conferme di lettura e "sta scrivendo…" spegnibili, segnalazioni verificate dal gateway con **sospensione degli account**, commenti e tag nascosti tra persone bloccate, **open point del catalogo chiusi** (sezione 3 di `OPEN-POINT.md`: correzione prima dell'approvazione, 57 amari nel seed, fine licenza di una fonte, cache della visibilità delle foto; non ancora in una release), **open point di social ed eventi chiusi** (sezione 4: chat di gruppo degli eventi con MLS, "Togliti dal post", ricerca delle persone per nome, eventi d'esempio sempre futuri). Fase 10 (`1.1.0`, rimessa in coda delle foto fallite in `1.1.1`): catalogo arricchito da **Open Food Facts** e **Wikidata** (vini, birre e amari europei, import mensile automatico), le bevande importate entrano **in revisione** e si vedono subito solo se complete (nome, produttore, foto), **foto delle etichette** copiate da noi e mostrate nella ricerca, foto allegabile alla proposta (anche dalla scansione), coda admin divisa tra proposte e importate, attribuzione delle fonti nel piè di pagina e nella privacy. Fase 8: blocchi, segnalazioni, moderazione, cancellazione dell'account, verifica 18+ dietro un'astrazione, privacy policy. Fase 7: scansione delle etichette con OCR nel browser. Fase 6: eventi. Gli open point delle fasi 4-10 sono in fondo; il piano per chiuderli, con le opzioni, è in `docs/OPEN-POINT.md`.
>
> **Cifratura delle chat (decisa con l'utente):** MLS (RFC 9420) con `ts-mls` (MIT, senza audit indipendente), suite `MLS_128_DHKEMX25519_AES128GCM_SHA256_Ed25519`. Ogni browser è un dispositivo; la chat è un gruppo MLS dei dispositivi dei due partecipanti (o, per un evento, dell'organizzatore e di chi risponde "Partecipo"); il server ordina i commit per epoca e conserva solo testo cifrato. Limiti noti:
> - **directory delle chiavi fidata:** le chiavi pubbliche dei dispositivi vengono dal server; un server disonesto potrebbe aggiungere un proprio dispositivo. Lo si scopre con il **codice di sicurezza** (60 cifre o QR, dalle chiavi del gruppo MLS), da confrontare tra le due persone, con un avviso quando cambia; non protegge da un server che serve anche JavaScript modificato;
> - **cronologia per dispositivo** (come Signal): un browser legge solo i messaggi arrivati dopo essere stato aggiunto; un browser nuovo entra quando un altro dispositivo della chat la apre, oppure quando scrive: in quel caso rifà il gruppo MLS all'epoca corrente e manda il welcome a tutti i dispositivi (così una chat non resta bloccata se tutti i browser che ne facevano parte sono stati cancellati);
> - **metadati non cifrati:** chi scrive a chi e quando, conferme di lettura, "sta scrivendo…", dimensione delle foto; l'utente può spegnere conferme di lettura e "sta scrivendo…" (nei due sensi);
> - le foto sono cifrate con AES-GCM (chiave nel messaggio MLS) e salvate come file opachi.
>
> Mancano nella `ui-kit`: un componente per i messaggi di una chat (oggi `ui-card` allineate dal layout) e `UiSlider`.
>
> Lo slider simili/diversi è per ora un `input[type=range]` della libreria: un componente `UiSlider` della `ui-kit` lo sostituirà.
>
> Riordino della classifica: trascinando (`ui-kit` 0.18.0, `UiSortableList`) oppure con i pulsanti ↑/↓.


## Context

Il repo `winematch` è vuoto (solo README, LICENSE, .gitignore). L'obiettivo è una piattaforma web, il più completa possibile, che sia insieme:
- **social del gusto**: profilo con scheda ordinata di vini/birre/amari, post di assaggi (cosa, dove, foto), follower che commentano;
- **app di incontri/amicizia**: una "pool" stile reel che propone profili simili e diversi dai tuoi gusti, con chat che nasce da un messaggio.

Si usa lo stack già in uso dall'utente (skill `aspnet-microservices`, `dotnet-conventions`, `dotnet-code-style`, `onion-architecture`, `angular-ui-library`, `file-storage`, `k3s-cluster`, `flux-gitops`): .NET Aspire + microservizi, Angular, PostgreSQL condiviso, Keycloak, deploy su K3s via Flux. Solo web oggi; domani Capacitor impacchetta la stessa app Angular per iOS/Android senza nuovo front-end.

## Regole di prodotto (decise con l'utente)

**Pool (discovery)**
- Card = scheda gusti + nome, età, città/paese, bio, genere (facoltativo). **Mai foto personali.**
- Filtri: città, paese, età, genere.
- Nessun limite giornaliero ai primi messaggi/inviti: solo blocca/segnala e il rate limit tecnico del gateway.
- Mix "simili / diversi" regolabile dall'utente (slider, default 70/30). Filtri città e paese. Pubblico unico (amicizia e amore mescolati), filtro età.
- **Like alla scheda** → il destinatario lo vede nella sezione "Like ricevuti".
- **Messaggio dalla scheda** → crea una **chat temporanea (30 giorni)**. Se il destinatario risponde la chat diventa **definitiva** (= match). Senza risposta scade e si cancella. Nessun bottone "richiesta di match" separato.

**Social**
- **Follow con approvazione** (profilo privato tipo Instagram): richiesta → il proprietario accetta. Il profilo si condivide con un link agli amici.
- Solo i **follower accettati** vedono le **foto personali** e i post, e possono **commentare** il profilo e i post.
- **Post di assaggio**: bevanda dal catalogo, luogo, foto, voto, testo.
- Le funzioni di incontro (chat dalla pool) restano separate dal follow.

**Eventi**
- Campi: una o più foto, titolo, descrizione, data inizio; data fine e location **opzionali**.
- **Pubblici** (visibili a tutti) o **privati** (solo invitati).
- Gli eventi pubblici compaiono: nella **sezione Eventi** (filtri città, paese, data), nel **profilo dell'organizzatore**, e **mescolati nella pool** (ogni tanto un evento al posto di un profilo).
- **Import da Instagram/Facebook**: l'utente incolla il link; se riusciamo a leggere i dati di anteprima (titolo, immagine, descrizione) precompiliamo, altrimenti li chiediamo all'utente. Nessuna lettura diretta dalle API di Meta (non è permessa).
- **Invito dalla pool**: al posto del primo messaggio si manda un messaggio con l'evento allegato e i bottoni di risposta. Apre la chat temporanea 30 gg; la risposta all'evento **non** rende definitiva la chat, serve un messaggio scritto.
- **Inoltro**: chi può girare l'evento lo manda a un altro utente, che lo trova nella sezione **"Inviti ricevuti"** (non in chat).
- **Opzioni attivabili dall'organizzatore per evento, tutte spente di default**: risposte (Partecipo/Forse/Non partecipo), lista partecipanti visibile agli invitati, gli invitati possono invitare altri, chat di gruppo dell'evento. Un evento senza risposte attive è solo informativo.
- **Chi invita/gira**: evento pubblico → chiunque lo vede; evento privato → l'organizzatore, più gli invitati se l'opzione è attiva. Stessa regola per l'invito dalla pool.
- **Eventi nella pool**: per città/paese della pool e affinità coi tuoi gusti, circa 1 ogni 10 card.

**Scheda gusti**
- Per ogni categoria (vini, birre, amari): classifica ordinata + **voto 1-100** + nota personale per bevanda.
- Nessun limite di bevande: la classifica è **paginata** e contiene tutti i gusti dell'utente (deciso 28/12/2026).
- **Annate** (deciso 28/12/2026): non nel titolo; nel dettaglio della bevanda una sezione con **più annate, ognuna col suo voto 1-100** (e nota). Il voto della bevanda in classifica resta separato.
- Bevande aggiunte a mano: **bloccate finché un admin non le approva** (deciso 28/12/2026).

**Profilo**
- Città scelta da una ricerca **OpenStreetMap** (paese ricavato dalla città), **data di nascita** di cui si mostra solo l'età (deciso 28/12/2026).
- **Genere** facoltativo: Uomo, Donna, Non binario, oppure non indicato (deciso 28/12/2026).
- **Nome** scelto nel profilo, precompilato con il nome dell'account Keycloak e modificabile (deciso 28/12/2026).

**Post di assaggio**
- I follower possono commentare, mettere **like al post**, **aggiungere la bevanda alla propria scheda**. Nel post si **taggano amici e locali**.
- Decisioni della fase 5 (28/12/2026):
  - **foto personali:** galleria di al massimo 6 foto nel profilo, visibile solo ai follower accettati; la prima fa da avatar, ma solo per loro (gli altri vedono le iniziali);
  - **commenti:** solo sui post di assaggio (e, in fase 6, sugli eventi); le foto del profilo non si commentano;
  - **foto del post:** esattamente una, obbligatoria;
  - **tag degli amici:** solo persone con follow reciproco; il taggato riceve una notifica;
  - **luogo:** un solo locale OSM per post, facoltativo (è il "locale taggato");
  - **voto e annata:** voto 1-100 e annata facoltativi; il post non cambia la scheda gusti;
  - **notifiche nuove:** richiesta di follow, tag in un post, commento e like ai propri post (in app attive, push ed email spente di default). Nessuna notifica per il follow accettato;
  - **cancellazioni:** un commento lo toglie chi l'ha scritto o il proprietario del post; il proprietario del profilo può rimuovere un follower.

**Luoghi**
- Locali e location degli eventi da **OpenStreetMap** (ricerca con Nominatim/Photon, mappe con tile OSM).

**Notifiche**
- In app (campanella in tempo reale), push del browser, email. Ogni canale e tipo **attivabile dall'utente**.

**Lingue**
- Italiano, inglese, francese, tedesco, spagnolo al lancio (i18n fin dalla fase 1).
- **La lingua la sceglie il browser** (decisione dell'utente, 29/12/2026): niente selettore nella pagina; un indirizzo senza prefisso va alla prima lingua del browser che il sito parla, altrimenti all'italiano. I link condivisi (profilo) non portano il prefisso, così si aprono nella lingua di chi li riceve.

**Navigazione** (decisa con l'utente, 29/12/2026)
- **Telefono:** barra in basso (`ui-tab-bar` della `ui-kit`) con icona e testo piccolo: Feed, Pool, Scansiona, Chat (con il numero dei non letti), Scheda, più **Altro**, un foglio dal basso con Catalogo, Eventi, Like ricevuti, Notifiche, le pagine admin, il tema e l'uscita. In alto restano il nome e la campanella.
- **PC:** rail a sinistra (`ui-nav-rail`, come MyWatchList) con tutte le sezioni, richiudibile alle sole icone (scelta ricordata nel browser).

**Catalogo** (richiesto dall'utente, 29/12/2026)
- Pagina `/catalog` per sfogliare le bevande visibili (approvate, o importate e complete): per **popolarità**, oppure per pertinenza con una ricerca su nome, produttore o stile; filtro Tutte/Vini/Birre/Amari; "Altre bevande" per la pagina dopo. Testo e categoria restano nell'indirizzo, così "indietro" torna alla stessa lista.
- **Popolarità** (decisa con l'utente, 29/12/2026): prima quella **interna**, schede + post di WineMatch che hanno la bevanda; a pari valore quella **esterna**, cioè le scansioni uniche di Open Food Facts (`unique_scans_n`) o il numero di voci Wikipedia di Wikidata (sitelinks); poi il nome. Con una ricerca: prima chi contiene il testo, poi la popolarità, poi la somiglianza del nome.
  - Profiles e Social pubblicano `DrinkCardCountChanged` / `DrinkPostCountChanged` (il conteggio intero, con l'ora) a ogni aggiunta o rimozione e alla cancellazione dei dati di un utente; all'avvio e una volta al giorno ripubblicano tutti i conteggi (recupera i messaggi persi e i dati di prima). Il Catalogo tiene solo il più recente e la somma in una colonna indicizzata.
  - La popolarità esterna arriva con l'import mensile: le bevande già importate la prendono al prossimo giro.
- Una bevanda apre il dialogo di aggiunta alla scheda già su voto e nota. Nel rail del PC e nel foglio "Altro" del telefono (la barra in basso resta con 5 voci).

**Monetizzazione**
- Nessuna per ora: tutto gratuito.

**Catalogo e scansione**
- Database di vini/birre/amari (seed da fonti aperte, es. Open Food Facts) + aggiunta manuale degli utenti (in revisione).
- **Scansione etichetta**: foto → riconoscimento (OCR / modello di visione, da scegliere in fase 5) → ricerca nel catalogo → conferma dell'utente.

**Sicurezza e legale**
- **Verifica 18+ alla registrazione** (senza non si entra), con fornitore esterno (doppio anonimato, tipo quelli imposti da AGCOM ai siti per adulti): l'app riceve solo "maggiorenne sì/no".
- Blocca, segnala, moderazione di foto e commenti, cancellazione account (GDPR), posizione solo a livello città.

**Account di prova** (deciso 28/12/2026)
- Due account, `Prova` e `Prova2`, **in sviluppo e in produzione**, **visibili** come profili normali (anche agli utenti veri).
- **Esenti dalla verifica 18+**: creati già verificati dall'amministratore.
- Contenuto: scheda con vini, birre e amari veri del catalogo (classifica, voto 1-100, note), foto personali segnaposto (illustrazioni, mai persone reali), post di assaggio ed eventi d'esempio.
- Sviluppo: utenti nel file del realm importato all'avvio, password da parametri Aspire `secret: true`; dati creati da un seed idempotente all'avvio.
- Produzione: utenti creati dalla console Keycloak (password nel password manager), dati caricati con lo stesso seed lanciato una volta da un endpoint admin idempotente.
- Si prepara in **fase 2** (account + scheda); post ed eventi d'esempio si aggiungono al seed quando esistono le loro funzioni (fasi 5 e 6).

## Architettura

Solution `WineMatch` (convenzioni delle skill .NET):

| Progetto | Responsabilità (dati di cui è proprietario) |
|---|---|
| `WineMatch.AppHost` | Aspire: Postgres, Keycloak, RabbitMQ, servizi, frontend |
| `WineMatch.ServiceDefaults` | bootstrap, errori/ProblemDetails, contratti messaggi, `DownstreamClient` |
| `WineMatch.Infra` | EF Core/Npgsql condiviso, `IFileStorage` (skill `file-storage`) |
| `WineMatch.Api` | gateway BFF (OIDC Keycloak + cookie), API `api/v1`, SSE per chat e notifiche, rate limit, orchestrazione cancellazione utente |
| `WineMatch.Catalog` | bevande, produttori, stili, ricerca, proposte utente, scansione etichette |
| `WineMatch.Profiles` | profilo, scheda gusti ordinata, foto personali, follow/richieste, blocchi, verifica età |
| `WineMatch.Discovery` | vettore gusti, pool (simili/diversi + filtri), like alle schede |
| `WineMatch.Social` | post di assaggio, commenti su profilo e post, feed dei seguiti |
| `WineMatch.Chat` | chat 1-a-1 temporanee/definitive, chat di gruppo degli eventi, messaggi (anche con evento allegato), scadenza 30 gg (job) |
| `WineMatch.Notifications` | preferenze per canale/tipo, notifiche in app, push del browser (Web Push), email |
| `WineMatch.Events` | eventi, foto, opzioni dell'organizzatore, inviti ("Inviti ricevuti"), risposte, import da link (lettura anteprima Open Graph) |
| `winematch-web` | Angular, componenti dalla libreria UI dell'utente (skill `angular-ui-library`) |

- **Database**: un database `winematch` nel PostgreSQL condiviso, **uno schema per servizio** (solo il proprietario scrive).
- **Eventi** (RabbitMQ): `TasteCardUpdated` (Profiles → Discovery), `FollowAccepted`/`UserBlocked` (Profiles → Social, Chat, Discovery), `ChatBecamePermanent`, `UserDataDeletionRequested`.
- **Foto**: storage locale (scelta dell'utente, 29/12/2026: per ora niente R2); foto personali servite con URL firmati emessi dal gateway solo dopo il controllo "è follower accettato".
- **Algoritmo pool**: ogni scheda diventa un vettore (bevande, stili, regioni, categoria, pesati per posizione in classifica). Similarità coseno → quota "simili" dai più vicini, quota "diversi" campionata dai lontani; esclusi già visti, bloccati e chi ha già una chat; filtri città/paese/età/genere.
- **Keycloak**: realm nuovo `WineMatch` (un realm per app), registrazione aperta, ruolo `winematch-user` assegnato dopo la verifica 18+.

## Passo 0 — pulizia dei residui di PacoCDN nel cluster (prima della fase 1)

Decisione dell'utente (28/12/2026): via namespace, volumi e cartelle dati sul nodo, **dati persi definitivamente** (nessun backup). Il repository `k8s-lab-01` **non si tocca** (la cartella `apps/pacocdn` resta, non è applicata: `apps/kustomization.yaml` non la include dal 01/12/2026). Keycloak, DNS e GHCR non si toccano.

Residui (verificati in sola lettura): namespace `pacocdn` (`prune: disabled`), StatefulSet `broker`, `media-storage`, `mongo` a 0 repliche, Secret TLS `pacocdn-tls` e `pacocdn-media-tls`, PVC/PV `Retain`:
- `pvc-11a9b055-cccb-4df2-aa54-f24423856f4b` (data-mongo-0)
- `pvc-64c49b6c-061e-4404-9415-b70c62de0a17` (data-broker-0)
- `pvc-b0b1f053-417b-4493-a0a6-a2573531c741` (data-media-storage-0)

Comandi (come da skill `k3s-cluster` li esegue l'utente, uno alla volta con il checkpoint; Claude verifica dopo ogni passo in sola lettura; niente rete/firewall coinvolti):
1. `kubectl delete namespace pacocdn` → cancella StatefulSet, Secret e PVC. Checkpoint: `kubectl get ns pacocdn` → NotFound; i 3 PV passano a `Released`.
2. `kubectl delete pv <i 3 PV sopra>` → checkpoint: `kubectl get pv | Select-String pacocdn` vuoto. Con `Retain` le cartelle restano sul disco.
3. Sul nodo (SSH `root@185.2.101.25`): `du -sh /var/lib/rancher/k3s/storage/*_pacocdn_*` per vedere quanto si libera, poi `rm -rf` dei **tre percorsi esatti** `/var/lib/rancher/k3s/storage/<pv>_pacocdn_<pvc>`. Checkpoint: `ls /var/lib/rancher/k3s/storage | grep pacocdn` vuoto, `df -h /` con più spazio libero.
4. `flux get kustomizations` → tutte `True` (Flux non ricrea nulla, `pacocdn` non è in `apps/kustomization.yaml`).

## Fasi

1. ✅ **Fondamenta**: solution, AppHost, ServiceDefaults/Infra, gateway con login Keycloak (realm di sviluppo), Angular con login/logout, pipeline CI con immagini su GHCR.
2. ✅ **Catalogo + scheda gusti**: catalogo con seed e ricerca; editor della scheda (aggiungi, riordina con drag&drop, voto 1-100, nota, tre categorie); pagina profilo; account di prova `Prova`/`Prova2` con scheda finta e foto segnaposto.
3. **Pool** ✅: vettore gusti, feed a scorrimento, slider simili/diversi, filtri, like e sezione "Like ricevuti".
   - Decisioni (28/12/2026): un profilo già visto (scartato o con like) **non torna più**; si compare nella pool degli altri solo con **almeno 3 bevande** in scheda; il like **si può togliere** e un like reciproco **non crea nulla** (niente match: la chat nasce da un messaggio, fase 4); filtri di default = paese del profilo, età ±10 anni (minimo 18), tutti i generi, 70% simili, e l'utente li salva come suoi.
   - Vettore: per ogni bevanda, peso = voto/100 / √posizione, distribuito su bevanda (×1), stile (×0,6), regione (×0,4), paese (×0,2) e categoria (×0,1); affinità = coseno × 100.
   - Mix: i candidati filtrati si ordinano per affinità; i "simili" vengono dalla metà più vicina in ordine, i "diversi" dalla metà lontana mescolati con un seed per utente e giorno; se una metà finisce, l'altra completa la pagina.
   - Sincronizzazione: Discovery tiene una copia dei profili (snapshot da Profiles) aggiornata dall'evento `ProfileChanged` e da un riallineamento periodico con cursore su `ChangedAt` (`Discovery:SyncInterval`, 5 min).
4. ✅ **Chat**: messaggio dalla pool → temporanea 30 gg → definitiva alla risposta; SSE per tempo reale; job di scadenza; servizio notifiche (in app, push del browser, email) con preferenze dell'utente.
   - Decisioni (28/12/2026): chi scrive per primo dalla pool può mandare **più messaggi senza limite** prima della risposta; una chat temporanea scaduta **si cancella** e si può aprirne una nuova; i messaggi contengono **testo ed emoji e foto**, con **conferma di lettura** e **"sta scrivendo…"**; le email partono da `no-reply@pacoaccess.com` con l'SMTP di **Brevo** (come Keycloak), in sviluppo Mailpit.
   - **Crittografia end-to-end** (28/12/2026): protocollo **MLS** (RFC 9420) con la libreria `ts-mls` (MIT) nel browser, scelto al posto di Signal (port per browser fermo e senza audit; libsignal ufficiale solo per Node). Ogni dispositivo ha le sue chiavi (KeyPackage pubblicati sul server); il server conserva e smista solo messaggi cifrati, foto comprese (ridotte e cifrate dal browser). Come in Signal, un dispositivo nuovo vede solo i messaggi da quel momento. Anche le chat di gruppo degli eventi (fase 6) saranno MLS. Segnalazioni (fase 8): il browser di chi segnala allega i messaggi decifrati.
   - Notifiche della fase 4: **nuova chat dalla pool**, **chat diventata definitiva**, **like ricevuto** (niente notifica per ogni messaggio). Canali di default: in app acceso, push ed email spenti finché l'utente non li accende. Push senza contenuto (il service worker legge le notifiche dall'API), così nessun testo passa dai server di push.
   - Eccezione approvata: i testi delle **email** si compongono nel servizio Notifiche, in 5 lingue, con la lingua salvata nelle preferenze.
5. ✅ **Social**: follow con approvazione, link di condivisione, foto personali protette, post di assaggio con foto e luogo OSM, tag di amici e locali, like e commenti, "aggiungi alla mia scheda", feed.
   - Servizi: **Profiles** possiede follow e galleria (tabelle `follows`, `profile_photos`); il nuovo **Social** (schema `social`, porta 5186) possiede post, tag, like e commenti e chiede a Profiles la relazione e i reciproci, a Catalog la bevanda. Il gateway riceve le foto, le riduce (SkiaSharp: firma, limite 50 MP, orientamento EXIF, WebP; profilo 1600 px + miniatura quadrata 256, post 1600 px) e le salva nello storage; i servizi ricevono solo id e misure.
   - Visibilità: foto e post solo al proprietario e ai follower accettati; un post lo vedono anche i taggati. Un post non visibile risponde 404 (`POST_NOT_FOUND`), la lista dei post di un profilo privato 403 (`POSTS_PRIVATE`). Le foto si servono dal gateway con `Cache-Control: private, max-age=31536000, immutable` (id nuovo a ogni foto); l'esito positivo del controllo di accesso resta in cache 1 minuto.
   - Feed: post di chi segui, tuoi e in cui sei taggato, dal più recente, paginati con cursore (data, id).
   - "Aggiungi alla mia scheda" aggiunge la bevanda del post con il voto del post (70 se manca); se c'è già risponde `TASTE_ENTRY_EXISTS`.
   - Account di prova: follow reciproco tra Prova e Prova2, 2 foto segnaposto a testa (illustrazioni generate, mai persone) e 3 post d'esempio con tag, creati all'avvio in sviluppo e dall'endpoint admin in produzione (idempotente: id fissi).
6. ✅ **Eventi**: creazione (foto, date, location opzionale), pubblici/privati, import da link, sezione Eventi, eventi nel profilo e nella pool, invito dalla pool, "Inviti ricevuti", risposte, opzioni dell'organizzatore, chat di gruppo (dal 29/12/2026, OPEN-POINT 4.4).
   - Servizio **Events** (schema `events`, porta 5187): eventi, foto (1-6, misure e posizione), inviti (chi ha invitato chi, da pool o da inoltro), risposte, commenti, eventi della pool già visti. Il gateway riceve le foto (multipart alla creazione, poi una alla volta), le riduce come quelle dei post e le salva in `event-photos/`; Events salva solo id e misure.
   - Regole: titolo e almeno una foto obbligatori, città obbligatoria (il modulo parte da quella del profilo), luogo OSM facoltativo; inizio non più di 12 ore nel passato e al più 2 anni avanti, durata al più 31 giorni. Un evento privato lo vedono solo organizzatore e invitati; per gli altri risponde 404 (`EVENT_NOT_FOUND`).
   - Chi invita: evento pubblico chiunque lo veda; privato l'organizzatore, più gli invitati se l'opzione è accesa (`EVENT_INVITE_FORBIDDEN`). Risposte solo con l'opzione accesa (`EVENT_ANSWERS_DISABLED`); la lista invitati la vede l'organizzatore e, con l'opzione, invitati e chi ha risposto.
   - **Invito dalla pool:** il gateway controlla il profilo, registra l'invito in Events e lo manda in Chat (`conversation_events`), che apre la chat temporanea di 30 giorni come un primo messaggio (notifica "nuova chat" se è il primo contatto); rispondere all'evento non rende definitiva la chat, serve un messaggio scritto. **Inoltro:** l'evento arriva in "Inviti ricevuti" con una notifica, non in chat.
   - **Pool:** eventi pubblici futuri della città (o del paese) dei filtri della pool, non organizzati da chi guarda e non ancora visti, ordinati per affinità con il gusto dell'organizzatore (Discovery), uno ogni 10 card circa (almeno uno se ce n'è). Scorrere la card in qualunque direzione la segna come vista.
   - **Import:** solo link `https` di Instagram e Facebook; il gateway legge l'anteprima Open Graph (titolo, descrizione, immagine) seguendo i redirect a mano solo verso gli stessi siti, al più 1 MB di pagina e 5 MB di immagine, connettendosi solo a indirizzi pubblici (niente rete interna, cluster o metadati cloud). Se non legge nulla l'utente compila a mano.
   - Notifiche nuove: invito ricevuto (solo inoltro: dalla pool c'è già la chat), risposta Partecipo/Forse a un tuo evento (ritirata se la risposta cambia), commento a un tuo evento; un evento cancellato toglie le sue notifiche.
   - Account di prova: un evento pubblico di Prova (risposte e lista visibili) e uno privato di Prova2 (risposte, gli invitati possono invitare), ognuno con l'altro invitato; foto segnaposto. Idempotente con id fissi.
7. ✅ **Scansione etichette**: upload foto, riconoscimento, match nel catalogo, conferma.
   - **Riconoscimento nel browser** (default scelto, vedi open point): `tesseract.js` (Apache-2.0, WebAssembly) con il modello inglese `4.0.0_best_int` (alfabeto latino, ~3 MB). Motore e modello sono serviti dal sito stesso in `/ocr/` (nessuna CDN) e scaricati solo alla prima scansione; il browser tiene il modello in IndexedDB. La foto viene ridotta a 2000 px e **non lascia mai il dispositivo**: al server arriva solo il testo, che l'utente può correggere.
   - **Match nel Catalog** (`POST internal/drinks/label-matches`, dal gateway `POST api/v1/drinks/label-matches` con `{ text, category }`): il testo si normalizza come la ricerca (minuscolo, senza accenti); le 6 parole più lunghe che non sono rumore (tipi, menzioni legali, unità, parole come tenuta/cantina, in 5 lingue) cercano i candidati con la ricerca a trigrammi (15 per parola); ogni candidato ha un punteggio 0-100 = quota delle lettere del nome presenti nell'etichetta × 70 + quota di quelle del produttore × 30 (solo nome se manca il produttore), con un errore OCR tollerato nelle parole di 5+ lettere; si propongono i 5 migliori con almeno 30, così basta il nome letto bene (70) e il solo produttore propone i suoi vini (30). Annata = primo anno tra 1950 e l'anno corrente; gradazione = prima percentuale fino a 80. Testo vuoto o oltre 4000 caratteri: `VALIDATION_FAILED`.
   - **Pagina `/scan`** ("Scansiona" nel menu): categoria, foto con avanzamento, testo letto modificabile, risultati con punteggio, annata e gradazione lette; con una bevanda scelta "Aggiungi alla scheda" (voto 70, modificabile dalla scheda) o "Scrivi un post" (apre il nuovo post con bevanda e annata già scelte, `?drinkId=&vintage=`); se non c'è, "cerca o proponi a mano" apre la stessa finestra della scheda.
8. ✅ **Sicurezza e legale**: verifica 18+, blocca/segnala, moderazione, cancellazione account, privacy policy.
   - **Blocchi** in Profiles (tabella `blocks`, `internal/blocks/users/{id}/blocked/{other}`): bloccare toglie i follow nei due sensi e ritira le richieste pendenti (notifiche comprese). Il gateway applica il blocco con una cache di 30 s per utente: profilo → `PROFILE_NOT_FOUND`; pool, like ricevuti ed eventi nella pool filtrati; like e messaggio dalla scheda rifiutati; chat nascosta dalla lista e chiusa (`CONVERSATION_NOT_FOUND`); invito a un evento rifiutato; richiesta di follow rifiutata da Profiles. Pagina `/blocked` per sbloccare (i follow non tornano).
   - **Segnalazioni** in Profiles (tabella `reports`, nessun servizio nuovo): tipo (profilo, foto del profilo, post, commento a un post, evento, commento a un evento, chat), motivo (spam, molestie, inappropriato, minorenne, profilo falso, altro), nota, proprietario e testo letti dal gateway nel servizio proprietario e, per le chat, gli ultimi 30 messaggi decifrati dal suo browser (il server non può leggerli). Una segnalazione aperta per persona e contenuto; non si segnala sé stessi (`REPORT_SELF`).
   - **Moderazione** (`/admin/reports`, ruolo admin): dalla più vecchia, con link al contenuto; "Rimuovi il contenuto" lo cancella come farebbe l'autore (foto, post, commenti, eventi, con i file), "Gestita" chiude dopo aver agito altrove, "Archivia" chiude senza azione. Profili e chat non si rimuovono da qui (`REPORT_REMOVAL_UNSUPPORTED`). L'autore di un contenuto rimosso riceve la notifica `ContentRemoved`. "Sospendi l'account" (`PUT`/`DELETE api/v1/admin/users/{id}/suspension`) salva la sospensione in Profiles e toglie il ruolo in Keycloak: ogni richiesta risponde `ACCOUNT_SUSPENDED` finché l'admin non riattiva.
   - **Cancellazione dell'account** (`POST api/v1/account/delete` con `{ confirm: true }`, aperta anche senza ruolo): controlla prima che l'API admin di Keycloak risponda, poi cancella in Social, Events, Chat (i file delle chat li toglie il consumer della chiusura), Discovery, Notifications, Catalog e per ultimo Profiles, poi i file di foto del profilo, dei post e degli eventi, infine l'utente Keycloak, e chiude la sessione. Idempotente: dopo un errore si ripete. UI: "Modifica profilo" e la pagina di verifica dell'età, con parola di conferma.
   - **API admin di Keycloak**: service account del client `winematch-web` (ruoli `manage-users` e `view-realm` di `realm-management`), token client-credentials in cache; `IdentityAdmin:Enabled` la accende (altrimenti `IDENTITY_UNAVAILABLE`, 503).
   - **Verifica 18+ — sostituita il 29/12/2026 dall'autodichiarazione (vedi sotto).** Prima era dietro `IAgeCheckClient` (fornitore da scegliere): `POST api/v1/age-verification` → indirizzo del fornitore con uno stato cifrato (utente + scadenza 30 min, Data Protection); il fornitore torna a `GET api/v1/age-verification/callback`, che controlla stato e risposta, assegna `winematch-user` e rifà il login (Keycloak ha già la sessione: nessuna password) perché il cookie abbia il ruolo. Errori: ritorno a `/no-access?error=CODICE`. In sviluppo `AgeVerification:Provider=Development` risponde "maggiorenne" senza controlli (solo con ambiente Development); altrove `None` → `AGE_VERIFICATION_UNAVAILABLE`.
   - **Autodichiarazione 18+** (decisa con l'utente il 29/12/2026, al posto del fornitore esterno e di SPID/CIE): la pagina `/no-access` chiede data di nascita (almeno 18 anni) e la spunta "Dichiaro di essere maggiorenne"; `POST api/v1/age-verification/declaration` controlla che l'API admin di Keycloak risponda, salva in Profiles (tabella `age_declarations`: data di nascita, data e ora, una per utente, sostituita da una nuova) e assegna `winematch-user`, poi rifà il login. Errori per campo `birthDate`/`adult` (`VALIDATION_FAILED`). La dichiarazione entra nell'export e si cancella con l'account; "Crea il tuo profilo" parte dalla sua data di nascita. Nessuna differenza tra utenti: un segno "età verificata" avrà senso solo se un giorno si aggiunge SPID/CIE.
   - **Privacy policy** su `/privacy` (aperta senza account, link nel piè di pagina) in 5 lingue: dati trattati, finalità, chi vede cosa, fornitori, cookie, conservazione, diritti.
9. ✅ **Produzione**: `apps/winematch/` nel repo `k8s-lab-01` (Flux, SOPS, Ingress su `winematch.app.pacoaccess.com`), RabbitMQ nel cluster. Il database era nel backup notturno su R2, tolto il 29/12/2026 (scelta dell'utente).
   - **Preparato** nel repository `k8s-lab-01` (locale, non pushato): realm `WineMatch` (`infrastructure/keycloak/realms/WineMatch-realm.json`, senza persone, con il service account di `winematch-web`) e i percorsi `/realms/WineMatch` (con il limite sulle `login-actions`); `apps/winematch/` con namespace (`prune: disabled`), ConfigMap, volumi `api-keys` (64 Mi) e `api-files` (10 Gi, `local-path-retain`), RabbitMQ (`broker`, StatefulSet 2 Gi), 8 servizi .NET (una replica, probe `/alive` e `/health`), sito Caddy, Ingress con redirect HTTPS e intestazioni di sicurezza, `ImageRepository`/`ImagePolicy` delle 9 immagini e `ImageUpdateAutomation`; database `winematch` nel ciclo di `postgres-backup`.
   - **Eseguito** (29/12/2026, `docs/DEPLOY.md`): DNS, ruolo e database, realm, client secret e SMTP di Brevo dalla console, segreti SOPS (`scripts/Set-WinematchSecrets.ps1`), release `v1.0.1` e `v1.0.2` (correzione della home che chiedeva il profilo `undefined`), app pubblicata. Restano dalla console: i ruoli `winematch-user`/`winematch-admin` alle persone e gli account di prova.
10. ✅ **Catalogo da fonti aperte e foto delle etichette** (decisa con l'utente il 29/12/2026).
   - **Fonti:** Open Food Facts (`search.openfoodfacts.org`, search-a-licious: una query per categoria e paese europeo, pagine da 100, al più 10.000 risultati per query; dati ODbL, foto CC BY-SA 3.0) e Wikidata (SPARQL: vini Q282, marchi di birra Q15075508, amari come bitter Q753069 e liquori d'erbe Q1883967 con le sottoclassi; produttore P176/P1716, paese P495/P17, immagine P18 letta da Wikimedia Commons con autore e licenza). Solo Europa (paese europeo o assente), solo voci con un nome vero.
   - **Import** nel Catalog (`CatalogImportScheduler`): ogni `Catalog:Import:CheckEvery` (1 h) controlla se una fonte è dovuta: ogni 30 giorni dopo un import riuscito, dopo 1 giorno da uno fallito (tabella `import_runs` con visti, inseriti, codice d'errore). Spento di default (`Catalog:Import:Enabled`); in sviluppo acceso con 60 voci per categoria e fonte, in produzione tutto. Una richiesta al secondo, `User-Agent` con il sito; i client delle fonti hanno il loro retry (429 con `Retry-After`, 5xx) e non la resilienza standard (10 s per tentativo: la query degli amari ne dura di più).
   - **Deduplica:** id esterno unico (`off:<barcode>`, `wd:<Qid>`) e chiave per categoria (nome e produttore normalizzati); una bevanda già nota (anche rifiutata, o del seed) non si reinserisce, e un import non modifica mai una voce esistente (aggiorna solo la popolarità alla fonte). Vale anche al contrario: il seed salta una bevanda già portata da un import.
   - **Revisione:** le importate sono `Pending` con origine `Import`. Sono **visibili e usabili** (ricerca, scansione, scheda, post) solo se complete: nome, produttore e foto salvata (`Listed`); le altre aspettano l'admin. Profiles e Social accettano le bevande `Listed` (`DRINK_NOT_APPROVED` resta il codice per le altre). La ricerca le mostra con "Da verificare".
   - **Foto delle etichette:** il gateway le copia (`LabelImageFetchHostedService`, ogni `LabelImages:FetchEvery` (10 min di default, 1 min in produzione dal 29/12/2026), lotti da 50, un download al secondo, solo da `images.openfoodfacts.org`, `thumb.wikimedia.org` e `upload.wikimedia.org`, solo indirizzi pubblici, ≤15 MB), le riduce in WebP (800 px + miniatura quadrata 256) in `label-photos/{drink}/{foto}/` e le registra nel Catalog; dopo 3 download falliti la voce resta senza foto. Servite da `GET api/v1/drinks/{id}/labels/{foto}/{full|thumb}` a chi vede la bevanda, con cache immutabile; credito e licenza accanto alla foto. Circa 60 KB per bevanda.
   - **Foto dell'utente:** `POST api/v1/drinks/{id}/label` (il corpo è l'immagine) per chi ha proposto la bevanda finché è in revisione, o per un admin; sostituisce quella importata. Dalla scansione la foto si allega da sola alla proposta.
   - **Admin:** `/admin/drinks` con le code "Proposte degli utenti" e "Importate" (`?origin=User|Import`), miniatura, fonte e credito.
   - **Correzione prima dell'approvazione** (29/12/2026): "Correggi" nella coda cambia nome, produttore, categoria e paese (`PUT api/v1/admin/drinks/{id}`), solo finché la voce è in revisione; ricerca e chiave di deduplica seguono i campi nuovi. La categoria di una bevanda già in una scheda o in un post non cambia (`DRINK_CATEGORY_IN_USE`), perché schede e post la salvano. Il nome dato dalla fonte resta in `ImportedName`: servirà a ricavare le regole di pulizia.
   - **Fine licenza di una fonte** (29/12/2026): `POST api/v1/admin/drinks/sources/{fonte}/removal` con la frase `REMOVE <fonte>`. Ferma gli import per sempre (`import_runs.StoppedAt`, anche per un import in corso), cancella file e crediti delle foto copiate (al più 2.000 per chiamata, ripetibile) e le voci che nessuna scheda e nessun post usa. Procedura in `DEPLOY.md`, sezione 10.
   - **Visibilità delle foto** (29/12/2026): il gateway tiene per un minuto l'esito positivo delle bevande visibili a tutti, uno per foto e non per utente.
   - **Migrazione** del Catalog `CorrectionsAndStoppedSources` (due colonne nullable), applicata all'avvio. Verifica del 29/12/2026: 531 test .NET e 78 del sito verdi, build delle 5 lingue; correzione e fine licenza non ancora provate nell'app avviata.
   - **Attribuzione:** "Dati: Open Food Facts (ODbL), Wikidata (CC0)" nel piè di pagina e una sezione "Dati del catalogo" nella privacy.

Dopo l'approvazione si parte dalla **fase 1** e si salva questo piano in `docs/PIANO.md` del repo, con lo stato in cima.

## Punti ancora da confermare (da chiedere prima della fase relativa, non inventare)

- ~~Verifica 18+: quale fornitore~~ → autodichiarazione (29/12/2026).

## Open point (lasciati aperti dopo la fase 4)

- **Cifratura delle chat:**
  - ~~manca un codice di sicurezza da confrontare tra le due persone~~ → ✅ 29/12/2026 (OPEN-POINT 2.1);
  - restano visibili al server chi scrive a chi e quando; conferme di lettura e "sta scrivendo…" si possono spegnere (OPEN-POINT 2.2).
- **`ui-kit`:** mancano un componente per i messaggi di una chat (oggi si usano le card) e lo slider (`UiSlider`).
- ~~**Produzione (fase 9):** chiave SMTP di Brevo come segreto, volume per le foto delle chat, RabbitMQ nel cluster~~ → ✅ preparati in fase 9 (il volume però è senza backup: vedi open point della fase 9).

## Open point (lasciati aperti dopo la fase 5)

Default scelti, reversibili; da confermare con l'utente:
- ~~**avatar nei commenti e nei tag**~~ → confermato (OPEN-POINT 4.1): oggi si mostra solo l'avatar dell'autore del post (a chi può vederlo); commenti e tag mostrano le iniziali. Default più prudente: l'avatar è una foto personale e chi commenta può non essere seguito dal lettore;
- ~~**tag dopo la fine del follow reciproco**~~ → confermato, e il taggato può togliersi (OPEN-POINT 4.2): il tag resta sul post (e il taggato continua a vederlo) anche se uno dei due smette di seguire l'altro;
- **ritardo dopo un unfollow o una foto eliminata:** il gateway tiene in cache per 1 minuto l'esito positivo del controllo di accesso alle foto, quindi per al più un minuto una foto resta scaricabile da chi aveva il permesso;
- ~~**liste follower/seguiti degli altri**~~ → confermato (OPEN-POINT 4.3): non sono esposte (solo i numeri); le proprie sì;
- **ricerca dei locali:** usa l'istanza pubblica di Photon (komoot) come le città; in produzione va valutata un'istanza propria o un limite di richieste;
- ~~**cancellazione dei dati utente**~~ → ✅ fase 8 (orchestrata dal gateway, file compresi);
- **`ui-kit`:** la galleria usa `uiImageTile` in una griglia del layout; un componente "galleria con azioni" nella libreria la renderebbe riusabile;
- ~~**produzione:** foto sullo stesso volume, Social nei manifest~~ → ✅ fase 9 (volume senza backup: vedi fase 9).

## Open point (lasciati aperti dopo la fase 6)

Default scelti, reversibili; da confermare con l'utente:
- ~~**chat di gruppo dell'evento**~~ → ✅ fatta il 29/12/2026 (OPEN-POINT 4.4, con i default da confermare);
- **invito dalla pool fuori da MLS:** l'evento allegato in chat è un riferimento in chiaro (id dell'evento, mittente, ora), mostrato sopra i messaggi e non conteggiato tra i non letti; rispondere si fa dalla pagina dell'evento;
- **città obbligatoria:** serve per la sezione Eventi e la pool; il modulo propone quella del profilo;
- **niente avatar negli eventi:** organizzatore, invitati e commenti mostrano solo il nome (l'avatar è una foto personale);
- **"Inviti ricevuti"** mostra solo gli inoltri; gli inviti dalla pool stanno nella chat;
- ~~**inoltro solo a chi segui**~~ → ✅ anche ricerca per nome (OPEN-POINT 4.5);
- ~~**eventi d'esempio**~~ → ✅ il seed sposta avanti quelli passati (OPEN-POINT 4.6);
- ~~**cancellazione dei dati utente**~~ → ✅ fase 8;
- **import:** Instagram e Facebook spesso rispondono solo a utenti autenticati: in quel caso l'import non trova nulla, lo dice e si compila a mano (confermato, OPEN-POINT 4.7). In produzione le richieste partono dall'IP del cluster;
- ~~**produzione:** Events nei manifest, foto sullo stesso volume~~ → ✅ fase 9 (volume senza backup: vedi fase 9).

## Open point (lasciati aperti dopo la fase 7)

Default scelti, reversibili; da confermare con l'utente:
- **servizio di riconoscimento:** non è stato scelto un fornitore a pagamento (era "da chiedere"); il default è gratuito e privato (OCR nel browser). Se le etichette artistiche o in corsivo si leggono male, si può aggiungere un modello di visione sul server (es. Claude o Google Vision) con un endpoint `POST api/v1/drinks/label-scan` che riceve la foto e restituisce lo stesso risultato: costa per scansione e manda la foto a terzi, quindi va deciso con l'utente e scritto nella privacy policy (fase 8);
- **solo modello inglese:** legge l'alfabeto latino (accenti compresi in modo approssimativo, la ricerca li ignora comunque); per etichette in greco, cirillico o giapponese servirebbero altri modelli;
- **peso degli asset:** il motore e il modello (~15 MB per lingua di build, perché ogni lingua ha la sua cartella) finiscono nell'immagine web; il browser li scarica solo alla prima scansione;
- **CSP:** il sito non ha ancora una Content-Security-Policy (resta aperta dopo la fase 9); quando si aggiunge servono `worker-src 'self'` e `'wasm-unsafe-eval'` per il WebAssembly dell'OCR;
- **una bevanda alla volta:** una foto con più bottiglie propone le bevande trovate, ma se ne conferma una;
- **la scansione non salva nulla:** né la foto né il testo; il voto di "Aggiungi alla scheda" è 70 e si cambia dalla scheda.

## Open point (lasciati aperti dopo la fase 8)

Default scelti, reversibili; da confermare con l'utente:
- ~~**fornitore della verifica 18+**~~ → autodichiarazione con data di nascita (29/12/2026);
- **privacy policy da completare prima del lancio:** titolare del trattamento e contatto, luogo dei server, fornitore email e fornitore 18+ per nome, base giuridica; manca l'**esportazione dei dati** (portabilità): oggi si chiede a mano;
- **ritardo dei blocchi:** la cache del gateway tiene i blocchi 30 s per istanza; un'altra istanza del gateway (fase 9 con più repliche) li vede con quel ritardo → si lascia così (OPEN-POINT 2.4);
- **cosa il blocco non nasconde:** le schede in elenchi già caricati, gli eventi pubblici e i loro commenti, i like; ~~commenti e tag nei post~~ → ✅ nascosti nei due sensi (OPEN-POINT 2.5); conferme di lettura, "sta scrivendo…" e allegati di una chat bloccata sono già chiusi perché la chat è nascosta;
- **segnalazioni:** il moderatore può non vedere un contenuto privato (foto per follower); i messaggi di una chat allegati a una segnalazione non sono verificabili; ~~proprietario ed estratto dal browser, nessuna notifica all'autore, nessuna sospensione dall'app~~ → ✅ 29/12/2026 (OPEN-POINT 2.3, con i default da confermare);
- **cancellazione dell'account:** se si ferma a metà (un servizio giù) l'utente può ripeterla perché l'account Keycloak si cancella per ultimo; le segnalazioni fatte e ricevute si cancellano con l'account; le copie di sicurezza conservano i dati fino a 30 giorni;
- **realm di sviluppo già creato:** il file del realm non si reimporta su un volume esistente; il service account si attiva una volta con `kcadm` (README) oppure cancellando il volume `winematch-aspire-keycloak`;
- ~~**produzione:** service account e `IdentityAdmin__Enabled`~~ → ✅ fase 9 (nel file del realm di produzione e nei manifest); le intestazioni di sicurezza sono sull'Ingress, la CSP resta aperta (fase 9).

## Open point (lasciati aperti dopo la fase 9)

Default scelti, reversibili; da confermare con l'utente:
- ~~**foto senza backup**~~ → deciso (29/12/2026): tutti i file restano sul volume locale `api-files`, niente su R2; perdere il nodo perde le foto;
- **una replica per servizio:** il gateway tiene in memoria cache dei blocchi e canali SSE e scrive un volume `ReadWriteOnce`; più repliche richiedono S3 per i file e una coda per istanza per gli eventi live;
- ~~**tema di login**~~ → ✅ il realm `WineMatch` usa il tema `paco`, che dalla 0.1.4 ha il marchio WineMatch (29/12/2026);
- **CSP:** l'Ingress non ha ancora una Content-Security-Policy (serve provarla con OCR, push e chat cifrate);
- ~~**istanza di Photon**~~ → ✅ resta quella pubblica di komoot, con limite di richieste per utente e cache di città e locali (29/12/2026);
- ~~**email**~~ → deciso (29/12/2026): resta lo stesso account Brevo e lo stesso mittente `no-reply@pacoaccess.com`;
- ~~**ramo e release:** il lavoro è sul ramo `fasi-0-5`, non ancora pushato né unito in `main`~~ → ✅ unito in `main`, release `v1.0.1` e `v1.0.2`.

## Open point (lasciati aperti dopo la fase 10)

Default scelti, reversibili; da confermare con l'utente:
- **amari scarsi:** nelle due fonti gli amari sono pochi e mal classificati (su Open Food Facts quasi nessuno ha la categoria `it:amari`, si cercano anche i liquori con "amaro" nel nome; su Wikidata molti amari famosi non hanno il tipo). Il seed resta la base per gli amari; il 29/12/2026 aggiunti 38 amari (57 in tutto);
- **nomi rumorosi:** i nomi di Open Food Facts sono scritti da chiunque ("vino rosso", formati e gradi tolti con regole semplici); il paese di una voce OFF resta vuoto (essere venduta in Italia non vuol dire essere italiana). Le regole di pulizia si migliorano con le correzioni vere dell'admin (query in `OPEN-POINT.md`, 3.2);
- **resa di Wikidata:** poche voci hanno produttore e foto, quindi poche diventano visibili prima dell'approvazione;
- ~~**niente modifica prima dell'approvazione**~~ → ✅ "Correggi" in `/admin/drinks` (29/12/2026): nome, produttore, categoria, paese (`PUT api/v1/admin/drinks/{id}`); la categoria di una bevanda già usata non cambia;
- ~~**rifiuto di una voce già usata**~~ → ✅ deciso (29/12/2026): resta nelle schede e nei post dove è stata aggiunta;
- **foto senza backup:** le foto delle etichette stanno sul volume `api-files` come le altre (si possono riscaricare dalle fonti, quelle degli utenti no);
- **spazio:** il volume `api-files` è dichiarato da 10 Gi ma `local-path-retain` non ha `allowVolumeExpansion` e il limite non è applicato (è una cartella del nodo, ~130 GB liberi): con tutta l'Europa servono circa 1,2-2,4 GB. Nessuna modifica al PVC;
- ~~**cancellazione per fine licenza**~~ → ✅ `POST api/v1/admin/drinks/sources/{fonte}/removal` (29/12/2026, `DEPLOY.md` sezione 10): ferma gli import, toglie le foto copiate e le voci non usate;
- ~~**download falliti:** dopo 3 tentativi una foto non si riprova più~~ → ✅ in `/admin/drinks`, scheda "Importate", il conteggio delle foto non scaricate e "Riprova a scaricarle" (`POST api/v1/admin/drinks/label-images/failed/requeue`) le rimette in coda con zero tentativi;
- **API sperimentale:** `RemoveAllResilienceHandlers` (EXTEXP0001, sopprimibile solo nel punto in cui si usa) toglie la resilienza standard ai client esterni del Catalog e al client dell'anteprima link del gateway; quando diventa stabile si toglie la soppressione (confermato il 29/12/2026: controllo a ogni aggiornamento di .NET);
- ~~**controllo di visibilità delle foto**~~ → ✅ cache di un minuto nel gateway per le bevande visibili a tutti (29/12/2026).

## Note da tenere presenti

- **Spazio verificato il 28/12/2026** (sola lettura): memoria 6,6 GB usati su ~11,7 (5,2 GB disponibili), richieste al 43%; CPU al 23%; disco 62,6 GB usati su 193 (130 GB liberi); PostgreSQL ~15,6 GB su 30 Gi. Stima WineMatch: 7 servizi + gateway (~120 Mi l'uno) + web + RabbitMQ ≈ 1,2-1,4 GB di RAM, poche centinaia di MB di database all'inizio. Ci sta, con ~3,5 GB di margine.
- Le limits di memoria del nodo sono già al 213% (overcommit): i pod WineMatch avranno requests realistiche e limits basse (~200-256 Mi).
- RabbitMQ: un broker nel namespace dell'app, come fa già `cityfy` (`broker-0`), aggiunto in fase 9.
- Dati non recuperabili senza backup: foto su volume locale e database `winematch` (scelta dell'utente, 29/12/2026: niente su R2).

- **Login con Keycloak che non risponde** (29/12/2026): durante un riavvio di Keycloak `GET api/v1/auth/login` rispondeva 500 con un ProblemDetails, che Safari su iPhone scaricava come file. Ora la navigazione torna a `/login?error=LOGIN_UNAVAILABLE` con un messaggio; test di regressione in `LoginUnavailableTests`.

## Verifica

- Ogni fase: `dotnet build` + `dotnet test` (unit, test di architettura, test del gateway con auth finta), `ng test`, `ng build`.
- End-to-end in locale con `dotnet run` dell'AppHost: due utenti di sviluppo nel realm, si prova il flusso della fase (es. fase 3: A mette like → B lo vede in "Like ricevuti"; fase 4: A scrive → chat temporanea → B risponde → definitiva).
- Fase 9: `kubectl kustomize`, `flux diff kustomization apps --path ./apps`, `curl -I https://winematch.app.pacoaccess.com` → 200.
