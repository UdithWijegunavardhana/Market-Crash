# Socket protocol (server ⇄ game client)

This is the contract between `apps/server` and any client (the Unity game in `unity/`, the TypeScript client in `packages/client`, or a test bot). The TypeScript source of truth is `packages/engine/src/protocol.ts` and, for Market Crash, `packages/farming/src/index.ts` (`FarmingView`) and `packages/farming/src/rules.ts`. The C# mirror lives in `unity/Assets/MarketCrash/Scripts/Net/`.

If you change one side, change the other in the same commit.

## Transport

- Socket.IO v4 (Engine.IO 4) on the server's port, default `3000`, path `/socket.io/`.
- Use the WebSocket transport. No auth or query parameters are needed.
- All JSON keys are **camelCase**.
- HTTP extras: `GET /health` → `{ "ok": true, "rooms": 0 }`, `GET /games` → list of games the server hosts.

## The model

The server owns all game state. Clients never compute results, they only:

1. send **actions** (each one is answered with an acknowledgement), and
2. render the latest **`room:state` snapshot**, which is pushed to every seat whenever anything changes and is already filtered for that player (secrets of other players are never sent).

Do not try to apply actions locally. Send the action, show a pending state if you like, and wait for the next snapshot.

## Acknowledgements

Every client → server event takes one JSON object as its payload (send `{}` when there is nothing to say) and an ack callback. The ack is:

```json
{ "ok": true, "data": <result or null> }
{ "ok": false, "error": "You cannot move right now", "code": "bad_state" }
```

`error` is a human-readable message you can show as-is. `code` is optional and machine-readable (for example `not_found`, `bad_state`, `full`, `not_host`).

## Client → server events

| Event | Payload | Ack `data` | Who |
| --- | --- | --- | --- |
| `room:create` | `{ "gameId": "farming", "name": "Udith" }` | `JoinResponse` | anyone |
| `room:join` | `{ "code": "DAZD", "name": "Ann" }` | `JoinResponse` | anyone |
| `room:resume` | `{ "code": "DAZD", "token": "k0tp…" }` | `JoinResponse` | a player who reconnects |
| `room:leave` | `{}` | `null` | in a room |
| `room:ready` | `{ "ready": true }` | `null` | in lobby |
| `room:config` | `{ "config": { "seasons": 8 } }` (partial patch) | `null` | host, in lobby |
| `room:addBot` | `{}` | `null` | host, in lobby |
| `room:kick` | `{ "playerId": "p3ciy3" }` | `null` | host |
| `room:start` | `{}` | `null` | host, everyone ready |
| `room:skip` | `{}` | `null` | host, ends the current phase now |
| `room:rematch` | `{}` | `null` | host, after the game ends |
| `game:move` | `{ "move": <game-specific> }` | `null` | when `phase.canAct` |
| `game:vote` | `{ "option": "…" }` | `null` | in a `vote` phase |
| `chat:send` | `{ "text": "rice is going to crash" }` | `null` | when `phase.chat` (or in lobby) |

`JoinResponse`:

```json
{ "code": "DAZD", "playerId": "p1jv18", "token": "k0tp7blmlm6mexca" }
```

Save `code` and `token` on the device (for example `PlayerPrefs`). After any reconnect, send `room:resume` with them to take your seat back. If resume fails, forget them and go back to the home screen.

## Server → client events

| Event | Payload |
| --- | --- |
| `room:state` | `RoomSnapshot`, filtered for the receiving player |

`RoomSnapshot`:

| Field | Type | Notes |
| --- | --- | --- |
| `code` | string | 4-letter room code |
| `gameId`, `gameTitle` | string | `"farming"`, `"Market Crash"` |
| `status` | `"lobby" \| "playing" \| "finished"` | |
| `hostId` | string \| null | |
| `you` | string \| null | your player id |
| `serverTime` | number (ms since epoch) | use `serverTime - localNow` as a clock offset for countdowns |
| `minPlayers`, `maxPlayers` | number | |
| `config` | object | game config, for Market Crash see below |
| `players` | `PlayerSummary[]` | |
| `phase` | `PhaseSummary \| null` | null in the lobby |
| `game` | object \| null | the game's own view, for Market Crash a `FarmingView` |
| `result` | `GameResult \| null` | set when the game ends |
| `chat` | `ChatMessage[]` | recent messages, oldest first |

`PlayerSummary`: `id`, `name`, `isBot`, `isHost`, `ready`, `connected`, `autopilot` (left mid-game, a bot plays for them), `submitted` (has acted this phase, never reveals what).

`PhaseSummary`: `seq` (increments every phase), `id` (game-specific, such as `"plant"`), `kind` (`secret`, `vote`, `timed`, `end`), `label` (show it as the phase title), `startedAt`, `deadline` (ms, or null), `chat` (chat open), `options` (vote options), `canAct` (you should act now), `yourMove`, `yourVote` (what you already sent, so you can show it back after a reconnect).

`GameResult`: `ranking` (`[{ "playerId", "score" }]`, best first), `winners` (player ids), `summary`.

`ChatMessage`: `id`, `at`, `playerId` (null for system lines), `name`, `text`, `system`.

## Saved farms (`village:*`)

Separate from rooms. A village is saved on disk and never ends. The source of truth is `packages/village/src/protocol.ts`, mirrored in `VillageProtocol.cs`.

| Event | Payload | Ack `data` |
| --- | --- | --- |
| `village:found` | `{ "name": "Ann", "friends": true }` | `FarmKey`, for a new village. With `friends`, crops there are only sold on market days and to customers, and snapshots say `marketOnly: true` |
| `village:join` | `{ "code": "MXRHZ", "name": "Ann" }` | `FarmKey`, for a new farm in that village. Signed-in players who have a farm there go back to it |
| `village:open` | `{ "key": "…" }`, or `{ "farmId": "…" }` for a farm of the signed-in player | `null`, reopens a farm after a reconnect or restart |
| `village:close` | `{}` | `null` |
| `village:plant` | `{ "plot": 0, "crop": "beans", "giant": false }` | `null`. `giant` uses a seed of the merchant |
| `village:harvest` | `{ "plots": [0, 1] }` | `null`, brings ripe crops into the store. If not all fit, the first ones do |
| `village:sell` | `{ "crop": "beans", "crates": 4 }` | `null`, sells from the store at today's price. Refused in a village with `marketOnly` |
| `village:loadCart` | `{ "crop": "beans", "crates": 4 }` | `null`, moves crates from the store to the cart for the next market day. They cannot come back |
| `village:guess` | `{ "crop": "beans" }` | `null`, guesses which crop most crates will come of. It can be changed until the market opens |
| `village:deliver` | `{ "order": 3 }` | `null`, hands over all that an order asks for |
| `village:decline` | `{ "order": 3 }` | `null`, sends the customer away |
| `village:buyLand` | `{}` | `null` |
| `village:upgrade` | `{ "what": "house" }`, `"tools"` or `"barn"` | `null`, buys the next level |
| `village:buyAnimal` | `{ "kind": "hen" }`, `"sheep"` or `"cow"` | `null` |
| `village:sellAnimal` | `{ "kind": "hen" }` | `null` |
| `village:say` | `{ "line": "bringing", "crop": "carrot" }` | `null`, says one of the snapshot's `lines` to the village. `crop` only for lines with `{crop}`. One message every 3 seconds |
| `village:help` | `{ "crop": "beans", "crates": 4 }` | `null`, brings crates from the store to the village's goal. Takes no more than it needs |
| `village:supply` | `{ "crates": 4 }` | `null`, sells crates of the crop that the town orders. Takes no more than it needs |
| `village:water` | `{ "farm": "farmId" }` | `null`, saves 20% of the time that the slowest plant of a neighbour still needs. Once for each neighbour between two markets |
| `village:remove` | `{ "farm": "farmId" }` | `null`, takes a farm out of the village for good and changes the code. Only for the `founder` |
| `village:offer` | `{ "to": "farmId", "crop": "beans", "crates": 4, "price": 20 }` | `null`. The crates leave the store until there is an answer. `price` is for all of them, and 0 is a gift. At most 5 open offers |
| `village:answerOffer` | `{ "offer": 7, "accept": true }` | `null`, buys the crates or sends them back |
| `village:takeBackOffer` | `{ "offer": 7 }` | `null` |
| `village:proposeDeal` | `{ "to": "farmId", "gives": { "kind": "bring", "crop": "carrot" }, "wants": { "kind": "avoid", "crop": "beans" } }` | `null`, asks a neighbour for a secret deal about the next market. One between two farms, and at most 3 of your own |
| `village:answerDeal` | `{ "deal": 7, "accept": true }` | `null` |
| `village:takeBackDeal` | `{ "deal": 7 }` | `null`, until the other one has agreed |
| `village:spy` | `{ "farm": "farmId" }` | `null`, pays to learn one true thing about a neighbour's cart. Once for each neighbour between two markets. They see that somebody looked, but not who |
| `village:haggle` | `{ "crop": "corn" }` | `null`, shows a crop from the cart to the shopkeeper, who names a price for up to 12 crates. Once before each market |
| `village:askPrice` | `{ "price": 80 }` | `null`. He agrees, offers more, or leaves. Name his own offer to take it |
| `village:cool` | `{ "crop": "corn", "crates": 4, "back": false }` | `null`, moves crates to the cold store, or back |
| `village:chooseWanted` | `{ "crop": "rice" }` | `null`, picks what the town wants at the market after the next one. Only for the mayor |
| `village:plantRow` | `{ "crop": "potato" }` | `null`, plants a row of the shared field. The first row decides the crop |
| `village:waterField` | `{}` | `null`, once between two markets |
| `village:harvestField` | `{}` | `null`, splits the ripe field between all who helped |
| `village:bringFood` | `{ "crop": "corn", "crates": 4 }` | `null`, brings crates from the store to the festival |
| `village:vote` | `{ "farm": "farmId" }` | `null`, votes for the best farm of the festival. It can be changed until the end |
| `village:buySeeds` | `{}` | `null`, buys a packet of giant seeds while the merchant is here |
| `village:wear` | `{ "title": "seer", "hat": "wizard" }` | `null`. Null is none |
| `village:collect` | `{}` | `null`, sells everything the animals have ready |

`FarmKey` is `{ "code", "farmId", "key" }`. Save it on the device: the server keeps only a hash of `key`, so a lost key cannot be recovered. For signed-in players `key` is null, because the farm belongs to their account.

Village codes have 5 letters and room codes have 4.

After every change, and whenever prices or weather may change (every 10 minutes), the server sends `village:state` with a `VillageSnapshot` to everyone who has the village open. It is `null` for a player who was sent away:

| Field | Notes |
| --- | --- |
| `serverTime` | ms since epoch, for the clock offset |
| `code`, `you` | village code and your farm id |
| `name`, `founder` | made-up name that other villages see, and the farm id of who made the village |
| `maxPlots` | most plots a farm can have |
| `weather` | the next 12 hours as `{ "kind", "from", "until" }`, current spell first. `kind` is `sunny`, `cloudy`, `rain`, `storm` or `heat` |
| `crops` | `id`, `name`, `level` (to plant it), `seedCost` (for you, now: beans never cost more than your coins), `price` (for your next crate, with the bonus of your house), `usualPrice` (on an ordinary day), `storeWorth` (all you have stored, sold at once), `crates` (per harvest on fresh soil), `pickings` (harvests per planting), `regrowMinutes` (between them), `growMinutes` (ordinary weather, with your tools), `growMinutesNow` (planted now, with the weather to come), `growth` (speed by kind of weather, 1 is ordinary) |
| `marketDay` | `opensAt` (ms, when all carts are sold), `wanted` (the crop with double demand), `demand` (crates of any other crop that sell at the usual price; grows with every farm that comes), `cartRoom`, `rumour` (null until 30 minutes before the market, see below), `last` (report or null), `guessPrize` (coins for a right guess), `special` (`{ "kind", "name", "text" }` when the next market has a rule of its own, or null), `nextSpecial` (the same with `opensAt`, from a day before it), `dealCrates` (crates that count as bringing a crop), `spyPrice` |
| `stories` | the last market days, newest first: `at`, `lines` (a few sentences) |
| `own` | what only you see: `coins`, `xp`, `levelXp` and `nextLevelXp` (where your level begins and ends), `store` (crates by crop), `storeRoom`, `cart` (crates by crop), `guess` (crop or null), `starterSeeds` (seeds that still cost half), `soil` (last crop of each plot), `orders`, `offers` (`{ "id", "from", "to", "crop", "crates", "price" }`, to you and from you), `deals` (`{ "id", "from", "to", "gives", "wants", "agreed" }`), `hints` (`{ "farm", "kind", "crop" }`, where `kind` is `some`, `none` or `empty`), `spiedOn` (times that somebody looked at your cart), `haggle` (`{ "crop", "crates", "offer", "asked", "state", "usual" }` or null; `state` is `open`, `agreed` or `gone`), `cold` (crates in the cold store), `giantSeeds`, `nextWanted` (what you picked as the mayor), `badges`, `title`, `hats` |
| `farms` | `id`, `name`, `online`, `level`, `coming` (has something on the cart), `weekEarned` (coins from this week's market days), `trophies` (weeks won), `seasonEarned`, `crowns` (seasons won), `title`, `hat`, `badges` (names), `kept` and `broken` (promises), `watered` (by you, since the last market), `plots`, `landPrice` (null at full size), `estate` |
| `dealsDone` | how the deals of the last market ended: `at`, `vows` (`{ "farm", "to", "kind", "crop", "kept" }`), or null. Everybody sees it |
| `coldStore`, `hats` | `room` and `rent` (coins for each crate and day); `id` and `name` of every hat |
| `jobs` | farm ids of this week's `mayor` and `watcher`. Null, like `field` and `festival`, for somebody alone |
| `field` | the shared field: `crop` (null when empty), `plantedAt`, `readyAt`, `sowingEndsAt`, `rows`, `mostRows`, `yours` (rows you may still plant), `watered` (by you), `shares` (crates by farm) |
| `festival` | `startsAt`, `endsAt`, `isOn`, `got` and `wants` (crates of food), `stage` of `stages` (decoration), `vote` (yours), `prize`, `feastPrize`, `last` (`winners`, `votes`, or null) |
| `merchant` | null unless he is here: `leavesAt`, `crop`, `price`, `seeds`, `times` (more crates from a giant plant), `left`, `bought` |
| `lines`, `messages` | what a farmer can say (`id`, `text`), and the last 20 things said (`id`, `farm`, `text`, `at`), oldest first |
| `ranking` | `endsAt` (weeks end on Sunday at midnight UTC), `champion` (`{ "farm", "earned" }` of the last week, or null) |
| `season` | `id` (`spring`, `summer`, `autumn`, `winter`), `name`, `endsAt` (after 4 weeks), `crops` (these grow 25% faster), `prize`, `champion` (as in `ranking`) |
| `contest` | this week against another village: `rival` (its name, or null while there is none), `ours`, `theirs` (average coins of a farm), `prize` (for every farm of the winner), `last` (`rival`, `ours`, `theirs`, or null). Null for a village without friends or with one farm |
| `townOrder` | `crop`, `crates`, `got`, `mine` (what you brought; the rest is secret), `pays` (for each crate), `bonus` (more for each if all come in time), `endsAt` (every 2 days) |
| `goal` | `project` (`bridge`, `fountain`, `garden`, `statue`, then always `feast`), `name`, `number` (reached before), `wants` (`crop`, `crates`, `got`), `helpers` (crates by farm), `pays` and `xp` (for every farm) |
| `shop` | `upgrades`: `id`, `name`, `levels` (`name`, `price`, `perk`). `animals`: `kind`, `name`, `price`, `refund`, `product`, `productPrice`, `minutes` |

`estate` is `{ "house", "tools", "barn", "animals" }`. The first three are levels, where 0 is nothing built, and the next level to buy is `levels[level]`. An animal is `{ "kind", "since", "readyAt" }`.

An order is `{ "id", "customer", "wants": [{ "crop", "crates" }], "pays", "xp", "from" }`. It can only be filled after `from`.

A rumour is `{ "kind": "lots" or "some", "crop" }`, or `{ "kind": "quiet" }` when nobody has packed a cart. It is drawn once, from the carts as they are 30 minutes before the market, and one in five names the wrong crop. A village with one farm has none.

A market day report is `{ "day", "wanted", "crops": [{ "crop", "crates", "price", "usualPrice" }], "farms": [{ "id", "name", "cart", "earned", "guessed", "fixed" }], "arrivals": [{ "farm", "prices" }] }`. `guessed` is `{ "crop", "right" }`, or missing. `fixed` is `{ "crop", "crates", "pays" }` for what the shopkeeper had bought, or missing. `arrivals` has the carts in the order to show them, best sale last, with the prices after each one. Only then does everyone see what the others brought. A market day that nobody came to leaves the last report in place.

A plot is `null` when bare, otherwise `{ "crop", "plantedAt", "readyAt", "crates", "picked", "giant" }`, with times in ms. `picked` counts earlier harvests of a plant that bears again. Crops are secret: a neighbour's plot only says `"crop": "covered"`. No event is sent when a crop ripens: compare `readyAt` with the server's clock. `readyAt` already includes the weather until then, so it never moves.

How the village economy works (`crops.ts`, `market.ts`, `marketDay.ts`, `orders.ts`, `level.ts`):

- **Soil.** A plot gives 4 crates. The same crop twice in a row gives 3, and any other crop after beans gives 5.
- **Market.** Every crate sold lowers the price of the next one, for the whole village, down to 40%. Half of what is unsold is eaten every 2 hours. Demand also drifts between 80% and 135% over the day. Prices only move every 10 minutes or with a sale.
- **Market day.** Every 4 hours, counted from 00:00 UTC, all carts are sold at once. The price of a crop is its usual price × (demand ÷ crates brought by everyone)², between 15% and 250%. Demand is 8 crates and 5 more for each cart, and double for the wanted crop. So twice as many crates as the town needs bring a quarter of the price. This does not move the everyday market.
- **Orders.** Three customers at a time ask for crops you can grow and pay 40% above the usual price. A new one comes 20 minutes after the last has left.
- **Levels.** Harvests and orders give experience. Each crop opens at its own level.

## Market Crash (`gameId: "farming"`)

### Config (`room:config`)

| Key | Default | Range |
| --- | --- | --- |
| `seasons` | 10 | 3 to 20 |
| `talkSeconds` | 20 | 0 to 120 (0 skips talk) |
| `plantSeconds` | 40 | 10 to 180 |
| `harvestSeconds` | 15 | 5 to 60 |

### Phases

Each season runs `talk` (timed, chat open) → `plant` (secret, send a move) → `harvest` (timed, results shown). After the last season the phase is `end`.

### Move (`game:move` in the `plant` phase)

```json
{ "move": { "plant": { "carrot": 2, "rice": 1 }, "buyLand": 0 } }
```

- `plant`: plots per crop. Crop ids: `beans`, `carrot`, `rice`, `tomato`, `chili`, `pumpkin`. Whole numbers, total at most your `plots`.
- `buyLand`: extra plots to buy now, ready next season. A farm has at most `maxPlots` plots.
- Total seed cost plus land cost must be at most your `money`. The server re-checks everything and rejects bad moves through the ack.
- You can send a new move to replace the old one until the phase ends.

### `game` view (`FarmingView`)

```json
{
  "season": 1, "seasons": 10, "stage": "plant",
  "crops": [{ "id": "carrot", "name": "Carrot", "emoji": "🥕", "seedCost": 10, "basePrice": 24 }],
  "forecast": { "kind": "export", "crop": "rice", "title": "…", "description": "…", "priceFactor": 1.5 },
  "standings": [{ "playerId": "p1", "name": "Udith", "money": 100, "plots": 3, "netWorth": 160 }],
  "history": [ HarvestReport, … ],
  "me": { "money": 100, "plots": 3, "landPrice": 70, "maxPlots": 12, "landValue": 20 }
}
```

- `stage`: `talk`, `plant`, `harvest` or `end`.
- `forecast.kind`: `festival`, `export`, `drought`, `pests`, `bumper`, `calm`, `storm`. `crop` is missing when it affects every crop. `priceFactor` and `yieldFactor` are optional multipliers.
- `history`: most recent harvest first. A `HarvestReport` is `{ season, prices: { cropId: int }, supply: { cropId: int }, forecast, surprise (event or null), farmers: [{ playerId, plant, landBought, seedCost, landCost, revenue, profit, grant }] }`. Everyone's plantings become public at harvest, which is how bluffs get caught.
- `me` is null for spectators.

All money and plot numbers are whole numbers. Event factors are decimals.

## Accounts and friends (`account:*`, `friends:*`)

An account holds all farms of a player, so they can be opened from any device. The source of truth is `packages/village/src/account.ts` and `friends.ts`, mirrored in `AccountProtocol.cs`.

| Event | Payload | Ack `data` |
| --- | --- | --- |
| `account:signUp` | `{ "login": "ann", "password": "…", "keys": ["…"] }` | `Session`. `keys` are the farm keys on this device, the player's own farm first |
| `account:signIn` | the same | `Session` |
| `account:resume` | `{ "token": "…" }` | `null`. Send it after every connect, before `village:open` |
| `account:password` | `{ "old": "…", "password": "…" }` | `null`, signs out all other devices |
| `account:recover` | `{ "login": "ann", "code": "…", "password": "…", "keys": ["…"] }` | `Session`. Sets a new password with the recovery code, which is replaced by a new one, and signs out all other devices |
| `account:newCode` | `{ "password": "…" }` | the new recovery code. The old one stops working |
| `account:signOut` | `{}` | `null`, makes this device's token useless |
| `friends:ask` | `{ "login": "bob" }` | `null`. If they asked first, you are friends at once |
| `friends:answer` | `{ "login": "bob", "accept": true }` | `null` |
| `friends:remove` | `{ "login": "bob" }` | `null`, ends a friendship or takes back a request |
| `friends:block` | `{ "login": "bob" }` | `null`, ends the friendship and refuses requests and invites from them. They are not told |
| `friends:unblock` | `{ "login": "bob" }` | `null` |
| `friends:invite` | `{ "login": "bob" }` | `null`, invites a friend to the village that is open. It must be one made with `friends` |
| `friends:answerInvite` | `{ "code": "MXRHZ", "accept": true, "name": "Bob" }` | `FarmKey` of the new farm, or `null` after turning it down |

`Session` is `{ "login", "token", "claimed", "recoveryCode" }`. Save the token. `recoveryCode` is only sent when it is new, so show it to the player once. `claimed` lists the keys whose farms moved into the account: forget those, and keep the others. A farm stays behind when the account has its own farm already, or lives in the same village.

After every change the server sends `account:state` to all devices of the player. It is `null` when this device was signed out, and otherwise a `PlayerSnapshot`:

| Field | Notes |
| --- | --- |
| `login` | Friends find each other by it |
| `farms` | `[{ "farmId", "code", "friends", "farmers" }]`. `friends` is false for the player's own farm |
| `friends` | `[{ "login", "online", "status" }]`. `status` is `friend`, `asked` (you asked them) or `asks` (they asked you) |
| `invites` | `[{ "code", "from", "farmers" }]` |
| `blocked` | logins |
| `hasRecoveryCode` | false for accounts from before there were recovery codes |

Logins have 3 to 20 letters, digits or `_`, in any case. Passwords have 8 to 72 characters and only a salted scrypt hash is saved. After 5 wrong tries for a login, or 30 tries in all, an address has to wait 15 minutes. A player can send 30 friend requests in that time.
