# Site: Caddy serves the Angular build (one folder per language) on :8080 inside the cluster (TLS and /api are on
# Traefik). Built by release.yml after `ng build` (build context: repository root).
# From the mirror of the Docker Hub official images: the runner fails Docker Hub auth (401/429) on pulls.
FROM mirror.gcr.io/library/caddy:2-alpine

COPY deploy/Caddyfile /etc/caddy/Caddyfile
COPY web/dist/web/browser /srv

# Non-root: port 8080 does not need privileges.
USER 1000
EXPOSE 8080
