---
name: aspnet-microservices
description: Regole per soluzioni a più servizi ASP.NET Core (Aspire, Mongo/SQL, RabbitMQ) — struttura di un servizio, librerie condivise ServiceDefaults e Infra (servizi in condivisione con dipendenze pesanti), errori ProblemDetails con codice, endpoint pubblici/interni/debug, client verso altri servizi, messaggistica, job in background annullabili. Usala prima di aggiungere un servizio, un endpoint, un messaggio, un consumer o un job.
---

# Microservizi ASP.NET Core

Carica anche `dotnet-conventions` (naming, classi, errori, test).

## Struttura della solution

- `<App>.AppHost`: orchestrazione Aspire (risorse, riferimenti, parametri e segreti).
- Una **libreria condivisa** (`ServiceDefault`/`<App>.ServiceDefaults`) con:
  - bootstrap comune `AddServiceDefaults()` / `UseServiceDefaults()`: log con NLog (JSON ECS su console, niente probe; regole in `dotnet-conventions`, sezione *Log*), OpenTelemetry, health `/health` e `/alive`, service discovery, ProblemDetails, enum JSON come stringhe;
  - `Errors/` (`<App>Exception`, `ErrorCodes`, handler);
  - `Contracts/` (messaggi);
  - `Messaging/` (publisher, base dei consumer, deduplicazione);
  - modelli condivisi tra servizi (es. eventi scritti da uno e letti da un altro, stato dei task).
- Una seconda **libreria di classi condivisa, `Infra`**, per i **servizi in condivisione** (Service, SubService, Repository, Client riusati da più servizi) che portano dipendenze pesanti o che non servono a tutti:
  - esempi: accesso a un database specifico (EF Core + provider), scrittura bulk, staging e scambio delle tabelle, client di sistemi esterni usati da due servizi;
  - la referenziano **solo** i servizi che la usano; `ServiceDefault` resta leggera, perché la referenziano tutti;
  - cartelle per area (`Infra/<Area>/`), namespace `Infra.<Area>`; stesse regole di naming, interfacce e test dei servizi;
  - tipi generici sul contesto quando servono a più servizi (es. `ISnapshotRepository<TContext>`), registrati in DI dal servizio che li usa;
  - quando un servizio ha bisogno di codice che un altro ha già, lo si sposta in `Infra` invece di copiarlo.
- Un progetto per servizio, `<App>.<Area>[.<Sorgente>]`, più il suo `<...>.Tests`.
- Un unico servizio **gateway** (`<App>.Api`) è esposto al browser: autenticazione, API pubbliche versionate, inoltro agli altri servizi.
  - **Eccezione approvata, servizio di consegna** (file grandi o molto richiesti, es. segmenti HLS): è esposto anche lui, ma dietro **URL firmati** emessi dal gateway.
    - Il gateway firma solo dopo aver verificato utente, ruolo e stato della risorsa.
    - Il token (HMAC-SHA256 di id e scadenza, chiave condivisa come parametro Aspire generato, confronto a tempo costante) sta nel **percorso** (`/media/{token}/{id}/{file}`), così i nomi relativi dentro una playlist lo ereditano.
    - Il servizio di consegna verifica firma, scadenza e id senza chiamare altri servizi, legge dallo storage e risponde `Cache-Control: private, max-age` pari al tempo residuo.
    - Codici `<AREA>_URL_INVALID` e `<AREA>_URL_EXPIRED` (403). In sviluppo il proxy del frontend lo serve sulla stessa origine; in produzione ha un host suo con CORS da configurazione.
- I servizi prendono il nome dalla **responsabilità**, non dall'operazione tecnica (`Catalog`, `Billing`, `ReportGenerator`; non `Processing` o `Elaboration`).

### AppHost

- Le dipendenze (database, broker, Identity Provider, frontend) sono risorse dell'AppHost, con `WaitFor` sulle dipendenze di ogni servizio.
- Le risorse il cui indirizzo finisce nei token o nei redirect (Identity Provider, origine del frontend) hanno una **porta fissa**: l'issuer deve essere lo stesso per il browser e per i servizi.
- Il realm dell'Identity Provider si importa all'avvio da un file versionato. I segreti (password degli utenti di sviluppo) arrivano da parametri Aspire `secret: true` tramite i placeholder `${VAR}` dell'import, mai scritti nel file. Keycloak (26.6+) rifiuta l'avvio se il file non si chiama esattamente `<NomeRealm>-realm.json`, con le stesse maiuscole del campo `realm`.
- Il frontend di sviluppo gira come risorsa JavaScript (`AddJavaScriptApp(...).WithNpm(install: true)`). Il suo dev server fa da proxy verso il gateway usando l'endpoint iniettato da `WithReference`: stessa origine per il browser, niente CORS.
- Senza la CLI Aspire installata, l'AppHost si avvia con `dotnet run` e `<NoWarn>$(NoWarn);ASPIRE010</NoWarn>`.
- **Aspire 17+**:
  - `Aspire.AppHost.Sdk` è obsoleto (ASPIRE012). L'AppHost usa `Microsoft.NET.Sdk` con i pacchetti `Aspire.Hosting.AppHost` e `Aspire.Hosting.Dotnet`.
  - I servizi si aggiungono con `AddDotnetProject("<nome>", "../<Progetto>/<Progetto>.csproj")`, senza `ProjectReference`. Gli endpoint vengono dal `launchSettings.json` del servizio.
  - L'AppHost ha un `Properties/launchSettings.json` con `DOTNET_ENVIRONMENT=Development`. I parametri generati e persistiti (`AddParameter(name, new GenerateParameterDefault { ... }, secret: true, persist: true)`) si salvano in `~/.aspire/secrets/<UserSecretsId>/<Ambiente>.json`. Senza profilo l'ambiente è Production: aggiungendo il profilo dopo si rigenerano i segreti, e un volume di database inizializzato con la vecchia password non si apre più.
  - L'integrazione Keycloak serve **HTTPS** sulla porta fissa, con il certificato di sviluppo ASP.NET (`dotnet dev-certs https --trust`). L'issuer è quindi `https://localhost:<porta>/realms/<realm>`, e l'AppHost lo passa ai servizi (`IdentityProvider__Authority`).
  - Il valore di una variabile d'ambiente costruito con una stringa interpolata viene preso dall'overload `ReferenceExpression`, che non accetta `int`: si costruisce prima la stringa (`string.Create(CultureInfo.InvariantCulture, $"...")`).
  - Si ferma con Ctrl+C. Uccidere il processo lascia orfani i container della sessione.
- **Resilienza degli HttpClient**: solo sui client verso altri servizi, mai come default globale (`ConfigureHttpClientDefaults`) se il servizio ha client che fanno chiamate con effetti per conto dell'utente (es. un "test reale" di un'API). Il retry automatico le ripeterebbe.
- **Object storage e file caricati**: contratto `IFileStorage` con driver locale e S3 intercambiabili in `Infra/Storage`. Regole, configurazione, upload, immagini e test nella skill **`file-storage`**.
- **Upload grandi**: l'action non riceve modelli dal form. Ha `[DisableRequestSizeLimit]` e un filtro che toglie le `FormValueProviderFactory`, `FormFileValueProviderFactory` e `JQueryFormValueProviderFactory`: altrimenti, appena l'action ha un parametro (anche solo il `CancellationToken`), MVC legge tutto il corpo prima dell'action. Il corpo si legge con `MultipartReader`, una sezione alla volta, e il file va direttamente allo storage. I campi possono arrivare in qualsiasi ordine; se la richiesta fallisce dopo il trasferimento, l'oggetto caricato si cancella.

## Confini tra servizi

- Ogni collection o tabella nuova ha **un solo servizio proprietario**, l'unico che la scrive. Gli altri servizi ottengono quei dati tramite il suo client HTTP o tramite eventi, mai leggendo la collection. L'unica eccezione sono i modelli dichiarati condivisi nella libreria comune.
- Un servizio nuovo si crea quando una responsabilità ha **dati propri** e un **contratto di input piccolo e stabile**, oppure quando ha un carico molto diverso (calcolo CPU contro query) che va scalato a parte. Esempio: il servizio dati produce un modello, il servizio di calcolo lo trasforma e salva il risultato.
- Le dipendenze vanno in una sola direzione: chi calcola chiama il servizio dati, mai il contrario. Per avvisare a monte si usano gli eventi.
- La cancellazione dei dati utente coinvolge ogni servizio proprietario (vedi "Dati utente").

## Struttura di un servizio

Cartelle: `Controllers/`, `Services/`, `SubServices/`, `Repositories/`, `Clients/`, `Mappers/`, `Models/`, `Options/`, `HostedServices/`, `Consumers/`, `Security/`.

Dentro `Services/`, `SubServices/`, `Repositories/`, `Clients/`, `Mappers/` (e ogni altra cartella con interfacce) le interfacce stanno in `INT/` e le implementazioni in `IMPL/`; un tipo per file, nessun modello annidato nelle classi di servizio (regole in `dotnet-code-style`).

- `Security/` contiene l'infrastruttura di autenticazione e autorizzazione del servizio: la registrazione degli schemi in un extension method `Add<Area>Authentication` (cookie, OIDC, Bearer, policy), gli eventi registrati come `EventsType` (`<Schema>Events`), gli `AuthenticationHandler` dei token propri e i middleware di sicurezza (`<Nome>Middleware`, es. CSRF). Non contiene logica di dominio: le verifiche che leggono dati (es. un token di dispositivo) chiamano un Service o un client.

`Program.cs` in quest'ordine, con un commento di una riga per blocco che spiega il perché:
1. `builder.AddServiceDefaults()`;
2. controller, Swagger, CORS;
3. Options (`ValidateOnStart`);
4. infrastruttura (database, cache, data protection);
5. client HTTP;
6. repository e servizi;
7. hosted service;
8. messaggistica e consumer;
9. `app.UseServiceDefaults()`, autenticazione/autorizzazione, `MapControllers()`.

## Livelli dentro un servizio

`Controller / Consumer / HostedService → Service → SubService → Repository | Client`

- **Service = flusso.** Un metodo di un Service è una lista di chiamate a SubService (più eventuali `if`/`foreach`/`try` sul flusso, log e mapping del risultato). Non usa mai repository, client, `IMongoDatabase`, `DbContext`, cache o publisher direttamente, nemmeno per una lettura semplice.
- **SubService = logica effettiva.** Un blocco operativo coeso: algoritmi, validazioni, mapping, e l'I/O che gli serve tramite repository/client. Non chiama altri SubService (se deve farlo, è un Service). Nome `I<Feature><Action>SubService`, cartella `SubServices/`.
- Anche la logica pura (calcoli, policy, mapping di errori) è un SubService con interfaccia, registrato in DI.
- Controller, consumer e hosted service parlano solo con i Service; un consumer fa una chiamata al Service per messaggio.
- Eccezione: nel **gateway** i client verso i servizi interni (`I<Servizio>Client`) fanno da layer di servizio per le chiamate passanti; i controller li ricevono tramite interfaccia. Serve un Service solo quando c'è un flusso su più chiamate (es. `IUserDataEraser`).
- I controller mappano verso DTO tipizzati (`record`), non oggetti anonimi.

## Endpoint

| Tipo | Controller | Route | Swagger |
|---|---|---|---|
| Pubblico (solo gateway) | `<Area>Controller`, `[Authorize]` | `api/v1/...` | `GroupName = "v1"` |
| Tra servizi | `Internal<Area>Controller` | `internal/...` | `GroupName = "Internal"` |
| API del servizio | `<Area>Controller` | `api/<area>/...` | `GroupName = "<Servizio>"` |
| Debug / admin di sviluppo | `Debug<Area>Controller` | `debug/...` | senza `GroupName` (documento "debug") |

- Gli endpoint `debug/` non vengono chiamati dal flusso di produzione: se il gateway ne ha bisogno, l'endpoint diventa `internal/`.
- I DTO pubblici sono separati dai modelli interni e mappati in un mapper dedicato del gateway (`V1Mapper`).
  - Eccezione: un contratto di **output puro e stabile** (es. il risultato geometrico di un calcolo, senza id interni, stati o dettagli tecnici) definito nella libreria condivisa può essere esposto dal v1 così com'è, invece di duplicarne i record.
- I job asincroni rispondono `202 Accepted` con l'id e la location dello stato (`AcceptedAtAction`).
- Paginazione e filtri via query string (`?limit=`, `?page=&pageSize=`), con `Math.Clamp` sui limiti.
- **File generati e protetti** (es. stream HLS, export): un endpoint autorizzato `api/v1/.../{id}/<cartella>/{file}` con `File(stream, contentType, enableRangeProcessing: true)`, non gli static files.
  - Si accettano solo nomi semplici con estensione in whitelist; un nome con un percorso o un'estensione diversa risponde 404 con un codice.
  - Il client di storage risolve ogni percorso dentro la cartella della risorsa e rifiuta quelli che ne escono.
- **Risorse create e salvate dall'utente** (es. risultati generati):
  - lista paginata `GET ...?page=&pageSize=`, che risponde `{ items, page, pageSize, total }`;
  - dettaglio `GET .../{id}`;
  - cancellazione singola `DELETE .../{id}`, che risponde 204;
  - accesso solo alle proprie risorse: una risorsa di un altro utente risponde 404, non 403;
  - un eventuale limite per utente risponde 409 `<AREA>_LIMIT_REACHED`.
- **Deduplica**: una richiesta con parametri in forma canonica identici a un risultato già pronto, sugli stessi dati di origine (versione), restituisce quel risultato invece di rifare il calcolo.

## Errori

- Ogni risposta d'errore è un ProblemDetails (RFC 9457) con le estensioni `code` (valore di `ErrorCodes`) e `traceId`.
- Nei controller: `return this.<App>Problem(code, detail, status)`; nei servizi: `throw new <App>Exception(code, message, status)`. L'handler globale converte le eccezioni; il messaggio di un errore 500 non previsto si vede solo in Development.
- Il catalogo dei codici è condiviso con il frontend (documento dedicato, es. `ERRORI_UI.md`).

## Client

- **Verso altri servizi**:
  - typed HttpClient con `BaseAddress = https+http://<risorsa-aspire>` e `AddStandardResilienceHandler()`;
  - base `DownstreamClient` **nella libreria condivisa** (la usano il gateway e i servizi che chiamano altri servizi): trasforma un ProblemDetails a valle in `<App>Exception` con lo stesso codice, status ed estensioni (es. `problems`), e un servizio irraggiungibile in `SERVICE_UNAVAILABLE` (503);
  - i client leggono il JSON con le opzioni Web di default, che **non** convertono gli enum scritti come stringhe: nei contratti tra servizi gli stati sono `string` (il nome dell'enum), oppure il client registra il converter;
  - ID nell'URL con `Uri.EscapeDataString`;
  - **un endpoint interno non restituisce mai una `string` nuda**: ASP.NET Core la scrive come `text/plain` (`None`, non `"None"`) e il client che legge JSON fallisce (`'N' is an invalid start of a value`). Un valore singolo si restituisce in un record (`{ "status": "Accepted" }`), letto dal client con un DTO. Gli altri tipi semplici (`Guid`, numeri, `bool`) escono già in JSON.
- **Verso API esterne**: retry gestito nel client (429 rispettando `Retry-After`, 5xx con backoff, attesa massima limitata). Al fallimento definitivo lancia `HttpRequestException` con lo `StatusCode`: un risultato parziale non deve mai sembrare completo.
- Upload e download lunghi: niente resilience handler standard (timeout totale di 30 s), timeout esplicito. Se i byte vanno direttamente dal gateway allo storage condiviso, il servizio a valle riceve solo i metadati e la chiamata resta breve.
- **Creazione via API interna**: l'id lo sceglie il chiamante e la creazione è idempotente sull'id (chiave duplicata → si restituisce l'esistente), perché la resilienza standard può ripetere un POST la cui risposta si è persa. Se il chiamante ha già scritto qualcosa (es. il file nello storage) e la chiamata fallisce, lo cancella e rilancia l'errore a valle con il suo codice.
- **Verifiche ripetute dal gateway** (es. "il video è pronto?" a ogni segmento HLS): cache in memoria breve (decine di secondi) solo degli esiti positivi. Un esito negativo non va in cache, così la risorsa appare appena è pronta; il ritardo massimo con cui una cancellazione diventa visibile va dichiarato.
- **Nei test del gateway** il client verso un servizio si sostituisce con un fake in memoria che fallisce con le stesse `<App>Exception` (codice e status) che produrrebbe `DownstreamClient`. Il client vero si testa a parte con uno `StubHttpHandler` (percorsi, query, escape, ProblemDetails), con il corpo **esattamente** come lo scrive il servizio. Il fake non vede il formato sul filo: per ogni endpoint nuovo serve almeno un test del client vero, e i test del servizio a valle leggono la risposta con lo stesso tipo del client (`ReadFromJsonAsync<T>`), mai normalizzandola (`GetStringAsync` + `Trim('"')` accetta sia testo sia JSON e nasconde l'errore).

## Messaggistica (RabbitMQ)

- I contratti sono `sealed record` in `Contracts/`, al passato per gli eventi (`ListeningImported`) e all'imperativo + `Requested` per i comandi (`BuildCityRequested`). Il routing key è il nome del tipo: **rinominarlo è una breaking change**, e il nome deve essere unico e specifico in tutta la solution (`UserProfileUpdated` e `ProductCatalogUpdated`, mai due significati per lo stesso nome). In testa al file, un commento con il diagramma del flusso.
- Consumer: `sealed class <Message>Consumer : MessageConsumer<T>`.
  - `QueueName = "<servizio>.<azione-kebab>"`, una coda per consumer.
  - La base si occupa di deduplicazione, scope DI, ack manuale, retry con code di ritardo e DLQ.
  - `OnFinalFailureAsync` pubblica l'evento di fallimento (`<X>Failed` con `ErrorCode`).
  - Le eccezioni con status 4xx non si ritentano.
- Ogni messaggio porta `RunId`/`JobId` come correlation id.
- La topologia (exchange, coda, coda di retry con TTL, DLQ) la dichiara la base del consumer in `StartAsync`, prima che l'host serva richieste. Un hosted service che pubblica all'avvio (es. il recovery) aspetta `IHostApplicationLifetime.ApplicationStarted`: altrimenti il messaggio può arrivare prima della coda e andare perso.
- Il publisher usa un canale con publisher confirmations, serializzato da un lock (il canale non è thread-safe).
- Gli handler sono idempotenti: un messaggio può arrivare più volte.
- **Eventi di fine run e di dato cambiato.** Lo stesso evento può fare da tutti e due (es. `<Data>Updated` con `RunId` nullable: chiude la run di chi l'ha chiesta e avvisa chi usa quel dato). Un esito "niente da fare" (es. utente senza dati) chiude comunque la run, con un codice esplicito.
- **Eventi di stato** ("cosa succede adesso", es. il brano in ascolto): un solo messaggio con i campi null per "fermo", invece di due messaggi. Portano l'ora dell'evento, e il consumer scarta quelli più vecchi di qualche minuto.
- **Rinominare un messaggio** crea code nuove: le vecchie restano sul broker, vuote. Segnalalo all'utente come pulizia da fare al deploy, insieme ai container o deployment rinominati. Con compose: `docker compose up -d --remove-orphans`. Con Kubernetes gestito da Flux (`prune: true`, vedi `flux-gitops`), le risorse tolte dai manifest si cancellano da sole, tranne quelle con `kustomize.toolkit.fluxcd.io/prune: disabled`, che vanno cancellate a mano. Senza Flux, tutte le risorse tolte vanno cancellate a mano.

## Job in background

- Il controller (o lo scheduler) **accoda**; un `BackgroundService` esegue.
- Lo stato è persistito in un documento task: `Pending → InProgress → Done | Failed | Cancelled` (enum PascalCase, salvato come stringa), con `ErrorCode`, `Message` tecnico, `ProgressPercent` (null = indeterminato), `ProgressDetail` e `UpdatedAt`.
- Annullamento con un `CancellationRegistry` (token per job):
  - prima si scrive `CANCELLED`, poi si annulla il token;
  - un job già `CANCELLED` non viene mai sovrascritto da un DONE/FAILED tardivo (filtro sull'update);
  - gli update di stato usano `CancellationToken.None`, così vengono salvati anche quando il job è annullato.
- **Job eseguiti da più istanze** (worker scalabile): il job ha un lease (`LeaseOwner`, `LeaseUntil`).
  - Si prende con un update atomico che accetta `Pending` o `InProgress` con lease scaduto e incrementa `Attempts`.
  - Durante il lavoro si rinnova ogni terzo della durata, con un SubService dedicato che lavora direttamente sul repository. Se il rinnovo trova il job perso, il lavoro si ferma senza scrivere nulla; un errore del database durante il rinnovo si ritenta al giro dopo.
  - Ogni scrittura di esito filtra su stato e proprietario.
  - Il recovery periodico (`PeriodicTimer`) riaccoda i job `Pending` e quelli con lease scaduto. Non si dichiara mai fallito un `InProgress` all'avvio: potrebbe appartenere a un'altra istanza viva.
- **Esiti verso il servizio proprietario dei dati**: il worker pubblica `<X>Started`, `<X>Done` e `<X>Failed` con `At`. Il proprietario applica solo le transizioni valide (`Started` solo da `Pending`; `Done` e `Failed` solo da uno stato aperto) e ignora gli eventi tardivi, perché code diverse non garantiscono l'ordine. Le code dei consumer hanno subito il nome del servizio che le possiederà, così uno spostamento successivo non lascia code orfane.
- **Annullamento tra servizi**: il proprietario dei dati scrive `Cancelled` (solo da uno stato aperto, altrimenti 409 `<AREA>_NOT_CANCELLABLE`) e poi pubblica il comando `Cancel<X>Requested`.
  - Il worker crea il job già `Cancelled` se la richiesta non è ancora arrivata, ferma il lavoro e pulisce l'output parziale. L'input resta, a differenza della cancellazione della risorsa.
  - Un annullamento arrivato dopo la fine rimuove comunque l'output, così una risorsa `Cancelled` non ha mai un output.
- **Avanzamento** di un job lungo: è un evento di stato (`<X>Progressed` con `At`), pubblicato a soglie (es. ogni 5 punti o dopo 10 s) senza mai bloccare il lavoro e con gli errori solo nel log. Il proprietario lo applica solo se la percentuale cresce e la risorsa è `InProgress`, e scarta gli eventi vecchi. Se la libreria non dà una percentuale affidabile, la si ricava dall'output del processo con un record immutabile (es. `Duration:` / `time=` di FFmpeg).
- Distingui l'annullamento dell'admin (`cts` del job) dallo shutdown (`stoppingToken`): solo il secondo diventa FAILED e viene rilanciato.
  - Eccezione: un job **ripristinabile**, che salva un punto di ripresa dopo ogni passo (es. la pagina successiva da leggere), allo shutdown resta `InProgress`. Il recovery all'avvio lo riaccoda e il job riparte dal punto salvato. Il punto di ripresa si salva prima dell'avanzamento visibile e il passo deve essere idempotente.
- **Limiti di un'API esterna per IP o per applicazione:** un solo limitatore singleton condiviso da tutte le richieste del servizio (job e polling). Gestisce la spaziatura minima e la pausa su "rate limit", che raddoppia fino a un massimo e si azzera dopo una richiesta riuscita.
- Scheduler: `PeriodicTimer` con intervallo da Options (0 = disabilitato); un giro fallito viene loggato e non ferma il servizio.
- All'avvio, un servizio di recovery riaccoda i task rimasti `Pending`.

## Dati utente

- Ogni servizio che possiede dati di un utente espone `DELETE internal/.../users/{userId}/data`, restituisce i conteggi (`UserDataDeletion`) ed è idempotente.
- Il gateway orchestra la cancellazione su tutti i servizi.
- Prima di salvare un risultato derivato, verifica che i dati di origine esistano ancora (cancellazione arrivata mentre un job era in coda).
- Un job che sta girando quando l'utente cancella i suoi dati non deve ricreare nulla: l'update finale filtra sullo stato atteso (es. `InProgress`), quindi un documento cancellato o annullato non viene riscritto.
- **Passaggio di proprietario** (es. da una sessione anonima a un account): stessa forma della cancellazione, `POST internal/.../users/{fromUserId}/transfer` con body `{ toUserId }`, idempotente, orchestrato dal gateway.
  - Lo espongono solo i servizi con **dati di origine**, e la risposta dice se il passaggio è completo (`complete: false` se, per esempio, un import del vecchio proprietario sta ancora girando).
  - I derivati del vecchio proprietario si cancellano con l'endpoint di cancellazione e si ricalcolano per il nuovo, facendo ripartire la pipeline.
  - Se l'id del documento contiene il proprietario, il passaggio riscrive con l'id nuovo prima di cancellare il vecchio: un'interruzione lascia al più una copia, mai una perdita.
  - Il gateway segna la sorgente "in passaggio" (così non scade) e ritenta finché non è completo; l'azione dell'utente (es. il login) riesce comunque.
- **Proprietari temporanei** (sessioni con scadenza): la verità sulla scadenza è un documento nel gateway, non il cookie. Alla scadenza un job del gateway chiama la cancellazione su tutti i servizi e ritenta finché non è completa. Un indice TTL non basta: toglierebbe solo il documento della sessione.
- **Dati da fonti esterne con licenza** (es. Last.fm): ogni dato salvato porta la sua sorgente, così si può cancellare tutto ciò che viene da una fonte se la licenza termina.
  - **Cancellazione totale per fine licenza:** un endpoint admin che chiede nel corpo una frase di conferma esatta.
    - Prima ferma la fonte (lettura periodica e job) e cancella i suoi dati nel servizio che la legge.
    - Poi cancella gli utenti che dipendono solo da quella fonte con la normale cancellazione per utente.
    - È ripetibile: risponde "incompleta" se resta qualcosa.
    - Dopo vanno tolte le credenziali della fonte, altrimenti si ricomincia.
  - **Deduplica tra fonti** di dati che hanno id diversi:
    - una **chiave di confronto** normalizzata (minuscolo, senza accenti, punteggiatura come spazi, senza le parti accessorie) più una tolleranza sul tempo;
    - si uniscono solo dati di fonti **diverse** (due eventi uguali della stessa fonte sono reali), scegliendo il candidato più vicino, e ognuno assorbe al più un dato;
    - il primo arrivato resta, il secondo aggiunge la sua fonte e i campi che ha;
    - l'indice copre proprietario, chiave e tempo.

## Dati derivati e risultati salvati

- **Dato precalcolato con versione.** Ciò che costa calcolare (es. arricchimento da un'API esterna) si calcola nella pipeline, si salva con una `Version` e si espone con un endpoint leggero che restituisce solo la versione corrente.
- **Calcoli su richiesta** per i parametri liberi (date, filtri): sul dato precalcolato, senza salvare nulla.
- **Risultati salvati dall'utente:** sono fotografie. Salvano i parametri canonici, l'hash dei parametri e la versione del dato con cui sono stati calcolati; non cambiano quando il dato si aggiorna.
- **Calcolo pesante** in un servizio separato dal servizio dati (vedi "Confini tra servizi"), con un job asincrono: `Pending` alla richiesta, poi l'evento `<X>Requested` consumato dal servizio stesso, recupero all'avvio dei job rimasti a metà.

## Eventi verso il browser (Server-Sent Events)

- **Dove:** solo nel gateway, con un endpoint `GET api/v1/<area>` che restituisce `TypedResults.ServerSentEvents(IAsyncEnumerable<SseItem<T>>)` (integrato in ASP.NET Core 10, nessuna libreria). Il browser usa `EventSource`, che si riconnette da solo e manda il cookie di sessione.
- **Flusso:**
  - un servizio pubblica un evento sul broker;
  - un consumer del gateway lo passa a un hub in memoria (SubService singleton) con un `Channel` limitato per ogni pagina aperta, `DropOldest`, così una pagina lenta non blocca le altre;
  - l'enumerazione dello stream legge il proprio canale.
- **Connessione:**
  - all'apertura si manda subito lo stato attuale, poi solo le variazioni;
  - un evento `ping` ogni 25 s tiene viva la connessione attraverso i proxy;
  - un tetto di connessioni per utente; oltre, 429 `RATE_LIMITED`.
- **Eventi di stato** ("cosa succede adesso"): il consumer scarta quelli più vecchi di qualche minuto (es. accodati mentre il gateway era giù) invece di ripeterli.
- **Ritorno verso i servizi:** se una pagina aperta deve cambiare il comportamento di un servizio (es. lettura più frequente), lo stream pubblica periodicamente un evento (`UserActive`) e il servizio lo considera valido solo per una finestra di tempo. In questo modo non serve sapere quando la pagina si chiude.
- **Proxy:** niente compressione e flush immediato sul percorso dello stream (Caddy: `encode` con un matcher che esclude il percorso, `flush_interval -1`).
- **Più istanze del gateway:** con una coda condivisa ogni evento arriverebbe a una sola istanza. Con più istanze serve una coda per istanza (fan-out).

## Limiti di richieste (gateway)

- Rate limiter integrato di ASP.NET Core (`AddRateLimiter` / `UseRateLimiter`), solo nel gateway e solo sulle API pubbliche: admin, `internal/` e health non sono limitati.
- **Chiave:** la rete del client, cioè l'indirizzo IPv4 o il /64 IPv6. Contare i singoli indirizzi IPv6 permetterebbe di aggirare il limite cambiando indirizzo.
- **Dietro un reverse proxy** serve `UseForwardedHeaders` come primo middleware, con `X-Forwarded-For` accettato solo dalle reti del proxy configurate. Senza, tutti i client hanno l'IP del proxy e condividono un contatore.
- **Policy per endpoint** (`[EnableRateLimiting]`) per le azioni costose o abusabili: creazione di sessioni, upload, login con terzi. Un `GlobalLimiter` concatenato (`PartitionedRateLimiter.CreateChained`) gestisce:
  - il tetto generale per rete;
  - i limiti per utente, per cui `UseRateLimiter` va dopo `UseAuthentication`;
  - la concorrenza sull'intero server per i lavori pesanti.
- **Configurazione:** numeri in una sezione di Options, validati all'avvio. Nei test sono alti di default, e i test dei limiti li abbassano.
- **Risposta:** 429 ProblemDetails con codice `RATE_LIMITED`, `Retry-After` ed estensione `retryAfterSeconds` quando il limiter li conosce. Le navigazioni del browser (login) tornano invece alla pagina del frontend con `?error=RATE_LIMITED`.

## Sicurezza

- Data Protection con un key ring persistente (`DataProtection:KeysPath`) per cookie e token salvati.
- **SPA con Identity Provider esterno** (es. Keycloak): pattern **BFF**, il browser non vede mai i token (decisione dell'utente, 16/11/2026, al posto di PKCE nel browser con token in `sessionStorage`).
  - Il gateway è un client OIDC **confidential** (`AddOpenIdConnect`, Authorization Code + PKCE, segreto del client come parametro Aspire `secret: true`) e dopo la callback emette un **cookie di sessione** proprio: `HttpOnly`, `Secure`, `SameSite=Lax`, nome con prefisso `__Host-`.
  - `SaveTokens = false`: il cookie resta piccolo. Se il gateway deve chiamare API per conto dell'utente, i token si salvano lato server cifrati con Data Protection.
    - **Eccezione approvata, id token come hint di logout** (18/11/2026): nel `TokenValidated` il cookie conserva il solo id token (`Properties.StoreTokens`), mai access o refresh token. Senza `id_token_hint`, Keycloak chiede all'utente di confermare il logout su una pagina sua.
    - Nello stesso evento il principal si riduce ai claim della sessione (`sub`, `preferred_username`, `name`, `email`, ruoli): `iss`, `aud`, `nonce`, `at_hash` e simili non servono e appesantiscono il cookie.
  - **Logout chiamato con fetch** (che non può seguire un redirect verso un'altra origine):
    - l'action chiama prima il `SignOutAsync` OIDC e poi quello del cookie, perché l'handler OIDC legge l'id token dalla sessione;
    - `OnRedirectToIdentityProviderForSignOut` imposta `PostLogoutRedirectUri` (assoluto, verso la pagina di login del frontend), `ClientId`, toglie `State`, mette `CreateLogoutRequestUrl()` in `HttpContext.Items` e chiama `HandleResponse()`;
    - l'action restituisce `{ redirectUrl }` e il frontend ci naviga;
    - se l'IdP non è raggiungibile (`InvalidOperationException` della discovery), la sessione locale si chiude comunque e `redirectUrl` è la pagina di login.
  - Anche gli errori del login sono navigazioni, non ProblemDetails. `OnRemoteFailure` e un IdP irraggiungibile all'avvio del challenge (eccezione catturata attorno a `ChallengeAsync`) tornano alla pagina di login con `?error=<CODICE>`.
  - `CallbackPath`, `SignedOutCallbackPath` e `RemoteSignOutPath` stanno sotto il prefisso delle API (es. `/api/v1/auth/...`): il proxy del dev server li inoltra senza regole in più. `CorrelationCookie` e `NonceCookie` sono `SecurePolicy = Always`: i cookie `SameSite=None` senza `Secure` vengono scartati dai browser su HTTP in sviluppo (`localhost` accetta `Secure`).
  - **IdP in un container accanto al server, senza Aspire**: in Keycloak si imposta `KC_HOSTNAME=<url pubblico>` con `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`, e nel server `Authority` è l'URL pubblico (l'issuer), mentre `MetadataAddress` è l'indirizzo interno (`http://<servizio>:8080/realms/<realm>/.well-known/openid-configuration`). L'issuer resta unico; token endpoint e JWKS passano dalla rete interna.
  - **Segreti di sviluppo senza Aspire** (compose): uno script crea `.env` (in `.gitignore`) con valori casuali e non li stampa. Compose li passa con `${VAR:?messaggio}`, che ferma l'avvio se mancano, e il realm li riceve con i placeholder `${VAR}`.
  - `MapInboundClaims = false` e `RoleClaimType` uguale alla claim dei ruoli, che un mapper del client dell'IdP mette nell'id token.
  - Endpoint di sessione nel gateway: `GET api/v1/auth/login?returnUrl=` (solo URL locali, altrimenti `/`), `POST api/v1/auth/logout` (cancella il cookie e chiude la sessione sull'IdP), `GET api/v1/auth/me` (utente e ruoli, `AllowAnonymous`, risponde `authenticated: false` invece di 401).
  - Le chiamate `api/` senza sessione rispondono **401 ProblemDetails**, mai un redirect al login (`OnRedirectToLogin`/`OnRedirectToAccessDenied` → 401/403): il redirect lo decide il frontend.
  - **CSRF:** oltre a `SameSite=Lax`, ogni richiesta non `GET`/`HEAD` autenticata dal cookie deve avere l'header `X-CSRF: 1`, che il frontend aggiunge sempre. Un sito esterno non può mandarlo senza un preflight CORS, che il gateway non autorizza. Senza l'header: 403 `CSRF_HEADER_MISSING`.
  - In sviluppo il dev server del frontend fa da proxy verso il gateway (stessa origine), così il cookie funziona senza CORS.
  - **Client non browser** (estensioni, app): uno schema Bearer separato con token propri; uno schema "policy" (`ForwardDefaultSelector`) sceglie Bearer se c'è l'header `Authorization`, altrimenti il cookie. La regola CSRF non si applica alle richieste Bearer.
  - La fallback policy richiede un utente autenticato: tutto è protetto, tranne gli health check e gli endpoint dichiarati `AllowAnonymous`.
  - **Realm condiviso tra più applicazioni** (e aperto alla registrazione): un account non basta. La fallback policy chiede anche il **ruolo dell'applicazione** (requisito proprio, es. `ApplicationAccessRequirement`), e un `IAuthorizationMiddlewareResultHandler` risponde 403 con un codice dedicato (`ACCOUNT_NO_ACCESS`) quando manca solo quello. `auth/me` resta aperto a ogni account e dice se ha accesso (`hasAccess`), così il frontend mostra una pagina "nessun accesso" con il logout invece di errori sparsi. Restano aperti a ogni account solo il logout e ciò che serve a ottenere l'accesso (es. accettare un invito, con una policy `account` senza il requisito). Nessun ruolo di applicazione nei ruoli predefiniti del realm.
  - Le policy sono per capacità (es. `video-viewer`, `video-admin`) costruite sui ruoli del realm, con costanti `<App>Roles` e `<App>Policies` nella libreria condivisa.
  - Il frontend legge i ruoli da `auth/me` solo per mostrare o nascondere le funzioni; la verifica vera la fa il gateway.
  - Nei test un handler di autenticazione fittizio emette le stesse claim della sessione (`sub`, `roles`, `preferred_username`). In alternativa, e meglio quando si prova anche il cookie, il test fabbrica un cookie di sessione vero con `TicketDataFormat.Protect` e lo manda come header `Cookie` (il test server è HTTP e il cookie è `Secure`, quindi il `CookieContainer` non lo invierebbe).
  - Nei test l'IdP non si contatta mai: si fa un `PostConfigure<OpenIdConnectOptions>` con `ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(...)` (authorization, token ed end-session endpoint finti). Un `IConfigurationManager` che lancia eccezioni simula l'IdP irraggiungibile.
- Scope OAuth minimi; token di refresh cifrati; access token solo in cache in memoria, con un margine prima della scadenza.
- **Più tipi di sessione nello stesso cookie** (es. anonima, account, admin):
  - un claim distingue il tipo;
  - un `CookieAuthenticationEvents` registrato come `EventsType` valida ogni richiesta sul documento lato server: una sessione scaduta o cancellata viene rifiutata anche se il browser manda ancora il cookie;
  - il rinnovo (sliding) lo decide il server, con `ShouldRenew`, e non lo sliding automatico;
  - un principal di tipo sconosciuto viene rifiutato.
- **Chiavi di sessione di terzi** salvate cifrate con Data Protection, su un key ring persistente. Se il key ring si perde, l'account va sospeso con un codice "ricollega", non lasciato fallire a ogni lettura.
- **Id casuali come segreti** (es. id di una sessione anonima): 128 bit da `RandomNumberGenerator`, mai `Guid` né contatori.
