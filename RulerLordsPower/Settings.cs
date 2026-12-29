using System;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Common;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Library;

namespace RulerLordsPower
{
    public sealed class ModSettingsData
    {
        public bool EnableKingdomRulers { get; set; } = true;
        public int KingdomRulerAttributes { get; set; } = 10;
        public int KingdomRulerFocus { get; set; } = 10;
        public int KingdomRulerSkills { get; set; } = 300;

        public bool EnableClanRulers { get; set; } = false;
        public int ClanRulerAttributes { get; set; } = 8;
        public int ClanRulerFocus { get; set; } = 7;
        public int ClanRulerSkills { get; set; } = 220;

        public bool EnableVassalLords { get; set; } = false;
        public int VassalLordAttributes { get; set; } = 6;
        public int VassalLordFocus { get; set; } = 5;
        public int VassalLordSkills { get; set; } = 150;

        public bool EnableWanderers { get; set; } = false;
        public int WandererAttributes { get; set; } = 5;
        public int WandererFocus { get; set; } = 5;
        public int WandererSkills { get; set; } = 120;
    }

    public static class McmManager
    {
        public static ModSettingsData Data { get; } = new ModSettingsData();
        private static FluentGlobalSettings _registeredSettings;

        public static void Register()
        {
            Unregister();
            DetectedGameCaps caps = GameCapDetector.DetectCaps();

            Data.KingdomRulerAttributes = MBMath.ClampInt(Data.KingdomRulerAttributes, 1, caps.MaxAttribute);
            Data.KingdomRulerFocus = MBMath.ClampInt(Data.KingdomRulerFocus, 0, caps.MaxFocus);
            Data.KingdomRulerSkills = MBMath.ClampInt(Data.KingdomRulerSkills, 0, caps.MaxSkill);

            Data.ClanRulerAttributes = MBMath.ClampInt(Data.ClanRulerAttributes, 1, caps.MaxAttribute);
            Data.ClanRulerFocus = MBMath.ClampInt(Data.ClanRulerFocus, 0, caps.MaxFocus);
            Data.ClanRulerSkills = MBMath.ClampInt(Data.ClanRulerSkills, 0, caps.MaxSkill);

            Data.VassalLordAttributes = MBMath.ClampInt(Data.VassalLordAttributes, 1, caps.MaxAttribute);
            Data.VassalLordFocus = MBMath.ClampInt(Data.VassalLordFocus, 0, caps.MaxFocus);
            Data.VassalLordSkills = MBMath.ClampInt(Data.VassalLordSkills, 0, caps.MaxSkill);

            Data.WandererAttributes = MBMath.ClampInt(Data.WandererAttributes, 1, caps.MaxAttribute);
            Data.WandererFocus = MBMath.ClampInt(Data.WandererFocus, 0, caps.MaxFocus);
            Data.WandererSkills = MBMath.ClampInt(Data.WandererSkills, 0, caps.MaxSkill);

            var builder = BaseSettingsBuilder.Create("RulerLordsPower_v1", "Ruler Lords Power")
                .SetFormat("json2")
                .SetFolderName("RulerLordsPower")
                .SetSubFolder("");

            AddSection(builder, 0, "1. Kingdom Rulers Only", "KingdomRulers", HeroCategory.KingdomRulers, caps,
                () => Data.EnableKingdomRulers, v => Data.EnableKingdomRulers = v,
                () => Data.KingdomRulerAttributes, v => Data.KingdomRulerAttributes = v,
                () => Data.KingdomRulerFocus, v => Data.KingdomRulerFocus = v,
                () => Data.KingdomRulerSkills, v => Data.KingdomRulerSkills = v);

            AddSection(builder, 1, "2. Clan Rulers Only (Non-Kingdom Rulers)", "ClanRulers", HeroCategory.ClanRulers, caps,
                () => Data.EnableClanRulers, v => Data.EnableClanRulers = v,
                () => Data.ClanRulerAttributes, v => Data.ClanRulerAttributes = v,
                () => Data.ClanRulerFocus, v => Data.ClanRulerFocus = v,
                () => Data.ClanRulerSkills, v => Data.ClanRulerSkills = v);

            AddSection(builder, 2, "3. All Vassal & Non-Ruler Lords", "VassalLords", HeroCategory.VassalLords, caps,
                () => Data.EnableVassalLords, v => Data.EnableVassalLords = v,
                () => Data.VassalLordAttributes, v => Data.VassalLordAttributes = v,
                () => Data.VassalLordFocus, v => Data.VassalLordFocus = v,
                () => Data.VassalLordSkills, v => Data.VassalLordSkills = v);

            AddSection(builder, 3, "4. Wanderers & Recruitable Heroes", "Wanderers", HeroCategory.Wanderers, caps,
                () => Data.EnableWanderers, v => Data.EnableWanderers = v,
                () => Data.WandererAttributes, v => Data.WandererAttributes = v,
                () => Data.WandererFocus, v => Data.WandererFocus = v,
                () => Data.WandererSkills, v => Data.WandererSkills = v);

            _registeredSettings = builder.BuildAsGlobal();
            _registeredSettings.Register();
        }

        private static void AddSection(
            ISettingsBuilder builder, int groupOrder, string groupTitle, string idPrefix, HeroCategory category, DetectedGameCaps caps,
            Func<bool> getEnable, Action<bool> setEnable,
            Func<int> getAttr, Action<int> setAttr,
            Func<int> getFocus, Action<int> setFocus,
            Func<int> getSkill, Action<int> setSkill)
        {
            builder.CreateGroup(groupTitle, group => group
                .SetGroupOrder(groupOrder)
                .AddToggle($"Enable_{idPrefix}", $"Enable {groupTitle}",
                    new ProxyRef<bool>(getEnable, setEnable),
                    b => b.SetOrder(0).SetRequireRestart(false)
                          .SetHintText($"Master toggle: When OFF, {groupTitle} will not be modified on new game start."))
                .AddInteger($"Attr_{idPrefix}", $"Set All Attributes (1 - {caps.MaxAttribute})", 1, caps.MaxAttribute,
                    new ProxyRef<int>(getAttr, setAttr),
                    b => b.SetOrder(1).SetRequireRestart(false)
                          .SetHintText($"Sets all 6 attributes. Detected game max: {caps.MaxAttribute}."))
                .AddInteger($"Focus_{idPrefix}", $"Set All Focus Points (0 - {caps.MaxFocus})", 0, caps.MaxFocus,
                    new ProxyRef<int>(getFocus, setFocus),
                    b => b.SetOrder(2).SetRequireRestart(false)
                          .SetHintText($"Sets focus across all 18 skills. Detected max focus cap: {caps.MaxFocus}."))
                .AddInteger($"Skill_{idPrefix}", $"Set All Skills (0 - {caps.MaxSkill})", 0, caps.MaxSkill,
                    new ProxyRef<int>(getSkill, setSkill),
                    b => b.SetOrder(3).SetRequireRestart(false)
                          .SetHintText($"Sets all 18 skill levels. Detected max skill cap: {caps.MaxSkill}."))
                .AddButton($"ApplyNow_{idPrefix}", "Apply Now to Current Save",
                    new ProxyRef<Action>(() => () => RulerLordsPowerBehavior.ApplyCategoryManually(category), _ => { }),
                    "Apply",
                    b => b.SetOrder(4).SetRequireRestart(false)
                          .SetHintText($"Immediately applies these settings to {groupTitle} in your current save."))
            );
        }

        public static void Unregister()
        {
            if (_registeredSettings != null)
            {
                _registeredSettings.Unregister();
                _registeredSettings = null;
            }
        }
    }

    public readonly struct DetectedGameCaps
    {
        public int MaxAttribute { get; }
        public int MaxFocus { get; }
        public int MaxSkill { get; }

        public DetectedGameCaps(int maxAttribute, int maxFocus, int maxSkill)
        {
            MaxAttribute = maxAttribute;
            MaxFocus = maxFocus;
            MaxSkill = maxSkill;
        }
    }

    public static class GameCapDetector
    {
        public static DetectedGameCaps DetectCaps()
        {
            int maxAttr = 10;
            int maxFocus = 10;
            int maxSkill = 330;

            try
            {
                CharacterDevelopmentModel devModel = Campaign.Current?.Models?.CharacterDevelopmentModel;
                if (devModel != null)
                {
                    if (devModel.MaxAttribute > 0)
                        maxAttr = devModel.MaxAttribute;

                    if (devModel.MaxFocusPerSkill > maxFocus)
                        maxFocus = devModel.MaxFocusPerSkill;

                    int detectedMax = 330;
                    for (int lvl = 331; lvl <= 1023; lvl++)
                    {
                        int xp = devModel.GetXpRequiredForSkillLevel(lvl);
                        if (xp <= 0 || xp == int.MaxValue)
                            break;

                        detectedMax = lvl;
                    }

                    maxSkill = detectedMax;
                }
            }
            catch
            {
            }

            return new DetectedGameCaps(maxAttr, maxFocus, maxSkill);
        }
    }
}
