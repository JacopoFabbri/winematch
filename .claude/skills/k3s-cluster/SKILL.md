---
name: k3s-cluster
description: Server e cluster Kubernetes privato dell'utente (VPS Contabo k8s-lab-01, K3s single-node) — risorse, componenti (Traefik, cert-manager, local-path, PostgreSQL condiviso, Keycloak, log con Elasticsearch e Kibana, Flux), repository GitOps k8s-lab-01, modello di sicurezza (API privata via tunnel SSH, porte pubbliche), decisioni già prese e vietate, schema per pubblicare un'applicazione (cartella apps/<app>, namespace, Ingress+TLS, storage, immagini versionate), procedura sicura per le modifiche. Usala prima di scrivere manifest Kubernetes, workflow di deploy o release, o di proporre qualunque modifica a server, rete, firewall, SSH o cluster.
---

# Cluster K3s `k8s-lab-01` (VPS Contabo)

Infrastruttura privata dell'utente per le applicazioni aziendali in container. Vale per **tutti** i progetti che ci vengono pubblicati; i dettagli di una singola applicazione stanno nelle skill di quel progetto.

**Mai** scrivere in questa skill, nel repository o in una risposta il contenuto di kubeconfig, token, chiavi private o password.

## Come lavorare con l'utente

- Guidarlo **passo dopo passo**: comandi precisi, cosa fa ognuno, e un **checkpoint** verificabile dopo ogni passo (cosa deve stampare). Non saltare passaggi.
- Prima di una modifica rischiosa (rete, firewall, SSH, Traefik, storage, cancellazioni) spiegare cosa cambia, cosa può rompersi e come tornare indietro, e **aspettare l'ok**.
- Le risorse del cluster si cambiano **nel repository GitOps** (vedi sotto), mai con `kubectl apply` a mano. Prima del push: `kubectl kustomize <cartella cambiata>` e `flux diff kustomization <nome> --path <radice della Kustomization>` (es. `flux diff kustomization apps --path ./apps`, mai `--path apps/<app>`: segnalerebbe come cancellate tutte le altre applicazioni). Per gli oggetti fuori da Flux resta `kubectl apply --dry-run=server -f ...` prima di ogni `apply`.
- Le modifiche al server e al cluster le esegue l'utente: Claude prepara file e comandi.

## Repository GitOps `k8s-lab-01`

- Cartella locale `c:\Users\jacop\k8s-lab-01`, repository GitHub **privato** `k8s-lab-01`. Schema e regole nella skill **`flux-gitops`**; la migrazione dal vecchio deploy (CI con tunnel SSH) è in `PLAN.md` di quel repository, con lo stato in cima.
- **Flux** (namespace `flux-system`, con image-reflector e image-automation) applica `clusters/k8s-lab-01/`: Kustomization `infrastructure` (`infrastructure/`) e `apps` (`apps/<app>/`), con segreti **SOPS + age** (Secret `flux-system/sops-age`).
- Gestiti da Flux: StorageClass `local-path-retain`, HelmChartConfig di Traefik, ClusterIssuer, PostgreSQL condiviso, le applicazioni. **Fuori da Flux:** K3s e i suoi componenti, cert-manager e Headlamp (Helm), `app-test`.
- I repository delle applicazioni pubblicano solo immagini con tag semver (`git tag vX.Y.Z`); Flux aggiorna da solo il tag nel repository del cluster.

## Server

| | |
|---|---|
| Provider / piano | Contabo Cloud VPS 4 — 6 CPU, 11 GB RAM, 193 GB disco, x86-64 (immagini `linux/amd64`) |
| OS | Ubuntu 24.04.5 LTS, kernel 6.8, timezone Europe/Rome |
| Hostname | `k8s-lab-01` |
| IP pubblici | IPv4 `185.2.101.25`, IPv6 `2a02:c207:2375:3506::1` |
| Utenti | `root` (accesso diretto mantenuto **intenzionalmente**), `devops`; entrambi con chiave Ed25519 |
| Budget | sotto i 10 €/mese |

**Firewall (UFW):** incoming deny, outgoing allow, routed deny. Aperte al pubblico: **22** (SSH), **80**, **443**. Consentite le reti interne `10.42.0.0/16` (pod) e `10.43.0.0/16` (service). **6443** (API Kubernetes) e **10250** (kubelet) **non** sono pubbliche.

## Cluster

- **K3s** `v1.37.2+k3s1`, installato con `--secrets-encryption`; nodo singolo, control-plane e worker insieme.
- Flannel (CNI), CoreDNS, Metrics Server, Local Path Provisioner, **Traefik** (ingress controller, unico ingresso pubblico su 80/443, CRD `traefik.io/v1alpha1`). Le NetworkPolicy sono applicate (controller integrato di K3s).
- **cert-manager** v1.21.3 (Helm, namespace `cert-manager`). ClusterIssuer `letsencrypt-staging` e `letsencrypt-prod`, solver HTTP-01 con Traefik.
- **Headlamp** (Helm, namespace `headlamp`, ServiceAccount `headlamp` cluster-admin): già installato e funzionante, **non dedicarci altro tempo**.
- **kubectl da Windows:** kubeconfig `%USERPROFILE%\.kube\k3s-headlamp.yaml` (server `https://127.0.0.1:6443`) attraverso un tunnel SSH automatico: script `%USERPROFILE%\Start-K3sTunnel.ps1` (`ssh -N -L 6443:127.0.0.1:6443 root@185.2.101.25` in un ciclo), attività pianificata "K3s SSH Tunnel" all'accesso dell'utente. Da fare: test di riavvio completo di Windows.

### Storage

| StorageClass | Reclaim | Quando |
|---|---|---|
| `local-path` (default) | **Delete**: cancellare il PVC cancella i dati | cache, file temporanei, dati riscaricabili |
| `local-path-retain` | Retain: la cartella resta sul nodo | database, chiavi di cifratura, tutto ciò che conta |

`local-path-retain` è definita in `infrastructure/storageclass-retain.yaml` del repository `k8s-lab-01`. I volumi stanno su `/var/lib/rancher/k3s/storage/` del nodo. **Backup parziale** (scelta dell'utente, 07/12/2026): solo i database del PostgreSQL condiviso elencati sotto (*Backup su R2*). Tutto il resto (volumi, Mongo, catalogo completo) non ha backup: non proporlo di propria iniziativa, ma segnalare quali dati non sarebbero recuperabili.

### PostgreSQL condiviso

- È il database relazionale **unico** del cluster per tutte le applicazioni: scelto dall'utente al posto di SQL Server, perché è più leggero. Non proporre SQL Server né un database per applicazione.
- Namespace `data`, StatefulSet `postgres` (`postgres:17-alpine`, versione maggiore fissata), volume `local-path-retain` da 30 Gi, `/dev/shm` in memoria da 256 Mi.
- Indirizzo interno: `postgres.data.svc.cluster.local:5432`; mai esposto fuori dal cluster, senza TLS (il traffico resta sul nodo).
- Password del superutente `postgres` nel Secret `data/postgres-superuser` (`infrastructure/postgres/superuser.sops.yaml`). Ogni applicazione ha il **suo ruolo e il suo database**, di cui il ruolo è proprietario (`CREATE ROLE <app> LOGIN PASSWORD '...'; CREATE DATABASE <db> OWNER <app>;`). Mai usare `postgres` nelle applicazioni.
- Amministrazione: `kubectl -n data exec -it postgres-0 -- psql -U postgres` (dal pod non chiede password).
- Accesso solo dai namespace con l'etichetta `pacoaccess.com/postgres-client: "true"` (NetworkPolicy `postgres-clients`).
- Connection string (Npgsql): `Host=postgres.data.svc.cluster.local;Port=5432;Database=<db>;Username=<ruolo>;Password=<...>`.
- Un passaggio di versione maggiore richiede dump e restore di tutti i database: va pianificato con l'utente.
- Manifest: `infrastructure/postgres/` del repository `k8s-lab-01`; namespace e StatefulSet hanno `prune: disabled`.
- **Memoria** (07/12/2026): limite 2 GiB, `shared_buffers` 512 MB, `work_mem` 16 MB, `jit=off`. Il disco del VPS è lento (circa 10 ms per lettura random): quello che non sta in memoria costa caro.
- **Backup su R2** (scelta dell'utente, 07/12/2026): CronJob `data/postgres-backup` (`infrastructure/postgres/backup.yaml`), ogni notte alle 03:30.
  - Salva `mywatchlist_library`, `mywatchlist_accounts`, `keycloak` e la tabella `external_ids` di `mywatchlist_catalog`, che serve a rimappare le librerie su un catalogo reimportato. Il database `winematch` non si salva (scelta dell'utente, 29/12/2026: niente di WineMatch su R2).
  - `pg_dump -Fc` con il ruolo di sola lettura `backup` (`pg_read_all_data`); rclone cifra (remote `crypt`) e carica in `<bucket>/postgres/<AAAA-MM-GG>/` su Cloudflare R2.
  - Conservazione 30 giorni, con una regola di lifecycle del bucket. La password di cifratura è nel password manager.
  - Credenziali nel Secret SOPS `postgres-backup`; la NetworkPolicy `postgres-clients` lascia entrare i pod `app: postgres-backup`.
  - Un database nuovo con dati degli utenti va aggiunto al ciclo del container `dump`. Controllo e ripristino: `README.md`, "Backup dei database".

### Keycloak condiviso

- È l'Identity Provider **unico** del cluster per tutte le applicazioni: di regola un realm per applicazione. Non proporre un Keycloak per applicazione.
- **Eccezione (scelta dell'utente, 16/11/2026):** il realm `Paco` è condiviso da PacoCDN e MyWatchList: un account vale per entrambe. MyWatchList ha nel realm i suoi client (`mywatchlist-web`, `mywatchlist-accounts`).
- **Registrazione aperta, accesso per ruolo (scelta dell'utente, 02/12/2026; piano in `paco-keycloak-theme/PIANO.md`):**
  - chiunque si registra sul realm `Paco` e conferma l'email, ma entra in un'app solo con il suo **ruolo di realm**: `mywatchlist-user`/`mywatchlist-admin`, `user`/`admin` per PacoCDN, `logs-viewer` per i log;
  - **nessun ruolo di app nei ruoli predefiniti** (`default-roles-paco`): un account appena registrato non vede nessuna app;
  - ogni app rifiuta nella fallback policy chi non ha il suo ruolo (403 `ACCOUNT_NO_ACCESS` nei BFF); il ruolo di MyWatchList lo concede un invito accettato (Accounts, con l'API admin: il service account `mywatchlist-accounts` ha `manage-users`, `view-users` e `view-realm`);
  - un ruolo nuovo si crea e si assegna dalla console **prima** del deploy dell'app che lo richiede, altrimenti gli utenti di oggi perdono l'accesso.
- **Tema di login `paco`** (repository `paco-keycloak-theme`, Keycloakify): stile dei siti, nome e logo dell'app scelti dal `client_id`. Keycloak gira con l'immagine `ghcr.io/jacopofabbri/paco-keycloak:X.Y.Z` = `keycloak:26.6` + il JAR in `/opt/keycloak/providers` (in produzione dal 03/12/2026), aggiornata da Flux (`images.yaml` e `image-automation.yaml` in `infrastructure/keycloak/`, pull secret `ghcr-pull` nel namespace `keycloak`). Ogni versione nuova del tema riavvia Keycloak (`Recreate`): qualche minuto senza login per tutte le app, quindi niente tag del tema senza modifiche. Il tema si sceglie per realm (`Paco`): il realm `master` resta standard.
- **Email del realm `Paco`:** SMTP di Brevo (piano gratuito), mittente `no-reply@pacoaccess.com`, dominio autenticato con SPF, DKIM e DMARC su Cloudflare. La chiave SMTP sta solo nella console di Keycloak, mai nel repository.
- **Abusi:** brute force detection sul realm `Paco` e `rateLimit` di Traefik su `/realms/Paco/login-actions/` (registrazione e reset). Captcha solo se compaiono registrazioni abusive.
- Namespace `keycloak`, immagine derivata `paco-keycloak` (Keycloak 26.6 + tema `paco`), su `https://auth.app.pacoaccess.com`. Ha ruolo e database `keycloak` nel PostgreSQL condiviso e nessun volume.
- Manifest in `infrastructure/keycloak/` del repository `k8s-lab-01`, applicati da una Kustomization Flux **propria** (`clusters/k8s-lab-01/keycloak.yaml`, dopo `infrastructure`): un Keycloak che non parte non blocca `infrastructure` né `apps`.
- Segreti in `keycloak-secrets`: `db-password` e `bootstrap-admin-password` (`temp-admin` del primo avvio, già cancellato; non viene ricreato finché `master` ha un admin).
- **Realm nuovo:** un file `realms/<Realm>-realm.json` senza utenti (importato solo se il realm non esiste) e il percorso `/realms/<Realm>` in `ingress.yaml`. Le modifiche successive si fanno dalla console.
- **Il file di un realm che esiste già non viene riapplicato** al riavvio. Un `--override` riscriverebbe il realm dal file e cancellerebbe gli account: non usarlo. Per portare nel realm vivo una modifica del file si usa la console, oppure, con l'ok esplicito dell'utente, si cancella il realm e si riavvia Keycloak, che lo reimporta perdendo gli account. Così è stato fatto per `Paco` il 16/11/2026.
- **Console admin pubblica** su `https://auth.app.pacoaccess.com/admin` (scelta dell'utente, 15/11/2026, al posto del port-forward). In cambio, il realm `master` ha la protezione brute force e l'OTP obbligatorio (`CONFIGURE_TOTP` come azione predefinita): ogni admin entra con password + OTP. Unico admin: `jacopo-admin`. Non togliere l'OTP né creare admin senza OTP.
- L'Ingress instrada solo `/realms/<realm delle app>`, `/realms/master`, `/admin` e `/resources`; il resto risponde 404.
- **Accesso admin perso:** `kubectl -n keycloak exec -it deploy/keycloak -- /opt/keycloak/bin/kc.sh bootstrap-admin user` crea un admin temporaneo.
- Da PowerShell 5.1 gli script passati a `kubectl exec ... bash -c` perdono le virgolette: usare Bash per `kcadm.sh`.

### Log (Fluent Bit, Loki, Grafana)

- Namespace `logging`, manifest in `infrastructure/logging/` del repository `k8s-lab-01`, applicati da una Kustomization Flux **propria** (`clusters/k8s-lab-01/logging.yaml`, dopo `infrastructure`): uno stack dei log che non parte non blocca il resto.
- **Raccolta:** Fluent Bit (DaemonSet) legge la console di tutti i pod (`/var/log/containers`, escluso il namespace `logging`) e la manda a Loki.
  - Etichette dello stream: `namespace`, `pod`, `container` (più `job=k8s`).
  - La riga è il record in JSON: i campi ECS dei servizi .NET alla radice, oppure il testo in `message`. In Grafana si leggono con `| json` (`log.level` diventa `log_level`, `service.name` diventa `service_name`).
  - Un pod si esclude con l'annotazione `fluentbit.io/exclude: "true"`.
- **Un'applicazione nuova non ha passi da fare:** basta che scriva su console, meglio in JSON ECS (skill `dotnet-conventions`, sezione *Log*). Niente invio diretto a Loki dalle applicazioni.
- **Conservazione 1 giorno** (compactor di Loki, scelta dell'utente del 02/12/2026), volume da 5 Gi `local-path`: i log si possono perdere.
- **Loki** 3.x monolitico, un solo tenant (`auth_enabled: false`), storage su file, mai esposto: la NetworkPolicy lascia passare solo Fluent Bit e Grafana. Admin: `kubectl -n logging port-forward svc/loki 3100`. Il `service_name` automatico è spento, così non entra in conflitto con il `service.name` di ECS.
- **Portale** `https://logs.app.pacoaccess.com`: Grafana con login **nativo** Keycloak.
  - Realm `Paco`, client `logs-portal`, PKCE. Il client ha un mapper dei ruoli di realm su ID token e userinfo.
  - Entra **solo chi ha il ruolo di realm `logs-viewer`**, come Editor (Explore e dashboard). Senza ruolo il login è rifiutato (`role_attribute_strict`).
  - Il form di login e l'accesso anonimo sono spenti.
- **Grafana:**
  - salva utenti e dashboard nel PostgreSQL condiviso: ruolo e database `grafana`, il namespace ha l'etichetta `postgres-client`;
  - datasource e dashboard "Log del cluster" vengono dal repository (`config/grafana/`), non si modificano dalla UI.
- **Segreti** in `logging-secrets` (SOPS): password admin di Grafana (non usabile, il form è spento), `secret_key`, password del database, segreto del client `logs-portal`.
- **Memoria:** limiti di circa 1,1 Gi in tutto: Loki 512 Mi, Grafana 512 Mi, Fluent Bit 128 Mi. In uso ~0,5 Gi.

### Dominio

- `pacoaccess.com`, DNS su **Cloudflare**, record in modalità **DNS only** (nuvola grigia): il TLS lo fa cert-manager, non Cloudflare.
- `app.pacoaccess.com` → `185.2.101.25`: app dimostrativa `whoami` (namespace `app-test`, secret TLS `app-pacoaccess-tls`, certificato prod valido fino all'11/02/2027). **Non cancellare** `app-test` né le sue risorse senza concordare la pulizia. È utile per verificare gli header (IP del client visto da Traefik).
- Le applicazioni usano un sottodominio proprio sotto `app.pacoaccess.com`, ad esempio `cityfy.app.pacoaccess.com`, ognuno con il suo record A.

## Decisioni già prese (non riproporre alternative)

- **Niente WireGuard**: è stato rimosso.
- Non modificare `PermitRootLogin` né l'autenticazione a password di SSH senza chiedere.
- **API Kubernetes mai pubblica**: si raggiunge solo con un tunnel SSH.
- Headlamp e l'API non si espongono su Internet; amministrazione separata dalla pubblicazione.
- Porte 80/443 aperte per la pubblicazione controllata delle applicazioni, una per una tramite Ingress.
- Firewall e rete: nessuna modifica senza spiegazione, verifica preventiva e una procedura che mantenga aperte le sessioni SSH esistenti (una seconda sessione sempre aperta).
- **GitOps con Flux** (15/11/2026): scelto al posto di Argo CD (più pesante) e del deploy dalla CI con tunnel SSH. La CI delle applicazioni **non tocca mai il cluster**: niente kubeconfig, ServiceAccount di deploy o chiavi SSH della CI.
- **Aggiornamento automatico** delle immagini da tag semver (image-automation di Flux), non bump manuali né PR dalla CI delle applicazioni.
- **Segreti con SOPS + age** nel repository del cluster, non GitHub secrets né Sealed Secrets.
- **Log** (02/12/2026): console JSON + Fluent Bit, non invio diretto dalle applicazioni; accesso con login Keycloak e ruolo dedicato.
- **Loki + Grafana** (06/12/2026) al posto di Elasticsearch + Kibana, che usavano circa 2,4 GiB di RAM per un giorno di log. Grafana fa il login Keycloak in modo nativo, quindi oauth2-proxy non serve più. Non riproporre Elasticsearch.

## Pubblicare un'applicazione (schema)

I passi pratici sono in `README.md` del repository `k8s-lab-01` (*Aggiungere un'applicazione*); la struttura è nella skill `flux-gitops`.

1. **Cartella `apps/<app>/`** nel repository `k8s-lab-01`, con `namespace.yaml` (etichetta `pacoaccess.com/postgres-client: "true"` solo se usa PostgreSQL, `prune: disabled`) e la riga in `apps/kustomization.yaml`. Modello: `apps/cityfy/`.
2. **Database:** ruolo e database propri nel PostgreSQL condiviso, creati dall'amministratore in `psql`; la connection string sta nel Secret SOPS dell'app.
3. **Nessuna identità di deploy:** Flux applica con i suoi diritti. Le vecchie identità `<app>-deployer` e le chiavi SSH della CI non si creano più.
4. **Immagini** `linux/amd64` su GHCR, con tag semver pubblicati dalla Release dell'applicazione (`git tag vX.Y.Z`). Con pacchetti privati serve il pull secret `ghcr-pull` (`docker-registry`, SOPS) nel namespace dell'app, usato dai pod e dall'`ImageRepository`. Va fatto con un PAT classic con **solo `read:packages`** e **senza scadenza** (scelta dell'utente: un token scaduto blocca in silenzio i pod che ripartono). Il `GITHUB_TOKEN` non basta, perché scade con il job. **Un solo PAT per tutto il cluster** (scelta dell'utente, 03/12/2026): un Secret vale solo nel suo namespace, quindi per un namespace nuovo si copia quello di un'altra app, senza mostrare il valore: `sops -d apps/mywatchlist/ghcr-pull.sops.yaml`, `namespace` cambiato, salvato come `<cartella>/ghcr-pull.plain.yaml` (ignorato da git), `sops -e` verso `ghcr-pull.sops.yaml` e copia in chiaro cancellata subito. `New-SopsSecret.ps1 -RegistryUser` solo per un token nuovo (rotazione).
5. **Ingress:** `ingressClassName: traefik`, annotazione `cert-manager.io/cluster-issuer: letsencrypt-prod` (staging per le prove), `tls` con un `secretName` dedicato. Middleware Traefik nel namespace dell'app per il redirect HTTPS e gli header di sicurezza, referenziati come `<namespace>-<nome>@kubernetescrd`. Traefik non comprime né bufferizza di default (va bene per SSE).
6. **Pod:** `runAsNonRoot`, `automountServiceAccountToken: false`, `enableServiceLinks: false`, requests/limits di memoria (11 GB in tutto; PostgreSQL ha un limite di 2 GiB), probe su liveness e readiness. Più repliche solo se l'app lo regge.
7. **Segreti** come `*.sops.yaml` cifrati nella cartella dell'app, creati con `scripts/New-SopsSecret.ps1`; mai in chiaro, mai in chat.
8. **Client IP:** Traefik sta nella rete dei pod (`10.42.0.0/16`), che va indicata come proxy fidato per `X-Forwarded-For`. L'IP reale arriva solo con `externalTrafficPolicy: Local` sul service di Traefik (`infrastructure/traefik-config.yaml`, HelmChartConfig: cambiarlo riavvia Traefik). Lo stesso file alza `readTimeout` a 600 s, perché il default di Traefik v3 è 60 s e interrompe gli upload lunghi.

## Checkpoint utili

```powershell
$env:KUBECONFIG = "$env:USERPROFILE\.kube\k3s-headlamp.yaml"
Test-NetConnection 127.0.0.1 -Port 6443          # tunnel attivo: TcpTestSucceeded True
kubectl get nodes                                # k8s-lab-01 Ready
kubectl get clusterissuer                        # letsencrypt-staging / -prod Ready
flux get kustomizations                          # flux-system, infrastructure, apps True
flux get image policy -A                         # versione scelta per ogni immagine
kubectl -n <ns> get pods,ingress,certificate
curl.exe -I https://<host>                       # 200 senza -k
```
