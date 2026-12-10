# StackIT: design

Written 2026-12-10 from the store README (`README.src.md`) and the code, for the design check (`DESIGN-CHECK.tsv`). **Stale when:** a
setting is added, removed or changes meaning, or a rule below changes. Claims are copied from the README; none was softened.
StackIT is a server-and-client BepInEx mod: the server decides every stack size, weight, carry allowance and pickup setting, and every
client follows it. It never makes gear stack, and never writes to a save.

## 1. Stack sizes (README chapter I)

- D1.1 Stack Multiplier scales the vanilla stack of every item that already stacks (3 by default).
- D1.2 Max Stack Size is a ceiling applied last, to whatever the settings produce.
- D1.3 Single Items Stack Size gives items the game keeps at one each (keys, mead bases, feasts, the Dragon Egg, saddles) that size; 1 leaves them at one.
- D1.4 Per category (Materials, Consumables, Ammo, Trophies, Fish, Misc) each take their own multiplier; 0 follows the global one.
- D1.5 Per resource (Wood, Stone, Metal, Leather) split out of Materials; 0 follows the category, then the global one.
- D1.6 The most specific setting wins, in this order: Excluded Items, Stack Size Overrides, Single Items Stack Size, Stack Multiplier Overrides, resource, category, global.
- D1.7 Stack Size Overrides set an absolute size that ignores every multiplier.
- D1.8 Stack Multiplier Overrides scale the vanilla stack of one item.
- D1.9 Excluded Items stay at their vanilla stack size.
- D1.10 Sizes are always recomputed from the vanilla value, so turning a multiplier down brings stacks down, and applying twice gives the same answer.
- D1.11 Weapons, armour, tools, and anything with durability or styles never stack, and an override aimed at one is ignored with one log warning.
- D1.12 Every list accepts the prefab name or the shared name token, case-insensitively; entries of zero or less, NaN and infinity are ignored with a warning.
- D1.13 Every prefab name the Wood, Stone, Metal and Leather groups list exists in the game.

## 2. Weight (README chapter II)

- D2.1 Weight Multiplier scales the weight of every item (0.5 by default).
- D2.2 Per category (all nine, gear included) takes its own weight multiplier; 0 follows the global one.
- D2.3 Weight Reduction Bonus (%) takes a further percentage off every item, on top of the multiplier and category multiplier.
- D2.4 Minimum Item Weight is a floor so nothing rounds down to free; items that weigh nothing in vanilla stay weightless.
- D2.5 Weight Overrides and Excluded Items name an exact or vanilla weight, are exempt from the bonus and the floor.
- D2.6 Extra Carry Weight adds a flat allowance to every player's carry limit, through the call the encumbrance check and the inventory readout both use.

## 3. Items that already exist (new in 0.4.0; the README says "no restart")

- D3.1 A stack already held in the inventory follows a changed stack cap at once, with no relog.
- D3.2 A stack already held follows a changed weight, and the inventory's total weight and the carry readout follow with it.
- D3.3 Items in a chest, cart, ship or tombstone follow a change when the container is loaded.
- D3.4 Items lying on the ground follow a change.
- D3.5 A cap that goes down never deletes or trims a held stack, on a live change or when a character or container loads.
- D3.6 Typing a setting into a config window applies it once it settles, not once per keystroke, and logs no parse warning for text that is still half typed.

## 4. Harvest All and pickup (README chapter III)

- D4.1 Holding the modifier (Shift) and pressing Use on a plant picks every pickable within the radius.
- D4.2 Plain Use does exactly what vanilla does.
- D4.3 Harvest All Max Count caps one harvest, nearest first, and the player is told when the cap was hit.
- D4.4 Harvest All Same Type Only takes only plants that drop the picked item.
- D4.5 Harvest All Excluded Items keep named plants out of every harvest; plants in tar, picked or out of season are skipped quietly.
- D4.6 A harvest does not recurse (the plants it picks do not each start a harvest).
- D4.7 The hover text shows "[Shift + E] Harvest all", follows the key, and is hidden on a gamepad and when Harvest All is off.
- D4.8 Auto Pickup Range sets the radius loose items are pulled in from (2 is vanilla, up to 64); nothing is pulled in while out of slots or over the carry limit.

## 5. Multiplayer and sync (hard rules 3 and 4)

- D5.1 Every setting except the Harvest All Modifier and Verbose Logging is server-synced, pushed on connect and again whenever an admin changes one.
- D5.2 Lock Configuration (on by default): only an admin's change reaches the server.
  <!-- 2026-12-10: the page no longer says the lock "stops a player editing their own copy" (owner's verdict on the review page: "just remove it"); a forced local edit sticks on that machine (two-player check N3) -->
- D5.3 A server's cfg file edited on disk is read again and pushed to every player without a restart.
- D5.4 The server asks for its own StackIT version; a player on another one, or with no StackIT, is refused (required on both ends).
- D5.5 A client's own values come back when it leaves the server.
- D5.6 StackIT touches item prefabs and live item copies only: it never writes to a save.

## 6. The standards every mod carries

- S1 Every in-game window meets the Menus schema. StackIT has no window: not applicable.
- S2 Every player-visible string is in the mod's 9L set.
- S3 The server decides anything that affects the world or another player.
- S4 Gameplay settings are synced and server-locked through ServerSync.
