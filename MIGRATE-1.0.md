# StackIT — Valheim 1.0.7 migration

> **Verified 2026-09-11 on Valheim 1.0.12 (client build 25253764 / dedicated server build 25253791, network
> version 40) - StackIT 0.2.2, no change.** The 1.0.7 -> 1.0.12 delta (37 types, 55 body changes, 5 methods
> added, 1 removed, 6 fields added, 1 removed, 1 const changed; `MigrationStation/diffs/{client,server}_assembly_valheim_1.0.7_to_1.0.12.md`
> + `.ildiff.txt`, and the decompile diff `assembly_valheim_SERVER.decompiled.cs.diff`) was walked member by
> member against every Harmony target, reflection lookup, direct call and vanilla-logic dependency in this
> mod and in the `libs-Tools/ServerSync.cs` it compiles in. Nothing this mod touches was added, removed,
> re-signed or re-shaped; assembly_utils / assembly_guiutils are IL-identical. **No source change, no
> rebuild, no version bump**: the 0.2.2 DLL shipped for 1.0.7 (md5 `fd764d51f07cd6f9085c34c39cc5e711`,
> identical in `bin/Release/net48/`, `HexiumDist/plugins/`, `HexiumDist/StackIT-v0.2.2-hexium.zip` and the
> testbed profile) is the DLL that was refchecked and booted on 1.0.12.
>
> **Evidence.**
> - refcheck against the real 1.0.12 client Managed: `RESULT: OK` (1205 references, 19 Harmony targets) -
>   `scratchpad/refcheck-1012/final-StackIT-StackIT-client.txt`; against the 1.0.12 server Managed:
>   `RESULT: OK` (same counts) - `.../final-StackIT-StackIT-server.txt`.
> - Boot on the 1.0.12 dedicated server, profile `~/valheim-testbed/profiles/final-StackIT`: **BOOTED after
>   22 s** - `scratchpad/boot-1012/final-StackIT.txt`. `Loading [StackIT 0.2.2]`, `StackIT v0.2.2 loaded
>   successfully.`, `Registered 'wubarrk.stackit ConfigSync' RPC - waiting for incoming connections`,
>   `Valheim version: l-1.0.12 (network version 40)`; no Harmony / MissingMethod / MissingField / TypeLoad /
>   "Could not find method" line. `BepInEx/LogOutput.log` is line-for-line identical to the 1.0.7 run kept
>   in `~/valheim-testbed/profiles/final-StackIT/logs-1.0.7-run/LogOutput.log` (same plugin lines;
>   `server-console.log` differs only in the version banner and timestamps).
>
> **Touchpoints against the 1.0.12 delta** (decompile lines are `libs-Tools/1.0/DECOMPILED/assembly_valheim.decompiled.cs`
> unless marked SERVER):
>
> | Where | Touchpoint | 1.0.12 delta | Verdict |
> |---|---|---|---|
> | `Patches.cs:9` | postfix `ObjectDB.Awake` (by name) | `ObjectDB` not among the 37 changed types; `private void Awake()` at 104110 | unaffected |
> | `Patches.cs:16` | postfix `ObjectDB.CopyOtherDB` (by name) | `public void CopyOtherDB(ObjectDB other)` at 104116, unchanged | unaffected |
> | `Patches.cs:23` | postfix `ZNetScene.Awake` (by name) | `ZNetScene` not changed; `Awake` at 82170 | unaffected |
> | `Patches.cs:32` | postfix `Player.GetMaxCarryWeight` | `Player`'s only changes are `HaveRequirementItems` (discover no longer skips the upgrader mismatch) and `TryPlacePiece` (ldsfld -> `get_s_bypassCheatChecks`); body at 14447-14452 is still `m_maxCarryWeight` -> `SEMan.ModifyMaxCarryWeight` -> `* Game.m_carryWeightRate` | unaffected |
> | `Patches.cs:45` | prefix `Player.AutoPickup`, writes `m_autoPickupRange` | `AutoPickup(float dt)` at 11156, field at 9580, both unchanged | unaffected |
> | `Patches.cs:58` | postfix `Pickable.GetHoverText` | `Pickable` (70906) not changed | unaffected |
> | `Patches.cs:65` | prefix `Pickable.Interact(Humanoid character, bool repeat, bool alt)`, args `character`/`repeat` | 71082, names unchanged | unaffected |
> | `ItemManager.cs:29,36,62-76` | `ObjectDB.m_items` (104086), `ZNetScene.m_prefabs` (82150), `ItemDrop.m_itemData`, `SharedData.m_maxStackSize` (69102) / `m_weight` / `m_itemType` (69091) / `m_name` | the 6 added fields live on `AchievementUnlockPopup`, `CookingStation`, `GrapplingPoint`, `Inventory`, `RuneStone`; the 1 removed is `PlayerProfile.s_bypassCheatChecks` | unaffected |
> | `ItemCategories.cs:47-91` | `ItemDrop.ItemData.ItemType` switch (enum 69001-69027, `Trinket = 24` still last) | the only constant change in the delta is `Version.c_networkVersion` 39 -> 40 | unaffected |
> | `PickupManager.cs:33,45,80,181,188,190-191,210` | `Player.m_localPlayer`, `Pickable.GetPicked` (71197) / `GetEnabled` (70978) / `m_tarPreventsPicking` (70944) / `m_itemPrefab` (70912), `Floating.IsInTar` (128104), `Character.Message(...)` (3952/14803, still 5 params with defaults) | none in the delta | unaffected |
> | `PickupManager.cs:38,85,107,112,198,211` | `ZInput.GetKey` / `IsGamepadActive`, `Utils.GetPrefabName` (assembly_utils), `Localization.instance.Localize` (assembly_guiutils) | both assemblies IL-identical | unaffected |
> | vanilla logic the stack multiplier relies on | `Inventory.AddItem` / `FindFreeStackItem` stacking by `m_maxStackSize` (SERVER 67787 / 68222) | `AddItem`'s only IL change is `ldsfld PlayerProfile::s_bypassCheatChecks` -> `call get_s_bypassCheatChecks()` (ildiff 318-326); `FindFreeStackItem` unchanged | unaffected |
> | `ServerSync.cs:236,245,307,558,1330,1366` | prefix `ZRpc.HandlePackage`; postfix `ZNet.Awake`; prefix+postfix `ZNet.OnNewConnection`; postfix `ZNet.Shutdown`; prefix `ZNet.Disconnect` | none in the delta (`ZNet`'s 5 changes are `OpenServer`, `SendPeerInfo`, `RPC_PeerInfo`, `ListContainsId`, `DelayThenRegisterCoroutine`) | unaffected |
> | `ServerSync.cs:753-892,1305` | prefix (Priority.First) + postfix `ZNet.RPC_PeerInfo`, and the VersionCheck prefix | body-changed only by the network-version literal 39 -> 40 in three places (ildiff 794-816; SERVER 79774); the patches wrap the call and never read the body, and the buffering-socket replay does not depend on the literal | unaffected |
> | `ServerSync.cs:1379` | postfix `FejdStartup.ShowConnectError` | `FejdStartup` changes are `Awake` / `SetupGui` / `JoinServer` (literal only) | unaffected |
> | `ServerSync.cs:264-290,349-351,886-888` | `AccessTools.DeclaredMethod(typeof(ZNet), "ListContainsId")` + `m_adminList` for the "lockexempt" (admin may edit a locked config) decision | body-changed (SERVER 80159-80173): `flag = list.Contains(filtered)` -> `flag \|= list.Contains(filtered)`, so an admin-list entry matches in both the filtered and the unfiltered ID spelling instead of only the filtered one | **behaviour-changed, no adaptation**: strictly widens who is lock-exempt, in lockstep with vanilla `ZNet.IsAdmin`; the reflection call exists precisely to inherit vanilla's rule |
> | `ServerSync.cs:819,847,870,713,817,821,846,849,824,1254,1335,1339` | reflection: `ZNet.GetPeer(ZRpc)`, `ZNet.m_connectionStatus`, `ZRoutedRpc.m_peers`, `ZRpc.m_socket` / `m_functions`, `ZNetPeer.m_socket`, `ZPlayFabSocket.m_remotePlayerId`, `RpcMethod.m_action` | none in the delta | unaffected |
> | `ServerSync.cs:756` | `BufferingSocket : ZPlayFabSocket, ISocket` | neither type in the delta; no game interface changed in 1.0.12 | unaffected |
> | `ServerSync.cs:948,964` | prefixes on `ConfigEntryBase.GetSerializedValue` / `SetSerializedValue` | BepInEx, not the game | n/a |
>
> Not present in this mod (greps over `*.cs` excluding bin/obj, and over `ServerSync.cs`): no transpiler;
> no `Terminal.ConsoleCommand` (the hideBehindDevCommands gating change and the new
> `yesiuseddevcommandsbutiwantmyachievementsanyway` command do not apply); no `Version.*` /
> `c_networkVersion` / `GetVersionString` (only the mod's own `ModVersion` string is compared, through
> ServerSync's `CurrentVersion` / `MinimumRequiredVersion`); no `PlayerProfile.s_bypassCheatChecks`, no
> `m_cheated`; no `ItemDrop.SaveToZDO` / item-stand / container / `ZDOMan` conversion code; no
> `CookingStation` / `Smelter` / `Fermenter`; no `UpdateGroundContact` / `m_onLand`; no `TerrainComp` /
> `TerrainOp`; no `Attack`, `Destructible`, `DropOnDestroyed`, `MineRock`, `ItemSets`, `Achievements`,
> `GrapplingPoint`, `RuneStone`, `PresentManager`, `ZoneSystem`. The three break classes the 2026-09-09
> reports missed do not apply: the mod implements no game interface (only `BaseUnityPlugin`; ServerSync's
> `ISocket` is unchanged), the delta contains no signature change at all (the 5 added methods are private
> and the 1 removed member is the field replaced by a same-named property), and no constructor changed
> shape (only the parameterless `CookingStation` / `PresentManager` `.ctor` bodies changed, for new field
> initialisers).
>
> **Open.** Nothing. Real client playtest on 1.0.12 still outstanding, as for every roster mod.

> **Applied 2026-09-09 - StackIT 0.2.2.** No source change was needed. Every Harmony target and every
> game member the mod touches was checked against `libs-Tools/1.0/DECOMPILED/assembly_valheim.decompiled.cs`
> (client 1.0.7, build 25185596, network 39) and `assembly_valheim_SERVER.decompiled.cs` (dedicated server
> build 25185644); all of it is unchanged on 1.0.7 (table below). Rebuilt against the 1.0.7 refs in
> `libs-Tools` on BepInEx 5.4.2350. Version bumped 0.2.1 -> 0.2.2 in lockstep (`StackIT.csproj`,
> `Plugin.cs` `ModVersion`, `HexiumDist/manifest.json`, README badge and its "everyone needs" line -
> `MinimumRequiredVersion` follows `ModVersion`, so the sync floor moves with it), CHANGELOG entry added,
> and the manifest dependency moved to `denikson-BepInExPack_Valheim-5.4.2350` (the 1.0 pack).
>
> **Evidence.**
> - Build: `dotnet build StackIT.csproj -c Release --no-incremental` -> **0 errors** (40 pre-existing
>   CS8632 nullable-annotation warnings, all from the shared `libs-Tools/ServerSync.cs`; not 1.0-related).
> - refcheck (Mono.Cecil, exact-signature): CLIENT `RESULT: OK` (1205 references, 19 Harmony targets);
>   SERVER `RESULT: OK` (1205 references, 19 Harmony targets).
> - Boot-check on the real 1.0.7 Linux dedicated server, profile `~/valheim-testbed/profiles/stackit`,
>   port 2621: **BOOTED after 25 s**. Key lines: `[Info : BepInEx] Loading [StackIT 0.2.2]`,
>   `[Info : StackIT] StackIT v0.2.2 loaded successfully.`, `Registered 'wubarrk.stackit ConfigSync' RPC`.
>   No Harmony / MissingMethod / MissingField / TypeLoad lines; the only errors are vanilla's headless
>   "Could not find video decode shader pass" noise. Logs:
>   `~/valheim-testbed/profiles/stackit/BepInEx/LogOutput.log` and `.../profiles/stackit/server-console.log`.
> - Off-game tests: none exist in this repo.
>
> **Deviations / notes.** `StackIT.csproj` has no post-build staging step at all (the sibling projects copy
> the DLL into `HexiumDist/plugins` with an MSBuild `Copy` target), so the 0.2.2 DLL was copied there by
> hand. Consider adding the same `PostBuild` target `TortalPortal.csproj` uses. `MinimumRequiredVersion`
> rising to 0.2.2 is the project's standing rule, not a new decision.
>
> **Open.** Nothing.

## Audit table (every Harmony target and engine member, checked 2026-09-09)

| Where | Target / member | 1.0.7 status |
|---|---|---|
| `Patches.cs` | `ObjectDB.Awake` (private, by name) | present, unchanged |
| `Patches.cs` | `ObjectDB.CopyOtherDB(ObjectDB other)` | present, unchanged |
| `Patches.cs` | `ZNetScene.Awake` (private, by name) | present, unchanged |
| `Patches.cs` | `Player.GetMaxCarryWeight() -> float` | present; body is `m_maxCarryWeight` -> `SEMan.ModifyMaxCarryWeight` -> `* Game.m_carryWeightRate`, postfix still adds on top |
| `Patches.cs` | `Player.AutoPickup(float dt)` (private, by name) | present, unchanged |
| `Patches.cs` | `Player.m_autoPickupRange` (public float = 2f) | present, unchanged |
| `Patches.cs` | `Pickable.GetHoverText()` | present, unchanged |
| `Patches.cs` | `Pickable.Interact(Humanoid character, bool repeat, bool alt)` - patch args `character`, `repeat` | present; parameter names match |
| `ItemManager.cs` | `ObjectDB.m_items`, `ZNetScene.m_prefabs` (`List<GameObject>`) | present, unchanged |
| `ItemManager.cs` | `ItemDrop.m_itemData`, `ItemData.m_shared`, `SharedData.m_maxStackSize` / `m_weight` / `m_itemType` / `m_name` | present, unchanged |
| `ItemCategories.cs` | `ItemDrop.ItemData.ItemType` - all 22 cases used, incl. `AmmoNonEquipable` (23), `TwoHandedWeaponLeft` (22), `Trinket` (24) | all present; `Trinket` is the 1.0 slot and was already mapped to Armor |
| `PickupManager.cs` | `Pickable.GetPicked()`, `Pickable.GetEnabled` (property `=> m_enabled`), `m_tarPreventsPicking`, `m_itemPrefab` | present, unchanged |
| `PickupManager.cs` | `Floating.IsInTar()` | present, unchanged |
| `PickupManager.cs` | `Player.m_localPlayer`; `Character.Message(MessageHud.MessageType, string, int = 0, Sprite = null, bool log = false)` | present; the 2-arg call binds to the 5-param method (refcheck OK) |
| `PickupManager.cs` | `ZInput.GetKey(KeyCode, bool logWarning = true)`, `ZInput.IsGamepadActive()` (assembly_utils) | present, unchanged |
| `PickupManager.cs` | `Localization.instance.Localize(string)` (assembly_guiutils) | present, unchanged |
| `PickupManager.cs` | `Utils.GetPrefabName(GameObject)` (assembly_utils) | present, unchanged |
| `PickupManager.cs` | `MessageHud.MessageType.TopLeft` | present |
| `ConfigManager.cs` | `ServerSync.cs` (shared, compiled in from `libs-Tools`) | compile-time bindings resolve on both client and server (refcheck); ServerSync was not edited |

Catalogue items that do **not** apply to this mod: no sector API, no `Vector2i`/`Vector2s`, no
`VisEquipment` / `ItemStand`, no `Inventory.Load` patch, no save paths, no `Version.*`, no `Minimap`,
no `PlacePiece` / `SetCreator` / `IsTeleportable`, no `Terminal.ConsoleCommand`, no `ItemDrop.SaveToZDO` /
`GetTooltip`.
