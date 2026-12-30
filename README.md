# Party Games

Multiplayer party games played on phones. The first game is **Market Crash**, a farming game with two ways to play:

- **My farm**: your own saved farm. Crops grow in real time, even while the app and server are off.
- **Play with friends**: a village of up to 8 farms with the same real-time rules. Everyone grows in secret and loads a cart, and the price is made when the market opens, by what everyone brought.

The project has two halves:

- a **TypeScript server** that owns every room and runs every rule (NestJS + Socket.IO), and
- a **Unity game client** with realistic 3D visuals that only renders and sends actions.

## Layout

```
apps/
  server/          NestJS server. Hosts the engine over Socket.IO. This is what you run.
packages/
  engine/          Room engine: join codes, host, ready check, timed phases, secret moves,
                   voting, chat, bots, reconnects. Pure TypeScript, no network code.
  farming/         Market Crash rules (a game module for the engine). All balance numbers live here.
  village/         Saved-farm rules: crops, soil, store, market, market days, orders, levels, land, weather, upgrades, animals. Pure TypeScript.
  client/          TypeScript reference client. Used by the server's end-to-end test; handy for bots,
                   load tests or a future web client.
unity/             Unity 6 (URP) game client. See unity/README.md.
docs/
  protocol.md      Socket event contract between the server and any client. Start here for client work.
```

Where things go:

| Change | Where |
| --- | --- |
| Game rules, prices, events, bots | `packages/farming/src/rules.ts` |
| Saved farms: crops, prices, growth times, soil | `packages/village/src/crops.ts` |
| Saved farms: market, market days, orders, levels | `market.ts`, `marketDay.ts`, `orders.ts` and `level.ts` in `packages/village/src` |
| Houses, tools, barns, animals and their prices | `packages/village/src/estate.ts` |
| Village weather: how often each kind comes, how crops react | `packages/village/src/weather.ts` |
| Rooms, phases, timers, reconnects | `packages/engine/src` |
| Socket events | `packages/engine/src/protocol.ts` + `apps/server/src/rooms/rooms.gateway.ts`, then `docs/protocol.md` and `unity/Assets/MarketCrash/Scripts/Net/Protocol.cs` |
| What players see on screen | `unity/` |
| A new game | see "Adding the next game" below |

## Run the server

Requirements: Node 22+ and pnpm 10 (`corepack enable`).

```bash
pnpm install
pnpm dev          # builds the packages and starts the server on http://0.0.0.0:3000
```

Check it's up: open `http://localhost:3000/health`.

| Setting | Default | Purpose |
| --- | --- | --- |
| `PORT` | `3000` | Port to listen on |
| `VILLAGE_DB` | `apps/server/data/village.db` | SQLite file with every saved farm. To back it up, stop the server and copy the `data` folder |
| `VILLAGE_SPEED` | `1` | Speeds up growth and weather for testing: `VILLAGE_SPEED=100` ripens beans in 3 seconds |

Node prints an "SQLite is an experimental feature" warning at start. It is harmless.

Other commands:

```bash
pnpm test         # engine and rules unit tests, plus a full game over real sockets against NestJS
pnpm typecheck
pnpm build        # compile everything to dist/
pnpm server       # start the already-built server
```

To play with friends, run the server on a laptop everyone's phones can reach (same Wi-Fi), or deploy `apps/server` anywhere that runs Node (Render, Railway, Fly.io), behind HTTPS for anything public.

## Run the game client

See [unity/README.md](unity/README.md): Unity 6000.7.1f1 with URP, SocketIOUnity for networking, and a test screen that plays a full game against your local server before any art exists.

## How saved farms work

A new farm starts with 100 coins and 3 plots. You plant seeds, bring the harvest into your store as crates, and sell the crates at the market or to customers. Ripe crops wait for you and never rot. More land costs more each time, up to 12 plots. **Play with friends** makes a separate village for up to 8 farms, and friends join with its 5-letter code. Crops there are only sold when the market opens, and to customers. What others grow stays secret: their plots are under covers.

| Crop | Level | Seed | Usual price per crate | First harvest | Harvests per planting |
| --- | --- | --- | --- | --- | --- |
| Beans | 1 | 8 | 5 | 5 min | 1 |
| Carrot | 1 | 10 | 6 | 15 min | 1 |
| Potato | 1 | 12 | 8 | 30 min | 1 |
| Rice | 2 | 15 | 9 | 40 min | 1 |
| Cabbage | 3 | 18 | 12 | 45 min | 1 |
| Tomato | 4 | 40 | 10 | 1 h | 3, every 30 min |
| Corn | 5 | 22 | 17 | 1 h 10 min | 1 |
| Strawberry | 6 | 44 | 11 | 1 h 5 min | 4, every 30 min |
| Chili | 7 | 48 | 15 | 1 h 20 min | 3, every 40 min |
| Eggplant | 8 | 54 | 18 | 1.5 h | 3, every 45 min |
| Watermelon | 9 | 34 | 31 | 1 h 40 min | 1 |
| Pumpkin | 10 | 36 | 40 | 2 h | 1 |

- **Levels.** Harvests and orders give experience, and higher levels open new crops.
- **Soil.** A plot gives 4 crates. The same crop twice in a row gives 3. Any other crop after beans gives 5.
- **Store.** It holds 40 crates, and 40 more per barn level.
- **Market.** Every crate sold lowers the price of the next one for the whole village, down to 40%. Half of what is unsold is eaten every 2 hours. Demand also drifts between 80% and 135% over the day.
- **Orders.** Three customers ask for certain crates and pay 40% more than the usual price. After you fill or decline an order, the next customer comes 20 minutes later.

### Market day

Every 4 hours the whole village meets at the market. Until then you load up to 24 crates from your store onto your cart. Nobody sees what is on it, only that you packed one, and what is on the cart stays there.

When the bell rings, all carts are sold at once and the price of each crop depends on what everyone brought together:

- What many brought crashes, down to 40% of its usual price. What few thought of pays up to 180%.
- The town buys double the crates of one crop. Everyone knows which, so think about who else will bring it.
- Every farm that comes also brings more buyers.

Then the secret is out: the report shows who brought what and what they earned. You are paid even while you are away.

### Weather

Everyone in a village has the same weather, which can change every hour: sun, clouds, rain, storms and heat. It speeds growth up or slows it down, differently for each crop, so the forecast for the next 12 hours, in four parts of the day, helps you choose. Weather never destroys crops.

| Growing speed | Sunny | Cloudy | Rain | Storm | Heat |
| --- | --- | --- | --- | --- | --- |
| Beans, pumpkin | 1 | 1 | 1.25 | 1.25 | 0.75 |
| Carrot | 1 | 1 | 1.5 | 1 | 0.75 |
| Potato | 1 | 1.25 | 1.25 | 0.75 | 0.75 |
| Rice | 1 | 1 | 2 | 2 | 0.5 |
| Cabbage | 1 | 1.25 | 1.25 | 1 | 0.5 |
| Tomato | 1.25 | 1 | 1 | 0.75 | 1 |
| Corn | 1.25 | 1 | 1.25 | 0.5 | 1 |
| Strawberry | 1.25 | 1 | 1 | 0.5 | 0.75 |
| Chili | 1 | 1 | 0.75 | 0.75 | 2 |
| Eggplant | 1.25 | 1 | 1 | 0.75 | 1.5 |
| Watermelon | 1.25 | 0.75 | 1 | 0.75 | 1.5 |

Coins also buy things that everyone in the village can see:

| What | Levels and prices | Effect |
| --- | --- | --- |
| House | Cottage (free), family house 300, inn 1000, castle 4000 | Crops sell for 5% more per level |
| Tools | Wheelbarrow 150, well 500, windmill 1500 | Crops grow 10% faster per level |
| Barn | Shed 250, barn 800, great barn 2000 | Room for 2 more animals and 40 more crates per level |

| Animal | Price | Gives |
| --- | --- | --- |
| Hen | 80 | Eggs for 12 every 2 hours |
| Sheep | 200 | Wool for 36 every 4 hours |
| Cow | 450 | Milk for 90 every 8 hours |

An animal starts its next product when you collect the last one. The shop buys animals back for half their price. Every purchase in the shop leaves at least 8 coins for a seed, and beans never cost more than you have, so nobody gets stuck.

Without an account, a farm belongs to the device that made it, through a secret key stored there, and deleting the app's data loses it. To keep your farms on every device, tap the friends button at the top left of the home screen and create an account. The farms on that device move into it. Nobody can recover a forgotten password.

With an account you can add friends by their login. In a friends' village, tap the blue button to invite them: they see the invite on their home screen and answer with Join or No. The 5-letter village code works too, also without an account.

The blue button in a village opens everything you do together:

- **Talk**: ready-made lines, such as "I'm bringing carrots!". They don't have to be true.
- **Trade**: offer a neighbour crates for coins, or as a gift. Nobody else sees it.
- **Goal**: everyone brings crates for a bridge, a fountain, a flower garden and a golden pumpkin, and later for feasts. When the last crate arrives, every farm gets the reward, and the building stays in the village.
- **Ranking**: who earned most on this week's market days. The winner gets a trophy beside the house.
- **Invite**: bring in friends.

Half an hour before the market opens, a rumour goes round, such as "someone is bringing a lot of potatoes". It names nobody, and one in five is wrong. Whatever you load after that stays secret.

On a phone, the game can remind you of ripe crops, and 15 minutes before the market opens. The phone asks for permission when you plant for the first time, and the settings can turn it off.

Passwords are hashed on the server but travel as they are over plain `http`. Put the server behind HTTPS before you let players outside your own network in.

The light on your farm follows your own clock: morning, noon, evening and night, with lanterns and fireflies after dark. Plants sway in the wind, more in a storm. This is only for looks and doesn't change growth.

## How a quick match plays

This is the older game in rounds. The server still offers it, but the app's home screen no longer does.

Each season has three phases:

1. **Market talk** (20s). A forecast is announced, such as a festival, an export order, a drought or pests. Chat is open for bluffing.
2. **Plant in secret** (40s). You split your plots across 6 crops and can buy more land. Others only see that you've locked in.
3. **Harvest** (15s). Prices are revealed, along with who planted what, so bluffs get caught.

Price per plot = base price × expected supply ÷ actual supply, kept between 0.25× and 2.2×, then adjusted by events. Expected supply assumes all plots are spread evenly over the crops. Sometimes a surprise storm hits at harvest. The richest farmer after 10 seasons wins, where net worth = cash + 20 per plot. Players who go broke get a small seed grant, so nobody is knocked out.

In bot-only simulations, spreading across crops beats chasing last season's best crop by a wide margin, which shows the boom-and-bust cycle works. Spreading may turn out too strong with humans, so watch for it in playtests.

## Architecture

**Server-authoritative.** The server holds the only copy of each game. Clients send actions and receive a snapshot filtered for that player, so hidden moves never reach other phones. This is also why the Unity client needs no rules code: swapping the client from React Native to Unity changed nothing on the server.

**Why NestJS gateways with our own engine, not Colyseus?** Colyseus wants to own the server, the room lifecycle and the state sync. Our games are turn-based and depend on hidden information, so the core need is simple: one server-owned state, filtered for each player. That makes the engine a small, pure TypeScript package, unit-testable with a fake clock. NestJS only wires it to Socket.IO. If it is ever outgrown, the engine can be wrapped in another transport without touching game rules.

**Game module contract** (`packages/engine/src/types.ts`). A game implements:

| Function | Purpose |
| --- | --- |
| `setup` | Initial state from players and config |
| `phase(state)` | Current phase: `secret` (hidden moves), `vote`, `timed` or `end`, with its duration and whether chat is open |
| `parseMove` | Validate an untrusted move |
| `resolve` | Close the phase with everyone's moves or votes and return the next state |
| `view(state, player)` | What one player may see. This is where secrets are kept |
| `result` | Final ranking |
| `botMove`, `botVote`, `botChat`, `timeoutMove` | Optional bots and timeout behaviour |

The engine handles everything else: codes, host migration, the ready check, timers, ending a phase early once everyone has acted, autopilot for players who leave, reconnecting with a token, chat, rematches and idle-room cleanup.

**Adding the next game** (for example, the party deduction game):

1. `packages/deduction/` exports a `GameModule`. Roles are private state returned only by `view(state, viewer)`, and ejections use a `vote` phase.
2. Add one `register()` line in `apps/server/src/games.ts`.
3. Document its view and move in `docs/protocol.md`.
4. In Unity, add `unity/Assets/MarketCrash/Scripts/Games/<Game>/` with C# types for its view and move, plus its scenes and UI. Lobby, chat and reconnects come from `PartyClient`.

## Known gaps (prototype)

- Quick matches live in server memory, so a restart ends them. Saved farms are on disk.
- No password recovery by email, matchmaking or push notifications yet.
- The client has only been checked with Mac builds, not on a phone yet.
