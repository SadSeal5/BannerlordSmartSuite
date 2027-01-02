# Bannerlord Smart Suite (`v1.7.0`)

A modular, plugin-based quality-of-life suite for **Mount & Blade II: Bannerlord**, configurable in-game via **MCM v5 (Mod Configuration Menu)** with automatic English and Turkish localization (`Auto`, `English`, `Türkçe`). Disabled modules are **never loaded into memory, never patched with Harmony, and never register campaign or mission behaviors**.

1. **Smart Captain**: Global optimal captain-to-formation assignment during deployment and mid-battle succession.
2. **Auto Settlement Builder**: Autonomous fief construction queue and daily project management.
3. **Smart Troop Upgrade**: Quota-driven troop upgrading with gold/mount reserves, tree lookahead, and clan party/garrison support.
4. **Auto Dual Perks**: Unlocks both branches of perk choices for the player, companions, and optionally AI lords.
5. **Smart Governor**: Optimal settlement governor and player party role assignment (`Scout`, `Quartermaster`, `Surgeon`, `Engineer`).
6. **Smart Steward**: Automated town provisioning, mount stocking, low-tier loot selling, and prisoner management.
7. **Smart Companion**: Automated companion armor/mount equipping and attribute/focus point allocation by archetype.
8. **Diagnostics**: In-memory decision log and `Ctrl + Shift + D` campaign overlay across all suite modules.
9. **Smart Smithing**: Stamina-aware low-tier weapon smelting and charcoal refining in friendly towns.
10. **Smart Trade**: Market bargain alerts and daily workshop profitability monitoring.
11. **Smart Garrison**: Automatic border/interior and wartime/peacetime garrison wage budget tuning.
12. **Smart Diplomacy**: War/peace diagnostics, held lord prisoner reminders, and low-influence alerts.
13. **Smart Arena**: Active tournament and prize value notifications on town entry.
14. **Smart Recruit**: Automated noble/culture-aware volunteer recruiting with gold and party-size reserves.
15. **Smart Logistics**: Cooldown-throttled alerts for food runway, wounded ratio, morale, overburdened state, and gold runway.
16. **Smart Loadout**: Adds a role-aware auto-equip button (and `Ctrl + Shift + L` hotkey) to the Inventory screen to equip best armor, mount/harness, and captain-role weapons via `InventoryLogic`.

---

## Features

### 1. Smart Captain
- Solves global captain-to-formation assignment via the Hungarian algorithm (`HungarianSolver`).
- Evaluates combat skills, leadership/tactics, captain perks, hero survivability, equipped banner bonuses (`WeightBannerBonus`), and formation weapon mix (bows, crossbows, thrown weapons, shields, two-handed weapons, polearms).
- Adapts scoring for `BattleEnvironment` (`Land` and `Naval` battles).
- Supports Order of Battle deployment auto-assignment, mission start assignment, and mid-battle succession when a captain falls.
- Optional dismount rules for mounted captains leading infantry formations, plus civilian/arena mission exclusion.

### 2. Auto Settlement Builder
- Monitors all player-owned towns and castles. The only saved state is a plain string listing queues paused for rebellion risk, so saves stay loadable without the mod.
- Prioritizes Loyalty, Food, and Security crises while deduplicating relief already queued in `BuildingsInProgress`, then falls back to construction speed, wartime fortifications, economy, and garrison buildings.
- Emergency rebellion pause moves a town's construction queue aside when loyalty drops below 25 and switches the daily project to Festivals and Games while it is paused (even if `LoyaltyCriticalThreshold` is below 25), and restores the same queue (including manually queued buildings; construction progress is kept) once loyalty recovers above `LoyaltyCriticalThreshold + DailyProjectHysteresis` (clamped to 35-90; the same point where the daily project leaves Festivals), or if the pause or builder is switched off. Castles are never paused because they have no festival project.
- Switches daily projects based on settlement needs with configurable hysteresis (`DailyProjectHysteresis`) to prevent flip-flopping near thresholds.
- Optional `AutoBoostConstructionFund` automatically deposits gold into settlement construction reserves when player gold exceeds the configured minimum.

### 3. Smart Troop Upgrade
- Configurable target army ratios across Shield Infantry, Shock Infantry, Ranged, Melee Cavalry, and Horse Archers, with optional automatic normalization to 100% (`NormalizeRoleQuotas`), splitting branching troop stacks across needed role quotas instead of upgrading an entire stack into one branch.
- Upgrade tree lookahead (`EnableTreeLookahead`) evaluates downstream troop branches so recruits advance toward needed roles.
- Enforces gold and mount reserve buffers, cheapest-horse-first consumption, max troop tier cap, locked troop/inventory protection, noble prioritization, and per-role culture priorities. Auto-upgrades give the party leader the same Leadership XP and fire the same upgrade event as upgrading in the party screen.
- Supports clan member parties (funded from either `Clan Party Budget` or `Player Gold` via `ClanPartyGoldSource`) and player-owned garrisons.
- Manual hotkey: `Ctrl + Shift + U` triggers an immediate upgrade pass.

### 4. Auto Dual Perks
- Grants counterpart perks in `Paired Choice (When Picked)` or `Full Auto Unlock (By Skill Level)` mode.
- Configurable targets: Player hero (default: enabled), Clan Companions (default: disabled), and AI Lords across the campaign (`DualPerksApplyToAILords`, default: disabled).
- Includes Harmony visual patches so perk screens reflect unlocked dual perks cleanly.

### 5. Smart Governor
- Solves optimal governor-to-settlement and hero-to-party-role (`Scout`, `Quartermaster`, `Surgeon`, `Engineer`) assignments using `HungarianSolver` and `GovernorScoring`; party roles only assign companions who outperform the player's own effective score so the leader keeps stronger roles.
- Weights culture match, settlement loyalty/food/construction crisis states, relevant skills, attributes, and matching governor/party-role perks, with an incumbency bonus so governors are not reshuffled between fiefs every day. Besieged settlements are left untouched.
- Only idle clan heroes become governors: heroes in your party, a clan party or a caravan, and heroes who are travelling or away on a quest, are never pulled out to govern.
- Configurable option to respect manual assignments (`GovernorRespectManualAssignments`).

### 6. Smart Steward
- Automatically maintains food variety and target food days (`MaintainFoodVariety`, `TargetFoodDays`) and stocks mounts/war horses (`AutoBuyWarHorsesForQuota`, `TargetHorseBuffer`) when entering friendly towns (not castles) while respecting `StewardMinGoldReserve`; loot sales and ransoms run first so their proceeds fund purchases.
- Optional `AutoSellLoot` sells unlocked non-food, non-mount, non-banner, non-trade-good equipment up to `AutoSellMaxTier` within buyer gold limits (`StewardPlanner`).
- Optional `AutoRecruitPrisoners` recruits compliant prisoners on hourly party ticks when party space allows, and `AutoRansomNonHeroPrisoners` ransoms non-hero prisoners in towns.

### 7. Smart Companion
- Evaluates companion archetypes (`InfantryCaptain`, `RangedCaptain`, `CavalryCaptain`, `GovernorSteward`) automatically from highest skills or via `CompanionBuildFocus` override (`CompanionOptimizer`).
- Optional `AutoEquipCompanions` equips higher-scoring unlocked armor (Head, Body, Leg, Gloves, Cape) and upgrades already-equipped mounts and matching-family horse harnesses from player inventory (unmounted companions are not given horses; quest items and armor restricted to the other gender are skipped). Post-battle processing waits until the encounter closes so newly looted upgrades are equipped before entering town. Inventory locks are matched per item and modifier, like the inventory screen.
- Optional `AutoAllocateCompanionPoints` spends unspent companion attribute and focus points along archetype-priority attributes and skills.

### 8. Diagnostics
- `SuiteDiagnostics` records recent automated decisions across all modules in an in-memory 100-entry ring buffer without altering save files.
- Press `Ctrl + Shift + D` on the campaign map (`DiagnosticsHotkeyEnabled`) to view the recent decision log formatted in English or Turkish (`DiagnosticsFormatter`) or clear history.

---

## Requirements
- Mount & Blade II: Bannerlord (`v1.5.x`)
- Harmony (`v2.2+`)
- MCM v5 (Mod Configuration Menu)

---

## Installation
Extract `BannerlordSmartSuite` into your Bannerlord `Modules/` directory:
`Mount & Blade II Bannerlord\Modules\BannerlordSmartSuite`

Activate `Bannerlord Smart Suite` in the Bannerlord launcher after Harmony and MCM v5.

---

## Building and Testing

### Build from Source
MSBuild reads game and workshop paths from `Directory.Build.props` (`BANNERLORD_GAME_DIR` and `BANNERLORD_WORKSHOP_DIR`), which can be overridden via CLI properties or a local `Directory.Build.props.user` file:

```powershell
dotnet build BannerlordSmartSuite.sln -c Release -p:BANNERLORD_GAME_DIR="C:\Path\To\Mount & Blade II Bannerlord" -p:BANNERLORD_WORKSHOP_DIR="C:\Path\To\steamapps\workshop\content\261550"
```

### Run Unit Tests
Run the full test suite locally against the compiled solution projects (`HungarianSolverTests`, `SettlementScoringTests`, `TroopQuotaCalculatorTests`, `SuiteDiagnosticsTests`, `GovernorScoringTests`, `StewardPlannerTests`, `CompanionOptimizerTests`, `DiagnosticsFormatterTests`):

```powershell
dotnet test tests/BannerlordSmartSuite.Tests/BannerlordSmartSuite.Tests.csproj -c Release
```

Run only the pure C# algorithmic tests (used in CI without Bannerlord game DLLs):

```powershell
dotnet test tests/BannerlordSmartSuite.Tests/BannerlordSmartSuite.Tests.csproj -c Release -p:CiPureTestsOnly=true
```

---

## License
MIT License. Created by SadSeal5.
