---
name: angular-ui-library
description: Regole per la grafica dei progetti Angular con una libreria di componenti propria e riusabile (repository a parte, pacchetto npm) — ogni modifica grafica passa da un componente della libreria, componenti generici senza nomi di dominio, tema solo con variabili CSS (stessi componenti, tema diverso per progetto), PrimeNG e Angular CDK sempre incapsulati, etichette traducibili, accessibilità, test e showcase per componente, versionamento e release su GitHub Packages, uso in un progetto (.npmrc, tema, provideUiKit, route lazy, componenti di dominio come composizione). Usala prima di cambiare l'aspetto di una pagina, creare o modificare un componente, aggiungere stili, o portare la libreria in un altro progetto.
---

# Libreria UI riusabile

Vale per ogni progetto Angular che usa la libreria di componenti dell'utente (un repository a parte, pacchetto
npm su GitHub Packages, es. `@<owner>/ui-kit`).

## Regola principale

**Ogni modifica grafica passa da un componente della libreria.** Una pagina compone componenti; non disegna.

- Nella pagina non si scrivono bottoni, card, campi, avatar, stati vuoti, griglie o overlay con classi proprie: si usa il componente della libreria. Se manca, **prima** si aggiunge alla libreria (nuova versione), poi lo si usa.
- Lo stile di una pagina contiene solo **layout** (griglie, colonne, spaziature tra blocchi) con i token del tema. Niente colori, ombre, raggi, font o misure scritti a mano.
- I componenti **di dominio** (es. la scheda di un film, la riga di un utente) restano nell'app ma sono **composizione** di componenti della libreria, senza CSS di aspetto propri.
- Una classe globale nuova non si aggiunge: al suo posto c'è un componente. Le classi globali che restano da migrazioni precedenti si tolgono quando l'ultima pagina smette di usarle.

## Quando un componente va nella libreria

| Va nella libreria | Resta nell'app |
|---|---|
| Serve (o servirebbe) in più di un progetto | Conosce un modello di dominio (titolo, ordine, utente dell'app) |
| Si descrive senza parole del dominio: "avatar", "card multimediale", "scelta immagine", "swipe deck" | Chiama un'API o un servizio dell'app |
| Ha solo input, output e contenuto proiettato | Compone componenti della libreria per un caso preciso |

Se un componente dell'app ripete lo stesso aspetto in più pagine, il suo aspetto diventa un componente generico della libreria e lui lo compone.

## Componenti della libreria

- **Standalone, `OnPush`, signals:** `input()`, `input.required()`, `model()`, `output()`, `computed()`, `linkedSignal()`. Niente `@Input()` o `EventEmitter`.
- **Selettore** `ui-<nome>`; classe `Ui<Nome>`. Per migliorare un elemento nativo si usa un selettore di attributo (`button[uiButton]`, `input[uiInput]`): l'elemento resta nativo, quindi form, `routerLink`, `disabled` e accessibilità funzionano senza ricrearli.
- **API generiche:** nessun nome di dominio negli input; varianti come stringhe (`variant`, `tone`, `size`, `shape`) esposte come `data-*` sull'host e stilizzate con `:host([data-variant='...'])`.
- **Contenuto proiettato** (`<ng-content>`) invece di input con HTML o template string.
- **Nessun I/O:** il componente non chiama API. Per un upload emette il file (`picked`) e riceve l'avanzamento (`progress`) dalla pagina.
- **Testi:** il componente non contiene testi nella lingua del progetto. Ogni testo proprio (es. "Rimuovi", "Carica altri") sta in `UiLabels`, con default in inglese, e il progetto li traduce una volta in `provideUiKit({ labels })`. I segnaposto sono `{nome}` (`formatLabel`).
- **Stili** nel componente (`styles`), solo con le variabili `--ui-*`, sotto il budget per componente (4 kB).
- **Icone** da un registro (`ui-icon name="..."`): set di default nella libreria, il progetto aggiunge le sue con `provideUiKit({ icons })`. Sono decorative (`aria-hidden`); il nome accessibile sta sul bottone o sul link.

### PrimeNG e CDK

- **PrimeNG è un motore nascosto:** si usa dentro un componente `ui-*` (tabella, dialog, menu, toast, select, progress bar, upload) e non compare mai nell'API pubblica né negli import delle pagine. Così si può aggiornare o sostituire senza toccare i progetti.
- PrimeNG è in modalità styled con un **preset che legge le variabili `--ui-*`**: un solo sistema di token, light e dark seguono il tema senza un secondo schema colori.
- **Angular CDK** per il comportamento senza aspetto: overlay su misura, focus trap, `a11y`, drag e gesture, liste virtuali.
- Import per singolo componente (`primeng/progressbar`), mai moduli interi: il bundle resta piccolo.
- Il preset PrimeNG si fornisce all'avvio, quindi finisce nel bundle iniziale di ogni progetto: contiene la base del tema (`@primeuix/themes/aura/base`) e **solo i token dei componenti PrimeNG incapsulati** (`@primeuix/themes/aura/<componente>`), mai il preset completo (~110 kB). Chi incapsula un componente PrimeNG nuovo aggiunge i suoi token al preset; un test controlla l'elenco.

### Tema

- Il **contratto** è la lista delle variabili `--ui-*` (colori, ombre, raggi, spaziature, tipografia, livelli, focus), documentata in `THEME.md` della libreria e definita dai mixin di `styles/_tokens.scss`.
- La libreria ha un tema di default. Un progetto definisce il proprio passando solo i valori che cambiano (`ui.light-theme((primary: ...))`).
- Light e dark: `ThemeService` mette `data-theme` su `<html>` (nessun attributo = segue il sistema) e ricorda la scelta. Uno script sincrono in `index.html`, con la stessa chiave, evita il lampo bianco.
- **Contrasto:** ogni tema ha un test con `checkThemeContrast(palette)` che deve restituire una lista vuota (WCAG AA).

### Accessibilità

- Ruoli e nomi: errori `role="alert"`, messaggi `role="status"`, bottoni solo icona con `aria-label`, immagini con `alt` (vuoto se decorative).
- Tastiera: tutto ciò che si clicca si raggiunge con Tab e si attiva con Invio/Spazio; gli overlay intrappolano il focus e si chiudono con Esc (CDK).
- Focus visibile con `--ui-focus-ring`; animazioni ridotte con `prefers-reduced-motion` (già nel `base`).

### Test e showcase

- Ogni componente ha uno spec Vitest: rendering degli input, output emessi, casi limite (immagine che non carica, file rifiutato), ruoli ARIA.
- Ogni componente ha la sua sezione nello **showcase** (app demo del repository), con tutte le varianti: è il controllo visivo di una release, in tema chiaro e scuro.

## Versioni e release

- Semver: componente o input nuovo = minor; correzione = patch; input rinominato o tolto, cambio di aspetto che rompe le pagine, variabile del tema rinominata = **major**.
- Release: versione in `projects/ui-kit/package.json`, voce in `CHANGELOG.md`, `git tag vX.Y.Z`. Il workflow controlla che tag e versione coincidano, esegue i test e pubblica su GitHub Packages. Una versione pubblicata non si sovrascrive.
- Durante lo sviluppo di una pagina che richiede un componente nuovo: si sviluppa il componente nella libreria con lo showcase, si rilascia, poi si aggiorna la dipendenza nel progetto. Per provare prima del rilascio: `npm run build:lib` e `npm install <percorso>/dist/ui-kit` nel progetto, senza committare quella dipendenza.

## Usare la libreria in un progetto

1. `.npmrc` con `@<owner>:registry=https://npm.pkg.github.com` e `//npm.pkg.github.com/:_authToken=${NODE_AUTH_TOKEN}`. In locale il token (PAT classic con solo `read:packages`) sta nella variabile d'ambiente, mai nel file.
2. CI e Dockerfile: il token arriva come **build secret** (`--secret id=npm,env=NODE_AUTH_TOKEN` e `RUN --mount=type=secret,id=npm`), mai come `ARG` o in un layer dell'immagine. In GitHub Actions basta `GITHUB_TOKEN` se il pacchetto concede l'accesso in lettura al repository del progetto (impostazioni del pacchetto, "Manage Actions access", ruolo Read). L'accesso vale per il pacchetto, non per una versione: si concede **una volta per ogni progetto** che lo usa, e le release successive lo mantengono. Senza, `npm ci` in CI risponde `E403 permission_denied: read_package`; dopo averlo concesso si rilancia il job.
3. `provideUiKit({ labels, themeStorageKey, themeColors, icons })` in `app.config.ts`.
4. Tema del progetto in `styles.scss` con i mixin della libreria, più `@use '<pacchetto>/styles/base'`.
5. **Route lazy** (`loadComponent`) per tutte le pagine: PrimeNG e i componenti pesanti finiscono nei chunk delle pagine che li usano, non nel bundle iniziale.
6. Le pagine importano solo `@<owner>/ui-kit`. Un controllo (lint o test) che nessun file dell'app importi da `primeng` è consigliato.

## Migrare un progetto esistente

- Una PR per gruppo di pagine: si sostituiscono pattern duplicati e classi globali con i componenti, poi si cancellano le classi globali non più usate.
- Durante la migrazione il tema del progetto può definire anche i vecchi nomi delle variabili come alias delle `--ui-*` (`--primary: var(--ui-primary)`), così le pagine non ancora migrate restano uguali. Gli alias si tolgono alla fine.
