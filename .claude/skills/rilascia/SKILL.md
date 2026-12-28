---
name: rilascia
description: Rilascia la versione corrente — commit unico delle modifiche, push su main, tag semver vX.Y.Z che avvia la Release (immagini su GHCR, poi Flux aggiorna il cluster). Si avvia solo quando l'utente scrive /rilascia o "rilascia".
disable-model-invocation: true
---

# Rilascio

Commit, push e tag si fanno **solo** con un `/rilascia` (o "rilascia" / "pubblica") esplicito dell'utente, e ognuno vale per un solo rilascio. "Procedi", "ok" o simili non bastano.

## Prima del commit

1. `git status --short`: controlla che ci siano solo i file del lavoro concordato, compresi i nuovi (`??`). Niente segreti, file di prova o output di build.
2. Verifica già fatta e pulita nella sessione: `dotnet build` (0 avvisi), `dotnet test`, `npx ng build` e `npx tsc -p tsconfig.spec.json --noEmit` in `web/`. Se manca o il codice è cambiato dopo, rifalla prima del rilascio.
3. Piano e documenti aggiornati (`PIANO_*.md`, `ERRORI_UI.md` per i codici d'errore nuovi).

## Versione

- Ultimo tag: `git tag --sort=-v:refname | head -1`.
- **minor** (`v1.5.0` → `v1.6.0`) per funzionalità nuove, **patch** (`v1.6.0` → `v1.6.1`) per sole correzioni.
- Un tag pubblicato non si sposta mai: una correzione è un tag nuovo.

## Comandi (Bash, non PowerShell 5.1)

```bash
git add -A
git commit -F - <<'EOF'
<Titolo in inglese: le aree toccate>

- <una riga per funzionalità, in inglese, con i codici d'errore nuovi>

<riga di attribuzione indicata dal sistema>
EOF
git push origin main
git tag vX.Y.Z
git push origin vX.Y.Z
```

## Dopo

- `gh run list --limit 3`: la Release del tag deve partire (CI, poi le immagini). Se fallisce, leggi il log con `gh run view <id> --log-failed` e riporta l'errore.
- Il deploy lo fa Flux da solo (image-automation): non si tocca il cluster.
- All'utente, in italiano: versione, commit, link o stato della Release, e i controlli da fare in produzione dopo il deploy (dal piano, sezione Verifica), comprese le migrazioni che partono all'avvio.
