---
name: dotnet-conventions
description: Convenzioni di codice .NET valide in ogni progetto — gestione dei casi fuori standard (chiedere e poi aggiornare le skill), lingua, file, namespace, interfacce, classi sealed (stile del codice in dotnet-code-style), naming, DI, Options, errori con codici stabili (anche per campo), log (NLog, JSON ECS su console, niente probe), logica pura, modelli con metodi e delegate, LINQ senza logica e oggetti creati con factory, parametri da stringa, porting numerico da JS, persistenza Mongo e PostgreSQL/EF Core, test. Usala prima di creare, rinominare o spostare classi, interfacce, DTO, Options o registrazioni DI, e prima di scrivere query LINQ.
---

# Convenzioni .NET (tutti i progetti)

Regole generali. Per l'architettura carica anche `onion-architecture` (singola applicazione a layer) oppure `aspnet-microservices` (più servizi ASP.NET/Aspire).

## Comportamenti fuori standard

Le skill sono lo standard. Se un caso non è coperto da nessuna skill, o richiede di derogare a una regola (nuovo pattern, nuova cartella o suffisso, eccezione a un layer, libreria nuova, convenzione diversa):

1. **Fermati e chiedi** all'utente prima di implementarlo: spiega il caso, la regola coinvolta e proponi un'opzione consigliata.
2. **Se l'utente approva**, aggiungi la regola alla skill generica pertinente (`dotnet-conventions`, `aspnet-microservices`, `onion-architecture`, `feature-workflow`). Scrivila in forma portabile, senza nomi di progetto, servizi o domini.
3. Se l'utente approva un'eccezione valida solo una volta, documentala nel codice con un commento e non nella skill.

Non introdurre in silenzio pattern nuovi e non lasciare in sospeso deroghe già approvate.

## Lingua

- **Tutto in inglese**: identificatori, commenti, log, messaggi di eccezione, testi restituiti dalle API, testi di progresso.
- La traduzione per l'utente la fa il frontend/UI a partire da un **codice di errore stabile**, mai dal testo tecnico.

## File e namespace

- Namespace **file-scoped** (`namespace X.Y;`), uguale a `<Progetto>.<Cartella>`.
- **Un tipo per file** (classi, record, enum, DTO e Options compresi), e il nome del file è quello del tipo: regole in `dotnet-code-style`.
- **Ogni interfaccia in un file a sé** `I<Nome>.cs`, nella sottocartella `INT/` della cartella del ruolo; l'implementazione in `IMPL/` (o `Abstractions/` nei progetti a layer). Dettagli in `dotnet-code-style`.

## Classi

- Nuove classi `sealed` salvo ereditarietà prevista (basi astratte esplicite: `<X>Base`, `MessageConsumer<T>`, `DownstreamClient`).
- Dipendenze in campi `private readonly` assegnati da un **costruttore esplicito**, mai primary constructor; niente membri con corpo `=>`. Ordine dei membri e dettagli in `dotnet-code-style`.
- Ogni Service, SubService, Repository e Client ha un'interfaccia ed è registrato tramite essa.
- Costanti con nome per numeri e stringhe significative (`private const int MaxPages = 20;`), mai magic number nel codice.

## Naming

| Cosa | Interfaccia / classe | Cartella |
|---|---|---|
| Caso d'uso / flusso | `I<Feature>Service` / `<Feature>Service` | `Services` |
| Logica (con o senza I/O) | `I<Feature><Action>SubService` / `<Feature><Action>SubService` | `SubServices` |
| Accesso a dati | `I<Entity>Repository` / `<Tecnologia><Entity>Repository` (es. `MongoSpotifyRepository`) | `Repositories` |
| Sistema esterno (HTTP, file, broker) | `I<Name>Client` / `<Name>Client`, base comune `<Name>ClientBase` | `Clients` |
| Conversione tra modelli | `I<Name>Mapper` / `<Name>Mapper` (metodi `To<Target>` / `MapTo<Target>`) | `Mappers` |
| Configurazione | `<Area>Options` con `public const string SectionName` | `Options` |
| Lavoro in background | `<Name>HostedService`, `<Name>Scheduler` | `HostedServices` |
| Consumer di messaggi | `<Message>Consumer` | `Consumers` |
| DTO esterni | `<Name>Dto`; richieste/risposte `<UseCase>Request` / `<UseCase>Result` | `Models` |

- Suffisso `Async` solo e sempre sui metodi asincroni; ogni metodo asincrono pubblico accetta un `CancellationToken ct` (anche nelle action dei controller).

## Dependency Injection

- Composition root unica (`Program.cs` o equivalente); raggruppa le registrazioni comuni in extension method `Add<Area>(...)`.
- Lifetime:
  - `Singleton`: classi senza stato (mapper, repository basati su un client thread-safe, code in memoria, registry);
  - `Scoped`: servizi che dipendono da typed HttpClient, DbContext o altri scoped;
  - typed HttpClient via `AddHttpClient<IClient, Client>()` (mai `new HttpClient()`).
- Un singleton o hosted service che ha bisogno di uno scoped crea uno scope con `IServiceScopeFactory`.

## Options

```csharp
builder.Services.AddOptions<XOptions>()
    .BindConfiguration(XOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

- Validazione con DataAnnotations (`[Required]`, `[Range]`, `[Url]`): una configurazione sbagliata ferma l'avvio.
- Segreti mai in `appsettings`: user-secrets in sviluppo, variabili d'ambiente / parametri altrove.
- Un nome che collide con un tipo del framework già importato (es. `SessionOptions` di ASP.NET Core) si qualifica con l'area: `AnonymousSessionOptions`.
- `TimeSpan` nelle Options si valida con `[Range(typeof(TimeSpan), "00:05:00", "30.00:00:00")]`.
- **OpenAPI generato in build** (`Microsoft.Extensions.ApiDescription.Server`): lo strumento avvia l'host senza segreti né configurazione di deploy, e `ValidateOnStart` fallirebbe la build.
  - Solo per le Options con segreti o indirizzi di deploy, `ValidateOnStart()` si salta quando l'entry assembly è `GetDocument.Insider`. Il flag sta in un'unica proprietà statica (es. `ContractInfo.IsGeneratingDocument`).
  - La validazione resta al primo uso, e c'è un test che verifica che un avvio reale senza la configurazione si fermi.

## Errori

- Errori attesi → eccezione applicativa con **codice stabile**: `<App>Exception(code, message, statusCode)`, con i codici in una classe statica `ErrorCodes` (costanti `UPPER_SNAKE_CASE`).
- Un codice non cambia mai significato: una nuova situazione richiede un nuovo codice.
- `message` è tecnico (inglese, per log e sviluppatori); il client mostra il testo in base al codice.
- Factory statiche per gli errori ricorrenti di un'area (`SpotifyAccountException.NotLinked(userId)`).
- Dove un'eccezione tecnica va tradotta in codice (job, consumer), usa un metodo `internal static string ToErrorCode(Exception ex)` con `switch` sui tipi, e testalo.
- Dati corrotti in input a un parser → `InvalidDataException`.
- Errori di più campi insieme (form, stringhe di parametri): un solo codice, più un'estensione con l'elenco `problems: [{ key, code }]` (codici stabili per campo). L'eccezione applicativa porta le estensioni (`Extensions`), che il gestore globale copia nel ProblemDetails.
- Testi per l'utente (titoli predefiniti, etichette di stato) non si costruiscono nel backend: il backend restituisce i dati (es. `name: null` + generi principali) e la UI compone il testo.
  - **Eccezione approvata, email:** un'email non passa dalla UI, quindi i suoi testi si compongono nel servizio che la invia, con un modello per lingua e la lingua scelta dall'utente salvata nelle sue preferenze (default la lingua principale del progetto). Le notifiche push restano senza testo dal backend: il service worker legge i dati dall'API e compone il testo nel frontend.

## Service e SubService

- **Service**: dà il flusso. Ogni metodo è una lista di chiamate a SubService, con al più `if`/`foreach`/`try` sul flusso, log e costruzione del risultato. Non usa mai direttamente repository, client, cache, publisher o librerie di I/O, nemmeno per una lettura banale.
- **SubService**: contiene la logica operativa effettiva di un blocco coeso (algoritmi, validazioni, mapping, policy, paginazione, retry applicativi) e l'I/O che gli serve tramite repository/client. Non chiama altri SubService: se deve farlo, quel flusso va nel Service.
- Anche la logica pura (calcoli, regole, mapping di errori) è un SubService con interfaccia, registrato in DI; riceve `now` come parametro per restare deterministico.
- Controller, consumer e hosted service chiamano solo Service.

```csharp
// Service: il flusso si legge dall'alto in basso
public async Task<CityModel> BuildAsync(string userId, string period, CancellationToken ct)
{
    var p = periods.Normalize(period);
    var plays = await listening.AggregateAsync(userId, periods.GetStart(p, now), ct);
    var artists = await artistResolve.ResolveAsync(plays, ct);
    var city = cityBuild.Build(userId, p, plays, artists, await genres.GetHierarchyAsync(ct), now);
    await cityStore.SaveAsync(city, ct);
    return city;
}
```

## Logica algoritmica e parametri

- **Calcoli senza stato esterno** (geometria, grafi, matematica): modelli immutabili (`record`) con i loro metodi, in `Models/<Area>/` (`polygon.Inset(d)`, `hierarchy.GetRoots(id)`). Non si creano nuove classi helper statiche con logica.
- **Parti intercambiabili di un algoritmo**: `delegate` con nome, in un file `Strategies.cs` accanto ai modelli. Un SubService sceglie quale delegate usare in base ai parametri. Niente gerarchie di classi o visitor quando bastano delle funzioni.
- **Parametri configurabili dall'utente**:
  - un `record` di parametri, con i preset come `static readonly` (`Recipe.Default`);
  - un SubService che li legge da una stringa `chiave=valore; chiave=valore`:
    - le chiavi assenti prendono il valore della base;
    - chiavi sconosciute, duplicate o fuori range sono errori, mai ignorati;
    - restituisce una **forma canonica** (tutte le chiavi, in ordine fisso, con valori normalizzati), usata per salvare e per l'hash di deduplica;
  - gli errori sono riportati per chiave (`problems: [{ key, code }]`);
  - lo schema (chiavi, range, default) è esposto dal backend, così la UI non ripete le costanti;
  - la UI offre sia la stringa sia un form, sincronizzati tra loro, e all'API invia sempre la stringa.
- **Algoritmi portati da un altro linguaggio o modulo**: prima di rimuovere l'originale, scrivi dei golden test che confrontano l'output della nuova implementazione con quello dell'originale su input di esempio.
- **Determinismo**: stesso input + stesso seed = stesso output. Niente `Random` senza seed e niente dipendenza dall'ordine di dizionari o hash randomizzati (`string.GetHashCode` cambia a ogni processo: per un seed usa FNV-1a o simili).

### Porting numerico da JavaScript/TypeScript

Per ottenere gli stessi numeri (golden test con tolleranza relativa 1e-6):
- **Ordinamenti**: `Array.sort` è stabile, `List.Sort` no. Usa `OrderBy`/`ThenBy`.
- **Somme**: da sinistra a destra con un ciclo, come `reduce`. L'ordine delle somme in virgola mobile cambia il risultato.
- **`Math.hypot`**: il browser scala e usa la somma di Kahan. Riproducilo invece di `Math.Sqrt(x*x+y*y)`.
- **`Math.round`**: arrotonda le metà verso +∞, quindi `Math.Floor(x + 0.5)`, non `Math.Round` (banker's).
- **`Math.imul` e `>>>`**: aritmetica `uint` in `unchecked`.
- **`Map`**: mantiene l'ordine di inserimento. Tieni una lista delle chiavi accanto al `Dictionary`.
- **`toFixed`**: formattazione invariante (`"F1"`, `CultureInfo.InvariantCulture`).
- **`x || 1`**: zero e NaN diventano 1.
- **Seno, coseno, atan2**: differiscono all'ultimo bit tra runtime. Ogni **pareggio** (distanze uguali, lati uguali, massimi uguali) va rotto con una tolleranza (`> best + 1e-9`, distanza arrotondata a 1e-6) **in entrambe le implementazioni**, poi si rigenerano i golden.

## LINQ e creazione degli oggetti

Regola dell'utente, valida per tutto il codice .NET di produzione, nuovo o toccato. Sono esclusi i progetti di test (fake e test) e il frontend.

- **Niente logica dentro le lambda di LINQ.** Una lambda contiene al massimo:
  - l'accesso a un membro (`x => x.Score`, `x => x.Plays.Count`);
  - **una sola chiamata** a un metodo o a una factory (`b => NewBuilding(b, color, max)`).
  
  Meglio ancora un **method group** (`.Select(ArtistTotals.From)`, `.OrderByDescending(ScoreOf)`).
- **Vietati nelle lambda:**
  - `new`, inizializzatori di oggetto, tipi anonimi;
  - ternari, `??` con logica, interpolazioni con calcoli, operazioni aritmetiche e confronti;
  - lambda con blocco `{ }`;
  - LINQ annidate dentro una lambda.
- **Le condizioni hanno un nome:** un predicato diventa un metodo o una proprietà (`.Where(IsPlaced)`, `artist.IsPlaced`); se serve più di una condizione, meglio un `foreach` con `if`/`continue`.
- **Gli oggetti si creano con le factory:**
  - un metodo statico `From`/`Create` sul tipo, quando il tipo ha i dati per farlo e non è un contratto condiviso;
  - altrimenti un metodo factory privato della classe che li costruisce (`NewDistrict`, `NewBuilding`) oppure un Mapper;
  - `new` e gli inizializzatori stanno solo dentro le factory, o in una costruzione diretta fuori da LINQ.
- **Tipi intermedi:** al posto di un tipo anonimo, un `internal sealed record` in `Models/`, in un file suo, con la sua factory (`ArtistTotals.From(group)`); mai annidato nella classe che lo usa (`dotnet-code-style`).
- **I selettori ricorrenti** (chiave, ordinamento, somma) diventano piccoli metodi statici con un nome (`ScoreOf`, `QualifiedOf`), raccolti in fondo alla classe, così le catene LINQ si leggono come frasi.
- **Quando una lambda non basta**, un `foreach`/`for` con `if`/`continue` è sempre ammesso: un filtro con confronti, una somma in ordine fisso, una costruzione con `new`.
- **Eccezioni:**
  - **query tradotte dal database**: filtri e update di MongoDB (`Find(x => ...)`, `Builders<T>.Filter.Where`, `Update.Set(x => x.Campo, ...)`) e le query EF (`Where`/`Select`/`OrderBy` prima di `ToListAsync`). Sono espressioni che il driver traduce in query, non codice che gira in memoria, e una proiezione EF verso un record o un tipo anonimo evita di caricare colonne inutili. Dopo la materializzazione valgono di nuovo le regole;
  - **delegate di strategia** restituiti da un metodo (es. una famiglia di tagli `s => new HalfPlane(...)`): non sono LINQ. Se il delegate è un campo statico, usa un method group (`Template = Run;`).

```csharp
// No
var buildings = placements.GroupBy(x => x.Artist.Mbid!).Select(g => new { Qualified = g.Sum(x => x.Plays.QualifiedPlays), ... });
// Sì
var buildings = placements.GroupBy(ArtistMbid).Select(ArtistTotals.From).ToList();
var districts = buildings.GroupBy(DistrictGenreIdOf).Select(d => NewDistrict(d, maxQualified)).OrderByDescending(ScoreOf).ToList();
```

## Persistenza (MongoDB)

- I documenti salvati hanno `[BsonIgnoreExtraElements]` quando un campo potrebbe sparire: togliere una proprietà non deve rompere la lettura dei documenti vecchi.
- I modelli annidati possono essere `record` immutabili (mappati dal costruttore). Evita gli `struct` nei documenti.
- Un test di andata e ritorno in memoria (`ToBson()` → `BsonSerializer.Deserialize`) per i documenti nuovi e complessi.
- Per sostituire un insieme di dati senza mostrarlo a metà: scrivi la versione nuova con un id di versione, sposta il puntatore alla versione corrente, poi cancella le vecchie.
- Le collection dismesse vanno comunque ripulite nella cancellazione dei dati utente, finché esistono.
- Indici creati una volta sola al primo uso (`Lazy<Task>`).

## Persistenza (PostgreSQL con EF Core)

- Il `DbContext` sta in `Repositories/` (`<Servizio>DbContext`), con la configurazione delle entità in `OnModelCreating` e le migrazioni in `Repositories/Migrations/`. Per `dotnet ef` serve un `IDesignTimeDbContextFactory` con una connection string fittizia (le migrazioni non si collegano al database).
  - **Variante per i servizi di dati** (cataloghi importati da dump, più contesti nello stesso database): i contesti stanno in `Data/` (`<Servizio>Context`, `<Servizio><Area>Context`) e le migrazioni in `Migrations/`, una sottocartella per ogni contesto oltre al principale (`Migrations/<Area>/`). Si sceglie una delle due forme per servizio, non entrambe.
- **Più contesti nello stesso database:** ognuno ha il suo schema (`HasDefaultSchema`) e la sua tabella della cronologia delle migrazioni dentro quello schema (`MigrationsHistoryTable("__EFMigrationsHistory", <Schema>)`). Così le tabelle scritte dall'utente (correzioni, ricerche in coda) sopravvivono allo scambio delle tabelle importate, e ogni contesto migra per conto suo.
- **Query solo con EF LINQ** (regola dell'utente, 06/12/2026): letture con LINQ, scritture con `ExecuteUpdateAsync`/`ExecuteDeleteAsync`. L'SQL scritto a mano (`FromSql`, `ExecuteSqlRaw`, `NpgsqlCommand`) è un'**eccezione grave**, ammessa solo per:
  - scritture di massa set-based che EF non esprime (migliaia di righe in un'istruzione): `INSERT … SELECT … ON CONFLICT`, `COPY` con tabelle di staging, scritture concatenate con `RETURNING`. L'upsert o l'inserimento di **una riga** non è un'eccezione: vedi sotto;
  - riempimenti di dati dentro una migrazione (`migrationBuilder.Sql`);
  - funzioni del database senza traduzione LINQ né plugin del provider.

  Ogni eccezione ha un commento che spiega perché EF non basta. Una query a mano che non rientra nei casi si riscrive in LINQ. Ogni testo SQL ammesso ha un **test senza database** che confronta i nomi di tabelle e colonne citati con il modello EF (`GetTableName()`, `GetColumnName(StoreObjectIdentifier)`, contesto dalla design-time factory): una proprietà rinominata fa fallire il test, non l'import in produzione.
- **Scritture di una riga senza SQL** (helper della libreria comune, es. `DbContextWriteExtensions`):
  - *inserisci o aggiorna*: `ExecuteUpdateAsync` sulla chiave; se aggiorna 0 righe, `Add` e `SaveChangesAsync`; se l'insert fallisce per chiave duplicata (un altro scrittore nel frattempo), di nuovo l'`ExecuteUpdateAsync`. Le regole del vecchio `DO UPDATE` stanno nell'update: `Math.Max` (GREATEST), `??` (COALESCE), `||`, incrementi `x => x.N + n`, che restano atomici;
  - *inserisci se manca* (`DO NOTHING`): `Add` e `SaveChangesAsync`, la chiave duplicata vuol dire "c'era già". Per più righe: si leggono le chiavi presenti, si aggiungono le mancanti, e con una chiave duplicata si riprova una volta;
  - la chiave duplicata si riconosce da `DbException.SqlState == "23505"` sull'`InnerException`, senza dipendere dal provider; l'entità aggiunta si stacca dal contesto (`Detached`) dopo il salvataggio;
  - dentro una transazione `SaveChanges` lavora su un savepoint: un insert fallito torna al savepoint e la transazione resta valida;
  - *usa una volta* (`UPDATE … RETURNING`): `ExecuteUpdateAsync` con le condizioni nel `Where`, poi, se ha aggiornato la riga, la lettura di ciò che serve.
- **Strumenti di Npgsql al posto dell'SQL:**
  - cursore di paginazione (keyset) con confronto di righe: `EF.Functions.LessThan(ValueTuple.Create(x.A, x.Id), ValueTuple.Create(a, id))`, con tipi uguali ai due lati (cast a `double?` se la colonna è nullable);
  - esclusione di una lista: `!ids.Contains(x.Id)` con un array, che diventa un solo parametro (`= ANY`);
  - array che contiene tutti i valori: `names.All(n => x.Tags.Contains(n))`, che diventa `<@`/`@>`;
  - array con almeno un valore in comune: `names.Any(n => x.Tags.Contains(n))`, che diventa `&&`;
  - più pagine unite: `Concat` di query già ordinate e con `Take`; EF le mette in sottoquery, ognuna con il suo `LIMIT`, unite da `UNION ALL`;
  - ricerca per somiglianza (pg_trgm): `EF.Functions.TrigramsAreSimilar` (`%`, usa l'indice GIN `gin_trgm_ops`) e `EF.Functions.TrigramsSimilarity` (`similarity`), già nel provider;
  - arrotondamento in SQL: `Math.Round((decimal)x, n)`, perché `Math.Round` su `double` non si traduce;
  - `OrderByDescending` mette i null **prima** in PostgreSQL: per averli in fondo, `.ThenBy(x => x.A == null).ThenByDescending(x => x.A)`.
- **Query che dipendono da un indice** (ordine, `LIMIT` per ramo, confronto di righe): un metodo `internal` costruisce l'`IQueryable` e un test controlla `ToQueryString()`, con un contesto dalla design-time factory (non serve il database). I risultati da soli non mostrano una query diventata lenta.
- Il repository si chiama `Postgres<Entity>Repository` e lavora con `AsNoTracking` e `ExecuteUpdateAsync`/`ExecuteDeleteAsync`: i servizi non usano mai il change tracker.
  - **Eccezione, lotti piccoli con metodi del modello:** un SubService che carica pochi elementi (es. un lotto di 10 richieste in coda), applica i metodi del modello (`MarkFound`, `MarkFailed`) e salva con `SaveChangesAsync` può usare il change tracker. Il contesto è scoped e non esce dal SubService; le scritture di massa restano `ExecuteUpdateAsync` o `COPY`.
- **Transizioni di stato atomiche:** un `ExecuteUpdateAsync` con lo stato atteso nel `Where` (es. "non ancora usato, non revocato, non scaduto") che restituisce se ha aggiornato una riga. Due richieste concorrenti non possono vincere entrambe; chi perde rilegge e decide il codice d'errore.
- **Creazione idempotente sull'id:** la violazione di chiave (`PostgresException` con `SqlState` `23505`) restituisce la riga esistente invece di fallire.
- Gli stati sono enum salvati come stringa (`HasConversion<string>()`); le date sono `DateTimeOffset` in UTC (`timestamptz`).
- Le migrazioni si applicano **all'avvio dal servizio stesso**, prima che risponda (helper condiviso della libreria comune, oppure `Database.Migrate()` in `Program.cs` per ogni contesto), mai a mano con `dotnet ef database update`. `Database:MigrateOnStartup = false` serve solo se i test dell'API non devono migrare; i test che usano un database vero migrano da soli. EF Core prende un lock sul database durante la migrazione, quindi più istanze non la eseguono insieme.
- Nei test: repository in memoria per i test dei servizi; il repository vero si prova con Testcontainers e un PostgreSQL reale, saltando il test (`Assert.Skip`/`Assert.SkipWhen`) se Docker non è disponibile.
- **Test dell'API su SQLite in memoria** (regola approvata, 18/11/2026): se il progetto supporta anche SQLite, la `WebApplicationFactory` usa un database SQLite in memoria vero (`Mode=Memory;Cache=Shared`, nome univoco per factory, una connessione tenuta aperta finché la factory vive) con le migrazioni reali applicate all'avvio. Costa quanto i fake, non serve Docker e prova anche la mappatura EF. I test dei servizi restano sui repository in memoria scritti a mano.
- **Due provider (PostgreSQL e SQLite) con lo stesso modello:**
  - un `<App>DbContext` astratto con il modello e un contesto derivato per provider (`Postgres<App>DbContext`, `Sqlite<App>DbContext`), ognuno con le sue migrazioni (`Repositories/Migrations/Postgres`, `.../Sqlite`) e la sua design-time factory. I repository dipendono solo dal contesto base, che la DI risolve in base a `Database:Provider`;
  - le migrazioni si generano per tutti e due i provider a ogni modifica del modello. Un test per provider verifica `Database.HasPendingModelChanges() == false` dopo `MigrateAsync`;
  - `dotnet ef migrations add ... --namespace X` scrive lo snapshot in una cartella ricavata dal namespace: va spostato accanto alla migrazione;
  - SQLite non ordina né confronta i `DateTimeOffset` salvati come testo: nel contesto SQLite, `ConfigureConventions` con `DateTimeOffsetToBinaryConverter` (le date sono sempre UTC, quindi l'ordine dell'intero è l'ordine del tempo);
  - per ricerca e ordinamento case-insensitive uguali sui due provider (le collation sono diverse) si usa una colonna normalizzata (shadow property in minuscolo) aggiornata dal repository;
  - chiave duplicata: `PostgresException.SqlState == "23505"` oppure `SqliteException.SqliteExtendedErrorCode` 1555 o 2067;
  - PostgreSQL salva le colonne `jsonb` riscrivendole (chiavi riordinate, spazi tolti): il testo riletto non è quello
    scritto. Confronti o hash di contenuti JSON (sincronizzazione, deduplica) si fanno su una forma canonica (chiavi
    ordinate, compatta), e un test di contratto sui due provider scrive, rilegge e confronta;
  - un errore transitorio del database (una `DbException` con `IsTransient`, cercata in tutta la catena delle `InnerException`, perché EF la avvolge) diventa 503 con un codice `DATABASE_UNAVAILABLE`, non un 500.
- **Documento unico per un contenitore** (un catalogo o una libreria per progetto):
  - una tabella con chiave uguale all'id del contenitore, una versione per la concorrenza ottimistica (409 con un
    codice `<AREA>_VERSION_CONFLICT`) e il contenuto in `jsonb`;
  - niente tombstone: il documento sparisce con il contenitore;
  - si copia, si esporta e si importa insieme al contenitore;
  - le invarianti del contenuto (id unici, padri esistenti, tipi validi) stanno in un SubService di contenuto che
    restituisce l'elenco dei problemi per campo, separato dal SubService che legge e scrive.
- **Un nuovo tipo di dato nella sincronizzazione tra client e server:** il client lo chiede con un parametro opt-in
  (`?<tipo>=true`) e il server dichiara nella risposta che lo gestisce (`includes<Tipo>`). Così un client nuovo
  verso un server vecchio, e viceversa, non scambiano dati che l'altro scarterebbe. I test coprono sia il server vecchio
  sia quello nuovo.
- **Campi facoltativi nuovi dentro un JSON salvato** (es. un grafo che il server deserializza e riserializza): un
  server o un'app di versione precedente li perdono in silenzio. Si rilasciano insieme alla versione che li conosce. Il
  server ne controlla solo la struttura e i limiti di dimensione, e un test di andata e ritorno verifica che il JSON
  vecchio, senza i campi, resti identico.
  - Per le versioni successive, i record contenitore di quel JSON (radice, elementi delle liste, sotto-documenti)
    hanno una proprietà `[JsonExtensionData] public IDictionary<string, JsonElement>? UnknownFields { get; init; }`:
    i campi sconosciuti si riscrivono come sono stati letti. Non si validano, ma contano nel limite di dimensione.
    Null quando non ce ne sono, così il JSON di oggi non cambia. Un test verifica che vengano conservati a ogni livello
    e che la riscrittura sia identica; un test dell'API fa PUT e GET con un campo sconosciuto.
- **Testcontainers quando i test girano in un container** (es. SDK .NET per Smart App Control): si monta `/var/run/docker.sock` e si impostano `TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal` e `TESTCONTAINERS_DOCKER_SOCKET_OVERRIDE=/var/run/docker.sock`.

## Log

Regola dell'utente (02/12/2026), per ogni servizio .NET:

- **NLog** come unico provider (`NLog.Web.AspNetCore`), configurato **in codice** nella libreria condivisa (es. `Logging/LoggingExtensions.cs` chiamato dal bootstrap comune): niente `nlog.config` copiato in ogni progetto.
  - `builder.Logging.ClearProviders()`, poi `AddNLogWeb` con una `LogFactory` **per host** (non il `LogManager` globale: i test avviano più host nello stesso processo) e `RemoveLoggerFactoryFilter = false`, così i livelli restano quelli di `Logging:LogLevel`.
  - Il provider OpenTelemetry si aggiunge dopo (dashboard di Aspire in sviluppo).
- **Solo console, una riga per evento**, mai file nei container:
  - produzione: JSON **ECS** (`Elastic.CommonSchema.NLog`, `EcsLayout` con `ApmServiceName` = nome dell'applicazione, proprietà degli scope e degli eventi), che il cluster raccoglie e manda al suo archivio dei log (oggi Loki, letto come JSON);
  - sviluppo: testo leggibile;
  - la scelta viene da `Logging:Format` (`Text` | `Json`), di default `Json` fuori da Development.
- **Niente log delle probe** (`/health`, `/alive`): un filtro NLog scarta ogni evento scritto durante quelle richieste, di qualunque logger e livello (es. il `SELECT 1` del controllo del database). Le tracce le escludono già.
- Livelli di produzione: `Default` Information, `Microsoft.AspNetCore` e `Microsoft.EntityFrameworkCore` Warning (il SQL a Information riempie i log).
- Messaggi strutturati con `[LoggerMessage]` (`{Name}`, mai interpolazioni): i segnaposto diventano campi cercabili.
- Mai nei log: segreti, token, password, cookie, corpi delle richieste, dati personali oltre all'id utente.
- Test: il layout JSON produce un oggetto ECS valido, il formato segue la configurazione, una richiesta alle probe non scrive nulla e una normale sì.

## Commenti

- Commenti e `<summary>` spiegano il **perché** (vincoli esterni, casi limite, scelte non ovvie), non il cosa.
- Le interfacce documentano le eccezioni/codici che un metodo può lanciare.

## Test

- xUnit; un progetto `<Progetto>.Tests` per ogni progetto con logica.
- **Niente librerie di mocking**: fake scritti a mano (es. `StubHttpHandler` per HttpClient, implementazioni in memoria delle interfacce).
- Integrazione con dipendenze reali tramite Testcontainers (database, broker); API con `WebApplicationFactory`.
  - Un servizio senza API pubbliche (worker con consumer) si prova avviando il suo host vero con `WebApplicationFactory` su broker e database in container, con solo FFmpeg e storage sostituiti da fake. Una coda di test legata agli eventi di uscita verifica il flusso dalla richiesta all'esito.
  - La `WebApplicationFactory` di un servizio con consumer toglie **tutti** gli hosted service che derivano da `MessageConsumer<>` (con un controllo sul tipo base), non un elenco di nomi: un consumer aggiunto dopo, senza broker, bloccherebbe l'avvio dell'host in ogni test.
  - Connection string Mongo per i client Aspire nei test: `MongoUrlBuilder` con `DatabaseName` e `AuthenticationSource = "admin"`. Con il database nel percorso, l'utente del container verrebbe cercato in quel database e l'autenticazione fallirebbe.
- Membri `internal` testati con `<InternalsVisibleTo Include="<Progetto>.Tests" />`.
- **DTO `record` posizionali con validazione:** gli attributi (`[Required]`, `[Range]`) vanno sui parametri, non con `[property: ...]`. Con il target `property`, ASP.NET Core lancia un'eccezione a runtime e la richiesta risponde 500 invece di 400.
- **Contratto OpenAPI e numeri:** le opzioni JSON web accettano anche numeri scritti come stringa, e il documento generato dichiara gli interi come `integer | string` (il client tipizzato riceve `number | string`). Si imposta `NumberHandling = JsonNumberHandling.Strict` sia nelle opzioni dei controller sia in `ConfigureHttpJsonOptions`.
- Nome test: `<Scenario>_<RisultatoAtteso>` (es. `TooManyRequests_IsRetriedAfterRetryAfter`).
- Ogni bug corretto ha un test di regressione.
- **Test di un rifiuto** (cookie, token, permesso): costruisci anche un **controllo positivo** con lo stesso meccanismo, che deve passare. Altrimenti il test può passare per il motivo sbagliato (es. un cookie che non si decifra dà 401 comunque). Un cookie di autenticazione si fabbrica con `IOptionsMonitor<CookieAuthenticationOptions>.Get(scheme).TicketDataFormat.Protect(ticket)`.
- **`WebApplicationFactory` senza infrastruttura:**
  - repository in memoria al posto del database;
  - un publisher che registra i messaggi al posto del broker;
  - i consumer (hosted service) tolti dalla collection dei servizi;
  - una connection string fittizia e gli health check della libreria client disattivati (Aspire: `Aspire:<Integrazione>:Client:DisableHealthChecks`);
  - i limiti di richieste alti di default, abbassati solo nei test che li verificano.
- **Indirizzo del client nei test:** il test server non ne ha uno. Uno `IStartupFilter` che imposta loopback, cioè un proxy considerato attendibile, permette di scegliere la rete con `X-Forwarded-For`.
- **Stream (SSE) nei test:** leggi la risposta con `HttpCompletionOption.ResponseHeadersRead` e uno `StreamReader`, riga per riga (`event:` / `data:`).
- **Date nei test:** quelle fisse devono stare nel passato rispetto a oggi, se il codice confronta con `DateTime.UtcNow` (es. "è già il momento di leggere").

## Anti-pattern

- Interfaccia dichiarata nello stesso file della classe.
- `new HttpClient()` o client HTTP singleton costruiti a mano.
- Testi per l'utente costruiti lato server o parsing del messaggio tecnico lato client.
- `DateTime.Now` (usa `DateTime.UtcNow` e passa `now` alla logica pura).
- Logica di dominio in controller, consumer o `Program.cs`.
- Nuove classi `static` di utilità che contengono logica (usa modelli con metodi o un SubService).
- Logica, `new`, inizializzatori o tipi anonimi dentro le lambda di LINQ (vedi "LINQ e creazione degli oggetti").
