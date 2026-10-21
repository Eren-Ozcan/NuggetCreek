using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NuggetCreek.Core;

namespace NuggetCreek.Core.Tests
{
    public class GameEventsTests
    {
        GameSession session;
        RecordedGameEvents events;

        [SetUp]
        public void SetUp()
        {
            session = new GameSession(new Economy(new EconomyConfig()), new PlayerProgress(), new Random(7));
            events = new RecordedGameEvents();
            session.Events = events;
        }

        [Test]
        public void EventNamesFollowFirebaseRules()
        {
            session.Collect(CollectibleKind.GoldDust, false);
            session.EarnGems(100, "debug");
            session.Earn(1e9);
            session.BuyAmosLevel();
            session.UnlockNextRegion();
            session.BuyNextTier();
            session.MarkSeen(PeteLine.Welcome);

            Assert.That(events.Events, Is.Not.Empty);
            foreach ((string name, Dictionary<string, object> parameters) in events.Events)
            {
                Assert.That(name.Length, Is.LessThanOrEqualTo(40), name);
                Assert.That(name.Any(char.IsDigit), Is.False, name);
                Assert.That(name, Does.Match("^[a-z][a-z_]*$"));
                // The sink adds mins_since_install and secs_since_install; session_end gets two more in GameRoot.
                int extra = 2 + (name == "session_end" ? 2 : 0);
                Assert.That(parameters.Count + session.CommonParameters().Length + extra, Is.LessThanOrEqualTo(25), name);
            }
        }

        [Test]
        public void GemsReportSourceAndItem()
        {
            session.EarnGems(10, "goal");
            session.Progress.CrewCandidates = new[] { 0, 1 };
            session.Progress.FreeHireUsed = true;
            session.HireCandidate(0);

            var earn = events.Named("earn_virtual_currency").Single();
            Assert.That(earn["value"], Is.EqualTo(10));
            Assert.That(earn["source"], Is.EqualTo("goal"));
            var spend = events.Named("spend_virtual_currency").Single();
            Assert.That(spend["item_name"], Is.EqualTo("crew_hire"));
            Assert.That(spend["value"], Is.EqualTo(session.Economy.CrewHireCost(0).Value));
            Assert.That(events.Named("crew_candidate").Single()["outcome"], Is.EqualTo("hired"));
        }

        [Test]
        public void FreeHireSpendsNothingAndSendsNoSpendEvent()
        {
            session.Progress.CrewCandidates = new[] { 0, 1 };
            Assert.That(session.HireCandidate(1), Is.True);
            Assert.That(events.Named("spend_virtual_currency"), Is.Empty);
            Assert.That(events.Named("crew_candidate").Single()["gem_cost"], Is.EqualTo(0));
        }

        [Test]
        public void PassedCandidatesAreEachReported()
        {
            session.Progress.CrewCandidates = new[] { 2, 3 };
            session.PassCandidates();
            Assert.That(events.Named("crew_candidate").Select(e => e["outcome"]), Is.EqualTo(new[] { "passed", "passed" }));
        }

        [Test]
        public void AmosFirstLevelUnlocksIdle()
        {
            session.Earn(session.AmosNextCost.Value);
            session.BuyAmosLevel();
            Assert.That(events.Named("idle_unlocked").Count, Is.EqualTo(1));
            var amos = events.Named("amos_level_up").Single();
            Assert.That(amos["level"], Is.EqualTo(1));
            Assert.That(amos["cap_h"], Is.EqualTo(0.5));
        }

        [Test]
        public void GoalCompleteCarriesItsNumber()
        {
            // The first goal counts manual catches.
            session.Progress.ManualCollected = session.CurrentGoal.Target;
            int reward = session.CurrentGoalReward;
            Assert.That(session.ClaimGoal(), Is.True);
            var goal = events.Named("goal_complete").Single();
            Assert.That(goal["goal_n"], Is.EqualTo(1));
            Assert.That(goal["gems"], Is.EqualTo(reward));
        }

        [Test]
        public void FeatureUnlockIsSentOnce()
        {
            session.Progress.ManualCollected = 1000;
            session.CheckFeatureUnlocks();
            session.CheckFeatureUnlocks();
            var unlocks = events.Named("feature_unlock").Select(e => e["feature"]).ToList();
            Assert.That(unlocks, Is.EqualTo(new[] { "upgrades" }));
        }

        [Test]
        public void IntroSkipAnnouncesNothing()
        {
            session.IntroSkipped = true;
            session.CheckFeatureUnlocks();
            Assert.That(events.Named("feature_unlock"), Is.Empty);
        }

        [Test]
        public void TutorialBeginsOnceWithTheFirstPeteLine()
        {
            session.MarkSeen(PeteLine.Welcome);
            session.MarkSeen(PeteLine.Welcome);
            session.MarkSeen(PeteLine.FirstDust);
            Assert.That(events.Named("tutorial_begin").Count, Is.EqualTo(1));
            Assert.That(events.Named("tutorial_step").Select(e => e["step_name"]), Is.EqualTo(new[] { "welcome", "first_dust" }));
        }

        [Test]
        public void StreakClaimReportsTheRescue()
        {
            session.Progress.StreakIndex = 4;
            session.Progress.LastStreakClaimDay = 10;
            session.UpdateDay(10);
            session.UpdateDay(12);
            Assert.That(events.Named("daily_streak_reset").Single()["lost_day"], Is.EqualTo(5));

            session.RescueStreak();
            session.ClaimStreak();
            var claim = events.Named("daily_streak_claim").Single();
            Assert.That(claim["day"], Is.EqualTo(5));
            Assert.That(claim["rescued"], Is.EqualTo(true));
        }

        [Test]
        public void SessionTallySplitsIncomeAndRestarts()
        {
            session.Collect(CollectibleKind.Nugget, false);
            session.Earn(500, IncomeSource.Offline);
            var end = session.EndSessionParameters(61.4).ToDictionary(p => p.Key, p => p.Value);
            Assert.That(end["duration_s"], Is.EqualTo(61L));
            Assert.That(end["catches_n"], Is.EqualTo(1L));
            Assert.That(end["nuggets_n"], Is.EqualTo(1L));
            Assert.That((double)end["manual_log10"], Is.GreaterThan(0));
            Assert.That(end["offline_log10"], Is.EqualTo(Math.Round(Math.Log10(500), 3)));

            var next = session.EndSessionParameters(1).ToDictionary(p => p.Key, p => p.Value);
            Assert.That(next["catches_n"], Is.EqualTo(0L));
        }

        [Test]
        public void CommonParametersDescribeThePlayer()
        {
            session.EarnGems(12);
            session.BeginSession();
            var common = session.CommonParameters().ToDictionary(p => p.Key, p => p.Value);
            Assert.That(common.Keys, Is.EquivalentTo(new[] { "creek", "tier", "prestige_n", "crew_n", "amos_lvl", "guild_lvl", "gem_bal", "dollar_log10", "session_n", "play_mins" }));
            Assert.That(common["creek"], Is.EqualTo(1));
            Assert.That(common["gem_bal"], Is.EqualTo(12));
            Assert.That(common["session_n"], Is.EqualTo(1));
        }

        [Test]
        public void GuildLevelsAndMilestonesAreReported()
        {
            session.AddGuildXp(100000);
            var levels = events.Named("level_up");
            Assert.That(levels.Count, Is.EqualTo(session.GuildLevel));
            Assert.That(levels.All(e => (string)e["character"] == "guild"), Is.True);
            Assert.That(levels.Count(e => (bool)e["milestone"]), Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void MotherLodeReportsTrigger()
        {
            session.EarnGems(50);
            MotherLodeRun run = session.SummonMotherLode();
            run.Hit();
            session.FinishMotherLode(run);
            var lode = events.Named("mother_lode").Single();
            Assert.That(lode["trigger"], Is.EqualTo("gem"));
            Assert.That(lode["taps"], Is.EqualTo(1));
            Assert.That(events.Named("spend_virtual_currency").Single()["item_name"], Is.EqualTo("mother_lode_summon"));
        }
        [Test]
        public void UpgradeBuyReportsLevelCostAndQuickBuy()
        {
            session.Earn(1e6);
            BigNumber cost = session.UpgradeCost(0).Value;
            Assert.That(session.BuyUpgrade(0), Is.True);
            Assert.That(session.QuickBuy(), Is.True);
            var buys = events.Named("upgrade_buy");
            Assert.That(buys.Count, Is.EqualTo(2));
            Assert.That(buys[0]["upgrade_id"], Is.EqualTo(GameCatalog.Upgrades[0].Id));
            Assert.That(buys[0]["level"], Is.EqualTo(1));
            Assert.That(buys[0]["cost_log10"], Is.EqualTo(EventValues.Log10(cost)));
            Assert.That(buys[0]["quick"], Is.EqualTo(0));
            Assert.That(buys[1]["quick"], Is.EqualTo(1));
        }

        [Test]
        public void TutorialCompletesWithTheFirstUpgradeLesson()
        {
            session.MarkSeen(PeteLine.Welcome);
            session.MarkSeen(PeteLine.FirstDust);
            Assert.That(events.Named("tutorial_complete"), Is.Empty);
            session.MarkSeen(PeteLine.UpgradesOpen);
            session.MarkSeen(PeteLine.UpgradesOpen);
            session.MarkSeen(PeteLine.AmosForHire);
            Assert.That(events.Named("tutorial_complete").Count, Is.EqualTo(1));
        }

        [Test]
        public void TierAndCreekReportPlayMinutesSinceThePreviousOne()
        {
            session.Earn(1e12);
            session.TickPlay(600);
            session.UnlockNextRegion();
            session.TickPlay(300);
            session.UnlockNextRegion();
            Assert.That(events.Named("region_unlock").Select(e => e["mins_since_prev"]), Is.EqualTo(new object[] { 10L, 5L }));
            session.TickPlay(120);
            session.BuyNextTier();
            Assert.That(events.Named("tier_up").Single()["mins_since_prev"], Is.EqualTo(17L));
        }

        [Test]
        public void WallHitIsSentOncePerCreekAClaim()
        {
            session = new GameSession(new Economy(new EconomyConfig { WallHitHours = 0.0001 }), new PlayerProgress(), new Random(7));
            session.Events = events;
            session.TickPlay(6);
            session.TickPlay(6);
            var walls = events.Named("wall_hit");
            Assert.That(walls.Count, Is.EqualTo(1));
            Assert.That(walls[0]["target"], Is.EqualTo("creek_2"));
            Assert.That((double)walls[0]["eta_h"], Is.GreaterThan(0));

            session.Earn(session.NextRegionCost.Value);
            session.UnlockNextRegion();
            session.TickPlay(6);
            Assert.That(events.Named("wall_hit").Select(e => e["target"]), Is.EqualTo(new[] { "creek_2", "creek_3" }));
        }

        [Test]
        public void WallHitWaitsForASlowCreek()
        {
            session.TickPlay(6);
            Assert.That(events.Named("wall_hit"), Is.Empty);
        }

        [Test]
        public void PrestigeOfferIsSentOnceAClaimAndPrestigeCarriesTheRunLength()
        {
            var config = new EconomyConfig { RebirthSuggestMinXp = 0, RebirthSuggestGain = 0, RebirthWallHours = -1, RebirthMinXp = 0 };
            session = new GameSession(new Economy(config), new PlayerProgress(), new Random(7));
            session.Events = events;
            session.TickPlay(600);
            session.TickPlay(6);
            var offer = events.Named("prestige_offer_shown").Single();
            Assert.That(offer["run_mins"], Is.EqualTo(10L));

            session.Earn(1e6);
            Assert.That(session.Rebirth(), Is.True);
            Assert.That(events.Named("prestige").Single()["run_mins"], Is.EqualTo(10L));
            session.TickPlay(6);
            Assert.That(events.Named("prestige_offer_shown").Count, Is.EqualTo(2));
            Assert.That(events.Named("prestige_offer_shown")[1]["run_mins"], Is.EqualTo(0L));
        }

        [Test]
        public void GearEquipSwapAndRemoveAreReported()
        {
            session.Progress.ChestsOpened = 1;
            session.Progress.GearLevels[0] = 1;
            session.Progress.GearLevels[1] = 1;
            Assert.That(session.Equip(0), Is.True);
            Assert.That(session.Unequip(0), Is.True);
            var gear = events.Named("gear_equip");
            Assert.That(gear.Select(e => e["action"]), Is.EqualTo(new[] { "equip", "remove" }));
            Assert.That(gear[0]["gear_id"], Is.EqualTo(GameCatalog.Gear[0].Id));
        }
    }
}
