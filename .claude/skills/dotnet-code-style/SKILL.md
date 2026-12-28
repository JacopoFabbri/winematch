---
name: dotnet-code-style
description: Stile del codice .NET voluto dall'utente in ogni progetto — costruttore esplicito con campi e proprietà in cima (niente primary constructor), interfacce in cartelle INT e implementazioni in cartelle IMPL, niente membri con corpo `=>` (metodi, proprietà, costruttori, funzioni locali), un tipo per file, nessun modello dichiarato dentro Service/SubService/Repository/Client/Mapper, controlli in build (.editorconfig) e test di architettura. Usala insieme a dotnet-conventions prima di creare, spostare o scrivere classi, interfacce, modelli o metodi C#.
---

# Stile del codice .NET

Regole dell'utente (07/12/2026), valide per il codice di produzione (`src/`) di ogni progetto .NET. Nei progetti di test valgono solo le regole su cartelle e namespace. Si usa insieme a `dotnet-conventions`, che per questi punti rimanda qui.

## Classi con dipendenze

Vale per Service, SubService, Repository, Client, Mapper, Controller, Consumer, HostedService, middleware e handler.

- **Niente primary constructor.** Le dipendenze sono campi `private readonly`, assegnati da un costruttore esplicito.
- **Ordine dentro la classe**:
  1. costanti;
  2. campi statici, poi campi `private readonly`;
  3. proprietà;
  4. costruttore;
  5. metodi pubblici;
  6. metodi privati.
- I `record` posizionali dei modelli restano ammessi: sono dati, non classi con dipendenze.

```csharp
public sealed class RecommendationService : IRecommendationService
{
    internal const int MaxRounds = 3;

    private readonly IRecommendationRulesSubService rules;
    private readonly TimeProvider time;

    public RecommendationService(IRecommendationRulesSubService rules, TimeProvider time)
    {
        this.rules = rules;
        this.time = time;
    }

    public async Task<RecommendationPage> GetAsync(string userId, CancellationToken ct)
    {
        ...
    }

    private static Guid TitleIdOf(UserEntry entry)
    {
        return entry.TitleId;
    }
}
```

## Cartelle INT e IMPL

- In ogni cartella che contiene interfacce (`Services`, `SubServices`, `Repositories`, `Clients`, `Mappers`, `Security`…):
  - le interfacce vanno in `<Cartella>/INT/`;
  - le loro implementazioni vanno in `<Cartella>/IMPL/`.
- **Il namespace segue la cartella**: `<Progetto>.Services.INT` e `<Progetto>.Services.IMPL`.
- Le classi **senza interfaccia** restano nella cartella del ruolo, fuori da `INT` e `IMPL`. Esempi: basi astratte, `DbContext`, design-time factory, extension di registrazione, wrapper e collector.
- I file della cartella `IMPL` contengono un solo tipo.

```
Services/
  INT/IRecommendationService.cs
  IMPL/RecommendationService.cs
SubServices/
  INT/IRecommendationRulesSubService.cs
  IMPL/RecommendationRulesSubService.cs
Repositories/
  CatalogDbContext.cs
  INT/ICatalogQueryRepository.cs
  IMPL/PostgresCatalogQueryRepository.cs
```

## Niente membri con corpo `=>`

- Metodi, proprietà, indexer, operatori, costruttori, accessor e funzioni locali hanno sempre un corpo `{ }`, con `return` dove serve.
  - No: `public int Count => items.Count;`
  - Sì: `public int Count { get { return items.Count; } }`
- **Le lambda come argomenti restano ammesse** (LINQ, EF, delegate, callback), con le regole LINQ di `dotnet-conventions`. Lo stesso vale per i method group.
- Le `switch` expression dentro un corpo `{ }` sono ammesse: `return status switch { ... };`.
- `.editorconfig` lo fa rispettare in build (`EnforceCodeStyleInBuild` + `TreatWarningsAsErrors`):

```ini
[src/**.cs]
csharp_style_expression_bodied_methods = false:warning
csharp_style_expression_bodied_constructors = false:warning
csharp_style_expression_bodied_operators = false:warning
csharp_style_expression_bodied_properties = false:warning
csharp_style_expression_bodied_indexers = false:warning
csharp_style_expression_bodied_accessors = false:warning
csharp_style_expression_bodied_local_functions = false:warning
csharp_style_prefer_primary_constructors = false
dotnet_diagnostic.IDE0021.severity = warning
dotnet_diagnostic.IDE0022.severity = warning
dotnet_diagnostic.IDE0023.severity = warning
dotnet_diagnostic.IDE0024.severity = warning
dotnet_diagnostic.IDE0025.severity = warning
dotnet_diagnostic.IDE0026.severity = warning
dotnet_diagnostic.IDE0027.severity = warning
dotnet_diagnostic.IDE0061.severity = warning
```

## Un tipo per file

- Ogni classe, record, struct, enum o interfaccia sta in un file proprio, `<Nome>.cs`.
- La regola vale per modelli, DTO, contratti, Options ed enum, **senza eccezioni per i tipi piccoli**.
- I modelli di un'area possono stare in una sottocartella (`Models/Recommendations/`). In quel caso il namespace segue la cartella.

## Nessun modello dentro le classi di servizio

- Service, SubService, Repository, Client e Mapper **non dichiarano tipi annidati**: niente record, classi, struct o enum al loro interno.
- **Un tipo di dati**, anche se intermedio e usato da una sola classe, va in `Models/` in un file proprio, `internal sealed`, con la sua factory. Esempi: un candidato con punteggio, una chiave composta, una riga intermedia di un `GroupBy`.
- **Un tipo con comportamento** va in un file proprio nella cartella del ruolo. Esempi: un wrapper di `Stream` in `Clients/`, un collector in `Mappers/`, una registrazione di annullamento in `SubServices/`.

## Controllo con un test di architettura

Un test, senza database, scansiona i `.cs` di `src/`, escluse le migrazioni e `obj/`, e fallisce se trova:
- una classe con primary constructor (`class \w+(<…>)?\(`);
- un'interfaccia `I<Nome>.cs` fuori da una cartella `INT`, o un file in `IMPL` con più di un tipo;
- un file con più di un tipo di primo livello;
- un tipo annidato in una classe di `Services`, `SubServices`, `Repositories`, `Clients` o `Mappers`.

Il messaggio d'errore elenca i file, così la correzione è immediata.
