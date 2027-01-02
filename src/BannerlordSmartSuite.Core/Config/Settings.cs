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

        private static volatile Settings _fallbackInstance;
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

        public static bool TryGetLoadedInstance(out Settings settings)
        {
            try
            {
                settings = AttributeGlobalSettings<Settings>.Instance;
                return settings != null;
            }
            catch
            {
                settings = null;
                return false;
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

        [SettingPropertyBool("Fade Out Dismounted Captain Mounts", Order = 11, RequireRestart = false, HintText = "Remove dismounted infantry captains' horses from the battlefield. Disable to leave riderless mounts behind.")]
        [SettingPropertyGroup("1. Smart Captain")]
        public bool FadeOutDismountedCaptainMounts { get; set; } = true;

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

        [SettingPropertyBool("Separate War Horse Quota", Order = 10, RequireRestart = false, HintText = "Track regular mounts and war horses separately so cheap mounts do not starve Tier 3+ cavalry upgrades.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool SeparateWarHorseQuota { get; set; } = true;

        [SettingPropertyInteger("Target War Horse Buffer", 0, 50, "0", Order = 11, RequireRestart = false, HintText = "Target reserve count of war horses to maintain when Separate War Horse Quota is enabled.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public int TargetWarHorseBuffer { get; set; } = 5;

        [SettingPropertyBool("Avoid Overburdened Food Buying", Order = 12, RequireRestart = false, HintText = "Stop buying bulk food when adding it would push the party over carry capacity.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool AvoidOverburdenedFoodBuy { get; set; } = true;

        [SettingPropertyBool("Skip Crafted Weapons When Selling", Order = 13, RequireRestart = false, HintText = "Never auto-sell player-crafted weapons.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool AutoSellSkipCraftedWeapons { get; set; } = true;

        [SettingPropertyInteger("Auto Recruit Min Morale", 0, 100, "0", Order = 14, RequireRestart = false, HintText = "Minimum party morale required before auto-recruiting prisoners.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public int AutoRecruitMinMorale { get; set; } = 40;

        [SettingPropertyBool("Auto Recruit Exclude Bandits", Order = 15, RequireRestart = false, HintText = "Do not auto-recruit bandit prisoners to avoid extra morale penalties.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public bool AutoRecruitExcludeBandits { get; set; } = false;

        [SettingPropertyInteger("Auto Ransom Max Tier", 1, 6, "0", Order = 16, RequireRestart = false, HintText = "Only auto-ransom non-hero prisoners up to this tier so higher-tier captives can be recruited.")]
        [SettingPropertyGroup("6. Smart Steward")]
        public int AutoRansomMaxTier { get; set; } = 6;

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

        [SettingPropertyBool("Apply To Clan Family Members", Order = 4, RequireRestart = false, HintText = "Allow Smart Companion to auto-equip and auto-allocate points for spouse, siblings, and adult children.")]
        [SettingPropertyGroup("7. Smart Companion")]
        public bool ApplyCompanionToClanFamily { get; set; } = false;

        [SettingPropertyBool("Companion Notifications Enabled", Order = 5, RequireRestart = false, HintText = "Display a summary notification when companion points are spent or gear is upgraded.")]
        [SettingPropertyGroup("7. Smart Companion")]
        public bool CompanionNotificationsEnabled { get; set; } = false;

        #endregion

        #region 8. Diagnostics

        [SettingPropertyBool("Diagnostics Enabled", Order = 0, RequireRestart = false, HintText = "Record recent automated decisions across Smart Suite modules for inspection.")]
        [SettingPropertyGroup("8. Diagnostics")]
        public bool DiagnosticsEnabled { get; set; } = true;

        [SettingPropertyBool("Diagnostics Hotkey Enabled", Order = 1, RequireRestart = false, HintText = "Allow opening the diagnostics overlay on the campaign map with Ctrl + Shift + D.")]
        [SettingPropertyGroup("8. Diagnostics")]
        public bool DiagnosticsHotkeyEnabled { get; set; } = true;

        #endregion

        #region 9. Smart Smithing

        [SettingPropertyBool("Smart Smithing Enabled", Order = 0, RequireRestart = false, HintText = "Automatically smelt unlocked low-tier weapons and refine charcoal when entering towns with a smithy.")]
        [SettingPropertyGroup("9. Smart Smithing")]
        public bool SmartSmithingEnabled { get; set; } = false;

        [SettingPropertyInteger("Auto Smelt Max Tier", 1, 6, "0", Order = 1, RequireRestart = false, HintText = "Maximum tier of unlocked, non-crafted, non-quest weapons eligible for auto-smelting.")]
        [SettingPropertyGroup("9. Smart Smithing")]
        public int SmithingAutoSmeltMaxTier { get; set; } = 2;

        [SettingPropertyInteger("Minimum Smithing Stamina", 0, 100, "0", Order = 2, RequireRestart = false, HintText = "Keep at least this much smithing stamina before stopping automated smelting or refining.")]
        [SettingPropertyGroup("9. Smart Smithing")]
        public int SmithingMinStamina { get; set; } = 20;

        [SettingPropertyBool("Auto Refine Charcoal", Order = 3, RequireRestart = false, HintText = "Automatically refine hardwood into charcoal when charcoal stock is low.")]
        [SettingPropertyGroup("9. Smart Smithing")]
        public bool SmithingAutoRefineCharcoal { get; set; } = true;

        [SettingPropertyBool("Smithing Notifications Enabled", Order = 4, RequireRestart = false, HintText = "Show summary notifications for automated smithing actions.")]
        [SettingPropertyGroup("9. Smart Smithing")]
        public bool SmithingNotificationsEnabled { get; set; } = true;

        #endregion

        #region 10. Smart Trade

        [SettingPropertyBool("Smart Trade Enabled", Order = 0, RequireRestart = false, HintText = "Monitor town market trade bargains and player workshop profitability.")]
        [SettingPropertyGroup("10. Smart Trade")]
        public bool SmartTradeEnabled { get; set; } = true;

        [SettingPropertyInteger("Minimum Profit Margin (%)", 5, 100, "#0'%'", Order = 1, RequireRestart = false, HintText = "Minimum discount vs global average price to flag a trade good as a bargain.")]
        [SettingPropertyGroup("10. Smart Trade")]
        public int TradeMinProfitPercent { get; set; } = 25;

        [SettingPropertyInteger("Low Workshop Profit Threshold", 0, 1000, "0", Order = 2, RequireRestart = false, HintText = "Alert when a player workshop earns less than this daily profit.")]
        [SettingPropertyGroup("10. Smart Trade")]
        public int TradeLowWorkshopProfitThreshold { get; set; } = 100;

        [SettingPropertyBool("Trade Alerts Enabled", Order = 3, RequireRestart = false, HintText = "Display notifications for market bargains and underperforming workshops.")]
        [SettingPropertyGroup("10. Smart Trade")]
        public bool TradeAlertsEnabled { get; set; } = true;

        #endregion

        #region 11. Smart Garrison

        [SettingPropertyBool("Smart Garrison Enabled", Order = 0, RequireRestart = false, HintText = "Automatically tune player settlement garrison wage limits between border/wartime and interior/peacetime fiefs.")]
        [SettingPropertyGroup("11. Smart Garrison")]
        public bool SmartGarrisonEnabled { get; set; } = false;

        [SettingPropertyInteger("Border Garrison Wage Limit", 100, 5000, "0", Order = 1, RequireRestart = false, HintText = "Base daily garrison wage budget for settlements near hostile factions.")]
        [SettingPropertyGroup("11. Smart Garrison")]
        public int GarrisonBorderWageLimit { get; set; } = 1200;

        [SettingPropertyInteger("Interior Garrison Wage Limit", 100, 5000, "0", Order = 2, RequireRestart = false, HintText = "Base daily garrison wage budget for safe interior settlements.")]
        [SettingPropertyGroup("11. Smart Garrison")]
        public int GarrisonInteriorWageLimit { get; set; } = 500;

        [SettingPropertyFloatingInteger("Wartime Budget Multiplier", 1.0f, 3.0f, "0.0'x'", Order = 3, RequireRestart = false, HintText = "Multiplier applied to garrison wage limits while the player clan is at war.")]
        [SettingPropertyGroup("11. Smart Garrison")]
        public float GarrisonWarBudgetMultiplier { get; set; } = 1.5f;

        [SettingPropertyBool("Garrison Notifications Enabled", Order = 4, RequireRestart = false, HintText = "Display notifications when garrison wage limits are updated.")]
        [SettingPropertyGroup("11. Smart Garrison")]
        public bool GarrisonNotificationsEnabled { get; set; } = true;

        #endregion

        #region 12. Smart Diplomacy

        [SettingPropertyBool("Smart Diplomacy Enabled", Order = 0, RequireRestart = false, HintText = "Provide alerts for wars, peace treaties, held lord prisoners, and low kingdom influence.")]
        [SettingPropertyGroup("12. Smart Diplomacy")]
        public bool SmartDiplomacyEnabled { get; set; } = true;

        [SettingPropertyInteger("Low Influence Warning Threshold", 0, 2000, "0", Order = 1, RequireRestart = false, HintText = "Warn when clan influence falls below this level while part of a kingdom.")]
        [SettingPropertyGroup("12. Smart Diplomacy")]
        public int DiplomacyLowInfluenceThreshold { get; set; } = 100;

        [SettingPropertyBool("Diplomacy Notifications Enabled", Order = 2, RequireRestart = false, HintText = "Display notifications for diplomacy alerts and prisoner lord reminders.")]
        [SettingPropertyGroup("12. Smart Diplomacy")]
        public bool DiplomacyNotificationsEnabled { get; set; } = true;

        #endregion

        #region 13. Smart Arena

        [SettingPropertyBool("Smart Arena Enabled", Order = 0, RequireRestart = false, HintText = "Notify when entering a town that hosts an active tournament and display its prize value.")]
        [SettingPropertyGroup("13. Smart Arena")]
        public bool SmartArenaEnabled { get; set; } = true;

        [SettingPropertyInteger("Minimum Prize Value Alert", 0, 50000, "0", Order = 1, RequireRestart = false, HintText = "Only notify for tournaments whose prize item value meets or exceeds this amount (0 = always).")]
        [SettingPropertyGroup("13. Smart Arena")]
        public int ArenaMinPrizeValue { get; set; } = 0;

        [SettingPropertyBool("Arena Notifications Enabled", Order = 2, RequireRestart = false, HintText = "Display in-game tournament notifications.")]
        [SettingPropertyGroup("13. Smart Arena")]
        public bool ArenaNotificationsEnabled { get; set; } = true;

        #endregion

        #region 14. Smart Recruit

        [SettingPropertyBool("Smart Recruit Enabled", Order = 0, RequireRestart = false, HintText = "Automatically recruit available troops from friendly towns and villages while respecting gold reserve and party size.")]
        [SettingPropertyGroup("14. Smart Recruit")]
        public bool SmartRecruitEnabled { get; set; } = false;

        [SettingPropertyInteger("Recruit Minimum Gold Reserve", 0, 500000, "0", Order = 1, RequireRestart = false, HintText = "Stop recruiting if player gold would fall below this amount.")]
        [SettingPropertyGroup("14. Smart Recruit")]
        public int RecruitMinGoldReserve { get; set; } = 5000;

        [SettingPropertyBool("Prefer Noble Recruits", Order = 2, RequireRestart = false, HintText = "Prioritize recruiting noble/higher-tier volunteers first.")]
        [SettingPropertyGroup("14. Smart Recruit")]
        public bool RecruitPreferNoble { get; set; } = true;

        [SettingPropertyBool("Preferred Culture Only", Order = 3, RequireRestart = false, HintText = "Only auto-recruit volunteers matching the player clan culture.")]
        [SettingPropertyGroup("14. Smart Recruit")]
        public bool RecruitPreferredCultureOnly { get; set; } = false;

        [SettingPropertyBool("Recruit Notifications Enabled", Order = 4, RequireRestart = false, HintText = "Display summary notifications when troops are recruited.")]
        [SettingPropertyGroup("14. Smart Recruit")]
        public bool RecruitNotificationsEnabled { get; set; } = true;

        #endregion

        #region 15. Smart Logistics

        [SettingPropertyBool("Smart Logistics Enabled", Order = 0, RequireRestart = false, HintText = "Monitor food supply, wounded ratio, morale, overburdened state, and daily gold runway.")]
        [SettingPropertyGroup("15. Smart Logistics")]
        public bool SmartLogisticsEnabled { get; set; } = true;

        [SettingPropertyInteger("Low Food Warning Days", 1, 30, "0", Order = 1, RequireRestart = false, HintText = "Alert when estimated food supply drops below this many days.")]
        [SettingPropertyGroup("15. Smart Logistics")]
        public int LogisticsMinFoodDays { get; set; } = 5;

        [SettingPropertyInteger("Max Wounded Ratio (%)", 5, 90, "#0'%'", Order = 2, RequireRestart = false, HintText = "Alert when wounded party members reach or exceed this percentage.")]
        [SettingPropertyGroup("15. Smart Logistics")]
        public int LogisticsMaxWoundedPercent { get; set; } = 35;

        [SettingPropertyInteger("Low Morale Warning Threshold", 10, 90, "0", Order = 3, RequireRestart = false, HintText = "Alert when party morale falls below this threshold.")]
        [SettingPropertyGroup("15. Smart Logistics")]
        public int LogisticsMinMorale { get; set; } = 45;

        [SettingPropertyInteger("Wage Runway Warning Days", 1, 30, "0", Order = 4, RequireRestart = false, HintText = "Alert when current gold covers fewer than this many days of net daily expenses.")]
        [SettingPropertyGroup("15. Smart Logistics")]
        public int LogisticsWageRunwayDays { get; set; } = 5;

        [SettingPropertyInteger("Alert Cooldown Days", 1, 14, "0", Order = 5, RequireRestart = false, HintText = "Minimum in-game days between repeated alerts of the same logistics warning type.")]
        [SettingPropertyGroup("15. Smart Logistics")]
        public int LogisticsAlertCooldownDays { get; set; } = 2;

        #endregion

        #region 16. Smart Loadout

        [SettingPropertyBool("Smart Loadout Enabled", Order = 0, RequireRestart = false, HintText = "Adds an auto-equip button (and Ctrl + Shift + L hotkey) to the Inventory screen to equip best armor, mount, and weapons for the hero's captain role.")]
        [SettingPropertyGroup("16. Smart Loadout")]
        public bool SmartLoadoutEnabled { get; set; } = true;

        [SettingPropertyDropdown("Loadout Role Focus", Order = 1, RequireRestart = false, HintText = "Override automatic captain-role detection when using the Inventory Smart Loadout button.")]
        [SettingPropertyGroup("16. Smart Loadout")]
        public Dropdown<string> SmartLoadoutRoleFocus { get; set; } = new Dropdown<string>(new string[] { "Auto (Best Role)", "Shield Infantry", "Shock Infantry", "Archer", "Crossbow", "Cavalry", "Horse Archer", "Governor / Steward" }, 0);

        [SettingPropertyBool("Equip Role Weapons", Order = 2, RequireRestart = false, HintText = "Also equip best matching weapons, shield, and ammo for the hero's captain role.")]
        [SettingPropertyGroup("16. Smart Loadout")]
        public bool SmartLoadoutEquipWeapons { get; set; } = true;

        [SettingPropertyBool("Equip Mount And Harness", Order = 3, RequireRestart = false, HintText = "Equip best mount and matching harness for mounted captain roles (or upgrade existing mount).")]
        [SettingPropertyGroup("16. Smart Loadout")]
        public bool SmartLoadoutEquipMount { get; set; } = true;

        [SettingPropertyBool("Respect Horse Reserve", Order = 4, RequireRestart = false, HintText = "Do not pull a mount from inventory if horse count is at or below Smart Troop's Minimum Horse Reserve.")]
        [SettingPropertyGroup("16. Smart Loadout")]
        public bool SmartLoadoutRespectHorseReserve { get; set; } = true;

        [SettingPropertyBool("Skip Crafted Weapons", Order = 5, RequireRestart = false, HintText = "Ignore player-crafted weapons when choosing Smart Loadout weapons.")]
        [SettingPropertyGroup("16. Smart Loadout")]
        public bool SmartLoadoutSkipCraftedWeapons { get; set; } = false;

        [SettingPropertyBool("Loadout Notifications Enabled", Order = 6, RequireRestart = false, HintText = "Display a summary notification after applying Smart Loadout.")]
        [SettingPropertyGroup("16. Smart Loadout")]
        public bool SmartLoadoutNotificationsEnabled { get; set; } = true;

        #endregion
    }
}
