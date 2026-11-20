# Game stores (Steam and GOG)

The collection needs Fallout 4 **1.10.163**. Steam's current game is newer, so the installer downgrades it. GOG's game is 1.10.163 and
was never updated. This page is the framework for supporting both. Only Steam has been run against a real install.

## What is built

- `GameStore` (`src/Core/GameStore.cs`): Unknown, Steam, Gog, Bethesda.
- `GameStoreInfo`: per-store facts in one place: the MO2 `game_edition` value, and the root files copied into the Stock Game folder.
  Every store uses Steam's values for now.
- `GameLocator` (`src/Core/GameLocator.cs`): `FindAll` lists every install it can find (Steam libraries, the GOG registry entry, the
  Bethesda launcher), Steam first. `Classify` names the store of a folder the person picked. Both run through `IGameEnvironment`, so
  tests use fake folders and registry values.
- Setup page: a line under the game folder box names the store and game version. A drop-down appears when more than one install is found.
- The install log has a `game store:` line, the Stock Game copy logs every root `.exe`/`.dll` it leaves out, and the report has a
  `Game store:` line.

Steam installs behave exactly as before.

## Unverified (needs a real GOG install)

1. **GOG markers.** `Classify` treats `goggame-1998527297.info`, `Galaxy64.dll`/`GalaxyPeer64.dll` and a "GOG Games" folder name as GOG.
   These are what GOG's installer is believed to leave. Not checked.
2. **MO2 `game_edition`.** Written as `Steam` for every store. MO2's Fallout 4 plugin may want `GOG` for a GOG install. Change the row in
   `GameStoreInfo.Mo2GameEdition` once tested.
3. **Root file whitelist.** A GOG game root may hold files that aren't on the Steam list, and the Stock Game copy would leave them out.
   The first GOG run's `left out ... root exe/dll file(s)` log line shows what to add in `GameStoreInfo.RootFiles`.
4. **F4SE launch.** Reports say F4SE under MO2 on GOG needs `f4se_steam_loader.dll` removed or "run without Steam". Not checked with the
   F4SE version the collection ships (0.6.23).
5. **Downgrader.** GOG is already 1.10.163, so the downgrade is skipped by the version check. Its `steam_api64.dll` target would log
   "not found, skipped" if it ever ran.
6. **Collection side.** Nothing in the collection JSON ties a list to a store. Whether Nexus or Vortex will mark one is not known.
   The collection has three mods with "GOG" in the name (Blood Fixes, Dried Blood, Unique Holotapes); what they are for hasn't been checked.

## Not built

Per-store behaviour beyond the table above, GOG-specific launch handling, Epic (no rollback exists there), and a store field in the
install record.
