# pitlane

Self-hosted web app for tracking what your cars cost.

## Running with Docker

Pitlane runs as a single container. All state — the SQLite database, attachments and the keys that protect login cookies — lives under `/data`, so mount a volume there.

The example [`docker-compose.yml`](docker-compose.yml) builds the image from this repository and maps it to port 8080:

```sh
docker compose up -d
```

Then open <http://localhost:8080>.

To build and run the image without compose:

```sh
docker build -t pitlane .
docker run -d -p 8080:8080 -v pitlane-data:/data pitlane
```

The app listens on port 8080 inside the container and serves plain HTTP; put a reverse proxy in front of it if you need HTTPS.

### Configuration

| Variable | Default | Meaning |
|---|---|---|
| `PITLANE_PASSWORD` | *(empty)* | Optional password. When set, the app asks for it before showing anything. |
| `PITLANE_CURRENCY` | `EUR` | Currency used for all amounts (ISO 4217 code). |
| `PITLANE_CULTURE` | `de-DE` | Culture used to format numbers and dates. |
| `PITLANE_DB_PATH` | `/data/pitlane.db` | Database file. Normally left alone. |

The compose file reads these from your shell or from a `.env` file next to it, for example:

```sh
PITLANE_PASSWORD=change-me
PITLANE_CURRENCY=CHF
PITLANE_CULTURE=de-CH
```

### Data and backup

`/data` contains everything:

```
/data/pitlane.db        database
/data/attachments/...   uploaded receipts and documents
/data/keys/...          data-protection keys (login cookies)
```

Recreating or updating the container keeps your data as long as the volume is kept (`docker compose down` keeps it; `docker compose down -v` deletes it).

A full backup is a copy of `/data`. Stop the container first so the database is not written to while you copy:

```sh
docker compose stop
docker run --rm -v pitlane_pitlane-data:/data -v "$PWD":/backup alpine \
  tar czf /backup/pitlane-backup.tar.gz -C /data .
docker compose start
```

To restore, extract the archive into the (empty) volume the same way with `tar xzf`. The volume name is `<project>_pitlane-data`, where the project defaults to the directory name; `docker volume ls` shows it.

If you bind-mount a host directory instead of a named volume, make it writable by the container user (UID 1654): `sudo chown -R 1654:1654 ./data`.
