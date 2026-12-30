using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace RulerLordsPower
{
    public enum HeroCategory
    {
        KingdomRulers,
        ClanRulers,
        VassalLords,
        Wanderers
    }

    public class SubModule : MBSubModuleBase
    {
        private bool _mcmRegisteredOnMenu;

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (!_mcmRegisteredOnMenu)
            {
                _mcmRegisteredOnMenu = true;
                TryRegisterMcm();
            }
        }

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            TryRegisterMcm();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            if (game.GameType is Campaign && gameStarterObject is CampaignGameStarter starter)
            {
                starter.AddBehavior(new RulerLordsPowerBehavior());
            }
        }

        public override void OnGameInitializationFinished(Game game)
        {
            base.OnGameInitializationFinished(game);
            if (game.GameType is Campaign)
            {
                TryRegisterMcm();
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryRegisterMcm()
        {
            try
            {
                McmManager.Register();
            }
            catch
            {
                // MCMv5 not installed; mod will still run with ModSettingsData defaults
            }
        }
    }

    public class RulerLordsPowerBehavior : CampaignBehaviorBase
    {
        private static readonly FieldInfo HeroAttributesField =
            typeof(Hero).GetField("_heroAttributes", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo FocusPointsField =
            typeof(HeroDeveloper).GetField("_focusPoints", BindingFlags.Instance | BindingFlags.NonPublic);

        public override void RegisterEvents()
        {
            CampaignEvents.OnNewGameCreatedPartialFollowUpEndEvent.AddNonSerializedListener(this, OnNewGameCreatedEnd);
        }

        private void OnNewGameCreatedEnd(CampaignGameStarter starter)
        {
            ModSettingsData cfg = LoadConfigSafe();

            if (cfg.EnableKingdomRulers)
            {
                ApplyToCategory(HeroCategory.KingdomRulers, cfg);
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Ruler Lords Power] Kingdom Rulers stats applied on game start.",
                    Colors.Green));
            }

            if (cfg.EnableClanRulers)
            {
                ApplyToCategory(HeroCategory.ClanRulers, cfg);
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Ruler Lords Power] Clan Rulers stats applied on game start.",
                    Colors.Green));
            }

            if (cfg.EnableVassalLords)
            {
                ApplyToCategory(HeroCategory.VassalLords, cfg);
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Ruler Lords Power] Vassal & Non-Ruler Lords stats applied on game start.",
                    Colors.Green));
            }

            if (cfg.EnableWanderers)
            {
                ApplyToCategory(HeroCategory.Wanderers, cfg);
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Ruler Lords Power] Wanderers & Recruitable Heroes stats applied on game start.",
                    Colors.Green));
            }
        }

        public static void ApplyCategoryManually(HeroCategory category)
        {
            if (Campaign.Current == null)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Ruler Lords Power] Load a campaign first before using Apply Now.",
                    Colors.Red));
                return;
            }

            ModSettingsData cfg = LoadConfigSafe();
            int affectedCount = ApplyToCategory(category, cfg);

            InformationManager.DisplayMessage(new InformationMessage(
                $"[Ruler Lords Power] Applied {category} settings to {affectedCount} heroes in current save.",
                Colors.Green));
        }

        private static int ApplyToCategory(HeroCategory category, ModSettingsData cfg)
        {
            int count = 0;

            foreach (Hero hero in Hero.AllAliveHeroes)
            {
                if (hero == null || hero == Hero.MainHero || hero.IsChild)
                    continue;

                if (hero.Clan == Clan.PlayerClan)
                    continue;

                if (category == HeroCategory.Wanderers)
                {
                    if (hero.IsWanderer)
                    {
                        ApplyHeroStats(hero, cfg.WandererAttributes, cfg.WandererFocus, cfg.WandererSkills);
                        count++;
                    }
                    continue;
                }

                if (hero.IsLord && hero.Clan != null && !hero.Clan.IsBanditFaction)
                {
                    bool isKingdomRuler = hero.Clan.Kingdom != null && hero.Clan.Kingdom.Leader == hero;
                    bool isClanRuler = hero.Clan.Leader == hero;

                    if (category == HeroCategory.KingdomRulers && isKingdomRuler)
                    {
                        ApplyHeroStats(hero, cfg.KingdomRulerAttributes, cfg.KingdomRulerFocus, cfg.KingdomRulerSkills);
                        count++;
                    }
                    else if (category == HeroCategory.ClanRulers && !isKingdomRuler && isClanRuler)
                    {
                        ApplyHeroStats(hero, cfg.ClanRulerAttributes, cfg.ClanRulerFocus, cfg.ClanRulerSkills);
                        count++;
                    }
                    else if (category == HeroCategory.VassalLords && !isKingdomRuler && !isClanRuler)
                    {
                        ApplyHeroStats(hero, cfg.VassalLordAttributes, cfg.VassalLordFocus, cfg.VassalLordSkills);
                        count++;
                    }
                }
            }

            return count;
        }

        private static void ApplyHeroStats(Hero hero, int targetAttribute, int targetFocus, int targetSkill)
        {
            if (hero.HeroDeveloper == null)
                return;

            foreach (CharacterAttribute attr in Attributes.All)
            {
                int current = hero.GetAttributeValue(attr);
                if (current < targetAttribute)
                {
                    hero.HeroDeveloper.AddAttribute(attr, targetAttribute - current, false);
                    if (hero.GetAttributeValue(attr) < targetAttribute)
                    {
                        SetAttributeDirect(hero, attr, targetAttribute);
                    }
                }
            }

            foreach (SkillObject skill in Skills.All)
            {
                int currentFocus = hero.HeroDeveloper.GetFocus(skill);
                if (currentFocus < targetFocus)
                {
                    hero.HeroDeveloper.AddFocus(skill, targetFocus - currentFocus, false);
                    if (hero.HeroDeveloper.GetFocus(skill) < targetFocus)
                    {
                        SetFocusDirect(hero.HeroDeveloper, skill, targetFocus);
                    }
                }
            }

            foreach (SkillObject skill in Skills.All)
            {
                hero.HeroDeveloper.SetInitialSkillLevel(skill, targetSkill);
                hero.HeroDeveloper.InitializeSkillXp(skill);
            }
        }

        private static void SetAttributeDirect(Hero hero, CharacterAttribute attr, int value)
        {
            try
            {
                object attrObj = HeroAttributesField?.GetValue(hero);
                if (attrObj != null)
                {
                    MethodInfo setMethod = attrObj.GetType().GetMethod("SetPropertyValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    object[] args = new object[2];
                    args[0] = attr;
                    args[1] = value;
                    setMethod?.Invoke(attrObj, args);
                }
            }
            catch
            {
            }
        }

        private static void SetFocusDirect(HeroDeveloper developer, SkillObject skill, int value)
        {
            try
            {
                object focusObj = FocusPointsField?.GetValue(developer);
                if (focusObj != null)
                {
                    MethodInfo setMethod = focusObj.GetType().GetMethod("SetPropertyValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    object[] args = new object[2];
                    args[0] = skill;
                    args[1] = value;
                    setMethod?.Invoke(focusObj, args);
                }
            }
            catch
            {
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static ModSettingsData LoadConfigSafe()
        {
            try
            {
                return McmManager.Data;
            }
            catch
            {
                return new ModSettingsData();
            }
        }

        public override void SyncData(IDataStore dataStore) { }
    }
}
