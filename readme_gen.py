"""Generated blocks for README.src.md (called by libs-Tools/readme-forge/forge_readme.py).

Every default on the page is read from ConfigManager.cs, so the store page shows what the DLL ships with. A number that
cannot be found stops the forge. VANILLA_CARRY is the game's (Player.m_maxCarryWeight), not the mod's.
"""
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))

VANILLA_CARRY = 300

# What each rune seals on this page (the rune legend's last column).
RUNE_SEALS = {
    "ᛖ": "the name: the horse that carries the load",
    "ᛞ": "what is new",
    "ᚾ": "what you need to know first",
    "ᛜ": "the store: bigger stacks",
    "ᚱ": "the road: lighter loads, carried further",
    "ᛒ": "the growing things: harvest all",
    "ᛃ": "the ledger of numbers",
    "ᚠ": "the toolbox",
    "ᚷ": "multiplayer",
    "ᛗ": "the folk: the ten languages",
    "ᛚ": "the settings",
    "ᛟ": "the credits",
}


def _read(name):
    with open(os.path.join(HERE, name), encoding="utf-8-sig") as fh:
        return fh.read()


def _default(key):
    """The default of the config entry with this key, from ConfigManager.cs (numbers, booleans, KeyCode)."""
    m = re.search(r'Bind\(\w+,\s*"%s",\s*([^,]+),' % re.escape(key), _read("ConfigManager.cs"))
    if not m:
        raise SystemExit(f"readme_gen: no default for {key!r} in ConfigManager.cs")
    raw = m.group(1).strip()
    if raw in ("true", "false"):
        return raw == "true"
    if raw.startswith("KeyCode."):
        return raw[len("KeyCode."):]
    return float(raw.rstrip("fF"))


def _n(value):
    return f"{int(value):,}" if float(value) == int(value) else f"{value:g}"


def stack(forge):
    return f"{_n(_default('Stack Multiplier'))}×"


def weight(forge):
    return f"{_n(_default('Weight Multiplier'))}×"


def single(forge):
    return _n(_default("Single Items Stack Size"))


def max_count(forge):
    return _n(_default("Harvest All Max Count"))


def stack_example(forge):
    m = _default("Stack Multiplier")
    return f"50 wood becomes {_n(50 * m)}, 20 trophies become {_n(20 * m)}"


def ledger(forge):
    m = _default("Stack Multiplier")
    w = _default("Weight Multiplier")
    out = [
        "**What StackIT does out of the box.**",
        "",
        "| What | Out of the box |",
        "|---|---|",
        f"| 📦 **Stacks** | **{_n(m)}×** vanilla: 50 wood becomes {_n(50 * m)}, 30 iron becomes {_n(30 * m)} |",
        f"| 🗝️ **Items the game keeps at one** | stack to **{_n(_default('Single Items Stack Size'))}** |",
        f"| 🪶 **Weight** | **{_n(w)}×** vanilla: a log that weighs 2 weighs {_n(2 * w)} |",
        f"| 🌾 **Harvest All** | {'on' if _default('Harvest All') else 'off'}, {_n(_default('Harvest All Radius'))} m, up to {_n(_default('Harvest All Max Count'))} plants, key {_default('Harvest All Modifier')} |",
        "",
        "<details>",
        "<summary>📜 <b>The whole ledger</b> — ceilings, floors and pickup</summary>",
        "",
        "| What | Out of the box |",
        "|---|---|",
        f"| **Largest stack StackIT makes** | {_n(_default('Max Stack Size'))} |",
        f"| **Lightest an item can get** | {_n(_default('Minimum Item Weight'))} (weightless items stay weightless) |",
        f"| **Weight Reduction Bonus** | {_n(_default('Weight Reduction Bonus (%)'))}% |",
        f"| **Carry limit** | vanilla's {VANILLA_CARRY} plus {_n(_default('Extra Carry Weight'))} |",
        f"| **Auto Pickup Range** | {_n(_default('Auto Pickup Range'))} m (vanilla) |",
        f"| **Harvest All takes only the same plant** | {'yes' if _default('Harvest All Same Type Only') else 'no'} |",
        "",
        "</details>",
    ]
    return "\n".join(out)
