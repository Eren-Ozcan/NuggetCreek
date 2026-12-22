using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NuggetCreek.Core;
using NuggetCreek.Game;
using NuggetCreek.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NuggetCreek.PlayModeTests
{
    /// <summary>
    /// Drives the greybox scene through its main loop by pressing real buttons: spawns,
    /// hiring Amos, idle income, and the offline return with trusted time. Swipes call
    /// CreekView.Sweep directly, except one test that drags an Input System pointer;
    /// the catch rules are covered by the core tests (GameSession.Collect).
    /// Set NC_SHOT_DIR to also save screenshots of each step.
    /// </summary>
    public class GreyboxSmokeTests
    {
        [UnitySetUp]
        public IEnumerator LoadFreshGame()
        {
            SaveStore.Delete();
            yield return SceneManager.LoadSceneAsync("Creek");
            yield return null;
            // Most tests drive later systems; the onboarding locks have their own test.
            Click("Skip intro");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator ClearSave()
        {
            // The old game first: a save of its own after the delete would leak into the next test.
            yield return StopGame();
            SaveStore.Delete();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreshGameLocksFeaturesAndPeteTakesOver()
        {
            // A reload drops the setup's skip (it is not saved).
            yield return SceneManager.LoadSceneAsync("Creek");
            yield return null;
            yield return null;

            // The age screen comes first; Accept waits for an answer (design doc 14.2).
            Assert.That(IsActive("PrivacyGate"), Is.True);
            Assert.That(Find("GateAccept").GetComponent<Button>().interactable, Is.False);
            yield return Shot("0_privacy_gate");
            Click("AgeAdult");
            Click("GateAccept");
            yield return null;
            Assert.That(IsActive("PrivacyGate"), Is.False);
            SendSave();
            Assert.That(SaveStore.Load().AgeBand, Is.EqualTo(AgeBand.Adult));

            Assert.That(Find("UpgradesButton").GetComponent<Button>().interactable, Is.False);
            Assert.That(LabelIn("UpgradesButton", "Label").text, Is.EqualTo("Swipe 15 by hand"));
            Assert.That(LabelIn("MapButton", "Label").text, Is.EqualTo("Hire Amos"));
            Assert.That(LabelIn("ShopButton", "Label").text, Is.EqualTo("Pine Hollow"));
            Assert.That(Find("GuildButton").GetComponent<Button>().interactable, Is.False);
            // Old Pete takes over at once; his lessons have their own tests.
            yield return WaitFor(() => IsActive("Tutorial"), 3);
            yield return Shot("0_onboarding");
        }

        [UnityTest]
        public IEnumerator FreshGameSpawnsGoldAndHiresAmos()
        {
            Assert.That(Label("Dollars").text, Is.EqualTo("$0"));
            Assert.That(Label("Goal").text, Does.Contain("swipe up 15 Gold Dust by hand  0/15"));
            Assert.That(Label("Gems").text, Is.EqualTo("0"));

            yield return WaitFor(() => GameObject.Find("GoldDust") != null, 3);
            yield return Shot("1_creek_fresh");

            Click("+$1K");
            yield return null;
            Assert.That(Label("Dollars").text, Is.EqualTo("$1K"));

            Click("UpgradesButton");
            yield return null;
            Assert.That(GameObject.Find("Upgrades"), Is.Not.Null);
            yield return Shot("2_upgrades");

            ClickIn("Amos", "Buy");
            ClickIn("sturdy_shovel", "Buy");
            yield return null;
            Assert.That(Label("Dollars").text, Is.EqualTo("$900"));
            StringAssert.StartsWith("Sturdy Shovel  1/10", LabelIn("sturdy_shovel", "Title").text);

            Click("Close");
            yield return new WaitForSeconds(2.5f);
            StringAssert.Contains("Amos +$", Label("Status").text);
            Assert.That(GameObject.Find("Crew_amos"), Is.Not.Null);
            yield return Shot("3_creek_with_amos");
        }

        [UnityTest]
        public IEnumerator UnlockingPineHollowOpensTierTwo()
        {
            Click("+$1M");
            Click("MapButton");
            yield return null;
            yield return Shot("4_map");
            ClickIn("Willow Bend", "Action");
            yield return null;
            StringAssert.StartsWith("Willow Bend", Label("Status").text);
            Assert.That(GameObject.Find("Map"), Is.Null, "map closes after unlocking");

            yield return UnlockCreek("Pine Hollow");
            StringAssert.StartsWith("Pine Hollow", Label("Status").text);
            double[] costs = new EconomyConfig().RegionUnlockCosts;
            Assert.That(Label("Dollars").text, Is.EqualTo(NumberFormat.Dollars(1e6 - costs[1] - costs[2])));
        }

        [UnityTest]
        public IEnumerator QuickBuyTakesTheCheapestUpgradeWithoutThePanel()
        {
            Click("+$1M");
            yield return null;
            StringAssert.StartsWith("+ ", LabelIn("QuickBuy", "Label").text);
            // The label is the price, which the next upgrade may share, so check the level bought.
            GameSession session = RobustnessTests.Session();
            int index = session.QuickBuyUpgrade;
            int level = session.UpgradeLevel(index);
            Click("QuickBuy");
            yield return null;
            Assert.That(session.UpgradeLevel(index), Is.EqualTo(level + 1));
            Assert.That(IsActive("Upgrades"), Is.False, "no panel opens");
        }

        IEnumerator UnlockCreek(string creek)
        {
            Click("MapButton");
            yield return null;
            ClickIn(creek, "Action");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SilverForkOffersCrewForGems()
        {
            Click("+$1M");
            yield return UnlockCreek("Willow Bend");
            yield return UnlockCreek("Pine Hollow");
            Assert.That(IsActive("CandidateModal"), Is.False, "no candidates in Pine Hollow");

            Click("+$1T");
            yield return UnlockCreek("Bear Falls");
            Assert.That(IsActive("CandidateModal"), Is.False, "no candidates in Bear Falls");
            yield return UnlockCreek("Silver Fork");
            Assert.That(IsActive("CandidateModal"), Is.True);
            StringAssert.StartsWith("Pick one. The offer ends in 10:00", LabelIn("CandidateModal", "Timer").text);
            Button hire = Find("CandidateModal").GetComponentsInChildren<Button>().First(b => b.name == "Hire");
            Assert.That(hire.interactable, Is.True, "the tutorial pays for the first hire");
            Assert.That(hire.GetComponentInChildren<Text>().text, Is.EqualTo("Hire  Free"));

            Click("Later");
            yield return null;
            Assert.That(IsActive("CrewChip"), Is.True);
            Click("+50 Gems");
            Click("CrewChip");
            yield return null;
            yield return Shot("6_crew_candidates");

            string hiredName = LabelIn("CandidateModal", "Name").text;
            ClickIn("CandidateModal", "Hire");
            yield return null;
            Assert.That(IsActive("CandidateModal"), Is.False);
            Assert.That(IsActive("CrewChip"), Is.False);
            Assert.That(Label("Gems").text, Is.EqualTo("50"), "the free hire costs nothing");

            Click("UpgradesButton");
            yield return null;
            Text title = Find("Upgrades").GetComponentsInChildren<Text>().First(t => t.name == "Title" && t.text.StartsWith(hiredName + "  Lv"));
            StringAssert.StartsWith(hiredName + "  Lv 1/10", title.text);
            yield return Shot("7_crew_row");
        }

        [UnityTest]
        public IEnumerator MotherLodeRunsAndPays()
        {
            Click("Lode now");
            yield return null;
            yield return null;
            Assert.That(IsActive("MotherLode"), Is.False, "the event never starts by itself");
            yield return CatchFloater("Floater_Boulder", tap: true);
            Assert.That(IsActive("MotherLode"), Is.True, "a caught boulder starts it");
            StringAssert.StartsWith("x1", LabelIn("MotherLode", "Combo").text);
            yield return Shot("8_mother_lode");
            // The controls draw over the event: the boulder must never slip under them.
            var boulder = (RectTransform)Find("Boulder").transform;
            foreach (string control in new[] { "GuildButton", "MoneyCard", "GoalButton", "MapButton", "UpgradesButton", "ShopButton" })
                Assert.That(OnScreen(boulder).Overlaps(OnScreen((RectTransform)Find(control).transform)), Is.False, control);
            yield return new WaitForSeconds(6);
            yield return Shot("8c_mother_lode_middle");

            float scale = Time.timeScale;
            Time.timeScale = 20;
            try
            {
                yield return WaitFor(() => !IsActive("MotherLode"), 5);
            }
            finally
            {
                Time.timeScale = scale;
            }
            Assert.That(IsActive("Reward"), Is.True, "no dialog: the haul flies to its counters");
            yield return Shot("9_mother_lode_haul");
            Assert.That(Label("Gems").text, Is.EqualTo("3"), "the first Mother Lode pays its Gems");
            Assert.That(Label("Dollars").text, Is.Not.EqualTo("$0"));
        }

        [UnityTest]
        public IEnumerator ABossFloatsInOnceAndEscapesUnhit()
        {
            Click("Boss now");
            yield return null;
            yield return CatchFloater("Floater_Boss", tap: true);
            Assert.That(IsActive("MotherLode"), Is.True, "a caught boss boulder starts the fight");
            Assert.That(IsActive("BossBar"), Is.True, "the boss's health shows");
            yield return Shot("8b_boss_fight");
            // The controls draw over the event: the boulder must never slip under them.
            var boulder = (RectTransform)Find("Boulder").transform;
            foreach (string control in new[] { "GuildButton", "MoneyCard", "GoalButton", "MapButton", "UpgradesButton", "ShopButton" })
                Assert.That(OnScreen(boulder).Overlaps(OnScreen((RectTransform)Find(control).transform)), Is.False, control);
            yield return new WaitForSeconds(6);
            yield return Shot("8d_boss_fight_middle");

            float scale = Time.timeScale;
            Time.timeScale = 20;
            try
            {
                yield return WaitFor(() => !IsActive("MotherLode"), 5);
            }
            finally
            {
                Time.timeScale = scale;
            }
            StringAssert.Contains("got away", Label("NewNugget").text);
            GameSession session = RobustnessTests.Session();
            Assert.That(session.NextBossRegion, Is.EqualTo(-1), "an escaped boss waits for the next claim");
        }

        [UnityTest]
        public IEnumerator CollectionLayersStayClosedUntilOpened()
        {
            yield return null;
            Assert.That(IsActive("Vein"), Is.False, "the vein is closed before perks");

            Click("Layers");
            yield return null;
            Assert.That(IsActive("Vein"), Is.True);
            StringAssert.StartsWith("VEIN x1.0  0/20", Label("Vein").text);
            yield return Shot("10_collection_layers");
        }

        [UnityTest]
        public IEnumerator CollectionShowsSavedStars()
        {
            StringAssert.StartsWith("0/138", LabelIn("CollectionButton", "Label").text);
            Click("CollectionButton");
            yield return null;
            Assert.That(LabelIn("pebble", "Title").text, Is.EqualTo("???"));
            Assert.That(StarsIn("pebble"), Is.Null, "an unfound nugget shows no stars");
            Click("Close");

            // Round-trip catches through the signed save, then reload the scene on it.
            var progress = new PlayerProgress();
            progress.NuggetCatches[GameCatalog.CommonNugget(0)] = 12;
            progress.NuggetCatches[GameCatalog.BossNugget(0)] = 1;
            Compliance.Accept(progress, AgeBand.Adult);
            yield return StopGame();
            SaveStore.Save(progress);
            yield return SceneManager.LoadSceneAsync("Creek");
            yield return null;

            StringAssert.StartsWith("3/138", LabelIn("CollectionButton", "Label").text);
            Click("CollectionButton");
            yield return null;
            Assert.That(LabelIn("pebble", "Title").text, Is.EqualTo("Pebble"));
            Assert.That(StarsIn("pebble").Filled, Is.EqualTo(2));
            StringAssert.Contains("12/40 to next star", LabelIn("pebble", "Detail").text);
            Assert.That(StarsIn("creek_heart").Filled, Is.EqualTo(1));
            Assert.That(LabelIn("button", "Title").text, Is.EqualTo("???"));
            yield return Shot("11_collection");
        }

        [UnityTest]
        public IEnumerator BetterGearSwapsInFromTheUpgradesPanel()
        {
            GameSession session = RobustnessTests.Session();
            session.Progress.ManualCollected = 100;
            int gloves = GearIndex("leather_gloves");
            int pick = GearIndex("hickory_pick");
            session.GrantGearCard(gloves);
            session.GrantGearCard(pick);
            Assert.That(session.Progress.GearNotice, Is.EqualTo(pick), "a Rare with the only slot full is pointed out");
            yield return null;
            Assert.That(Find("UpgradesButton").transform.Find("Badge").gameObject.activeSelf, Is.True);

            Click("UpgradesButton");
            yield return null;
            Transform wear = Find("hickory_pick").transform.Find("Left");
            Assert.That(wear.Find("Label").GetComponent<Text>().text, Is.EqualTo("Swap in"));
            Assert.That(wear.Find("Badge").gameObject.activeSelf, Is.True);
            yield return Shot("6b_gear_swap");

            wear.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(session.IsEquipped(pick), Is.True);
            Assert.That(session.IsEquipped(gloves), Is.False);
            Assert.That(wear.Find("Label").GetComponent<Text>().text, Is.EqualTo("Take off"));
            Assert.That(wear.Find("Badge").gameObject.activeSelf, Is.False);
            Assert.That(Find("leather_gloves").transform.Find("Left/Label").GetComponent<Text>().text, Is.EqualTo("Wear"),
                "a Common never swaps out a Rare");
        }

        static int GearIndex(string id)
        {
            for (int i = 0; i < GameCatalog.Gear.Count; i++)
                if (GameCatalog.Gear[i].Id == id)
                    return i;
            throw new ArgumentException(id);
        }

        [UnityTest]
        public IEnumerator FirstChestOpensAtOnceAndGivesWornGear()
        {
            Assert.That(IsActive("Tray0"), Is.False);
            Click("Chest now");
            yield return CatchFloater("Floater_Chest");
            Assert.That(IsActive("Tray0"), Is.True, "a caught chest waits in the tray");

            Click("Tray0");
            yield return null;
            Assert.That(IsActive("ChestModal"), Is.True);
            Assert.That(LabelIn("ChestModal", "ChestStatus").text, Is.EqualTo("Ready!"), "the first chest has no timer");
            StringAssert.Contains("Common 80%", LabelIn("ChestModal", "Odds").text);

            Click("OpenChest");
            yield return null;
            StringAssert.StartsWith("NEW COMMON GEAR", LabelIn("ChestModal", "ChestReward").text);
            Assert.That(Label("Dollars").text, Is.Not.EqualTo("$0"));
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("12_chest_reward");

            Click("ChestCollect");
            yield return null;
            Assert.That(IsActive("ChestModal"), Is.False);

            Click("UpgradesButton");
            yield return null;
            Assert.That(IsActive("GEAR"), Is.True);
            StringAssert.StartsWith("Slots:  ", Label("GearSlots").text);
            StringAssert.DoesNotContain("Slots:  empty", Label("GearSlots").text, "new gear is worn at once");
            yield return Shot("13_gear");
        }

        [UnityTest]
        public IEnumerator GearBoxOpensOnItsOwnCard()
        {
            Click("Chest now");
            yield return CatchFloater("Floater_Chest");
            Click("Tray0");
            yield return null;
            Click("OpenChest");
            yield return null;
            Click("ChestCollect");
            yield return null;

            Click("+50 Gems");
            Click("+50 Gems");
            Click("ShopButton");
            yield return null;
            Click("TabGemShop");
            yield return null;
            ClickIn("Box_0", "Buy");
            yield return null;
            Assert.That(IsActive("GearBoxReveal"), Is.True);
            Assert.That(LabelIn("GearBoxReveal", "Title").text, Is.EqualTo("GREEN BOX"));
            Assert.That(IsActive("Card2"), Is.True, "a Green Box holds 3 cards");
            Assert.That(IsActive("Card3"), Is.False);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("19_gear_box");

            Click("BoxCollect");
            yield return null;
            Assert.That(IsActive("GearBoxReveal"), Is.False);
            Assert.That(IsActive("Shop"), Is.True);
        }

        [UnityTest]
        public IEnumerator StakingANewClaimResetsTheCreeks()
        {
            Assert.That(LabelIn("GuildButton", "Label").text, Is.EqualTo("Guild Lv 0"));
            Click("+$1T");
            yield return UnlockCreek("Willow Bend");
            yield return UnlockCreek("Pine Hollow");

            Click("GuildButton");
            yield return null;
            Assert.That(IsActive("Guild"), Is.True);
            StringAssert.Contains("Prospecting XP this claim: +63", Label("ClaimText").text);
            Assert.That(LabelIn("PerkPoints", "PerkPoints").text, Is.EqualTo("Perk Points: 0"));
            Assert.That(IsActive("night_watch"), Is.True);
            yield return Shot("14_guild");

            Click("Rebirth");
            yield return null;
            Assert.That(IsActive("ClaimConfirm"), Is.True, "a card shows what the claim keeps and resets");
            StringAssert.StartsWith("Income x1.00  ->  x", Label("Income").text);
            yield return Shot("14b_claim_card");
            Click("ClaimConfirmNo");
            yield return null;
            Assert.That(IsActive("ClaimConfirm"), Is.False);
            Assert.That(IsActive("Guild"), Is.True, "not yet keeps the Guild open");
            Click("Rebirth");
            yield return null;
            Click("ClaimConfirmYes");
            yield return null;

            Assert.That(IsActive("Guild"), Is.False);
            Assert.That(Label("Dollars").text, Is.EqualTo("$0"));
            StringAssert.StartsWith("Nugget Creek", Label("Status").text);
        }

        [UnityTest]
        public IEnumerator DailyStreakJobsAndWashRunOnTrustedDays()
        {
            Click("DailyButton");
            yield return null;
            Assert.That(IsActive("Daily"), Is.True);
            // Needs the network for trusted time; nothing daily opens before it.
            yield return WaitFor(() => Label("StreakText").text.StartsWith("Day 1/30"), 15);
            StringAssert.Contains("5 Gems", Label("StreakText").text);

            Click("ClaimStreak");
            yield return null;
            Assert.That(Label("Gems").text, Is.EqualTo("5"));
            Assert.That(LabelIn("ClaimStreak", "Label").text, Is.EqualTo("Come back tomorrow"));

            Click("Wash");
            yield return null;
            StringAssert.StartsWith("The pan shows:", Label("WashResult").text);
            // The sluice rocks first, then the outcome's tile lights up.
            yield return new WaitForSeconds(0.9f);
            yield return Shot("15_daily");

            Click("Close");
            Click("Next day");
            yield return null;
            yield return null;
            Click("DailyButton");
            yield return null;
            StringAssert.StartsWith("Day 2/30", Label("StreakText").text);
            Assert.That(LabelIn("ClaimStreak", "Label").text, Is.EqualTo("Claim"));
        }

        [UnityTest]
        public IEnumerator ShopSellsGemsThroughTheTestSheetAndBoostsForGems()
        {
            Click("ShopButton");
            yield return null;
            Assert.That(IsActive("Shop"), Is.True);
            Assert.That(IsActive("Offer_RemoveAds"), Is.True);
            StringAssert.Contains("Purchases add up", Label("AdsLine").text);
            yield return Shot("16_shop_offers");

            Click("TabGems");
            yield return null;
            ClickIn("Gems_nc.gems.handful", "Buy");
            yield return null;
            Assert.That(IsActive("StoreSheet"), Is.True);
            ClickIn("StoreSheet", "Cancel");
            yield return null;
            Assert.That(IsActive("StoreSheet"), Is.False);
            Assert.That(Label("Gems").text, Is.EqualTo("0"), "a cancelled sheet grants nothing");

            ClickIn("Gems_nc.gems.handful", "Buy");
            yield return null;
            yield return Shot("17_shop_test_sheet");
            ClickIn("StoreSheet", "Buy");
            yield return WaitFor(() => !IsActive("StoreSheet"), 3);
            Assert.That(Label("Gems").text, Is.EqualTo("40"));
            StringAssert.Contains("You got: 40 Gems", Label("ShopResult").text);

            Click("TabGemShop");
            yield return null;
            ClickIn("Boost_RichVein", "Buy");
            yield return null;
            Assert.That(Label("Gems").text, Is.EqualTo("35"));
            StringAssert.StartsWith("OUT OF STOCK", LabelIn("Boost_RichVein", "Label").text);
            yield return Shot("18_shop_gem_shop");

            Click("Close");
            yield return WaitFor(() => IsActive("GiantNugget"), 2);
        }

        [UnityTest]
        public IEnumerator OfflineReturnPaysAfterTrustedTime()
        {
            Click("+$1K");
            Click("UpgradesButton");
            yield return null;
            ClickIn("Amos", "Buy");
            Click("Close");
            yield return null;

            Click("Away 2h");
            yield return null;
            // Needs the network for trusted time; the modal must not offer Claim before it.
            yield return WaitFor(() => IsActive("Claim"), 15);
            yield return Shot("5_offline_modal");

            StringAssert.Contains("You were away 2h", LabelIn("Card", "Body").text);
            StringAssert.Contains("Amos stopped at 30 min", LabelIn("Card", "CapLine").text);
            Assert.That(IsActive("UpgradeAmos"), Is.True);

            string before = Label("Dollars").text;
            Click("Claim");
            yield return null;
            Assert.That(GameObject.Find("OfflineModal"), Is.Null);
            Assert.That(Label("Dollars").text, Is.Not.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator ASecondAbsenceIsPaidWithTheFirst()
        {
            Click("+$1K");
            Click("UpgradesButton");
            yield return null;
            ClickIn("Amos", "Buy");
            Click("Close");
            yield return null;
            Click("Away 2h");
            yield return WaitFor(() => IsActive("Claim"), 15);

            // Leaves again with the haul still on the screen, for another hour.
            var root = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
            root.SendMessage("OnApplicationPause", true);
            GameClock.ShiftLeave(RobustnessTests.Session().Progress, -3600);
            root.SendMessage("OnApplicationPause", false);
            yield return null;
            StringAssert.Contains("You were away 3h", LabelIn("Card", "Body").text);
            Click("Claim");
            yield return null;
            Assert.That(IsActive("OfflineModal"), Is.False);
        }

        [UnityTest]
        public IEnumerator BackClosesWhatIsOpenAndAsksOnTheCreek()
        {
            var root = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
            foreach ((string button, string panel) in new[] { ("UpgradesButton", "Upgrades"), ("SettingsButton", "Settings"), ("DailyButton", "Daily") })
            {
                Click(button);
                yield return null;
                Assert.That(IsActive(panel), Is.True);
                root.GoBack();
                yield return null;
                Assert.That(IsActive(panel), Is.False, panel);
                Assert.That(IsActive("ExitCard"), Is.False);
            }
            root.GoBack();
            yield return null;
            Assert.That(IsActive("ExitCard"), Is.True);
            yield return Shot("20_exit_card");
            root.GoBack();
            Assert.That(IsActive("ExitCard"), Is.False, "Back again stays in the game");
        }

        [UnityTest]
        public IEnumerator CreekUnlockPlaysAnInterstitialOnceTheScreenIsCalm()
        {
            // Past the early game (design doc 8.4: creek 3 and 20 minutes of play).
            var progress = new PlayerProgress { RegionsUnlocked = 4, BestRegionsUnlocked = 4, RegionIndex = 3, PlaySeconds = 30 * 60 };
            yield return StopGame();
            SaveStore.Save(progress);
            yield return SceneManager.LoadSceneAsync("Creek");
            yield return null;
            Click("Skip intro");
            Click("+$1T");
            Click("+$1T");
            // Let the fake interstitial fill before the break.
            yield return new WaitForSecondsRealtime(3.5f);

            yield return UnlockCreek(GameCatalog.RegionNames[4]);
            StringAssert.StartsWith(GameCatalog.RegionNames[4], Label("Status").text);
            // Creek 5 brings crew candidates; no ad while their modal is up (studio ad policy 4).
            Assert.That(IsActive("CandidateModal"), Is.True);
            yield return new WaitForSecondsRealtime(2);
            SendSave();
            Assert.That(SaveStore.Load().LastFullScreenAdUtc, Is.Zero);

            ClickIn("CandidateModal", "Later");
            // The ad plays about a second after the screen settles, then saves the shared cooldown.
            yield return WaitFor(() => SaveStore.Load().LastFullScreenAdUtc > 0, 6);
        }

        [UnityTest]
        public IEnumerator SaveSurvivesReload()
        {
            Click("+$1M");
            Click("UpgradesButton");
            yield return null;
            ClickIn("Amos", "Buy");
            Click("Close");
            // The autosave also runs on quit and pause; force one through a scene reload path.
            SendSave();
            yield return SceneManager.LoadSceneAsync("Creek");
            yield return null;

            StringAssert.StartsWith("$999", Label("Dollars").text);
            StringAssert.Contains("Amos +$", Label("Status").text);
        }

        [UnityTest]
        public IEnumerator SettingsKeepChoicesAndDeleteStartsOver()
        {
            Click("+$1M");
            Click("SettingsButton");
            yield return null;
            Assert.That(IsActive("Settings"), Is.True);
            Assert.That(LabelIn("Vibration", "Label").text, Is.EqualTo("Vibration: On"));
            Click("Vibration");
            Click("HighContrast");
            Assert.That(LabelIn("Vibration", "Label").text, Is.EqualTo("Vibration: Important only"));
            Assert.That(SaveStore.Load().Vibration, Is.EqualTo(VibrationMode.Important));
            Assert.That(SaveStore.Load().HighContrast, Is.True);
            Assert.That(LabelIn("Music", "Label").text, Is.EqualTo("Music: On"));
            Click("Music");
            Assert.That(LabelIn("Music", "Label").text, Is.EqualTo("Music: Off"));
            Assert.That(SaveStore.Load().MusicOn, Is.False);
            Assert.That(SaveStore.Load().SoundOn, Is.True);
            Assert.That(Sound.MusicOn, Is.False);
            Click("Music");
            yield return Shot("9_settings");

            // Delete asks once more, and "Keep my progress" backs out.
            Click("DeleteData");
            Assert.That(IsActive("CancelDelete"), Is.True);
            Click("CancelDelete");
            Assert.That(IsActive("CancelDelete"), Is.False);
            Click("DeleteData");
            Click("DeleteData");
            yield return null;
            yield return null;

            Assert.That(IsActive("PrivacyGate"), Is.True, "a fresh start asks the age again");
            StringAssert.StartsWith("$0", Label("Dollars").text);
            Assert.That(SaveStore.Load().AgeBand, Is.EqualTo(AgeBand.Unknown));
        }

        [UnityTest]
        public IEnumerator GoldDriftsDownTheWaterBesideTheDredge()
        {
            var creek = UnityEngine.Object.FindAnyObjectByType<CreekView>();
            var river = UnityEngine.Object.FindAnyObjectByType<RiverView>();
            var dredge = UnityEngine.Object.FindAnyObjectByType<DredgeView>();
            Transform water = creek.transform.Find("Gold");
            var lastY = new System.Collections.Generic.Dictionary<Transform, float>();
            int moves = 0;
            float end = Time.realtimeSinceStartup + 20;
            while (moves < 40 || lastY.Count < 3)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), $"only {lastY.Count} pieces seen, {moves} moves");
                yield return null;
                float top = creek.AreaSize.y;
                foreach (RectTransform gold in water)
                {
                    Vector2 p = gold.anchoredPosition;
                    float half = gold.sizeDelta.x / 2;
                    // Gold washing out from under a bank starts half under it, so only its centre
                    // has to be over the water; it never touches the hull.
                    bool leftLane = p.x >= river.WaterLeft && p.x + half <= dredge.HullLeft;
                    bool rightLane = p.x - half >= dredge.HullRight && p.x <= river.WaterRight;
                    Assert.That(leftLane || rightLane,
                        $"{gold.name} at x {p.x:0} is off the water lanes {river.WaterLeft:0}-{dredge.HullLeft:0} / {dredge.HullRight:0}-{river.WaterRight:0}");
                    if (lastY.TryGetValue(gold, out float y))
                    {
                        Assert.That(p.y, Is.LessThanOrEqualTo(y), "gold only drifts downstream");
                        if (p.y < y)
                            moves++;
                    }
                    else
                    {
                        // It drifts in at the top, or washes out of a bank or rises in the open water,
                        // never under the controls.
                        bool fromTop = p.y > top * 0.8f;
                        bool inOpenWater = p.y >= creek.OpenWaterBottom && p.y <= creek.OpenWaterTop;
                        Assert.That(fromTop || inOpenWater, $"{gold.name} turned up at y {p.y:0}, under the controls");
                    }
                    lastY[gold] = p.y;
                }
            }
        }

        [UnityTest]
        public IEnumerator DredgeShowsEveryTierAndSwapsQuietlyOnRebirth()
        {
            var creek = UnityEngine.Object.FindAnyObjectByType<CreekView>();
            var dredge = UnityEngine.Object.FindAnyObjectByType<DredgeView>();
            GameObject flash = dredge.transform.Find("Body/Flash").gameObject;
            GameSession session = RobustnessTests.Session();
            PlayerProgress progress = session.Progress;
            Assert.That(dredge.ShownTier, Is.EqualTo(0));
            Assert.That(flash.activeSelf, Is.False, "no show for the tier the game starts on");
            yield return Shot("dredge_tier_01");

            // Bought behind the Upgrades panel, the new tier waits for the creek to be in view.
            Click("UpgradesButton");
            yield return null;
            progress.TierIndex = 1;
            yield return null;
            yield return null;
            Assert.That(dredge.ShownTier, Is.EqualTo(0), "no show behind the panel");
            Click("Close");
            yield return null;
            yield return null;
            Assert.That(dredge.ShownTier, Is.EqualTo(1));
            Assert.That(flash.activeSelf, Is.True, "tier 2 arrives with a flash");
            Assert.That(LabelIn("Caption", "Title").text, Is.EqualTo("SLUICE TIER 2"));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("dredge_show");
            yield return new WaitForSeconds(0.7f);
            yield return Shot("dredge_tier_02");

            for (int tier = 2; tier < session.Economy.Config.TierCount; tier++)
            {
                progress.TierIndex = tier;
                yield return null;
                Assert.That(dredge.ShownTier, Is.EqualTo(tier));
                Assert.That(flash.activeSelf, Is.True, $"tier {tier + 1} arrives with a flash");
                yield return new WaitForSeconds(1);
                yield return Shot($"dredge_tier_{tier + 1:00}");
            }

            // With the cut parts (local art only), chains slide and buckets dip.
            if (Art.DredgePart("tier_10_flow_ladder") != null)
            {
                var chain = dredge.transform.Find("Body/Art/tier_10_flow_ladder").GetComponent<RawImage>();
                float before = chain.uvRect.y;
                yield return new WaitForSeconds(0.3f);
                Assert.That(chain.uvRect.y, Is.Not.EqualTo(before), "the bucket chain moves");

                progress.TierIndex = 4;
                yield return null;
                Transform bucket = dredge.transform.Find("Body/Art/tier_05_bucket");
                yield return WaitFor(() => bucket.localScale.x < 0.9f, 7);
                yield return Shot("dredge_bucket_dip");
                progress.TierIndex = 9;
                yield return null;
            }

            // A catch flies from the water to the chest.
            Transform water = creek.transform.Find("Gold");
            yield return WaitFor(() => water.childCount > 0, 5);
            // The newest: the oldest may be drifting out and destroyed this very frame.
            var gold = (RectTransform)water.GetChild(water.childCount - 1);
            creek.Sweep(gold.anchoredPosition, gold.anchoredPosition);
            Assert.That(gold.parent.name, Is.EqualTo("Flights"));
            yield return new WaitForSeconds(0.15f);
            yield return Shot("gold_flight");
            yield return new WaitForSeconds(0.5f);
            Assert.That(gold == null, "the gold is gone once it lands in the chest");

            progress.TierIndex = 0;
            yield return null;
            Assert.That(dredge.ShownTier, Is.EqualTo(0));
            Assert.That(flash.activeSelf, Is.False, "a rebirth swaps the dredge without the show");
        }

        [UnityTest]
        public IEnumerator CratesAndPouchesWaitInTheTray()
        {
            PlayerProgress progress = RobustnessTests.Session().Progress;
            // Past the tutorial chest, with a crate due now (design doc 3.1.4).
            progress.ChestsOpened = 1;
            progress.CrateSecondsLeft = 0.01;
            yield return CatchFloater("Floater_Crate", true);
            Assert.That(progress.CratesWaiting, Is.EqualTo(1));
            Assert.That(IsActive("Tray0"), Is.True);
            yield return new WaitForSeconds(0.7f);
            yield return Shot("tray_crate");

            Click("Tray0");
            yield return null;
            Assert.That(IsActive("CrateModal"), Is.True);
            StringAssert.StartsWith("+$", LabelIn("CrateModal", "CrateAmount").text);
            yield return Shot("crate_modal");
            string before = Label("Dollars").text;
            Click("CrateClaim");
            yield return null;
            Assert.That(IsActive("CrateModal"), Is.False);
            Assert.That(progress.CratesWaiting, Is.EqualTo(0));
            Assert.That(Label("Dollars").text, Is.Not.EqualTo(before));

            // A pouch shows its Gem range before the ad; closing keeps it, Throw away drops it.
            progress.PouchesWaiting = 1;
            yield return null;
            Click("Tray0");
            yield return null;
            Assert.That(IsActive("PouchModal"), Is.True);
            StringAssert.StartsWith("Inside: 1-6 Gems", LabelIn("PouchModal", "Contents").text);
            yield return Shot("pouch_modal");
            ClickIn("PouchModal", "Close");
            yield return null;
            Assert.That(progress.PouchesWaiting, Is.EqualTo(1));
            Click("Tray0");
            yield return null;
            Click("PouchThrow");
            yield return null;
            Assert.That(progress.PouchesWaiting, Is.EqualTo(0));

            // More than fit: the rest wait out of sight, counted on the last tile.
            progress.CratesWaiting = 15;
            yield return null;
            int shown = Enumerable.Range(0, TrayView.MaxTiles).Count(i => IsActive("Tray" + i));
            Assert.That(shown, Is.InRange(1, TrayView.MaxTiles));
            Assert.That(LabelIn("Tray" + (shown - 1), "More").text, Is.EqualTo("+" + (15 - shown)));
            yield return Shot("tray_full");
        }

        [UnityTest]
        public IEnumerator DredgeSailsToANewCreek()
        {
            var river = UnityEngine.Object.FindAnyObjectByType<RiverView>();
            PlayerProgress progress = RobustnessTests.Session().Progress;
            Assert.That(river.Traveling, Is.False);
            progress.RegionsUnlocked = 2;
            progress.RegionIndex = 1;
            yield return null;
            yield return null;
            Assert.That(river.Traveling, Is.True, "a new creek starts the journey");
            Assert.That(LabelIn("Caption", "Title").text, Is.EqualTo(GameCatalog.RegionNames[1]));
            yield return new WaitForSeconds(1);
            Assert.That(river.Travel, Is.GreaterThan(0.5f), "full speed in the middle of the journey");
            yield return Shot("creek_travel");
            yield return WaitFor(() => !river.Traveling, 3);
        }

        [UnityTest]
        public IEnumerator APointerDraggedAcrossTheCreekPicksUpGold()
        {
            PlayerProgress progress = RobustnessTests.Session().Progress;
            long before = progress.ManualCollected;
            // A batch run has no focused game view; let the queued events reach the game anyway.
            InputSettings settings = InputSystem.settings;
            var playModeBehavior = settings.editorInputBehaviorInPlayMode;
            var backgroundBehavior = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                // Back and forth across the middle of the creek, a quarter of its width a frame,
                // until gold drifting down meets the pointer.
                float y = Screen.height * 0.5f;
                float end = Time.time + 10;
                for (int step = 0; progress.ManualCollected == before && Time.time < end; step++)
                {
                    float x = Screen.width * Mathf.PingPong(step * 0.25f, 1);
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(x, y) }.WithButton(MouseButton.Left));
                    yield return null;
                }
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(0, y) });
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                settings.editorInputBehaviorInPlayMode = playModeBehavior;
                settings.backgroundBehavior = backgroundBehavior;
            }
            Assert.That(progress.ManualCollected, Is.GreaterThan(before), "a dragged pointer collects gold");
        }

        // --- helpers ---

        /// <summary>Waits for a floater to come down the creek and swipes it (design doc 3.1.4).</summary>
        static IEnumerator CatchFloater(string name, bool tap = false)
        {
            var creek = UnityEngine.Object.FindAnyObjectByType<CreekView>();
            yield return WaitFor(() => creek.Floaters.Position.HasValue, 5);
            Assert.That(IsActive(name), Is.True, $"{name} floats down the creek");
            // Out from under the top controls, in the open water.
            yield return WaitFor(() => creek.Floaters.Position.Value.y < creek.AreaSize.y * 0.6f, 8);
            yield return Shot("floater_on_water");
            Vector2 at = creek.Floaters.Position.Value;
            if (tap)
                Assert.That(creek.Floaters.Tap(at), Is.True, "a tap picks a floater up");
            else
                creek.Sweep(at + new Vector2(-60, 0), at + new Vector2(60, 0));
            Assert.That(creek.Floaters.Position.HasValue, Is.False, "caught");
            yield return new WaitForSeconds(0.2f);
            yield return Shot("floater_flight");
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>
        /// Removes the running game before a test writes a save for the next load, so a late
        /// callback (trusted time, autosave) of the old game cannot write over it.
        /// </summary>
        internal static IEnumerator StopGame()
        {
            var root = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
            if (root != null)
                UnityEngine.Object.Destroy(root.gameObject);
            yield return null;
        }

        static void SendSave() =>
            UnityEngine.Object.FindAnyObjectByType<GameRoot>().SendMessage("Save");

        internal static GameObject Find(string name)
        {
            GameObject go = GameObject.Find(name);
            Assert.That(go, Is.Not.Null, $"'{name}' not found");
            return go;
        }

        /// <summary>The active star row of a card, or null while it is hidden.</summary>
        static StarRow StarsIn(string parent) => Find(parent).GetComponentInChildren<StarRow>();

        internal static bool IsActive(string name) => GameObject.Find(name) != null;

        internal static Text Label(string name) => Find(name).GetComponent<Text>();

        internal static Text LabelIn(string parent, string child) =>
            Find(parent).GetComponentsInChildren<Text>(true).First(t => t.name == child);

        internal static void Click(string name)
        {
            var button = Find(name).GetComponent<Button>();
            Assert.That(button.interactable, Is.True, $"'{name}' is not interactable");
            button.onClick.Invoke();
        }

        internal static void ClickIn(string parent, string child)
        {
            Button button = Find(parent).GetComponentsInChildren<Button>(true).First(b => b.name == child);
            Assert.That(button.interactable, Is.True, $"'{parent}/{child}' is not interactable");
            button.onClick.Invoke();
        }

        static Rect OnScreen(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        internal static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end)
                    Assert.Fail($"Condition not met within {seconds}s");
                yield return null;
            }
        }

        /// <summary>Renders the overlay UI through the camera into a 1080x1920 PNG.</summary>
        internal static IEnumerator Shot(string name)
        {
            string dir = Environment.GetEnvironmentVariable("NC_SHOT_DIR");
            if (string.IsNullOrEmpty(dir))
                yield break;
            yield return null;

            Camera camera = Camera.main;
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c => c.isRootCanvas).ToArray();
            foreach (Canvas canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
            }

            var target = new RenderTexture(1080, 1920, 24);
            camera.targetTexture = target;
            // Two frames at the new size let scroll views clamp content whose height follows the
            // width (the map); masks then need a nudge, as they keep the clip from the old mode.
            yield return null;
            yield return null;
            foreach (RectMask2D mask in UnityEngine.Object.FindObjectsByType<RectMask2D>(FindObjectsSortMode.None))
            {
                mask.enabled = false;
                mask.enabled = true;
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            UnityEngine.Object.Destroy(target);

            foreach (Canvas canvas in canvases)
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), texture.EncodeToPNG());
            UnityEngine.Object.Destroy(texture);
        }
    }
}
