---
name: file-storage
description: Storage di file generico e riusabile in ogni progetto .NET — contratto IFileStorage con driver intercambiabili scelti da configurazione (cartella locale oggi, bucket S3-compatibile domani: AWS S3, Cloudflare R2, Backblaze B2, SeaweedFS), chiavi sicure, Options validate, scrittura atomica, multipart a lunghezza ignota, test di contratto sui due driver, upload dal gateway in streaming, immagini caricate e ridotte sul server (PNG e JPEG con orientamento EXIF, decompression bomb, WebP), file serviti con versione nella chiave e cache, volumi e segreti nel deploy. Usala prima di salvare o servire file caricati dagli utenti o generati, di aggiungere un driver, o di copiare il modulo in un altro progetto.
---

# Storage di file (driver intercambiabili)

Vale per ogni progetto. Per l'architettura carica anche `dotnet-conventions` e `aspnet-microservices` (o `onion-architecture`).

## Il modulo

Sta nella libreria condivisa dei servizi con dipendenze pesanti (`Infra/Storage/`, namespace `Infra.Storage`), referenziata **solo** dai servizi che salvano file. È generico: nessun nome di applicazione, così la cartella si copia in un'altra solution insieme ai suoi test (`tests/Infra.Tests`).

| Tipo | Ruolo |
|---|---|
| `IFileStorage` | `PutAsync(key, stream, contentType)`, `OpenReadAsync(key)` → `StoredFile?`, `DeleteAsync(key)` (idempotente), `ExistsAsync(key)` |
| `StoredFile` | `Content`, `ContentType`, `Length`; si chiude con `await using` |
| `StorageKey` | regole delle chiavi, uguali per tutti i driver |
| `LocalFileStorage` | cartella del server (in un container: un volume persistente) |
| `S3FileStorage` | bucket S3-compatibile (`AWSSDK.S3`) |
| `FileStorageOptions` + `FileStorageOptionsValidator` | sezione `FileStorage`, validata all'avvio solo per il driver scelto |
| `FileStorageUnavailableException` | lo storage non risponde o rifiuta (disco, rete, credenziali, bucket) |
| `services.AddFileStorage()` | registra il driver scelto come singleton |

- **Il codice dell'applicazione dipende solo da `IFileStorage`.** Cambiare driver è solo configurazione: nessun `if (driver == ...)` fuori da `AddFileStorage`.
- Un file mancante **non** è un errore (`null` / `false`); lo è uno storage irraggiungibile. L'applicazione traduce `FileStorageUnavailableException` nel suo codice (es. `STORAGE_UNAVAILABLE`, 503) nel gestore globale.
- Un driver nuovo (es. Azure Blob) implementa `IFileStorage`, aggiunge un valore a `FileStorageDriver` e le sue Options, e **eredita i test di contratto**.

## Chiavi

- Percorsi relativi di segmenti `[a-z0-9._-]` separati da `/`, massimo 512 caratteri. Niente segmenti vuoti, `.` o `..`, niente `\`, niente percorsi assoluti, niente suffisso `.meta` (riservato al driver locale). Una chiave non valida è `ArgumentException`: un errore di programmazione, non dell'utente.
- **La chiave la costruisce sempre il server**, mai dal nome del file caricato: `<area>/<id-proprietario>/<tipo>-<guid>.<ext>`.
- **Una versione nella chiave** (un guid nuovo a ogni caricamento) invece di sovrascrivere: l'URL cambia con il contenuto, quindi la risposta si può tenere in cache per sempre e non serve invalidare niente. Il file precedente si cancella dopo che il nuovo riferimento è salvato.

## Driver

**Locale**
- Ogni percorso è risolto dentro la radice e rifiutato se ne esce (difesa in più oltre a `StorageKey`).
- Scrittura atomica: file temporaneo nella stessa cartella, poi `File.Move(..., overwrite: true)`. Un lettore non vede mai mezzo file.
- Il tipo di contenuto sta in un file `<nome>.meta` accanto.
- Una sola istanza del servizio scrive il volume (`ReadWriteOnce`): con più repliche serve S3.

**S3**
- `ForcePathStyle = true`, `RequestChecksumCalculation` e `ResponseChecksumValidation` a `WHEN_REQUIRED`: i server non AWS non supportano tutti i checksum nuovi né tutti i nomi virtual-host.
- `ServiceUrl` vuoto = AWS (endpoint dalla regione); per R2 la regione è `auto`.
- Stream di lunghezza nota: una richiesta. Lunghezza ignota: multipart scritto a mano con **un solo buffer** di una parte (minimo 5 MiB, default 8 MiB); se tutto sta in una parte, una richiesta sola. Un multipart fallito si annulla con `AbortMultipartUpload` usando `CancellationToken.None`.
- Credenziali solo da segreti (variabili d'ambiente / Secret), mai in `appsettings`.
- Non MinIO (OSS archiviato): in sviluppo e nei test SeaweedFS (`server -s3`, credenziali da `AWS_ACCESS_KEY_ID`/`AWS_SECRET_ACCESS_KEY`, health `/healthz`).

## Configurazione

```
FileStorage__Driver=Local
FileStorage__Local__RootPath=/uploads

FileStorage__Driver=S3
FileStorage__S3__ServiceUrl=https://<account>.r2.cloudflarestorage.com
FileStorage__S3__Bucket=<bucket>
FileStorage__S3__Region=auto
FileStorage__S3__AccessKeyId=<segreto>
FileStorage__S3__SecretAccessKey=<segreto>
```

- **Sviluppo (Aspire):** driver `Local` con una cartella persistente dell'AppHost (bind mount o cartella sotto il profilo utente), oppure SeaweedFS come container generico.
- **Kubernetes:** driver `Local` con un PVC dedicato sulla StorageClass con reclaim `Retain`, annotato contro il prune, montato solo sul servizio che scrive (strategia `Recreate`, una replica). Passando a S3 il volume si toglie dopo aver copiato i file nel bucket (`rclone copy` o uno script).
- I file caricati sono dati degli utenti: vanno nel backup insieme al database, oppure va dichiarato che non lo sono.

## Upload dal gateway

- I byte vanno **dal gateway allo storage**; il servizio proprietario dei dati riceve solo i metadati (la chiave). Così le chiamate tra servizi restano brevi.
- Action senza binding del form (filtro che toglie i value provider del form), corpo letto con `MultipartReader` una sezione alla volta, limite esplicito (`[RequestSizeLimit(max + margine)]`) e controllo della lunghezza durante la lettura: oltre il limite 413 con un codice `<AREA>_FILE_TOO_LARGE`.
- Ordine: valida → elabora → `PutAsync` → salva il riferimento nel servizio proprietario → cancella il file precedente. Se il salvataggio del riferimento fallisce, cancella il file appena scritto e rilancia l'errore a valle con il suo codice.
- La cancellazione dei dati utente cancella anche i suoi file.

## Immagini caricate

- Si accettano solo i formati dichiarati, controllando la **firma** (i primi byte), non l'estensione né il `Content-Type` del browser.
- **Decompression bomb:** si leggono le dimensioni dall'header (`SKCodec`) prima di decodificare e si rifiuta oltre un limite di pixel (es. 50 MP); si decodifica già ridotti (decodifica campionata) per non allocare l'immagine piena.
- Si salva **solo la versione ridotta** (es. avatar quadrato 256 px, banner 3:1 1500×500), tagliata al centro, in WebP: pagine leggere e storage piccolo. Libreria: SkiaSharp (MIT), con gli asset nativi Linux senza dipendenze nell'immagine container.
- Codici: `<AREA>_IMAGE_INVALID` (400: formato, file corrotto, troppi pixel) e `<AREA>_IMAGE_TOO_LARGE` (413).
- **JPEG:** le foto dei telefoni sono salvate di lato con un orientamento EXIF: va applicato (`SKCodec.EncodedOrigin`, decodificando con larghezza e altezza scambiate per gli orientamenti 5–8), perché `SKCodec` non lo fa. La decodifica ridotta del JPEG va a ottavi: si usa una scala che copra ancora la misura finale, non la più vicina.
- La riduzione è un SubService con interfaccia (logica pura su stream), testato con immagini generate nel test (per il JPEG anche con un segmento EXIF di orientamento).

## Servire i file

- Endpoint autorizzato del gateway (`GET .../{id}/<tipo>`), mai static files: `File(stream, contentType)` con `enableRangeProcessing` per i file grandi.
- Con la versione nella chiave: `Cache-Control: private, max-age=31536000, immutable` e un URL con la versione (`?v=<versione>`) costruito dal gateway nei DTO.
- File mancante → 404 con un codice; storage irraggiungibile → 503.

## Test

- **Una classe astratta di test di contratto** (`FileStorageContractTests`) con i casi comuni: scrittura e rilettura, sovrascrittura, file mancante, cancellazione idempotente, chiavi non valide (`..`, assolute, maiuscole, `\`, `.meta`), stream di lunghezza ignota più grande di una parte e più piccolo.
- Una sottoclasse per driver: locale in una cartella temporanea; S3 con Testcontainers su SeaweedFS, **un container per classe** (`IClassFixture`), saltato con `Assert.SkipWhen` se Docker non c'è.
- Il validatore delle Options ha i suoi test (manca la radice, manca il bucket, configurazione completa).
- Nei test dei servizi `IFileStorage` si sostituisce con un fake in memoria.

## Copiare il modulo in un altro progetto

1. Copia `src/Infra/Storage/` e `tests/Infra.Tests/` (contratto, driver, fixture SeaweedFS).
2. Pacchetti: `AWSSDK.S3`, `Microsoft.Extensions.Options.ConfigurationExtensions`; nei test `Testcontainers`.
3. Nel `Program.cs` del servizio che salva file: `builder.Services.AddFileStorage();`, poi la configurazione della sezione `FileStorage`.
4. Nel gestore globale degli errori: `FileStorageUnavailableException` → 503 con il codice del progetto.
