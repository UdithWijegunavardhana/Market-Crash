# Unity client (Market Crash)

The game client is a Unity project. It only renders and sends actions. All game rules run on the NestJS server in `apps/server`, so the client cannot cheat and never needs its own copy of the rules.

```
unity/
  Assets/
    Lobby.unity            The game scene: Party (PartyClient), UI (all screens) and World (the 3D village)
    MarketCrash/
      Scripts/
        Net/
          Protocol.cs        Event names and snapshot types (mirror of packages/engine/src/protocol.ts)
          PartyClient.cs     Socket.IO connection, actions, auto-resume, server clock offset
          PartyClient.Village.cs, PartyClient.Account.cs, VillageProtocol.cs, TogetherProtocol.cs, MarketLifeProtocol.cs, AccountProtocol.cs   The same for saved farms, accounts and friends (mirror of packages/village)
        Games/
          Farming/
            FarmingModels.cs   Market Crash view, move and config types (mirror of packages/farming)
            FarmingDebugGUI.cs No-art IMGUI screen that plays a whole game, for testing
        Audio/
          SoundPlayer.cs, SoundBank.cs   Plays short effects by name
          Soundscape.cs        Music and nature: birds, crickets, rain and wind
        UI/
          RoomScreen.cs        Base class: shows, hides and redraws a screen from RoomSnapshot
          HomeScreen.cs, LobbyScreen.cs, GameScreen.cs, ResultsScreen.cs
          VillageScreen.cs     The saved farm: status, tabs and visits to neighbours
          VillageTab.cs        Base class of its tabs: SeedTab, MarketTab, OrdersTab and ShopTab
          AccountPanel.cs      Create an account or sign in, on the home screen
          FriendsPanel.cs, InviteCard.cs   Friends list, and a friend's invite, on the home screen
          TogetherPanel.cs     Pages in three groups (base: TogetherPage)
                               The blue button: TalkPage, DealsPage, TradePage, RankingPage and InvitePage
                               The green button: ShopPage, GoalPage, TownPage, FieldPage, FairPage and MerchantPage
                               Your level: ProfilePage
          ShopTalk.cs          What the shopkeeper says, on his page and on the square
          RumourChip.cs, VillageNews.cs   What people say about the carts, and what the others just did
          ReminderPlan.cs, Reminders.cs   Notifications for ripe crops and the market, on phones only
          MarketChip.cs, MarketPanel.cs   Next market day, and your guess for it
          MarketReport.cs, MarketReveal.cs, MarketVerdict.cs   The last market day: cart by cart, price by price, then its story
          TapSounds.cs         A click for every button
          WeatherChip.cs       The weather now. Tap it for the forecast (Forecast.cs, ChipPanel.cs)
          StoreChip.cs, ColdStorePart.cs   How full your store is. Tap it to see what is inside, and the cold store
          SpecialChip.cs       A market with a rule of its own
          PickTiles.cs         Row of tiles to pick from: seeds, and things in the shop
          DragScroll.cs, CoinFlight.cs   Drag tile rows with the mouse, coins that fly to your purse
          UiWarmUp.cs          Works around a Unity startup race that scrambled the UI
          TalkPanel.cs, PlantPanel.cs, HarvestPanel.cs   One per stage, inside GameScreen
        World/
          WorldDirector.cs     Turns each RoomSnapshot into a scene: farmers, crops, camera, time of day
          VillageDirector.cs   Does the same for each VillageSnapshot
          MarketGoods.cs, MarketCarts.cs   Crates on the square on a market day, and the carts that bring them
          TownLife.cs, SharedField.cs   Shopkeeper, travelling merchant, the field of everyone and the festival
          Seasons.cs           Blossoms, orange leaves and snow
          Projects.cs          What the village built together, and its building site
          AnimalCalls.cs       Hens, sheep and cows that make themselves heard
          EstateView.cs, FarmAnimal.cs   House, barn, tools and animals of a farm
          Weather.cs           Light, wind, rain and lightning for each kind of weather
          NightLights.cs       Lanterns and fireflies after dark
          WildLife.cs          Butterflies, and puffs of soil and leaves when you work
          PlantGrowth.cs       Grows one plant through its stages, from seedling to ripe
          FrameRate.cs         Caps the game at 60 FPS to save battery
          Village.cs, Farm.cs, PlotView.cs, Farmer.cs, CropCatalog.cs
          WorldTaps.cs         Tap a plot to plant the picked seed, tap a farmer to say hello
          CameraGestures.cs    Drag to rotate, pinch or scroll to zoom, twist to turn
          CameraRig.cs, Daylight.cs, NameTags.cs, Mover.cs
      UI/                    UI Toolkit layouts (.uxml), styles (.uss), Icons/, Fonts/ and PanelSettings
      Editor/
        ProjectSetup.cs      "Market Crash" menu: scene setup, Mac, Android and iOS builds
        IosPermissions.cs, IosServerAddress.cs   Add the local network text and this computer's address to iOS builds
        VillageBuilder.cs    Builds the World object (SceneryBuilder, PlantBuilder, LifeBuilder, TownBuilder, SeasonBuilder, NightBuilder, WeatherBuilder, EstateBuilder, PrefabFactory, MeshFactory and ArtImport help it)
        VillageMap.cs        Where farms, roads, buildings and ponds are. Change the layout here
        CartBuilder.cs       Handcarts for the market
        GoodsBuilder.cs, AudioBuilder.cs, NatureSounds.cs   Market crates, and the sounds made in code
        IconBuilder.cs       Takes the pictures in UI/Icons/ from the game's own models
      Shaders/               Foliage: leaves and grass that sway in the wind
      Art/                   Model packs (see Art/CREDITS.md) and Generated/ meshes and materials
      Audio/                 Music and effects (see Art/CREDITS.md), and Generated/ nature sounds
      Prefabs/               Crops and farmers, made by PrefabFactory
  README.md
```

Everything Unity generates (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, builds) is ignored by the root `.gitignore`. Do commit `Assets/`, `Packages/` and `ProjectSettings/`, including the `.meta` files.

## Choices

- **Unity 6000.7.1f1** (Unity 6.7), the version in `ProjectSettings/ProjectVersion.txt`. Install exactly this editor with Unity Hub and add the **Android Build Support** and/or **iOS Build Support** modules.
- **URP (Universal Render Pipeline)**, not HDRP. HDRP does not run on phones. URP in Unity 6 still gets you a realistic look on mobile: PBR materials, baked lighting with light probes, the GPU Resident Drawer, post-processing (tonemapping, bloom, color grading), and shader-graph foliage with wind. If a PC version ever needs more, that can be a separate HDRP build later.
- **[SocketIOUnity](https://github.com/itisnajim/SocketIOUnity)** for networking. It wraps the `SocketIOClient` .NET library, speaks Socket.IO v4 like the server, and can run callbacks on Unity's main thread. It pulls in Unity's Newtonsoft JSON package, which the scripts here use.

## Set up the project

The project already contains the URP template files, `Packages/` and `ProjectSettings/`.

1. In Unity Hub, choose **Add > Add project from disk** and pick this `unity/` folder. Open it with Unity 6000.7.1f1. The first open rebuilds `Library/` and takes several minutes.
2. SocketIOUnity is declared in `Packages/manifest.json` (`com.itisnajim.socketiounity`), so it installs by itself on first open. This needs `git` on your PATH. To add it by hand instead, use **Window > Package Management > Package Manager > + > Install package from git URL** with `https://github.com/itisnajim/SocketIOUnity.git`. The menu bar is the macOS one at the top of the screen, not inside the Unity window.
3. The scripts should compile with no errors. The `NoSubscription` errors from `generators.ai.unity.com` come from Unity's AI Assistant package and are unrelated to the game.

To start a fresh URP project instead, create one from the **Universal 3D** template in a temporary folder, close Unity, copy its `Assets/`, `Packages/` and `ProjectSettings/` into this folder (merge, so `Assets/MarketCrash/` survives), re-add SocketIOUnity, and delete the temporary project.

## Play a test game against the server

1. Start the server from the repository root: `pnpm install && pnpm dev` (see the top-level README). It listens on port 3000.
2. In Unity, open `Assets/Lobby.unity`. It is already wired. If something is missing, run **Market Crash > Set Up Project**.
3. Press Play. Choose **Start my farm** for your own farm, or **Play with friends** for a village that others join with its code.

The server address can be changed in the settings on the home screen (the gear) and is remembered:

- Editor on the same computer: `http://localhost:3000` (the default)
- Android emulator: `http://10.0.2.2:3000` (the default on Android)
- Real phone on the same Wi-Fi: your computer's address, such as `http://192.168.1.20:3000`

`FarmingDebugGUI` still works for testing without the real UI. Add it next to PartyClient, and disable the `UI` object so the two do not overlap.

## The 3D village

**Market Crash > Rebuild Village** makes the whole `World` object, the prefabs and `Art/Generated/` again from code. It replaces them, so make lasting changes in `VillageBuilder.cs`, `SceneryBuilder.cs`, `PlantBuilder.cs` and `PrefabFactory.cs`, not by hand in the scene. Set Up Project leaves an existing village alone.

On a saved farm, morning, noon, evening and night follow the player's own clock. To look at another time of day, set **Fixed Hour** (0 to 23, or -1 for the clock) on the `VillageDirector` component of `World/Director`.

## The UI look

Colors, buttons, panels and pills are in `UI/Common.uss`; use its `--color-` tokens instead of new colors. Icons are pictures of 3D models: `UiElements.Icon("carrot")` in code, or the classes `icon icon--carrot` in a layout. To add one, add a subject in `IconBuilder.cs`, run **Market Crash > Rebuild Icons**, and add its class to `UI/Icons.uss`.

## Build for Mac

Choose **Market Crash > Build Mac**. The result is `Builds/MarketCrash.app`, a phone-shaped window that is handy for checking the game without a phone. Start the server first.

## Build for Android

Needs **Android Build Support** for this editor version, plus an Android SDK, NDK r27c and JDK 17. Set the paths in **Settings > External Tools** if you use your own instead of the ones Unity Hub installs.

1. Choose **Market Crash > Build Android (Development)**. The result is `Builds/MarketCrash.apk`.
2. Install it with `adb install -r Builds/MarketCrash.apk`.

## Build for iPhone

Needs a Mac with Xcode, and **iOS Build Support** for this editor version. In Xcode, sign in under **Settings > Accounts**; a free Apple ID is enough. On the iPhone, turn on **Settings > Privacy & Security > Developer Mode**.

1. Choose **Market Crash > Build iOS (Development)**. The result is an Xcode project in `Builds/iOS`.
2. Open `Builds/iOS/Unity-iPhone.xcodeproj`. Under **Signing & Capabilities** of the `Unity-iPhone` target, pick your team. If Apple says the bundle identifier is taken, change it to one of your own.
3. Connect the iPhone by cable, choose it at the top of the window and press **Run**. If iOS does not trust the developer, allow it in **Settings > General > VPN & Device Management**.
4. Allow local network access when iOS asks. The app starts with the Wi-Fi address of the computer that built it. If that address changes, build again or enter the new one under the gear on the home screen.

With a free Apple ID the app stops opening after 7 days. Run it from Xcode again to renew it.

## Play with several players

To play with several real players, build to phones (**File > Build Profiles**) or open a second editor with a tool such as Multiplayer Play Mode, all pointing at the same server.

## How the client works

- `PartyClient` is a single persistent component (`PartyClient.Instance`). UI code calls its async actions, such as `await PartyClient.Instance.SendMove(new PlantMove { ... })`. A refused action throws `ActionException` with a message you can show to the player.
- The server pushes a `RoomSnapshot` after every change. Subscribe to `StateChanged` and redraw from `Room`. Read the game part with `room.GameAs<FarmingView>()`.
- Never change game state locally. Send the action and render the next snapshot. The server checks every move.
- Countdowns: use `PartyClient.Instance.PhaseSecondsLeft`, which corrects for the difference between the phone's clock and the server's.
- Reconnects: the room code and seat token are saved in `PlayerPrefs`. After a dropped connection, or when the app comes back from the background, the client resumes the seat on its own. If the game was killed, it resumes on the next launch.
- Saved farms work the same way through `Village` and `VillageChanged`. The farm's key is kept in `PlayerPrefs`, one per server address, and is the only way back to that farm.

The full event contract is in [`docs/protocol.md`](../docs/protocol.md). When the server changes, update `Protocol.cs` and `FarmingModels.cs` to match.

## Building the real game on top

Suggested order:

1. **Flow and UI** with UI Toolkit (first version done): home, lobby, talk, plant, harvest and results. Drive every screen from `RoomSnapshot`. To add one, extend `RoomScreen` and add its layout to `Screens.uxml`.
2. **The farm scene** (first version done, with stylised low-poly art): one shared village, a plot grid per player, and a camera tour at harvest that reveals who planted what. Tap plots to plant them. Next: show the price crash in the world.
3. **Realistic art**, if wanted: photoscanned or PBR assets for terrain, fences, barns, tools and the six crops (beans, carrot, rice, tomato, chili, pumpkin), realistic humanoid farmers with Mecanim animations, baked lighting with a day/night or seasonal sky. Keep phone budgets in mind: LODs, texture compression (ASTC), and a target of 30 to 60 FPS on mid-range Android.
4. **Feel**: camera moves, harvest effects, market board, sound.

## Networking notes

- Plain `http://` is fine for local testing. Before release, put the server behind HTTPS and use an `https://` URL; the socket then uses secure WebSockets.
- If a phone can't connect over plain HTTP during testing, in **Player Settings > Other Settings** set **Allow downloads over HTTP** to **Always allowed** for development builds, and check the computer's firewall allows port 3000.
