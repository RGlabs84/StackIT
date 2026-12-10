<!-- README schema v3 -->
<!-- README schema v3.1 -->
<!-- README schema v4 -->
<!-- README schema v4.1 -->
# 📦 StackIT

![ᛖ STACKIT · CARRY MORE, CARRY IT FURTHER](https://img.shields.io/badge/STACKIT-CARRY_MORE%2C_CARRY_IT_FURTHER-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDUgNUw5IDFWMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2NhOWY4YiIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)
![VERSION · 0.4.0](https://img.shields.io/badge/VERSION-0.4.0-8b1e1e?style=for-the-badge&labelColor=1b1b1b)
![SERVER & CLIENT · THE SERVER DECIDES](https://img.shields.io/badge/SERVER_%26_CLIENT-THE_SERVER_DECIDES-1f4e79?style=for-the-badge&labelColor=1b1b1b)

| 📦 **3×** | 🪶 **0.5×** | 🗝️ **50** | 🌾 **Shift + E** |
|:-:|:-:|:-:|:-:|
| stack size out of the box | weight out of the box | keys and single items per slot | the whole patch at once |

> *Forty trips to the cart. Forty times bent over the same berry patch. The gods gave the Viking two strong arms and a back like a longship's keel, and then, for reasons of their own, a pocket that holds fifty logs. StackIT has words with the gods.*

### Carry more of it, carry it further, and take the whole patch at once.

StackIT decides two numbers for every item in the game: **how many fit in a slot**, and **what one of them weighs**. Set one multiplier for each and forget them, or tune them per category, per resource and per item, with exclusions and a hard ceiling.

It also stops you pressing E forty times in a berry patch: **hold Shift** and the whole patch comes up at once. The server owns every number and players sync to it, so nobody compares config files. And it never makes weapons, armour or tools stackable, on purpose.

![An open inventory holding full stacks of 150 berries, mushrooms, resin and honey, and 2000 coins, at 213 of 300 weight](https://raw.githubusercontent.com/RGlabs84/StackIT/v0.4.0/screenshots/01-hero.jpg)

*Eight stacks of 150 and a purse of 2000 coins: three times vanilla, and still under the carry limit.*

---

![ᛞ NEW IN 0.4.0 · WHAT YOU CARRY FOLLOWS THE SERVER](https://img.shields.io/badge/NEW_IN_0.4.0-WHAT_YOU_CARRY_FOLLOWS_THE_SERVER-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

**What you already carry follows a changed setting at once.** Until now a new stack size or weight reached only items you picked up afterwards: a stack in your pack, a chest or on the ground kept the size and weight it was born with until you logged out and in again. Now every stack you hold, store or have dropped takes the new numbers the moment the setting changes, and the weight in the corner of your inventory with them.

![An open inventory with a stack of 600 resin in one slot under a cap of 1000, shown as 600 of 1000](https://raw.githubusercontent.com/RGlabs84/StackIT/v0.4.0/screenshots/02-live-update.jpg)

*Resin was held at 150; Stack Size Overrides was set to Resin:1000 with the inventory open, and the stack grew to 600 in one slot.*

| Now | Was |
|---|---|
| 🎒 **Held, stored and dropped stacks** follow a changed stack size or weight at once | only items you picked up afterwards did, until you relogged |
| 🛡️ **A lowered stack size never deletes items.** A stack above the new size stays whole, saved and loaded; it just takes no more | vanilla trims a stack to its size when a pack or chest loads: the excess was lost |
| 📝 **The server's config file, edited on disk, reaches every player** within a second, with no restart | the server had to be restarted |
| ⌨️ **Typing a setting applies it once** you stop typing | every keystroke swept every item |
| 🌍 **The Harvest All hint and message speak ten languages**: the game's own, machine-translated | English only |
| 🤝 **Required on the server and every player.** A player without StackIT, or on another version, is turned away at the door | a player without it could join, and load a 1000-stack back down to vanilla's |

🔹 **Update together:** server and every client run 0.4.0; older ones are refused · 🔹 `Verbose Logging` is now yours alone

---

![ᚾ BEFORE YOU INSTALL · READ THIS](https://img.shields.io/badge/BEFORE_YOU_INSTALL-READ_THIS-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| | If… | Then… |
|---|---|---|
| 🪶 | you add it to an **existing world** | stacks are **3×** and items weigh **0.5×** from the first launch. That is deliberate: bigger stacks are only worth having if you can carry them. Set `Weight Multiplier` to `1.0` for vanilla weights. |
| 🏃 | you **sprint** with Shift | Shift is also the Harvest All key: press Use on a bush while still running and you take the whole patch. Change `Harvest All Modifier`, or set `Harvest All` to `false`. |
| 🤝 | you play on a **server** | install it on the server **and** every player. StackIT is required on both ends: a player without it, or on another version, is turned away and asked to update, rather than play with different numbers or load a stack back down to vanilla's size. |
| 🔄 | you **update** an older StackIT | your settings carry over, and nothing moves until you change one. Every player and the server must update together: 0.4.0 refuses 0.3.x. |
| 🛡️ | you want **stackable swords** | StackIT will never stack weapons, armour or tools. Chapter I says why. |

---

![ᛜ I · BIGGER STACKS](https://img.shields.io/badge/I-BIGGER_STACKS-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxTDkgN0w1IDEzTDEgN1oiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2NhOWY4YiIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

**One multiplier for everything that stacks, then as fine as you like.**

| Dial | What it does |
|---|---|
| 📦 `Stack Multiplier` | **3×** by default: 50 wood becomes 150, 20 trophies become 60 |
| 🧱 `Max Stack Size` | a ceiling applied last, so a big multiplier never makes a silly number |
| 🗝️ `Single Items Stack Size` | **50** by default: keys, mead bases, feasts and anything else the game keeps at one each |
| 🗂️ **Per category** | `Materials`, `Consumables`, `Ammo`, `Trophies`, `Fish` and `Misc` each take their own multiplier |
| 🪵 **Per resource** | `Wood`, `Stone`, `Metal` and `Leather` split out of Materials |
| 🎯 **Per item** | an absolute size, a multiplier, or held at vanilla |
| 🔁 **Always from vanilla** | sizes are recomputed from the vanilla value, so turning the multiplier down really brings stacks down |

<details>
<summary>📖 <b>Read the saga</b> — which setting wins, and why gear never stacks</summary>

**The most specific setting wins.** For any item, StackIT takes the first of these that applies:

1. **Excluded Items**: held at the vanilla stack size.
2. `Stack Size Overrides`: an absolute size.
3. `Single Items Stack Size`: for an item the game keeps at one each (a multiplier of one would only make 3).
4. `Stack Multiplier Overrides`: that one item's own multiplier.
5. **Per resource**: the item's resource group, if it is set.
6. **Per category**: the item's category, if it is set.
7. `Stack Multiplier`: the global default.

`Max Stack Size` clamps whatever comes out. A category or resource left at `0` follows the next one down the list, so nothing changes until you set it. Push a new config from the server ten times and you get the same answer ten times.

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

![ᚱ II · LIGHTER LOADS](https://img.shields.io/badge/II-LIGHTER_LOADS-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNEwzIDdMOCAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjY2E5ZjhiIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**Bigger stacks are only worth having if you can carry them.**

| Dial | What it does |
|---|---|
| 🪶 `Weight Multiplier` | **0.5×** by default |
| ➖ `Weight Reduction Bonus (%)` | a further percentage off **every** item, on top of the multipliers |
| 🗂️ **Per category** | all nine categories, `Weapons`, `Armor` and `Tools` included, take their own weight multiplier |
| 🎯 **Per item** | an exact weight, or held at vanilla |
| 🧮 `Minimum Item Weight` | a floor so nothing rounds down to free by accident |
| 🎒 `Extra Carry Weight` | a flat allowance on top of vanilla's 300 and Megingjord |

<details>
<summary>📖 <b>Read the saga</b> — how the weight dials stack up</summary>

**Weightless stays weightless.** Items that weigh nothing in vanilla are meant to be free, and stay that way. Everything else is held above the minimum-weight floor.

**The bonus is never replaced.** A category with its own multiplier replaces the global one, but the Weight Reduction Bonus still applies on top, so it is the one dial that moves every weight in the game at once. Set it to `25` and everything is 25% lighter than the multipliers alone make it: at a multiplier of `0.5`, a log that weighs 2 in vanilla ends up at 0.75. `Weight Overrides` and Excluded Items name an exact weight and are exempt; the floor still holds, so `100` leaves everything at the floor rather than at nothing.

**Carry weight agrees with itself.** `Extra Carry Weight` hooks the same call the encumbrance check and the inventory readout use, so the number in the corner of your inventory and the point where you start to waddle always match. It ships at 0: the stack and weight multipliers usually get you there on their own.

</details>

---

![ᛒ III · HARVEST ALL](https://img.shields.io/badge/III-HARVEST_ALL-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDRMMyA3TDggMTBMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjY2E5ZjhiIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**Hold Shift, press Use, and the whole patch comes up.**

| You | It |
|---|---|
| **Shift + E** on a raspberry bush | picks every bush nearby, not just one |
| **Shift + E** on mushrooms, thistle, dandelion, flint, branches, stone | the same: anything the game calls a pickable |
| **E** on its own | exactly what it always did |
| **Look at a plant** | `[Shift + E] Harvest all` sits under vanilla's `[E] Pick up`, follows your key, and hides on a gamepad |

<details>
<summary>📖 <b>Read the saga</b> — pickup range and the two guards</summary>

**Harvests drop on the ground.** Picking a plant puts its items where the plant stood: fine for one bush, useless for forty. `Auto Pickup Range` is the radius loose items are pulled in from: `2` in vanilla, up to `64` here. Raise it and a harvest collects itself. Vanilla's rules still hold: nothing is pulled in while you are out of slots or over your carry limit.

`Harvest All Max Count` (50 by default) caps one harvest and takes the **nearest** plants first. If a harvest hits the cap you are told so in the corner: it never quietly stops and lets you believe the patch is empty.

`Harvest All Same Type Only` (off by default) takes only plants that drop the item you actually picked, for when you want the berries out of a clearing and the mushrooms left alone.

Plants sitting in tar are skipped quietly, and **Excluded Items** keeps named plants out of every harvest.

</details>

---

![ᛃ THE LEDGER · THE NUMBERS OUT OF THE BOX](https://img.shields.io/badge/THE_LEDGER-THE_NUMBERS_OUT_OF_THE_BOX-3d3d3d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNCAyTDEgNUw0IDhNNiA2TDkgOUw2IDEyIiBmaWxsPSJub25lIiBzdHJva2U9IiM5NDk0OTQiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**What StackIT does out of the box.**

| What | Out of the box |
|---|---|
| 📦 **Stacks** | **3×** vanilla: 50 wood becomes 150, 30 iron becomes 90 |
| 🗝️ **Items the game keeps at one** | stack to **50** |
| 🪶 **Weight** | **0.5×** vanilla: a log that weighs 2 weighs 1 |
| 🌾 **Harvest All** | on, 8 m, up to 50 plants, key LeftShift |

<details>
<summary>📜 <b>The whole ledger</b> — ceilings, floors and pickup</summary>

| What | Out of the box |
|---|---|
| **Largest stack StackIT makes** | 9,999 |
| **Lightest an item can get** | 0.01 (weightless items stay weightless) |
| **Weight Reduction Bonus** | 0% |
| **Carry limit** | vanilla's 300 plus 0 |
| **Auto Pickup Range** | 2 m (vanilla) |
| **Harvest All takes only the same plant** | no |

</details>

---

![ᚠ THE TOOLBOX · QUICK START · KEYS · HOW-TO](https://img.shields.io/badge/THE_TOOLBOX-QUICK_START_%C2%B7_KEYS_%C2%B7_HOW--TO-1b1b1b?style=for-the-badge&labelColor=8b1e1e&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZThjMzVhIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**First ten minutes:** install it on the server and every player → launch once to make `BepInEx/config/wubarrk.stackit.cfg` → set your multipliers → walk up to a berry patch → **Shift + E**.

| Key | Does |
|---|---|
| **Shift + E** | Harvest All: the key is `Harvest All Modifier`, and yours alone |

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

Every list takes either the **prefab name** (`Wood`) or the **shared name token** (`$item_wood`), because item dumps and tooltips disagree on which one you are looking at. All are case-insensitive and read the same on every machine, whatever its decimal separator. `Verbose Logging` prints what was applied, so you can see the mod read your config the way you meant it.

</details>

---

![ᚷ MULTIPLAYER · THE SERVER'S NUMBERS](https://img.shields.io/badge/MULTIPLAYER-THE_SERVER%27S_NUMBERS-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| Works on its own | Decided by the server | Yours alone |
|---|---|---|
| single player and dedicated servers, no extra setup | every stack, weight, carry and pickup setting, pushed on connect and again whenever an admin changes one or the server's config file is edited, no restart | `Harvest All Modifier` · `Verbose Logging` |

> ⚠️ **Versions must match, and everyone needs it.** A player without StackIT, or on another version, is turned away and asked to update. StackIT changes the stack size and weight of items in the game and never writes to your save.

---

![ᛚ SETTINGS · CONFIGURATION MANAGER · F1](https://img.shields.io/badge/SETTINGS-CONFIGURATION_MANAGER_%C2%B7_F1-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZDdiYzc4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**Configuration Manager** (`F1`) in game, or `BepInEx/config/wubarrk.stackit.cfg`. The defaults of every number are in the Ledger above.

<details>
<summary>🔒 <b>Server-synced</b> — set on the server</summary>

| Section | Setting | What it does |
|---|---|---|
| 1 - General | `Lock Configuration` | only admins change the settings |
| 2 - Settings | `Stack Multiplier` | the global stack multiplier |
| 2 - Settings | `Max Stack Size` | the ceiling |
| 2 - Settings | `Single Items Stack Size` | stack size for items the game keeps at one each (1 = leave them at one) |
| 2 - Settings | `Excluded Items` · `Stack Size Overrides` · `Stack Multiplier Overrides` | the per-item stack lists |
| 3 - Stack Categories | `Materials` · `Consumables` · `Ammo` · `Trophies` · `Fish` · `Misc` | 0 follows the global multiplier |
| 3 - Stack Resources | `Wood` · `Stone` · `Metal` · `Leather` | 0 follows the category, then the global multiplier |
| 4 - Weight | `Weight Multiplier` | the global weight multiplier |
| 4 - Weight | `Weight Reduction Bonus (%)` | a percentage off every weight |
| 4 - Weight | `Minimum Item Weight` | the floor |
| 4 - Weight | `Excluded Items` · `Weight Overrides` | the per-item weight lists |
| 5 - Weight Categories | `Materials` · `Consumables` · `Ammo` · `Trophies` · `Fish` · `Misc` · `Weapons` · `Armor` · `Tools` | 0 follows the global multiplier |
| 6 - Carry Weight | `Extra Carry Weight` | added to every player's carry limit |
| 7 - Pickup | `Auto Pickup Range` | pickup radius in metres |
| 7 - Pickup | `Harvest All` · `Harvest All Radius` · `Harvest All Max Count` · `Harvest All Same Type Only` | the Harvest All switch and its limits |
| 7 - Pickup | `Excluded Items` | plants never mass-harvested |

</details>

<details>
<summary>🖥️ <b>Local to your game</b> — yours alone</summary>

| Section | Settings |
|---|---|
| **1 - General** | `Verbose Logging`: what is logged is a personal choice |
| **7 - Pickup** | `Harvest All Modifier`: a keybind is a matter of taste and keyboard, not balance |

</details>

---

![ᛗ LANGUAGES · TEN, MACHINE-TRANSLATED](https://img.shields.io/badge/LANGUAGES-TEN%2C_MACHINE--TRANSLATED-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4MzlkYjUiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

The Harvest All hint (`[Shift + E] Harvest all`) and the message when a harvest hits its cap speak the game's own language: English, German, French, Spanish, Brazilian Portuguese, Russian, Polish, Chinese, Korean and Japanese. **The translations are machine-made and no native speaker has reviewed them.**

<details>
<summary>🌐 <b>Fix a word, or add your language</b></summary>

Put a file at `BepInEx/config/StackIT/Translations/<Language>/anything.json`, with the game's own language folder name (`German`, `Portuguese_Brazilian`, `Chinese_Trad` ...). It holds only the words you change, later files win, a value of `""` means "not translated yet", an unknown word is ignored with a warning, and a broken file is skipped with a warning. `TEMPLATE-English.json` beside it lists every word. **What stays English:** setting names and descriptions (they are file keys), the log, and the console.

</details>

---

![ᛟ CREDITS · THANK YOU](https://img.shields.io/badge/CREDITS-THANK_YOU-1b1b1b?style=for-the-badge&labelColor=c9a227&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiMxYjFiMWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**Needs:** **BepInExPack Valheim** `5.4.2360` (the mod loader; it also provides HarmonyX). Install with a mod manager, or unzip into `BepInEx/plugins`, on a dedicated server too, since the server's copy decides.

- **`ServerSync.cs`** by Blaxxun is compiled into the DLL for server-synced settings. It is not covered by StackIT's MIT grant and stays under its author's own terms.

> 🔗 Also by me: **TortalPortal** · **VikingOS** · **Fatty** · **LetItGrow** · **Shadows of Midgard** · **AwayFromHome** · **Njord** · **Wings of the Valkyrie** · **Dvergr Allies** · **Blighted World Heart** · **Runebound Rest** · **Mists of Avalor** · **The Eye**

*Made by Wubarrk, [ravenirongames.com](https://ravenirongames.com/). Bug reports and suggestions genuinely wanted on [Discord](https://discord.gg/GTTCnGS6Ym).* **License:** MIT: fork it, ship it, sell it, put it in your modpack; keep the copyright notice. Full text in `LICENSE.md`.

<details>
<summary>ᛟ <b>The runes on this page</b> — every banner is sealed with one</summary>

| Rune | Means | Seals |
|---|---|---|
| ![ᛖ Ehwaz](https://img.shields.io/badge/-EHWAZ-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDUgNUw5IDFWMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2NhOWY4YiIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | the horse, movement | the name: the horse that carries the load |
| ![ᛞ Dagaz](https://img.shields.io/badge/-DAGAZ-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | dawn, a new day | what is new |
| ![ᚾ Nauthiz](https://img.shields.io/badge/-NAUTHIZ-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | need, what must be | what you need to know first |
| ![ᛜ Ingwaz](https://img.shields.io/badge/-INGWAZ-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxTDkgN0w1IDEzTDEgN1oiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2NhOWY4YiIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | the seed, a thing complete | the store: bigger stacks |
| ![ᚱ Raidho](https://img.shields.io/badge/-RAIDHO-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNEwzIDdMOCAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjY2E5ZjhiIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the ride, the road | the road: lighter loads, carried further |
| ![ᛒ Berkano](https://img.shields.io/badge/-BERKANO-a0522d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDRMMyA3TDggMTBMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjY2E5ZjhiIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the birch, growth | the growing things: harvest all |
| ![ᛃ Jera](https://img.shields.io/badge/-JERA-3d3d3d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNCAyTDEgNUw0IDhNNiA2TDkgOUw2IDEyIiBmaWxsPSJub25lIiBzdHJva2U9IiM5NDk0OTQiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the harvest, the year's reckoning | the ledger of numbers |
| ![ᚠ Fehu](https://img.shields.io/badge/-FEHU-1b1b1b?style=for-the-badge&labelColor=8b1e1e&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZThjMzVhIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | cattle, wealth earned | the toolbox |
| ![ᚷ Gebo](https://img.shields.io/badge/-GEBO-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | the gift, give and take | multiplayer |
| ![ᛚ Laguz](https://img.shields.io/badge/-LAGUZ-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZDdiYzc4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | water, the flow | the settings |
| ![ᛗ Mannaz](https://img.shields.io/badge/-MANNAZ-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4MzlkYjUiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | humankind, the folk | the folk: the ten languages |
| ![ᛟ Othala](https://img.shields.io/badge/-OTHALA-1b1b1b?style=for-the-badge&labelColor=c9a227&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiMxYjFiMWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the homestead, heritage | the credits |

</details>
