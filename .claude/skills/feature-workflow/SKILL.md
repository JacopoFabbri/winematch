---
name: feature-workflow
description: Procedura end-to-end per aggiungere una feature in un progetto .NET (modello, logica pura, servizio, endpoint/UI, DI, test, verifica, piano). Usala quando l'utente chiede una nuova funzionalità o un passo di un piano di sviluppo.
---

# Workflow di una feature

Prima di iniziare carica `dotnet-conventions` e la skill di architettura del progetto (`onion-architecture` oppure `aspnet-microservices`), più le eventuali skill di dominio del progetto.

## Procedura

1. **Perimetro.** Individua dati, servizi e file coinvolti e cosa deve cambiare. Se la feature richiede di interpretare un formato o un'API esterna, il primo deliverable è il parser o il client, con un test su dati reali.
2. **Modello.** Aggiungi record, enum e DTO; nessuna logica.
3. **Logica pura.** Implementa algoritmi e regole in classi senza I/O (SubService o classi pure) e scrivi subito i test:
   - golden: input reale → output atteso;
   - roundtrip, quando applicabile: parse → serialize → dati identici;
   - robustezza: input troncati o corrotti → errore esplicito.
4. **Servizio.** Orchestra i passi. Per le operazioni distruttive l'ordine è obbligatorio:
   1. backup o verifica che l'operazione sia ripetibile;
   2. load;
   3. modifica;
   4. validazione;
   5. write.

   In caso di errore l'originale non deve mai essere sovrascritto. Nei job asincroni: accoda, aggiorna lo stato, rendi il job annullabile (vedi `aspnet-microservices`).
5. **Errori.** Ogni nuova situazione d'errore ha un nuovo codice in `ErrorCodes` (aggiorna anche il catalogo condiviso con il frontend).
6. **DI.** Registra interfacce e implementazioni nella composition root. Interfacce in `INT/`, implementazioni in `IMPL/`, costruttore esplicito e niente corpi `=>` (`dotnet-code-style`).
7. **Endpoint / UI.** Controller che delegano al servizio e restituiscono DTO tipizzati, oppure ViewModel e View dedicati. Le conferme e la scelta dei file passano da un servizio di dialogo.
8. **Verifica (solo automatica: le prove manuali le fa l'utente).**
   - `dotnet build <solution>` senza warning;
   - `dotnet test <solution>` tutto verde;
   - test d'integrazione sul flusso completo con dati reali o di esempio;
   - **non** avviare l'app e non toccare dati reali dell'utente: a fine lavoro indica all'utente cosa provare a mano.
9. **Piano.** Aggiorna lo stato nel documento di piano del progetto, se esiste (`docs/` o `PIANO_*.md`).
10. **Documentazione.** README, catalogo degli errori per la UI e guida di deploy (servizi, code, collection nuove o rinominate).

## Piani di lavoro (feature grandi o cambi di architettura)

- Prima del codice, un documento `PIANO_<TEMA>.md` nella radice del repository con:
  - obiettivo e situazione attuale (dove sta oggi la logica);
  - una tabella **Decisioni** numerate (D1, D2, …) con la proposta consigliata;
  - l'architettura (servizi, dati, messaggi, endpoint);
  - le **fasi** in tabella (contenuto + come si verifica), ognuna rilasciabile da sola;
  - i rischi e le domande aperte.
- Le decisioni si chiedono all'utente con domande a scelta, l'opzione consigliata per prima. Le risposte vanno nel piano; se l'utente cambia idea, il piano si aggiorna prima del codice.
- Una fase completata si segna con ✅ e una nota sulle differenze rispetto al piano. Le scelte prese durante l'implementazione vanno nel piano, non solo nel messaggio.
- Se l'utente dice "salva il piano ma non procedere", non si scrive codice.
- Le rinomine (servizi, progetti, namespace) sono una fase a sé, a parità di comportamento, prima delle modifiche funzionali.
- **Sostituire un'integrazione** (es. un login o una fonte di dati con un'altra):
  1. si costruisce la nuova accanto alla vecchia;
  2. si toglie la vecchia dal frontend;
  3. solo alla fine si dismette il servizio vecchio, come fase a sé.
- **Checklist della dismissione di un servizio:**
  - progetto e test, solution, AppHost (risorsa, parametri e segreti);
  - client, endpoint e pannello admin del gateway, health check, elenco dei proprietari di dati per la cancellazione;
  - codici d'errore nei tre cataloghi (backend, documento per la UI, frontend) e costanti condivise rimaste senza uso;
  - manifest di deploy (compose o Kubernetes), workflow, segreti ed esempi di configurazione, con i passi da fare una volta in produzione (container o deployment orfani, volumi, dati);
  - README, guida di deploy, skill;
  - una ricerca finale dei riferimenti residui.
- **Dismissione di un metodo di login:** i cookie già emessi restano validi finché scadono. Il controllo del cookie deve rifiutare i principal che non sono più di un tipo previsto, altrimenti restano utenti fantasma senza scadenza.

- **Lavoro in più fasi senza fermarsi** (l'utente chiede di continuare fino al limite di utilizzo):
  - a ogni fase si fanno implementazione, verifica completa e note nel piano, poi si passa subito alla successiva;
  - niente commit se l'utente non li chiede;
  - alla fine del lavoro, nel piano va scritto dove si è arrivati, con i numeri della verifica e i punti "Non fatto"
    diventati passi successivi.
- **Test e2e che falliscono:** prima di dare la colpa alla fase, si controlla se falliscono anche su `main`, per
  esempio screenshot con poca differenza di pixel. Quelli che falliscono già si elencano come preesistenti e non si
  rigenerano le loro baseline.

## Editor, modelli di alto livello e generazione

Scelte approvate in un piano di editor a più livelli (disegno di alto livello → dettaglio → test). Valgono per ogni
editor con un modello che ne genera un altro.

- **Stadi dello stesso documento** (crea, modifica, prova):
  - nella stessa pagina, scelti con un parametro della query (`?stage=…`) che si scrive sempre;
  - un solo store, così cambiare stadio non perde selezione, undo o salvataggi;
  - la simulazione e il debugger esistono solo nello stadio di prova, dove canvas e Inspector sono in sola lettura;
  - un documento con solo il livello alto si apre su quello.
- **Più parti modificabili nello stesso store** (disegno e dettaglio): una storia di undo per parte. Le scorciatoie
  (undo, elimina, seleziona tutto) agiscono sulla parte dello stadio corrente.
- **Riferimenti a tipi:** una stringa vuota vuol dire nessun tipo, una stringa è il nome di un tipo della libreria del
  progetto, un oggetto è un frammento di JSON Schema. I valori salvati prima (solo nomi) restano validi senza
  migrazione. Il selettore del tipo offre primitivi, enum, tipi della libreria, liste, oggetti inline e JSON libero,
  non solo un campo JSON.
- **Catalogo di entità del progetto** (componenti, servizi, utenti):
  - elenco piatto con `parentId`, non un albero annidato: spostare un elemento vuol dire cambiare il padre;
  - id corti e locali al documento (`nextId`), così copia, import e sync non li traducono;
  - le operazioni stanno sull'entità e i documenti le riusano per id;
  - prima di eliminare un elemento usato da altri documenti si mostra dove è usato e si chiede conferma;
  - un'importazione dai nomi liberi già presenti nei documenti si offre con anteprima. Una seconda importazione non
    trova niente.
  - una rinomina si porta nei documenti che usano il vecchio nome solo su richiesta (*Update flows*). Le rinomine si
    ricavano confrontando per id il catalogo con cui i documenti sono allineati e quello attuale (undo e rinomine
    ripetute si compongono da sole). Prima si salva il catalogo; ogni documento si salva alla versione letta, e uno
    cambiato nel frattempo resta com'è. Il catalogo di riferimento vive per tutta la sessione fuori dall'editor, così un
    reload della pagina non fa dimenticare le rinomine. Valgono anche per le operazioni (per id), cercate con i nomi
    che il documento ha ancora, così rinomine di elemento e di operazione fatte insieme si applicano entrambe.
- **Generazione da alto livello a dettaglio modificabile:**
  - ogni elemento generato ha una chiave stabile ricavata dall'elemento di origine (`step:<edge>`, `decision:<node>`);
  - insieme al documento si salva una base: per ogni nodo e campo generato, l'hash della forma canonica (JSON con
    chiavi ordinate, dopo il parse dello schema, così valori equivalenti non danno falsi conflitti);
  - la rigenerazione fa un merge a tre vie (base, documento corrente, nuovo generato):
    - campo cambiato solo nel disegno → aggiornato;
    - campo cambiato solo a mano → resta;
    - cambiato in tutti e due → conflitto, con "tieni le mie modifiche" come scelta predefinita; l'anteprima mostra
      i due valori e permette di scegliere campo per campo (la scelta del campo vince su quella del nodo);
    - un nodo generato e poi eliminato a mano non si ricrea;
    - nodi ed edge scritti a mano non si toccano, tranne alla prima generazione: un nodo scritto a mano che è ciò
      che un blocco genererebbe (stesso tipo, trovato per posizione dal nodo già adottato o per identità unica) si
      adotta invece di duplicarlo, con *tieni le mie modifiche* come predefinita e *aggiungi un blocco nuovo* come
      alternativa. L'auto-layout di tutto si fa solo su un dettaglio vuoto: i nodi scritti a mano restano dove sono e i
      blocchi nuovi si mettono accanto a quello da cui partono;
  - un campo aggiunto dopo a un blocco generato ha un valore predefinito nello schema (`.default(...)`), così i
    documenti salvati prima restano validi. Nel merge, un campo assente dalla base vale come se avesse il suo valore
    predefinito: un documento generato prima riceve il campo come aggiornamento, non come conflitto;
  - prima di scrivere si mostra un'anteprima con le differenze. La conferma è un solo passo di undo e lascia
    evidenziazioni di sessione sui nodi (New / Updated / Review);
  - quando il disegno cambia dopo l'ultima generazione, il dettaglio lo segnala con un banner e un avviso di
    validazione.
- **Diagrammi generati** (Mermaid): un golden del testo e un `mermaid.parse` nello stesso test. Una sezione nuova
  della documentazione compare solo se ha contenuto, così i golden esistenti non cambiano.

## Dipendenze esterne

- Prima di basare un flusso su un'API di terze parti, verifica con una ricerca aggiornata: quote, limiti di utenti in modalità sviluppo, scope, termini d'uso, webhook o push disponibili. Le condizioni cambiano spesso; non fidarti della memoria e cita le fonti all'utente.
- Preferisci le integrazioni che non dipendono da un unico fornitore limitato (es. un aggregatore che riceve i dati dal fornitore lato server) e tieni sempre un'importazione manuale (export) come riserva.
- **Termini d'uso:** leggili prima del codice e riporta nel piano, clausola per clausola, cosa comportano. Esempi: uso solo non commerciale, approvazione scritta per le pagine pubbliche, attribuzione, dati da cancellare a fine licenza, limiti di richieste non dichiarati. Le azioni che spettano all'utente (es. chiedere un'approvazione) vanno segnalate subito come bloccanti per l'apertura al pubblico, e conviene offrire una bozza della richiesta.
- **Credenziali di un'API di terze parti:**
  - alcuni fornitori mostrano il secret **una sola volta**, alla creazione dell'applicazione: avvisa l'utente di copiarlo subito; se l'ha perso, serve una nuova applicazione (e la vecchia va disattivata);
  - la callback di OAuth/web auth va registrata con il percorso giusto; se il fornitore accetta una callback per richiesta (es. `cb`), quella della richiesta prevale;
  - i secret vanno in user-secrets (sviluppo) e nei segreti della CI (produzione), mai in un file del repository. Chiedi all'utente di impostarli da sé, senza incollarli in chat; se lo fa comunque, impostali e fagli presente che restano nel registro della conversazione.

## Strumenti (Windows / PowerShell 5.1)

- Per modifiche di testo usa il tool Edit; negli script PowerShell:
  - non chiamare una funzione `R` (è l'alias di `Invoke-History`) né `Enum` (parola chiave): usa nomi come `Rep` o `Sub`;
  - leggi e scrivi con `[IO.File]::ReadAllText/WriteAllText` e `UTF8Encoding($false)`, normalizzando `\r\n` → `\n` prima dei confronti;
  - `-ne` e `-eq` ignorano maiuscole e minuscole: per i confronti esatti usa `[string]::Equals(a, b, 'Ordinal')`;
  - un array di una sola coppia viene "srotolato": avvolgilo con `,@(...)` o usa una funzione per coppia;
  - i metodi .NET (`[IO.File]::…`) risolvono i percorsi relativi sulla cartella del **processo**, non su quella di `Set-Location`: passa percorsi assoluti (`(Resolve-Path x).Path`);
  - nelle stringhe tra virgolette doppie il backtick è un carattere di escape (`` `a `` diventa il carattere "bell", `` `n `` un a capo): per cercare testo Markdown con backtick usa stringhe tra apici singoli, oppure il tool Edit;
  - una sostituzione che non trova il testo deve dirlo: stampa le chiavi mancanti invece di fallire in silenzio;
  - `robocopy` termina con codice 1 quando ha copiato dei file: non è un errore (lo sono i codici da 8 in su).
- Prima di modifiche estese fai un backup mirato dei soli sorgenti (escludi bin, obj, node_modules, dump): copiare tutto il repository può richiedere minuti. Se `git` non è disponibile, prima di **cancellare** un progetto fanne uno zip nella cartella temporanea della sessione e dì all'utente dove si trova.
- **Smart App Control / criteri di controllo delle applicazioni** (errore `0x800711C7`, "Un criterio di controllo dell'applicazione ha bloccato il file"): gli assembly compilati in locale non si caricano, quindi falliscono test, `dotnet run` e la generazione OpenAPI in build. Verifica con `VerifiedAndReputablePolicyState` in `HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy` (1 = attivo). Soluzione approvata: build, test ed esecuzione nel container `mcr.microsoft.com/dotnet/sdk` con il repository montato e la cache NuGet in un volume con nome; le uscite Linux in una cartella separata (`UseArtifactsOutput` + `ArtifactsPath` con condizione `'$(OS)' != 'Windows_NT'`), così non si scontrano con `bin/obj` dell'IDE. Per Playwright si usa il browser firmato installato (`channel: 'msedge'`). Non proporre di disattivare la protezione.
- Uno script PowerShell che inoltra argomenti a un altro programma (`ValueFromRemainingArguments`) non riceve `-v`: PowerShell lo interpreta come `-Verbose`. Usa le opzioni lunghe (`--verbosity`).
- `Set-Content -Encoding utf8` in PowerShell 5.1 scrive il BOM, che rompe il parsing di `package.json` e di altri JSON: usa `[IO.File]::WriteAllText` con `UTF8Encoding($false)` o il tool Edit.
- React + Radix: un componente avvolto da un `Trigger asChild` (Tooltip, Popover) riceve le classi unite come stringhe, quindi una `className` a funzione (es. `NavLink`) diventa testo e il componente perde lo stile. Usa una classe fissa e stila lo stato con gli attributi ARIA (`[aria-current='page']`).
- Playwright: `--update-snapshots` aggiorna solo le immagini che superano la tolleranza; dopo una correzione visiva usa `--update-snapshots=all` e riguarda le immagini. Prima di uno screenshot aspetta il contenuto reso in modo asincrono (font, editor come Monaco), non solo la sua visibilità.
- **Test di UI in jsdom** (Vitest + Testing Library):
  - jsdom non ha layout e tutti i rettangoli misurano 0×0. Un clic può quindi finire nell'area attiva di un
    separatore ridimensionabile (es. `react-resizable-panels`), che prende il focus. Nei test dei campi dentro
    pannelli ridimensionabili: `focus()` e poi `userEvent.keyboard`, oppure `fireEvent.change` per gli
    `<input type="number">`, dove jsdom non tiene il cursore. I clic veri li fanno gli e2e;
  - per lo stesso motivo un menu o un Select di Radix in quella pagina non si apre con un clic (il separatore prende il
    pointer down e Radix ignora l'evento già gestito): `focus()` sul trigger, `Enter`, poi il clic sull'opzione. Anche
    il cursore di una `<textarea>` resta all'inizio: il testo si sostituisce con `fireEvent.change`;
  - per lo stesso motivo un canvas (es. React Flow) in jsdom non disegna i nodi: lo stato si verifica dallo store o
    dall'Inspector, il disegno negli e2e;
  - nel calcolo del nome accessibile, lo spazio finale dentro uno span nascosto viene tolto ("AddHTTP Request"):
    lo spazio va fuori dallo span (`<span class="visually-hidden">Add</span> {label}`).
- **Copia/incolla nel browser**:
  - per copiare e incollare dati propri si usano gli eventi `copy`/`cut`/`paste` su `document`
    (`clipboardData.setData`/`getData`), che non chiedono permessi. Si ignorano quando il focus è in un campo di
    testo, così Ctrl+C/V restano al campo;
  - `navigator.clipboard.readText` fuori da un evento chiede un permesso e non esiste sulle origini non sicure:
    un'azione di menu "Incolla" usa una copia tenuta in memoria;
  - un registro di scorciatoie che chiama `preventDefault` non deve intercettare quei tasti, altrimenti l'evento
    `copy` non parte.
- **Cicli infiniti di render** ("Maximum update depth exceeded", con `forceStoreRerender` nello stack):
  - un valore NaN in uno store esterno (es. un viewport calcolato su un contenitore di dimensione zero) non è mai
    uguale a se stesso e fa ridisegnare per sempre. I calcoli geometrici vanno fatti solo con contenitori misurati
    e numeri finiti;
  - lo stato di un pannello comprimibile si legge dal pannello (`isCollapsed()`), non dai pixel: subito dopo
    `expand()` la dimensione può non essere ancora nota;
  - un'azione dello store che riceve misure (`setMeasured`) non crea uno stato nuovo se il valore non cambia.
- **Effetti di React al montaggio:** gli effetti dei figli girano prima di quelli del padre. Una sottoscrizione
  registrata in un effetto del padre (es. il salvataggio automatico) non vede le modifiche fatte dagli effetti dei
  figli al primo montaggio: quando si sottoscrive deve controllare se c'è già qualcosa da fare.
- **Colori del testo nel codice** (Monaco, highlighting): i colori di accento o di categoria sono pensati per icone e
  bordi (3:1) e spesso non bastano per il testo (4,5:1). Usa token di testo dedicati e metti nel test del contrasto
  ogni colore con cui l'editor scrive, sullo sfondo del codice.
- **CI con un SDK .NET più recente del PC** (`dotnet-version: 10.0.x` prende l'ultima patch): nuove regole di analisi, con `TreatWarningsAsErrors`, fermano la build solo in CI (es. CA2026 `JsonElement.Parse` al posto di `JsonDocument.Parse(...).RootElement`). Prima del tag si riproduce con `docker run ... mcr.microsoft.com/dotnet/sdk:10.0 dotnet build -c Release`, con una cartella di uscita propria.
- **Container Docker pubblicati su `127.0.0.1`:** dall'host usa `127.0.0.1`, non `localhost`. Su Windows `localhost`
  risolve prima `::1`, dove Docker Desktop risponde con una connessione vuota invece di rifiutarla, e un client .NET
  non ripiega su IPv4 (errore di invio, non "connessione rifiutata").
- **Diff editor di Monaco:** sotto i 900 px passa da solo alla vista in linea (le etichette sopra le due colonne non valgono più): `useInlineViewWhenSpaceIsLimited: false`. Non passa `ariaLabel` ai due editor interni (axe `aria-input-field-name`): impostalo al montaggio con `getOriginalEditor()/getModifiedEditor().updateOptions`. I colori del diff vanno nel tema e nel test del contrasto, come quelli del testo.
- **Monaco disegna solo le righe visibili:** un marker o una decorazione su una riga fuori vista non è nel DOM. Un
  editor in un pannello basso deve avere un'altezza minima utile, e i test dei marker vanno fatti con la riga visibile.
- **Limiti del server rispettati dalla UI:** se il server rifiuta in blocco un documento salvato per intero (es. un nome
  che non soddisfa un'espressione regolare), un campo che si applica a ogni tasto non deve mandarlo a metà: si applica
  solo quando è valido, mostrando il motivo, e i campi hanno gli stessi limiti di lunghezza del server (`maxLength`).
- **Testo di un campo con valore normalizzato** (liste "a, b", JSON): il campo mostra ciò che si scrive e si riallinea al
  valore salvato solo quando questo cambia da fuori (undo). Con React 19 e il lint `react-hooks/set-state-in-effect`
  si fa durante il render, ricordando l'ultimo valore visto (`if (value !== seen) { setSeen(value); … }`), non in un
  effetto.
- **Nomi accessibili di righe composte** (badge + testo + nota): niente `aria-label` diverso dal testo visibile (axe
  `label-content-name-mismatch`, WCAG 2.5.3); separatori nascosti (`visually-hidden`) dentro il testo. Chrome aggiunge
  spazi tra gli elementi di una griglia: nei test e2e il nome si cerca con una regex tollerante.
- **Riferimenti tra elementi copiati insieme** (un flow che chiama un'API dello stesso progetto): con id di copia
  deterministici (hash di destinazione + origine) i riferimenti si traducono senza cercarli.
- **Scritture in più richieste** (es. creare un progetto e poi un'API dentro): gli id li sceglie il client **una volta**,
  all'inizio dell'operazione, non a ogni tentativo. Con la creazione idempotente sull'id, un tentativo ripetuto dopo un
  errore di rete non crea niente due volte.
- **Import da formati esterni** (OpenAPI, CSV…): ciò che il modello non rappresenta non si scarta in silenzio e non si
  porta dentro a metà: si elenca con il punto esatto del documento (puntatore JSON), raggruppato per tipo, prima della
  conferma. I limiti del server si applicano già nella conversione, così un import confermato non viene rifiutato.
- **Toggle con icona**: nome fisso e stato in `aria-pressed` (es. "Favorite X"), non un nome che cambia ("Add X to
  favorites" / "Remove X from favorites"). Il nome che cambia si confonde con altri bottoni ("Add X") e con il
  controllo vocale.
- **Accessibilità di componenti di terzi**: axe vieta `aria-label` su un elemento senza ruolo (es. gli handle di un
  canvas, che sono `div`). Il testo va in un'etichetta visibile o nascosta accanto. Gli stili interni di una
  libreria si selezionano per attributo (`[class~='libreria__nodo']`), non con `:global`, e le sue variabili CSS si
  impostano sul contenitore, dato che si ereditano.
- Vitest su Windows: "Vitest failed to find the runner" su tutti i file, con un solo `vitest` installato, dipende dalla lettera del disco minuscola nella cartella corrente (`c:\...` contro `C:\...`), che fa caricare vitest due volte. Lancialo da un percorso con la lettera maiuscola (`Set-Location 'C:\...'`). Lo stesso vale per il dev server di Vite (e quindi per gli e2e di Playwright che lo avviano): con `c:\...` il pre-bundle delle dipendenze contiene React due volte ("Invalid hook call", pagina bianca).
- **Server di sviluppo in un container con `dotnet watch`** e build/test lanciati a parte nello stesso repository:
  ognuno deve avere la sua cartella di uscita (es. `ArtifactsPath` con un suffisso da variabile d'ambiente), e i file
  generati in build (es. il documento OpenAPI) li scrive uno solo. Con la cartella in comune le due build si bloccano
  i file a vicenda (`IOException ... being used by another process`) o cancellano l'una l'output dell'altra.
- **Playwright e Resource Timing:** il server di sviluppo di Vite serve ogni modulo come risorsa separata e il buffer
  di `performance` tiene 250 voci; un test che cerca una risorsa caricata tardi (un worker) alza il limite con
  `performance.setResourceTimingBufferSize` in un init script.
- **Tool locali .NET in un container `--rm`** (`dotnet ef` dopo `dotnet tool restore`): oltre alla cache NuGet va
  persistita `/root/.dotnet/toolResolverCache` in un volume, altrimenti ogni comando chiede di nuovo il restore.
- **Test con `userEvent.keyboard`:** `{` e `[` aprono il nome di un tasto; per scriverli vanno raddoppiati
  (`text.replace(/[{[]/g, '$&$&')`), altrimenti `/orders/{id}` non viene scritto.
- **Un foglio di stile usato anche come testo** (export HTML autonomo): lo stesso file CSS si importa come modulo per la
  pagina e con `?raw` per l'export, dove le `var(--token)` si accompagnano ai valori letti con `getComputedStyle`.
  Vitest non carica i CSS come testo: la funzione riceve il foglio come parametro nei test unitari, e il file vero si
  verifica negli e2e (download letto e aperto da solo).
- **Layout responsive:**
  - jsdom ha una finestra larga 1024 px (un tablet): se il layout dipende dalla larghezza, il setup dei test fissa
    `window.innerWidth` a quella desktop prima di ogni test, e i test di tablet e mobile la cambiano esplicitamente
    (più un evento `resize`);
  - una griglia con la colonna della sidebar che sparisce su mobile deve cambiare anche `grid-template-columns`: con un
    solo figlio rimasto, il contenuto finisce nella prima colonna (larga 0);
  - pannelli di `react-resizable-panels` mostrati o nascosti: un `key` sul gruppo per ogni insieme di pannelli, e le
    dimensioni salvate per insieme, altrimenti le dimensioni iniziali non si applicano;
  - le classi di larghezza vivono in un modulo TS e sono ripetute nelle media query (CSS non legge le costanti): un
    commento nei due posti dice dove sta l'altro.
- **Server ASP.NET che serve anche una SPA** (`UseStaticFiles` + `MapFallbackToFile`): `app.UseRouting()` va chiamato
  esplicitamente **dopo** i file statici. Con il routing implicito all'inizio della pipeline, l'endpoint di fallback è
  già scelto e il middleware dei file statici si fa da parte: ogni file (script compresi) riceve `index.html`. Il
  fallback va limitato ai percorsi che non sono file (`{*path:nonfile:regex(^(?!api/).*$)}`), così un file o un'API
  mancanti restano 404. Nei test: `WebApplicationFactory` con `UseWebRoot` su una cartella di prova.
- **Script PowerShell 5.1 che lanciano strumenti nativi** (`npm`, `dotnet`): con `$ErrorActionPreference = 'Stop'` un
  avviso scritto su stderr (es. la build di Vite) diventa un errore. Si usa `Continue` e si controlla `$LASTEXITCODE`.
- **Monaco negli e2e:** `keyboard.type` e anche `keyboard.insertText` passano dalla chiusura automatica delle
  parentesi (`{` diventa `{}`): per scrivere un valore si usa un testo senza parentesi, e si controlla il risultato
  anche sul server, non solo nell'editor.
- **Playwright e click su elementi più alti del loro contenitore** (le righe di Monaco, un nodo fuori dal canvas): il
  click va al centro dell'elemento, che può essere coperto da un altro pannello. Si clicca in una posizione esplicita,
  o si porta l'elemento davvero in vista; un test che passa grazie allo scroll automatico di un contenitore con
  overflow nascosto fallisce sotto carico.
- **File di test presi da fuori** (specifiche reali, esempi pubblici): copie esatte con fonte e licenza in un README
  della cartella, ed esclusi dai formattatori (`.prettierignore`): un `prettier --write` li riscrive e i golden non
  sono più su dati reali.
- **Timeout dei test unitari dell'app intera:** con la suite in parallelo, i test che montano gli editor e aspettano il
  salvataggio superano i 5 s predefiniti di Vitest; il limite si alza nella configurazione (`testTimeout`), non test per
  test.
- **Testing Library e chunk lazy:** con la suite in parallelo il primo test di un file aspetta il caricamento delle
  pagine lazy; il timeout predefinito di `findBy` (1 s) si alza nel setup (`configure({ asyncUtilTimeout })`).
- **Toast di Radix nei test:** il testo compare anche in una copia nascosta per gli screen reader, per un momento: le
  ricerche si limitano all'area delle notifiche.
- **Tab di Radix nascosti ma visibili:** i pannelli non attivi restano nel DOM con `hidden`, e una classe di layout
  (`display: flex`) lo annulla: padding vuoto o, con un `min-height`, grandi spazi bianchi. La regola
  `[hidden] { display: none }` va nel componente Tabs condiviso, non in ogni pannello.
- **Toolbar con uno stato che contiene azioni** (salvataggio in conflitto con "Reload"): lo stato non deve restringersi
  sotto il suo contenuto (`flex: 1 0 auto`, non `min-width: 0`), altrimenti i pulsanti vengono coperti dai gruppi vicini
  e non si cliccano; a cedere è il titolo (puntini). Ogni nuovo gruppo nella toolbar si prova anche nello stato più
  largo (conflitto, errore). Dei controlli si mostrano solo quelli utili nello stato corrente.
- **Web Worker con Vite in sviluppo:** il primo messaggio aspetta anche il caricamento del modulo del worker, che su un
  dev server freddo e carico richiede secondi. Il limite di tempo dell'avvio è separato (più largo) da quello dei passi;
  le dipendenze del worker vanno in `optimizeDeps.include` e il worker in `server.warmup`. Che il codice giri davvero
  nel worker si verifica negli e2e dalle Resource Timing.
- **`JsonElement` facoltativo in un record .NET:** il valore mancante è `default` (`Undefined`) e
  `JsonSerializer.Serialize` lancia `InvalidOperationException` (500). Sulla proprietà:
  `[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]`, con un test di andata e ritorno senza
  il valore.
- **Dipendenza transitiva vulnerabile** (`npm audit`): `overrides` in `package.json` verso la versione corretta, poi
  tutta la suite (unitari ed e2e) per verificare chi la usa.
- **Script di modifica su Windows:** le heredoc lunghe nel Bash tool (Git Bash) si rompono su apici e backtick, e `sed`
  mangia le barre rovesciate. Per modifiche meccaniche su più file si scrive uno script Python nella scratchpad e lo si
  lancia da PowerShell. Nello script il testo da cercare va in stringhe raw (`r"""…"""`), altrimenti `'\n'` scritto
  nel codice diventa un vero a capo. Se un `assert` non trova il testo, lo script si ferma.
- **`git commit` da PowerShell 5.1:** `-F -` con una here-string in pipe non funziona: il messaggio viene preso come
  percorso. Il messaggio si scrive in un file della scratchpad e si passa con `-F <file>`.
- **Vitest dal Bash tool (Git Bash):** dà errori finti ("failed to find the runner"). I test web si lanciano da
  PowerShell, con la lettera del disco maiuscola.
- **React Router:** due `setSearchParams` nello stesso evento partono dagli stessi parametri, quindi il secondo
  cancella il primo. Si fa un solo aggiornamento per evento: una funzione che cambia stadio e selezione insieme.
- **Lint di React** (`react-refresh/only-export-components`): un file di componenti non esporta hook o costanti. Gli
  hook condivisi vanno in un modulo `useX.ts` a parte.
- **Stylelint del progetto:** le classi dei CSS module sono in camelCase, e le misure usano i token
  (`var(--space-2)`), non i `px`.
- **Radix `ToggleGroup type="single"`:** il gruppo ha ruolo `radiogroup` e le voci `radio` (non `group`/`button`);
  nei test si cercano con questi ruoli.
- **Axe `heading-order`:** un pannello con titoli `h3` sotto un `h1` senza `h2` viola la regola. Si aggiunge un `h2`
  nascosto (`visually-hidden`) che dà il nome al pannello.
- **Nomi accessibili in jsdom:** il testo di elementi vicini viene unito senza spazi ("AddOrders"). Nei test di
  unità si usa una regex tollerante (`/^Add\s?Orders\b/`).
- `dotnet test` va lanciato dalla cartella del `global.json`, se questo sceglie il runner (Microsoft.Testing.Platform): `dotnet test --solution <sln>`.
- Angular: i test si lanciano con `ng test --watch=false`; `vitest` da solo non carica il setup di Angular. Il budget di stile per componente (4 kB) si rispetta dividendo gli stili in più file (`styleUrls`).

## Regole
- Ogni comportamento fuori standard (non coperto dalle skill o in deroga a una regola) va chiesto all'utente prima di implementarlo. Se approvato, va aggiunto alla skill generica pertinente (vedi `dotnet-conventions` › Comportamenti fuori standard).
- Nessuna modifica distruttiva senza backup o idempotenza.
- Una feature non è finita senza almeno un test di regressione.
- Porta prima gli algoritmi puri, poi i casi d'uso, poi endpoint e UI. Non copiare 1:1 la struttura di codice legacy.
- Spostare logica tra linguaggi o tra frontend e backend: genera i golden dall'implementazione originale con uno script, confronta campo per campo con tolleranza, e solo dopo rimuovi l'originale (vedi `dotnet-conventions` › Porting numerico). Le fixture restano come riferimento congelato.
- A fine lavoro dichiara cosa **non** è stato verificato (app non avviata, integrazioni reali non provate).

## Definition of Done

- Build verde e test passati.
- Flusso completo funzionante sui dati di test.
- Codici d'errore e documentazione aggiornati.
- Indicazioni all'utente sulle verifiche manuali da fare.
