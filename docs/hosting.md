# Put the server online

This runs the game server on a rented Linux machine, with HTTPS and a copy of all farms every day. Any machine with 1 GB of memory and Docker will do.

## Before you start

- A machine with [Docker](https://docs.docker.com/engine/install/) and its Compose plugin. Ports 80 and 443 must be open.
- A domain, such as `game.example.com`, whose DNS A record points to that machine.

## Start it

```bash
git clone https://github.com/UdithWijegunavardhana/Market-Crash.git
cd Market-Crash/deploy
echo "DOMAIN=game.example.com" > .env
docker compose up -d --build
```

Open `https://game.example.com/health`. It answers `{"ok":true,…}`. Caddy fetches and renews the certificate on its own.

In the app, tap the gear on the home screen and enter `https://game.example.com`. To build an app that starts with this address, set **Server Url** and **Android Server Url** on the `Party` object in `Assets/Lobby.unity` first. iOS builds from the menu use the address of your computer instead, so there enter it under the gear.

## Update it

```bash
git pull
docker compose up -d --build
```

Phones reconnect by themselves. Farms are kept.

## Backups

The server copies its database once a day to `/data/backups` and keeps the last 7 copies. They are on the same disk as the farms, so also copy them to another place now and then:

```bash
docker compose cp server:/data/backups ./backups
```

To go back to a copy, put its file name in the second line:

```bash
docker compose stop server
docker compose run --rm --entrypoint sh server -c "rm -f /data/village.db-wal /data/village.db-shm && cp /data/backups/village-2026-01-31.db /data/village.db"
docker compose start server
```

Everything since that copy is lost.

## Without Docker

Hosts that build from the `Dockerfile`, such as Fly.io, Railway or Render, work too. They bring their own HTTPS. Give the server a disk that stays, mounted at `/data`, set `TRUST_PROXY=1`, and run only one copy of it, because all players must be on the same one.

## Settings

| Setting | In the container | Purpose |
| --- | --- | --- |
| `PORT` | `3000` | Port to listen on |
| `VILLAGE_DB` | `/data/village.db` | SQLite file with all farms and accounts |
| `BACKUP_DIR` | `/data/backups` | Folder for the daily copies. None are made without it |
| `TRUST_PROXY` | `1` in `compose.yaml` | Takes the player's address from the `X-Forwarded-For` header, to slow down password guessing. Only set it behind a proxy that writes this header, or players could make up an address |
