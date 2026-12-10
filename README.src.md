<!-- README schema v4.1 -->
<!--
  SOURCE of the store README (README schema v4.1, forged to v4 markers). Edit THIS file, then run:  python -X utf8 fold-package.py
  The fold forges HexiumDist/README.md from it with ../libs-Tools/readme-forge/forge_readme.py. Never edit that output.
  Numbers come from the code through readme_gen.py; setting names go through {{key ...}} (category and resource names
  are enum names, so they are plain backticks).
  Converted 2026-11-27 from the 0.3.2/0.3.3 store page (schema v2); to v4.1 with recorded screenshots 2026-12-10 (0.4.0).
-->
# 📦 StackIT

{{rune ᛖ | STACKIT | CARRY MORE, CARRY IT FURTHER | a0522d}}
{{badge VERSION | {{version}} | 8b1e1e}}
{{badge SERVER & CLIENT | THE SERVER DECIDES | 1f4e79}}

| 📦 **{{gen stack}}** | 🪶 **{{gen weight}}** | 🗝️ **{{gen single}}** | 🌾 **Shift + E** |
|:-:|:-:|:-:|:-:|
| stack size out of the box | weight out of the box | keys and single items per slot | the whole patch at once |

> *Forty trips to the cart. Forty times bent over the same berry patch. The gods gave the Viking two strong arms and a back like a longship's keel, and then, for reasons of their own, a pocket that holds fifty logs. StackIT has words with the gods.*

### Carry more of it, carry it further, and take the whole patch at once.

StackIT decides two numbers for every item in the game: **how many fit in a slot**, and **what one of them weighs**. Set one multiplier for each and forget them, or tune them per category, per resource and per item, with exclusions and a hard ceiling.

It also stops you pressing E forty times in a berry patch: **hold Shift** and the whole patch comes up at once. The server owns every number and players sync to it, so nobody compares config files. And it never makes weapons, armour or tools stackable, on purpose.

{{shot screenshots/01-hero.jpg | An open inventory holding full stacks of 150 berries, mushrooms, resin and honey, and 2000 coins, at 213 of 300 weight | Eight stacks of 150 and a purse of 2000 coins: three times vanilla, and still under the carry limit.}}

---

{{rune ᛞ | NEW IN {{version}} | WHAT YOU CARRY FOLLOWS THE SERVER | 8b1e1e}}

**What you already carry follows a changed setting at once.** Until now a new stack size or weight reached only items you picked up afterwards: a stack in your pack, a chest or on the ground kept the size and weight it was born with until you logged out and in again. Now every stack you hold, store or have dropped takes the new numbers the moment the setting changes, and the weight in the corner of your inventory with them.

{{shot screenshots/02-live-update.jpg | An open inventory with a stack of 600 resin in one slot under a cap of 1000, shown as 600 of 1000 | Resin was held at 150; Stack Size Overrides was set to Resin:1000 with the inventory open, and the stack grew to 600 in one slot.}}

| Now | Was |
|---|---|
| 🎒 **Held, stored and dropped stacks** follow a changed stack size or weight at once | only items you picked up afterwards did, until you relogged |
| 🛡️ **A lowered stack size never deletes items.** A stack above the new size stays whole, saved and loaded; it just takes no more | vanilla trims a stack to its size when a pack or chest loads: the excess was lost |
| 📝 **The server's config file, edited on disk, reaches every player** within a second, with no restart | the server had to be restarted |
| ⌨️ **Typing a setting applies it once** you stop typing | every keystroke swept every item |
| 🌍 **The Harvest All hint and message speak ten languages**: the game's own, machine-translated | English only |
| 🤝 **Required on the server and every player.** A player without StackIT, or on another version, is turned away at the door | a player without it could join, and load a 1000-stack back down to vanilla's |

🔹 **Update together:** server and every client run {{version}}; older ones are refused · 🔹 {{key Verbose Logging}} is now yours alone

---

{{rune ᚾ | BEFORE YOU INSTALL | READ THIS | b8860b}}

| | If… | Then… |
|---|---|---|
| 🪶 | you add it to an **existing world** | stacks are **{{gen stack}}** and items weigh **{{gen weight}}** from the first launch. That is deliberate: bigger stacks are only worth having if you can carry them. Set {{key Weight Multiplier}} to `1.0` for vanilla weights. |
| 🏃 | you **sprint** with Shift | Shift is also the Harvest All key: press Use on a bush while still running and you take the whole patch. Change {{key Harvest All Modifier}}, or set {{key Harvest All}} to `false`. |
| 🤝 | you play on a **server** | install it on the server **and** every player. StackIT is required on both ends: a player without it, or on another version, is turned away and asked to update, rather than play with different numbers or load a stack back down to vanilla's size. |
| 🔄 | you **update** an older StackIT | your settings carry over, and nothing moves until you change one. Every player and the server must update together: 0.4.0 refuses 0.3.x. |
| 🛡️ | you want **stackable swords** | StackIT will never stack weapons, armour or tools. Chapter I says why. |

---

{{rune ᛜ | I | BIGGER STACKS | a0522d}}

**One multiplier for everything that stacks, then as fine as you like.**

| Dial | What it does |
|---|---|
| 📦 {{key Stack Multiplier}} | **{{gen stack}}** by default: {{gen stack_example}} |
| 🧱 {{key Max Stack Size}} | a ceiling applied last, so a big multiplier never makes a silly number |
| 🗝️ {{key Single Items Stack Size}} | **{{gen single}}** by default: keys, mead bases, feasts and anything else the game keeps at one each |
| 🗂️ **Per category** | `Materials`, `Consumables`, `Ammo`, `Trophies`, `Fish` and `Misc` each take their own multiplier |
| 🪵 **Per resource** | `Wood`, `Stone`, `Metal` and `Leather` split out of Materials |
| 🎯 **Per item** | an absolute size, a multiplier, or held at vanilla |
| 🔁 **Always from vanilla** | sizes are recomputed from the vanilla value, so turning the multiplier down really brings stacks down |

<details>
<summary>📖 <b>Read the saga</b> — which setting wins, and why gear never stacks</summary>

**The most specific setting wins.** For any item, StackIT takes the first of these that applies:

1. **Excluded Items**: held at the vanilla stack size.
2. {{key Stack Size Overrides}}: an absolute size.
3. {{key Single Items Stack Size}}: for an item the game keeps at one each (a multiplier of one would only make 3).
4. {{key Stack Multiplier Overrides}}: that one item's own multiplier.
5. **Per resource**: the item's resource group, if it is set.
6. **Per category**: the item's category, if it is set.
7. {{key Stack Multiplier}}: the global default.

{{key Max Stack Size}} clamps whatever comes out. A category or resource left at `0` follows the next one down the list, so nothing changes until you set it. Push a new config from the server ten times and you get the same answer ten times.

**The resources, and their vanilla stacks.**

| Resource | Covers | Vanilla stack |
|---|---|---|
| 🪵 `Wood` | Wood, Finewood, Corewood, Yggdrasil Wood, Ancient Bark, Ashwood, Timberwood | 50 |
| 🪨 `Stone` | Stone, Grausten, Black Marble | 50 |
| ⛓️ `Metal` | every ore and scrap the smelter and blast furnace take, and every bar they give back: copper, tin, bronze, iron, silver, black metal, flametal and bloodgold | 30 |
| 🦌 `Leather` | hides, pelts, leather scraps and leather straps | 50 (Troll Hide 20) |

**Why gear never stacks.** Valheim decides whether two items can merge by comparing **name, quality and world level**, never durability. If gear could stack, a sword at full durability dropped onto a pile of worn ones would simply become a worn one: the game keeps one durability value for the whole stack, and the better item's is thrown away without a word. There is no setting for it, because there is no version of it that is not silent data loss. The same goes for any other item with durability or styles (variants), and a modded one is checked the same way; point an override at one and StackIT ignores it and says so once in the log. Hair and beard styles are not carried, and are left alone. Weight reduction still applies to gear in full.

</details>

---

{{rune ᚱ | II | LIGHTER LOADS | a0522d}}

**Bigger stacks are only worth having if you can carry them.**

| Dial | What it does |
|---|---|
| 🪶 {{key Weight Multiplier}} | **{{gen weight}}** by default |
| ➖ {{key Weight Reduction Bonus (%)}} | a further percentage off **every** item, on top of the multipliers |
| 🗂️ **Per category** | all nine categories, `Weapons`, `Armor` and `Tools` included, take their own weight multiplier |
| 🎯 **Per item** | an exact weight, or held at vanilla |
| 🧮 {{key Minimum Item Weight}} | a floor so nothing rounds down to free by accident |
| 🎒 {{key Extra Carry Weight}} | a flat allowance on top of vanilla's 300 and Megingjord |

<details>
<summary>📖 <b>Read the saga</b> — how the weight dials stack up</summary>

**Weightless stays weightless.** Items that weigh nothing in vanilla are meant to be free, and stay that way. Everything else is held above the minimum-weight floor.

**The bonus is never replaced.** A category with its own multiplier replaces the global one, but the Weight Reduction Bonus still applies on top, so it is the one dial that moves every weight in the game at once. Set it to `25` and everything is 25% lighter than the multipliers alone make it: at a multiplier of `0.5`, a log that weighs 2 in vanilla ends up at 0.75. {{key Weight Overrides}} and Excluded Items name an exact weight and are exempt; the floor still holds, so `100` leaves everything at the floor rather than at nothing.

**Carry weight agrees with itself.** {{key Extra Carry Weight}} hooks the same call the encumbrance check and the inventory readout use, so the number in the corner of your inventory and the point where you start to waddle always match. It ships at 0: the stack and weight multipliers usually get you there on their own.

</details>

---

{{rune ᛒ | III | HARVEST ALL | a0522d}}

**Hold Shift, press Use, and the whole patch comes up.**

| You | It |
|---|---|
| **Shift + E** on a raspberry bush | picks every bush nearby, not just one |
| **Shift + E** on mushrooms, thistle, dandelion, flint, branches, stone | the same: anything the game calls a pickable |
| **E** on its own | exactly what it always did |
| **Look at a plant** | `[Shift + E] Harvest all` sits under vanilla's `[E] Pick up`, follows your key, and hides on a gamepad |

<details>
<summary>📖 <b>Read the saga</b> — pickup range and the two guards</summary>

**Harvests drop on the ground.** Picking a plant puts its items where the plant stood: fine for one bush, useless for forty. {{key Auto Pickup Range}} is the radius loose items are pulled in from: `2` in vanilla, up to `64` here. Raise it and a harvest collects itself. Vanilla's rules still hold: nothing is pulled in while you are out of slots or over your carry limit.

{{key Harvest All Max Count}} ({{gen max_count}} by default) caps one harvest and takes the **nearest** plants first. If a harvest hits the cap you are told so in the corner: it never quietly stops and lets you believe the patch is empty.

{{key Harvest All Same Type Only}} (off by default) takes only plants that drop the item you actually picked, for when you want the berries out of a clearing and the mushrooms left alone.

Plants sitting in tar are skipped quietly, and **Excluded Items** keeps named plants out of every harvest.

</details>

---

{{rune ᛃ | THE LEDGER | THE NUMBERS OUT OF THE BOX | 3d3d3d}}

{{gen ledger}}

---

{{rune ᚠ | THE TOOLBOX | QUICK START · KEYS · HOW-TO | 1b1b1b | 8b1e1e | e8c35a}}

**First ten minutes:** install it on the server and every player → launch once to make `BepInEx/config/wubarrk.stackit.cfg` → set your multipliers → walk up to a berry patch → **Shift + E**.

| Key | Does |
|---|---|
| **Shift + E** | Harvest All: the key is {{key Harvest All Modifier}}, and yours alone |

<details>
<summary>🛠️ <b>Triple wood, double metal</b></summary>

```
[3 - Stack Resources]
Wood  = 3
Metal = 2
```

Wood stacks go 50 → 150 and metal 30 → 60, each independent of the other and of the Materials category. The exact prefab names in each group are listed in the config file's comments, ready to copy into an exclusion or override list.

</details>

<details>
<summary>🎯 <b>Set single items</b></summary>

Three comma-separated lists. The first two set **absolute** values that ignore every multiplier; the third **scales the vanilla stack**:

```
Stack Size Overrides       = Wood:500, Stone:500, Coins:9999, CryptKey:10
Weight Overrides           = Wood:0.1, Iron:4, BlackMetal:3
Stack Multiplier Overrides = Coal:4, Flint:2
```

The multiplier list is separate so that `Coal:4` can only ever mean "four times the vanilla stack", never "four per stack". It is also where modded items go, since they belong to no built-in group. Entries of zero or less, and `NaN` or infinity, are ignored with a warning.

</details>

<details>
<summary>🚫 <b>Keep items at vanilla</b></summary>

```
[2 - Settings]  Excluded Items = Coins, SurtlingCore
[4 - Weight]    Excluded Items = Ymirremains
[7 - Pickup]    Excluded Items = Dandelion
```

Every list takes either the **prefab name** (`Wood`) or the **shared name token** (`$item_wood`), because item dumps and tooltips disagree on which one you are looking at. All are case-insensitive and read the same on every machine, whatever its decimal separator. {{key Verbose Logging}} prints what was applied, so you can see the mod read your config the way you meant it.

</details>

---

{{rune ᚷ | MULTIPLAYER | THE SERVER'S NUMBERS | 1f4e79}}

| Works on its own | Decided by the server | Yours alone |
|---|---|---|
| single player and dedicated servers, no extra setup | every stack, weight, carry and pickup setting, pushed on connect and again whenever an admin changes one or the server's config file is edited, no restart | {{key Harvest All Modifier}} · {{key Verbose Logging}} |

> ⚠️ **Versions must match, and everyone needs it.** A player without StackIT, or on another version, is turned away and asked to update. StackIT changes the stack size and weight of items in the game and never writes to your save.

---

{{rune ᛚ | SETTINGS | CONFIGURATION MANAGER · F1 | b8860b}}

**Configuration Manager** (`F1`) in game, or `BepInEx/config/wubarrk.stackit.cfg`. The defaults of every number are in the Ledger above.

<details>
<summary>🔒 <b>Server-synced</b> — set on the server</summary>

| Section | Setting | What it does |
|---|---|---|
| 1 - General | {{key Lock Configuration}} | only admins change the settings |
| 2 - Settings | {{key Stack Multiplier}} | the global stack multiplier |
| 2 - Settings | {{key Max Stack Size}} | the ceiling |
| 2 - Settings | {{key Single Items Stack Size}} | stack size for items the game keeps at one each (1 = leave them at one) |
| 2 - Settings | {{key Excluded Items}} · {{key Stack Size Overrides}} · {{key Stack Multiplier Overrides}} | the per-item stack lists |
| 3 - Stack Categories | `Materials` · `Consumables` · `Ammo` · `Trophies` · `Fish` · `Misc` | 0 follows the global multiplier |
| 3 - Stack Resources | `Wood` · `Stone` · `Metal` · `Leather` | 0 follows the category, then the global multiplier |
| 4 - Weight | {{key Weight Multiplier}} | the global weight multiplier |
| 4 - Weight | {{key Weight Reduction Bonus (%)}} | a percentage off every weight |
| 4 - Weight | {{key Minimum Item Weight}} | the floor |
| 4 - Weight | {{key Excluded Items}} · {{key Weight Overrides}} | the per-item weight lists |
| 5 - Weight Categories | `Materials` · `Consumables` · `Ammo` · `Trophies` · `Fish` · `Misc` · `Weapons` · `Armor` · `Tools` | 0 follows the global multiplier |
| 6 - Carry Weight | {{key Extra Carry Weight}} | added to every player's carry limit |
| 7 - Pickup | {{key Auto Pickup Range}} | pickup radius in metres |
| 7 - Pickup | {{key Harvest All}} · {{key Harvest All Radius}} · {{key Harvest All Max Count}} · {{key Harvest All Same Type Only}} | the Harvest All switch and its limits |
| 7 - Pickup | {{key Excluded Items}} | plants never mass-harvested |

</details>

<details>
<summary>🖥️ <b>Local to your game</b> — yours alone</summary>

| Section | Settings |
|---|---|
| **1 - General** | {{key Verbose Logging}}: what is logged is a personal choice |
| **7 - Pickup** | {{key Harvest All Modifier}}: a keybind is a matter of taste and keyboard, not balance |

</details>

---

{{rune ᛗ | LANGUAGES | TEN, MACHINE-TRANSLATED | 1f4e79}}

The Harvest All hint (`[Shift + E] Harvest all`) and the message when a harvest hits its cap speak the game's own language: English, German, French, Spanish, Brazilian Portuguese, Russian, Polish, Chinese, Korean and Japanese. **The translations are machine-made and no native speaker has reviewed them.**

<details>
<summary>🌐 <b>Fix a word, or add your language</b></summary>

Put a file at `BepInEx/config/StackIT/Translations/<Language>/anything.json`, with the game's own language folder name (`German`, `Portuguese_Brazilian`, `Chinese_Trad` ...). It holds only the words you change, later files win, a value of `""` means "not translated yet", an unknown word is ignored with a warning, and a broken file is skipped with a warning. `TEMPLATE-English.json` beside it lists every word. **What stays English:** setting names and descriptions (they are file keys), the log, and the console.

</details>

---

{{rune ᛟ | CREDITS | THANK YOU | 1b1b1b | c9a227 | 1b1b1b}}

**Needs:** **BepInExPack Valheim** `5.4.2360` (the mod loader; it also provides HarmonyX). Install with a mod manager, or unzip into `BepInEx/plugins`, on a dedicated server too, since the server's copy decides.

- **`ServerSync.cs`** by Blaxxun is compiled into the DLL for server-synced settings. It is not covered by StackIT's MIT grant and stays under its author's own terms.

> 🔗 Also by me: **TortalPortal** · **VikingOS** · **Fatty** · **LetItGrow** · **Shadows of Midgard** · **AwayFromHome** · **Njord** · **Wings of the Valkyrie** · **Dvergr Allies** · **Blighted World Heart** · **Runebound Rest** · **Mists of Avalor** · **The Eye**

*Made by Wubarrk, [ravenirongames.com](https://ravenirongames.com/). Bug reports and suggestions genuinely wanted on [Discord](https://discord.gg/GTTCnGS6Ym).* **License:** MIT: fork it, ship it, sell it, put it in your modpack; keep the copyright notice. Full text in `LICENSE.md`.

<details>
<summary>ᛟ <b>The runes on this page</b> — every banner is sealed with one</summary>

{{runes}}

</details>
