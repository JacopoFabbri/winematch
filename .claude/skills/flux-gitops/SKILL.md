---
name: flux-gitops
description: Schema GitOps con Flux valido per ogni progetto — repository del cluster (clusters/, infrastructure/, apps/<app>/), segreti SOPS + age, aggiornamento automatico delle immagini da tag semver (ImageRepository/ImagePolicy/ImageUpdateAutomation), Release delle immagini nel repository dell'applicazione, presa in carico di risorse già esistenti senza cambiarle, protezione dei dati dal prune, rollback. Usala prima di scrivere o modificare manifest Flux, un'applicazione nel repository del cluster, il workflow di Release di un'applicazione, o un Secret cifrato.
---

# GitOps con Flux

Il dettaglio del cluster dell'utente (server, rete, decisioni, nome del repository) è nella skill **`k3s-cluster`**: caricala insieme a questa.

## Modello

- **Repository dell'applicazione:** compila, testa e pubblica **solo immagini versionate** su un registry: tag git `vX.Y.Z` → immagini `<registry>/<app>-<componente>:X.Y.Z`. Non conosce il cluster: niente kubeconfig, SSH, `kubectl` o segreti dell'applicazione nella sua CI.
- **Repository del cluster:** descrive tutto quello che gira. **Flux**, dentro il cluster, lo legge e lo applica (pull). L'API Kubernetes non si espone mai.
- **Versioni:** Flux controlla il registry (`ImageRepository`), sceglie il tag semver stabile più alto (`ImagePolicy`), scrive il commit nel repository del cluster (`ImageUpdateAutomation`) e lo applica.

## Struttura del repository del cluster

```
clusters/<cluster>/flux-system/      generato da flux bootstrap: mai a mano
clusters/<cluster>/infrastructure.yaml   Kustomization → ./infrastructure
clusters/<cluster>/apps.yaml             Kustomization → ./apps, dependsOn infrastructure
infrastructure/                      risorse condivise (StorageClass, issuer, database condivisi, config ingress)
apps/kustomization.yaml              elenco delle applicazioni
apps/<app>/                          namespace, manifest, *.sops.yaml, images.yaml, image-automation.yaml
scripts/New-SopsSecret.ps1           Secret cifrato senza copie in chiaro
.sops.yaml                           regole SOPS + chiave pubblica age
```

API da usare: `kustomize.toolkit.fluxcd.io/v1`, `source.toolkit.fluxcd.io/v1`, `image.toolkit.fluxcd.io/v1`. Le Kustomization Flux hanno `prune: true`, `wait: true`, un `timeout` più lungo dell'avvio più lento (startupProbe) e `decryption: { provider: sops, secretRef: { name: sops-age } }`.

## Regole

1. **Segreti** solo come `*.sops.yaml`, cifrati con `encrypted_regex: ^(data|stringData)$`; si creano con lo script, si modificano con `sops <file>`. Mai un segreto in chiaro in git, in un comando che finisce nella cronologia o in chat. Le password si digitano nei prompt nascosti (`Read-Host -AsSecureString`). Nel `.gitignore`: `*.plain.yaml`, `*.agekey`, `age.key`.
2. **Chiave age:** quella privata sta solo nel PC dell'amministratore (`%APPDATA%\sops\age\keys.txt` su Windows), nel Secret `flux-system/sops-age` (la chiave del Secret deve finire con `.agekey`) e nel password manager. Perderla vuol dire ricreare tutti i segreti.
3. **Dati protetti dal prune:** Namespace, StatefulSet, PVC e StorageClass con dati che contano hanno l'annotazione `kustomize.toolkit.fluxcd.io/prune: disabled`.
4. **Tag semver immutabili:** un tag pubblicato non si sovrascrive. Ogni correzione è una versione nuova. `ImagePolicy` con `semver.range` (per esempio `>=1.0.0`): le pre-release e i tag `sha-*` vengono ignorati.
5. **Nessuna modifica manuale** a oggetti gestiti da Flux, perché vengono annullate. Niente `kubectl rollout undo` né `kubectl edit`: si cambia il file. Fanno eccezione le operazioni che non toccano lo spec (`rollout restart`, `exec`, `logs`).
6. Il bot di Flux scrive su `main`: `git pull` prima di ogni modifica. Ogni modifica si verifica con `kubectl kustomize <cartella>` e `flux diff kustomization <nome> --path <radice>` prima del push.
   - `<radice>` è la cartella **intera** della Kustomization Flux (il suo `spec.path`, es. `./apps` per `apps`), mai una sottocartella come `apps/<app>`: con una sottocartella Flux confronta solo quella e segnala come cancellato tutto il resto della Kustomization (falso allarme, ma nasconde le differenze vere).
   - `kubectl kustomize` invece si può fare sulla sola cartella cambiata (`apps/<app>`).
7. I file di ogni Kustomization stanno nella loro cartella. I segreti vanno nello stesso namespace delle risorse che li usano.

## Un'applicazione in `apps/<app>/`

- `namespace.yaml`, con `prune: disabled`.
- I manifest con le regole del cluster (`k3s-cluster`).
- `kustomization.yaml`:
  ```yaml
  namespace: <app>
  resources: [namespace.yaml, secrets.sops.yaml, ghcr-pull.sops.yaml, ..., images.yaml, image-automation.yaml]
  images:
    - name: <app>-api                                   # nome nudo usato nei Deployment
      newName: ghcr.io/<owner>/<app>-api # {"$imagepolicy": "<app>:<app>-api:name"}
      newTag: "1.0.0" # {"$imagepolicy": "<app>:<app>-api:tag"}
  ```
  I commenti sono i marcatori che Flux riscrive: non toglierli. Il formato è `<namespace della policy>:<nome della policy>:name|tag`.
- `images.yaml`: per ogni immagine un `ImageRepository` (`secretRef: ghcr-pull` se il registry è privato; Flux accetta il Secret `dockerconfigjson` dei pod) e un `ImagePolicy` semver.
- `image-automation.yaml`: un `ImageUpdateAutomation` **nel namespace dell'app**, perché considera solo le `ImagePolicy` del suo namespace. Usa `sourceRef` verso `GitRepository flux-system` nel namespace `flux-system`, `update: { path: ./apps/<app>, strategy: Setters }` e il commit su `main`.
- La riga in `apps/kustomization.yaml`.

## Release nel repository dell'applicazione

GitHub Actions con `on: push: tags: ['v*.*.*']`, `permissions: { contents: read, packages: write }`, `GITHUB_TOKEN` per il push su GHCR.
1. Si ricava `VERSION=${GITHUB_REF_NAME#v}` e si controlla che sia `X.Y.Z`.
2. Si fanno test e build, poi si creano **tutte** le immagini in locale.
3. Il `docker push` di tutte (tag `X.Y.Z` e `sha-<commit>`) avviene **solo alla fine**, così la finestra con versioni miste nel cluster resta di pochi secondi.

Le immagini devono corrispondere all'architettura del nodo. Il cluster scarica i pacchetti privati con un PAT dedicato (`read:packages`), mai con il `GITHUB_TOKEN`.

## Prendere in carico risorse già esistenti

1. I manifest si copiano **identici** a quelli vivi. Per i Secret: `New-SopsSecret.ps1 -FromCluster`, che copia i valori.
2. La Kustomization Flux nasce con `suspend: true`.
3. `flux diff kustomization <nome> --path <radice>` (cartella intera della Kustomization, vedi regola 6) deve mostrare solo differenze attese: annotazioni, oggetti nuovi di Flux, Secret mascherati. Una differenza su StatefulSet, PVC o volumi = fermarsi.
4. Si toglie `suspend`, si fa il push e `flux reconcile kustomization <nome> --with-source`. Poi si verifica che i pod con dati **non** siano ripartiti (stessa AGE).
5. Le vecchie identità di deploy (ServiceAccount, chiavi SSH, segreti della CI) si cancellano.

## Operazioni

| Cosa | Come |
|---|---|
| Stato | `flux get kustomizations`, `flux get image policy -A`, `flux logs --level=error` |
| Applicare subito | `flux reconcile kustomization <nome> --with-source` |
| Leggere subito il registry | `flux reconcile image repository <nome> -n <app>` |
| Rollback | `flux suspend image update <app> -n <app>`, `newTag` alla versione buona, commit; `flux resume ...` dopo una versione più alta con la correzione |
| Segreto cambiato | push del `*.sops.yaml`, poi `kubectl -n <app> rollout restart deployment` (i pod non lo rileggono da soli) |
| Password lette solo al primo avvio (Mongo, RabbitMQ, PostgreSQL) | prima si cambiano nel servizio, poi nel Secret, poi `rollout restart` |
