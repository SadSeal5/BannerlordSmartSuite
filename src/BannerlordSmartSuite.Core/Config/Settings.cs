using System;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Common;

namespace BannerlordSmartSuite.Core.Config
{
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "BannerlordSmartSuite";
        public override string DisplayName => "Bannerlord Smart Suite";
        public override string FolderName => "BannerlordSmartSuite";
        public override string FormatType => "json2";

        private static Settings _fallbackInstance;
        public static new Settings Instance
        {
            get
            {
                try
                {
                    return AttributeGlobalSettings<Settings>.Instance ?? (_fallbackInstance ??= new Settings());
                }
                catch
                {
                    return _fallbackInstance ??= new Settings();
                }
            }
        }

        #region General

        [SettingPropertyBool("Mod Enabled", Order = 0, RequireRestart = false, HintText = "Master switch to enable or disable the entire suite.")]
        [SettingPropertyGroup("General")]
        public bool ModEnabled { get; set; } = true;

        [SettingPropertyBool("Debug Logging", Order = 1, RequireRestart = false, HintText = "Enable detailed logging to Bannerlord debug stream.")]
        [SettingPropertyGroup("General")]
        public bool DebugLogging { get; set; } = false;

        [SettingPropertyDropdown("Language", Order = 2, RequireRestart = false, HintText = "Language for Smart Suite notifications and UI text. Auto uses the game language.")]
        [SettingPropertyGroup("General")]
        public Dropdown<string> Language { get; set; } = new Dropdown<string>(new string[] { "Auto", "English", "Türkçe" }, 0);

        #endregion

        #region 1. Smart Captain

        [SettingPropertyBool("Smart Captain Enabled", Order = 0, RequireRestart = false, HintText = "Enable or disable intelligent captain assignment.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool SmartCaptainEnabled { get; set; } = true;

        [SettingPropertyBool("Optimize Main Hero", Order = 1, RequireRestart = false, HintText = "Whether the player character is evaluated and assigned to captain roles.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool OptimizeMainHero { get; set; } = true;

        [SettingPropertyBool("Auto Assign On Deployment", Order = 2, RequireRestart = false, HintText = "Whether Order of Battle automatically assigns optimal captains to formations.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool AutoAssignOnDeployment { get; set; } = true;

        [SettingPropertyBool("Mid-Battle Succession", Order = 3, RequireRestart = false, HintText = "Whether captaincy passes to the next best companion if the current formation captain falls in battle.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool MidBattleSuccession { get; set; } = true;

        [SettingPropertyBool("Dismount Mounted Infantry Captains", Order = 4, RequireRestart = false, HintText = "Preference for foot captains in infantry formations, dismounting mounted captains who lead infantry.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool DismountMountedInfantryCaptains { get; set; } = true;

        [SettingPropertyBool("Dismount Player If Infantry Captain", Order = 5, RequireRestart = false, HintText = "Allow forcibly dismounting the player if player character is captain of an infantry formation.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool DismountPlayerIfInfantryCaptain { get; set; } = false;

        [SettingPropertyBool("Exclude Civilian And Arena Missions", Order = 6, RequireRestart = false, HintText = "Skip captain assignment in tournaments, arena practice, tavern brawls, and hideout raids.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool ExcludeCivilianAndArenaMissions { get; set; } = true;

        [SettingPropertyBool("Weight Captain Survivability", Order = 7, RequireRestart = false, HintText = "Factor hero armor and durability into captain score so resilient leaders are favored.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool WeightCaptainSurvivability { get; set; } = true;

        [SettingPropertyBool("Require Player General", Order = 8, RequireRestart = false, HintText = "Require the player party to be the army/battle general before auto-assigning captains.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool RequirePlayerGeneral { get; set; } = true;

        [SettingPropertyBool("Show Captain Assignment Summary", Order = 9, RequireRestart = false, HintText = "Display a summary notification of assigned formation captains on deployment.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool ShowCaptainAssignmentSummary { get; set; } = false;

        [SettingPropertyBool("Weight Banner Bonus", Order = 10, RequireRestart = false, HintText = "Factor equipped banner bonuses into captain scoring for matching formations.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool WeightBannerBonus { get; set; } = true;

        #endregion

        #region 2. Auto Settlement Builder

        [SettingPropertyBool("Auto Settlement Builder Enabled", Order = 0, RequireRestart = false, HintText = "Enable or disable automatic settlement building queue.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public bool AutoSettlementBuilderEnabled { get; set; } = true;

        [SettingPropertyBool("Settlement Notifications Enabled", Order = 1, RequireRestart = false, HintText = "Display notifications when buildings or daily projects are auto-queued.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public bool SettlementNotificationsEnabled { get; set; } = true;

        [SettingPropertyInteger("Food Deficit Threshold", 0, 100, "0", Order = 2, RequireRestart = false, HintText = "Food stock threshold below which food buildings and daily projects are prioritized.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public int FoodDeficitThreshold { get; set; } = 10;

        [SettingPropertyFloatingInteger("Loyalty Critical Threshold", 0f, 100f, "#0", Order = 3, RequireRestart = false, HintText = "Loyalty threshold below which festivals or loyalty buildings are prioritized.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public float LoyaltyCriticalThreshold { get; set; } = 40f;

        [SettingPropertyFloatingInteger("Security Critical Threshold", 0f, 100f, "#0", Order = 4, RequireRestart = false, HintText = "Security threshold below which security buildings are prioritized.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public float SecurityCriticalThreshold { get; set; } = 40f;

        [SettingPropertyDropdown("Default Daily Project", Order = 5, RequireRestart = false, HintText = "Baseline daily project when settlement is healthy and has no crises.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public Dropdown<string> DefaultDailyProject { get; set; } = new Dropdown<string>(new string[] { "Housing", "Militia", "Irrigation", "Festivals", "KeepCurrent" }, 0);

        [SettingPropertyInteger("Max Building Queue Depth", 1, 3, "0", Order = 6, RequireRestart = false, HintText = "Maximum number of buildings allowed in the construction queue.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public int MaxBuildingQueueDepth { get; set; } = 1;

        [SettingPropertyBool("Emergency Rebellion Queue Pause", Order = 7, RequireRestart = false, HintText = "Pause town construction queues when loyalty drops below 25 so Festivals and Games can prevent rebellion (castles are not paused). The paused queue (including your manual choices) is restored automatically once loyalty recovers above Loyalty Critical Threshold + Daily Project Hysteresis (at least 35, at most 90).")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public bool EmergencyRebellionQueuePause { get; set; } = true;

        [SettingPropertyDropdown("Castle Default Daily Project", Order = 8, RequireRestart = false, HintText = "Default daily project for castles when healthy.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public Dropdown<string> CastleDefaultProject { get; set; } = new Dropdown<string>(new string[] { "Militia", "Housing", "Irrigation", "KeepCurrent" }, 0);

        [SettingPropertyBool("Auto Boost Construction Fund", Order = 9, RequireRestart = false, HintText = "Automatically inject gold into settlement construction reserves when player gold exceeds the minimum threshold.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public bool AutoBoostConstructionFund { get; set; } = false;

        [SettingPropertyInteger("Auto Boost Minimum Player Gold", 0, 2000000, "0", Order = 10, RequireRestart = false, HintText = "Gold the player always keeps: a construction fund boost only happens if at least this much gold is left afterwards.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public int AutoBoostMinPlayerGold { get; set; } = 150000;

        [SettingPropertyInteger("Auto Boost Fund Amount", 1000, 50000, "0", Order = 11, RequireRestart = false, HintText = "Gold amount to deposit when auto-boosting a settlement's construction fund.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public int AutoBoostFundAmount { get; set; } = 10000;

        [SettingPropertyFloatingInteger("Daily Project Hysteresis", 0f, 25f, "#0", Order = 12, RequireRestart = false, HintText = "Buffer margin above critical thresholds before switching away from crisis daily projects.")]
        [SettingPropertyGroup("2. Auto Settlement Builder")]
        public float DailyProjectHysteresis { get; set; } = 10f;

        #endregion

        #region 3. Smart Troop Upgrade

        [SettingPropertyBool("Smart Troop Upgrade Enabled", Order = 0, RequireRestart = false, HintText = "Enable or disable automatic troop upgrades.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool SmartTroopUpgradeEnabled { get; set; } = true;

        [SettingPropertyFloatingInteger("Shield Infantry Ratio (%)", 0f, 100f, "#0'%'", Order = 1, RequireRestart = false, HintText = "Target quota percentage for shield infantry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public float ShieldInfantryPercent { get; set; } = 40f;

        [SettingPropertyFloatingInteger("Shock Infantry Ratio (%)", 0f, 100f, "#0'%'", Order = 2, RequireRestart = false, HintText = "Target quota percentage for shock infantry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public float ShockInfantryPercent { get; set; } = 10f;

        [SettingPropertyFloatingInteger("Ranged Ratio (%)", 0f, 100f, "#0'%'", Order = 3, RequireRestart = false, HintText = "Target quota percentage for foot archers/crossbowmen.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public float RangedPercent { get; set; } = 25f;

        [SettingPropertyFloatingInteger("Cavalry Ratio (%)", 0f, 100f, "#0'%'", Order = 4, RequireRestart = false, HintText = "Target quota percentage for melee cavalry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public float CavalryPercent { get; set; } = 15f;

        [SettingPropertyFloatingInteger("Horse Archer Ratio (%)", 0f, 100f, "#0'%'", Order = 5, RequireRestart = false, HintText = "Target quota percentage for mounted archers.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public float HorseArcherPercent { get; set; } = 10f;

        [SettingPropertyInteger("Minimum Gold Reserve", 0, 100000, "0", Order = 6, RequireRestart = false, HintText = "Player gold reserve buffer. Upgrades will stop if gold would fall below this amount.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public int MinGoldReserve { get; set; } = 2000;

        [SettingPropertyInteger("Minimum Horse Reserve", 0, 50, "0", Order = 7, RequireRestart = false, HintText = "Preserve at least this many mount items in inventory before upgrading to cavalry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public int MinHorseReserve { get; set; } = 5;

        [SettingPropertyBool("Respect Locked Troops", Order = 8, RequireRestart = false, HintText = "Do not auto-upgrade troops that are locked in the party screen.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool RespectLockedTroops { get; set; } = true;

        [SettingPropertyBool("Prioritize Noble Troops", Order = 9, RequireRestart = false, HintText = "Give priority weighting to noble/elite troop lines when upgrading.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool PrioritizeNobleTroops { get; set; } = true;

        [SettingPropertyDropdown("Shield Infantry Culture Priority", Order = 10, RequireRestart = false, HintText = "Preferred culture for shield infantry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public Dropdown<string> ShieldCulturePriority { get; set; } = new Dropdown<string>(new string[] { "Sturgia", "Empire", "Vlandia", "Aserai", "Battania", "Khuzait" }, 0);

        [SettingPropertyDropdown("Ranged Foot Culture Priority", Order = 11, RequireRestart = false, HintText = "Preferred culture for ranged foot troops.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public Dropdown<string> RangedCulturePriority { get; set; } = new Dropdown<string>(new string[] { "Battania", "Empire", "Aserai", "Vlandia", "Khuzait", "Sturgia" }, 0);

        [SettingPropertyDropdown("Cavalry Culture Priority", Order = 12, RequireRestart = false, HintText = "Preferred culture for melee cavalry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public Dropdown<string> CavalryCulturePriority { get; set; } = new Dropdown<string>(new string[] { "Vlandia", "Empire", "Sturgia", "Aserai", "Khuzait", "Battania" }, 0);

        [SettingPropertyDropdown("Horse Archer Culture Priority", Order = 13, RequireRestart = false, HintText = "Preferred culture for horse archers.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public Dropdown<string> HorseArcherCulturePriority { get; set; } = new Dropdown<string>(new string[] { "Khuzait", "Aserai", "Empire" }, 0);

        [SettingPropertyDropdown("Shock Infantry Culture Priority", Order = 14, RequireRestart = false, HintText = "Preferred culture for shock infantry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public Dropdown<string> ShockCulturePriority { get; set; } = new Dropdown<string>(new string[] { "Sturgia", "Battania", "Empire", "Aserai", "Vlandia", "Khuzait" }, 0);

        [SettingPropertyBool("Allow Bandit Upgrades Without Perk", Order = 15, RequireRestart = false, HintText = "Allow upgrading bandit/outlaw troops without the Veteran's Respect Leadership perk.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool AllowBanditUpgradesWithoutPerk { get; set; } = false;

        [SettingPropertyBool("Consume Cheapest Horses First", Order = 16, RequireRestart = false, HintText = "Sort inventory mounts by value and consume lowest-value horses first when upgrading cavalry.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool ConsumeCheapestHorsesFirst { get; set; } = true;

        [SettingPropertyInteger("Max Troop Tier", 2, 6, "0", Order = 17, RequireRestart = false, HintText = "Maximum troop tier for automated upgrades to prevent excessive party wage inflation.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public int MaxTroopTier { get; set; } = 6;

        [SettingPropertyBool("Upgrade Clan Parties", Order = 18, RequireRestart = false, HintText = "Automatically upgrade troops in parties led by other clan members (caravans and other non-lord parties are excluded).")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool UpgradeClanParties { get; set; } = false;

        [SettingPropertyBool("Upgrade Garrisons", Order = 19, RequireRestart = false, HintText = "Automatically upgrade troops in player-owned settlement garrisons.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool UpgradeGarrisons { get; set; } = false;

        [SettingPropertyDropdown("Clan Party Gold Source", Order = 20, RequireRestart = false, HintText = "Gold pool used when upgrading troops in clan member parties.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public Dropdown<string> ClanPartyGoldSource { get; set; } = new Dropdown<string>(new string[] { "Clan Party Budget", "Player Gold" }, 0);

        [SettingPropertyBool("Normalize Role Quotas", Order = 21, RequireRestart = false, HintText = "Automatically normalize troop role percentages so they sum to 100%.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool NormalizeRoleQuotas { get; set; } = true;

        [SettingPropertyBool("Enable Tree Lookahead", Order = 22, RequireRestart = false, HintText = "Evaluate downstream upgrade branches so troops progress toward target roles.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool EnableTreeLookahead { get; set; } = true;

        [SettingPropertyBool("Show Upgrade Summary", Order = 23, RequireRestart = false, HintText = "Display a summary notification when troops are automatically upgraded.")]
        [SettingPropertyGroup("3. Smart Troop Upgrade")]
        public bool ShowUpgradeSummary { get; set; } = false;

        #endregion

        #region 4. Auto Dual Perks

        [SettingPropertyBool("Auto Dual Perks Enabled", Order = 0, RequireRestart = false, HintText = "Automatically unlocks alternative perks whenever a perk is chosen or skill threshold is met.")]
        [SettingPropertyGroup("4. Auto Dual Perks")]
        public bool AutoDualPerksEnabled { get; set; } = true;

        [SettingPropertyBool("Apply To Player", Order = 1, RequireRestart = false, HintText = "Grant dual perks to the main hero.")]
        [SettingPropertyGroup("4. Auto Dual Perks")]
        public bool DualPerksApplyToPlayer { get; set; } = true;

        [SettingPropertyBool("Apply To Companions", Order = 2, RequireRestart = false, HintText = "Grant dual perks to companion heroes and clan members.")]
        [SettingPropertyGroup("4. Auto Dual Perks")]
        public bool DualPerksApplyToCompanions { get; set; } = false;

        [SettingPropertyDropdown("Perk Grant Mode", Order = 3, RequireRestart = false, HintText = "Paired Choice grants the counterpart when a perk is chosen. Full Auto grants all perks matching skill requirement.")]
        [SettingPropertyGroup("4. Auto Dual Perks")]
        public Dropdown<string> PerkGrantMode { get; set; } = new Dropdown<string>(new string[] { "Paired Choice (When Picked)", "Full Auto Unlock (By Skill Level)" }, 0);

        [SettingPropertyBool("Perk Notifications Enabled", Order = 4, RequireRestart = false, HintText = "Show subtle notification when dual perks are granted.")]
        [SettingPropertyGroup("4. Auto Dual Perks")]
        public bool PerkNotificationsEnabled { get; set; } = false;

        [SettingPropertyBool("Apply To AI Lords", Order = 5, RequireRestart = false, HintText = "Grant dual perks to AI lords across the campaign.")]
        [SettingPropertyGroup("4. Auto Dual Perks")]
        public bool DualPerksApplyToAILords { get; set; } = false;

        #endregion

        #region 5. Smart Governor

        [SettingPropertyBool("Smart Governor Enabled", Order = 0, RequireRestart = false, HintText = "Enable or disable automatic governor and clan party role assignment.")]
        [SettingPropertyGroup("5. Smart Governor")]
        public bool SmartGovernorEnabled { get; set; } = true;

        [SettingPropertyBool("Auto Assign Governors", Order = 1, RequireRestart = false, HintText = "Automatically assign optimal idle clan heroes (not in any party, caravan or on a quest) as settlement governors. Heroes are never pulled out of your party.")]
        [SettingPropertyGroup("5. Smart Governor")]
        public bool AutoAssignGovernors { get; set; } = true;

        [SettingPropertyBool("Auto Assign Party Roles", Order = 2, RequireRestart = false, HintText = "Automatically assign optimal Surgeon, Quartermaster, Scout, and Engineer roles in the player party.")]
        [SettingPropertyGroup("5. Smart Governor")]
        public bool AutoAssignPartyRoles { get; set; } = true;

        [SettingPropertyBool("Respect Manual Assignments", Order = 3, RequireRestart = false, HintText = "Avoid overriding manually assigned settlement governors and party roles.")]
        [SettingPropertyGroup("5. Smart Governor")]
        public bool GovernorRespectManualAssignments { get; set; } = false;

        #endregion

        #region 6. Smart Steward

        [SettingPropertyBool("Smart Steward Enabled", Order = 0, RequireRestart = false, HintText = "Enable or disable automatic town market provisioning, loot selling, and prisoner management.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool SmartStewardEnabled { get; set; } = true;

        [SettingPropertyBool("Maintain Food Variety", Order = 1, RequireRestart = false, HintText = "Buy diverse food types when visiting towns to maximize Steward morale and XP bonuses.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool MaintainFoodVariety { get; set; } = true;

        [SettingPropertyInteger("Target Food Days", 5, 60, "0", Order = 2, RequireRestart = false, HintText = "Target number of days of food supply to maintain when buying provisions.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public int TargetFoodDays { get; set; } = 15;

        [SettingPropertyBool("Auto Buy War Horses For Quota", Order = 3, RequireRestart = false, HintText = "Automatically buy mounts and war horses in towns to meet upgrade and speed buffers.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool AutoBuyWarHorsesForQuota { get; set; } = true;

        [SettingPropertyInteger("Target Horse Buffer", 0, 50, "0", Order = 4, RequireRestart = false, HintText = "Target reserve count of mounts and war horses to keep in inventory.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public int TargetHorseBuffer { get; set; } = 10;

        [SettingPropertyInteger("Steward Minimum Gold Reserve", 0, 500000, "0", Order = 5, RequireRestart = false, HintText = "Minimum player gold to keep before Smart Steward purchases food or horses.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public int StewardMinGoldReserve { get; set; } = 5000;

        [SettingPropertyBool("Auto Sell Loot", Order = 6, RequireRestart = false, HintText = "Automatically sell unlocked low-tier equipment loot when entering towns.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool AutoSellLoot { get; set; } = false;

        [SettingPropertyInteger("Auto Sell Max Tier", 1, 6, "0", Order = 7, RequireRestart = false, HintText = "Maximum item tier eligible for automatic loot selling.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public int AutoSellMaxTier { get; set; } = 3;

        [SettingPropertyBool("Auto Recruit Prisoners", Order = 8, RequireRestart = false, HintText = "Automatically recruit compliant prisoners into the party when space is available.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool AutoRecruitPrisoners { get; set; } = false;

        [SettingPropertyBool("Auto Ransom Non-Hero Prisoners", Order = 9, RequireRestart = false, HintText = "Automatically ransom non-hero prisoners upon entering a town.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool AutoRansomNonHeroPrisoners { get; set; } = false;

        #endregion

        #region 7. Smart Companion

        [SettingPropertyBool("Smart Companion Enabled", Order = 0, RequireRestart = false, HintText = "Enable or disable automatic companion gear equipping and point allocation.")]
        [SettingPropertyGroup("7. Smart Companion")]
        public bool SmartCompanionEnabled { get; set; } = true;

        [SettingPropertyBool("Auto Equip Companions", Order = 1, RequireRestart = false, HintText = "Automatically equip companions with better unlocked gear from player inventory.")]
        [SettingPropertyGroup("7. Smart Companion")]
        public bool AutoEquipCompanions { get; set; } = false;

        [SettingPropertyBool("Auto Allocate Companion Points", Order = 2, RequireRestart = false, HintText = "Automatically spend unspent attribute and focus points for companions.")]
        [SettingPropertyGroup("7. Smart Companion")]
        public bool AutoAllocateCompanionPoints { get; set; } = false;

        [SettingPropertyDropdown("Companion Build Focus", Order = 3, RequireRestart = false, HintText = "Preferred specialization when equipping companions or allocating their points.")]
        [SettingPropertyGroup("7. Smart Companion")]
        public Dropdown<string> CompanionBuildFocus { get; set; } = new Dropdown<string>(new string[] { "Auto (From Best Role)", "Infantry Captain", "Ranged Captain", "Cavalry Captain", "Governor / Steward" }, 0);

        #endregion

        #region 8. Diagnostics

        [SettingPropertyBool("Diagnostics Enabled", Order = 0, RequireRestart = false, HintText = "Record recent automated decisions across Smart Suite modules for inspection.")]
        [SettingPropertyGroup("8. Diagnostics")]
        public bool DiagnosticsEnabled { get; set; } = true;

        [SettingPropertyBool("Diagnostics Hotkey Enabled", Order = 1, RequireRestart = false, HintText = "Allow opening the diagnostics overlay using the suite hotkey.")]
        [SettingPropertyGroup("8. Diagnostics")]
        public bool DiagnosticsHotkeyEnabled { get; set; } = true;

        #endregion
    }
}
