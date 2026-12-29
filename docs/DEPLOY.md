# WineMatch — messa in produzione (fase 9)

Cluster `k8s-lab-01`, repository GitOps `k8s-lab-01` (Flux). I manifest sono già scritti in `apps/winematch/` e
`infrastructure/keycloak/` di quel repository; i passi sotto li esegue l'amministratore, uno alla volta, con il
controllo indicato. Nessun segreto va in chat, in un comando della cronologia o in un file in chiaro.

Cosa gira: namespace `winematch` con gateway (`api`), 7 servizi .NET, sito (`web`, Caddy) e RabbitMQ (`broker`);
database `winematch` nel PostgreSQL condiviso (uno schema per servizio, migrazioni all'avvio); realm `WineMatch` nel
Keycloak condiviso; foto su un volume `local-path-retain` da 10 Gi (senza backup). Neanche il database ha un backup (scelta
dell'utente, 29/12/2026: niente su R2); gli account di login restano nel backup di Keycloak, condiviso.
Memoria richiesta circa 1,1 Gi, limiti circa 3,5 Gi.

## 1. DNS

Cloudflare, zona `pacoaccess.com`: record **A** `winematch.app` → `185.2.101.25`, **DNS only** (nuvola grigia).

Controllo: `Resolve-DnsName winematch.app.pacoaccess.com` → `185.2.101.25`.

## 2. Database

```powershell
$env:KUBECONFIG = "$env:USERPROFILE\.kube\k3s-headlamp.yaml"
kubectl -n data exec -it postgres-0 -- psql -U postgres
```

In `psql` (la password si digita nel prompt nascosto di `\password`; salvala nel password manager, servirà al passo 4):

```sql
CREATE ROLE winematch LOGIN;
\password winematch
CREATE DATABASE winematch OWNER winematch;
\q
```

Controllo: `kubectl -n data exec postgres-0 -- psql -U postgres -tAc "select datname from pg_database where datname='winematch'"` → `winematch`.
(Catalog crea da sé l'estensione `pg_trgm`, che è "trusted": basta essere proprietari del database.)

## 3. Realm Keycloak (primo push)

Nel repository `k8s-lab-01`: `git pull`, poi il commit locale "keycloak: realm WineMatch" (file
`infrastructure/keycloak/realms/WineMatch-realm.json`, percorsi `/realms/WineMatch` in `ingress.yaml`).

```powershell
kubectl kustomize infrastructure/keycloak > $null
flux diff kustomization keycloak --path ./infrastructure/keycloak
git push
flux reconcile kustomization keycloak --with-source
```

**Attenzione:** il ConfigMap dei realm cambia nome, quindi Keycloak riparte (`Recreate`): qualche minuto senza login
per tutte le applicazioni. Meglio in un momento tranquillo.

Controlli:
- `kubectl -n keycloak get pods` → `Running`, `curl.exe -s https://auth.app.pacoaccess.com/realms/WineMatch/.well-known/openid-configuration` → JSON con `"issuer":"https://auth.app.pacoaccess.com/realms/WineMatch"`.
- Console `https://auth.app.pacoaccess.com/admin` → realm **WineMatch**:
  - *Clients → winematch-web → Credentials*: copia il **Client secret** (servirà al passo 4, non incollarlo altrove);
  - *Clients → winematch-web → Service account roles*: ci sono `manage-users` e `view-realm` di `realm-management`;
  - *Realm settings → Email*: lo stesso SMTP di Brevo del realm `Paco` (host `smtp-relay.brevo.com`, porta 587, STARTTLS, mittente `no-reply@pacoaccess.com`), poi "Test connection";
  - *Realm settings → Themes*: tema di login `paco`, dalla versione del tema che conosce WineMatch (prima mostra il marchio "Paco");
  - *Users*: il tuo account amministratore dell'app (registrati dal sito o crealo qui) con i ruoli `winematch-user` e `winematch-admin`.

## 4. Segreti (SOPS)

Dalla radice di `k8s-lab-01`:

```powershell
.\scripts\New-SopsSecret.ps1 -Namespace winematch -Name winematch-secrets -OutFile apps\winematch\secrets.sops.yaml `
  -Keys db-password,rabbitmq-password,web-client-secret,smtp-user,smtp-password
```

- `db-password`: quella del passo 2;
- `rabbitmq-password`: nuova, **solo lettere e cifre** (finisce in un URL `amqp://`), salvata nel password manager;
- `web-client-secret`: il Client secret del passo 3;
- `smtp-user`, `smtp-password`: login e chiave SMTP di Brevo (le stesse del realm `Paco` vanno bene).

Pull secret di GHCR (lo stesso PAT delle altre app, senza mostrarlo):

```powershell
sops -d apps\mywatchlist\ghcr-pull.sops.yaml > apps\winematch\ghcr-pull.plain.yaml
# nel file cambia solo "namespace: mywatchlist" in "namespace: winematch"
sops -e apps\winematch\ghcr-pull.plain.yaml > apps\winematch\ghcr-pull.sops.yaml
Remove-Item apps\winematch\ghcr-pull.plain.yaml
```

Controllo: `sops -d apps\winematch\secrets.sops.yaml | Select-String -Pattern '^(  [a-z-]+):' | ForEach-Object { $_.Matches[0].Groups[1].Value }`
→ le 5 chiavi (solo i nomi); `git status` non mostra file `*.plain.yaml`.

## 5. Prima release delle immagini

Nel repository `winematch` (GitHub): il ramo con le fasi va unito in `main`, poi `git tag v1.0.0 && git push origin v1.0.0`.
  Fatto il 29/12/2026: `v1.0.0` ha pubblicato le 8 immagini .NET ma non `winematch-web` (GHCR ha risposto `denied`),
  quindi la prima Release completa è `v1.0.1`, stesso commit; i manifest partono da `1.0.1`.

- CI e Release leggono la `ui-kit` con il segreto del repository `UI_KIT_TOKEN`: un PAT classic con solo
  `read:packages` e senza scadenza. La pagina del pacchetto non offre "Manage Actions access" per `winematch`, quindi
  il `GITHUB_TOKEN` del job riceve `E403 read_package`. Si imposta una volta con
  `gh secret set UI_KIT_TOKEN -R JacopoFabbri/winematch` (il valore si incolla nel prompt, non nel comando).
- Controllo: la Release è verde e GHCR ha `winematch-{api,catalog,profiles,discovery,chat,notifications,social,events,web}:1.0.1`.

## 6. Applicazione (secondo push)

Nel repository `k8s-lab-01` (cartella `apps/winematch/` con i due `*.sops.yaml`, riga `winematch` in
`apps/kustomization.yaml`):

```powershell
git pull
kubectl kustomize apps/winematch > $null
flux diff kustomization apps --path ./apps
flux diff kustomization infrastructure --path ./infrastructure
git add apps
git commit -m "winematch: first deploy"
git push
flux reconcile kustomization infrastructure --with-source
flux reconcile kustomization apps --with-source
```

Controlli:
- `kubectl -n winematch get pods` → 10 pod `Running` e pronti (i servizi possono ripartire qualche volta finché `broker-0` e il database non sono pronti);
- `kubectl -n winematch get certificate` → `winematch-tls` `True`;
- `curl.exe -I https://winematch.app.pacoaccess.com` → `302` verso `/it/`, poi `curl.exe -I https://winematch.app.pacoaccess.com/it/` → `200`;
- `curl.exe -s https://winematch.app.pacoaccess.com/api/v1/auth/me` → `{"authenticated":false,...}`;
- `flux get image policy -n winematch` → `1.0.1` per le 9 immagini;
- login dal sito con il tuo account: si entra (ruolo `winematch-user`).

## 7. Account di prova

Come in `README.md` ("Account di prova in produzione"): `prova` e `prova2` creati dalla console con il ruolo
`winematch-user`, poi `POST /api/v1/admin/test-accounts` con i loro id (da un account admin).

## 8. Fase 10: catalogo da fonti aperte (release `1.1.0`)

- Il Catalog importa solo con `Catalog__Import__Enabled=true`, già nel Deployment `catalog` di `apps/winematch/services.yaml`
  (preparato, da pushare insieme alla release): il primo import parte entro un'ora dall'avvio e poi ogni 30 giorni.
- Il gateway copia le foto delle etichette a lotti di 50, un download al secondo: ogni minuto in produzione
  (`LabelImages__FetchEvery=00:01:00` nel Deployment `api`, al più ≈3.000 foto l'ora), ogni 10 minuti di default.
  `LabelImages__FetchEvery=00:00:00` lo spegne.
- Nessun volume nuovo: le foto vanno in `api-files` (`label-photos/`), circa 60 KB a bevanda (1,2-2,4 GB in tutto).
  `local-path-retain` non permette di allargare il PVC, ma il limite di 10 Gi non è applicato (cartella del nodo).
- Controlli: `kubectl -n winematch logs deploy/catalog | Select-String import`; `kubectl -n data exec postgres-0 --
  psql -U postgres -d winematch -c "select * from catalog.import_runs;"` (visti, inseriti, `ErrorCode` vuoto).

## 9. Controllo mensile dello spazio

Le foto e gli allegati restano sul volume locale `api-files`: il limite di 10 Gi del PVC non è applicato, quindi conta
lo spazio libero del nodo. Una volta al mese:

```powershell
kubectl -n winematch exec deploy/api -- du -sh /files
kubectl -n winematch exec deploy/api -- df -h /files
```

Controllo: `Use%` sotto l'80%. Sopra, si libera spazio o si allarga il disco prima che si riempia: lo stesso disco
contiene PostgreSQL e le altre app.

## Rollback

`flux suspend image update winematch -n winematch`, `newTag` alla versione buona in `apps/winematch/kustomization.yaml`,
commit e push; `flux resume image update winematch -n winematch` dopo una versione più alta con la correzione.
Per togliere l'app: la riga da `apps/kustomization.yaml` (namespace, volumi e broker restano: `prune: disabled`).

## 10. Fine della licenza di una fonte del catalogo

**Non si annulla.** Toglie ciò che viene da Open Food Facts o da Wikidata: ferma per sempre i suoi import, cancella le
foto copiate e le bevande che nessuna scheda e nessun post usa. Le bevande usate restano, senza la foto della fonte; una
foto caricata da un admin su una bevanda usata resta. Dal sito, con un account admin, nella console del browser:

```js
await (await fetch('/api/v1/admin/drinks/sources/OpenFoodFacts/removal', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json', 'X-CSRF': '1' },
  body: JSON.stringify({ confirmation: 'REMOVE OpenFoodFacts' }),
})).json();
```

- Ogni chiamata toglie al più 2.000 foto: si ripete finché la risposta ha `complete: true`.
- "Usata" segue i conteggi di Profiles e Social, che arrivano a ogni modifica e una volta al giorno. Prima di chiamarlo
  si controlla che il broker funzioni e che i conteggi siano recenti:
  `select max("CardCountAt"), max("PostCountAt") from catalog.drinks;`
- Per riprendere una fonte fermata: `update catalog.import_runs set "StoppedAt" = null where "Source" = 'OpenFoodFacts';`
