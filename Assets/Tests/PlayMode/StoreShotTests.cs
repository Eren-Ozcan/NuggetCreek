using System.Collections;
using NuggetCreek.Core;
using NuggetCreek.Game;
using NuggetCreek.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static NuggetCreek.PlayModeTests.GreyboxSmokeTests;

namespace NuggetCreek.PlayModeTests
{
    /// <summary>
    /// Raw frames for the store listing: a mid-game and a late-game claim, with the debug
    /// button hidden. Explicit, so it only runs when named:
    /// <c>-testFilter NuggetCreek.PlayModeTests.StoreShotTests</c> with NC_SHOT_DIR set.
    /// </summary>
    [Explicit("Store frames; run by name with NC_SHOT_DIR set")]
    public class StoreShotTests
    {
        [UnitySetUp]
        public IEnumerator LoadFreshGame()
        {
            SaveStore.Delete();
            yield return SceneManager.LoadSceneAsync("Creek");
            yield return null;
            Click("Skip intro");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator ClearSave()
        {
            Time.timeScale = 1;
            SaveStore.Delete();
            yield return null;
        }

        static IEnumerator Unlock(int creeks)
        {
            GameSession session = RobustnessTests.Session();
            session.Earn(1e15);
            // Late creeks wait on prestige and bosses; the frame only needs them open.
            while (session.Progress.RegionsUnlocked < creeks)
                if (!session.UnlockNextRegion())
                    session.Progress.RegionsUnlocked++;
            yield return null;
        }

        static void SetUp(int tier, int creek, int amos, double dollars, int upgradeLevel)
        {
            GameSession session = RobustnessTests.Session();
            PlayerProgress p = session.Progress;
            p.TierIndex = tier;
            session.TravelTo(creek);
            p.AmosLevel = amos;
            for (int i = 0; i < p.UpgradeLevels.Length; i++)
                if (GameCatalog.Upgrades[i].TierIndex <= tier)
                    p.UpgradeLevels[i] = Mathf.Min(upgradeLevel, GameCatalog.Upgrades[i].MaxLevel);
            p.ManualCollected = System.Math.Max(p.ManualCollected, 5000L);
            p.Dollars = BigNumber.FromDouble(dollars);
            p.Gems = 85;
        }

        static int GoldOnWater()
        {
            int n = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "GoldDust" || t.name.StartsWith("Nugget"))
                    n++;
            return n;
        }

        /// <summary>Waits for a moment with at least <paramref name="count"/> pieces on the water; real spawns only.</summary>
        static IEnumerator BusiestMoment(int count, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (GoldOnWater() < count && Time.realtimeSinceStartup < end)
                yield return null;
            Debug.Log($"[STORE] gold on water {GoldOnWater()}");
        }

        static IEnumerator Settle(float seconds)
        {
            GameObject toggle = GameObject.Find("DebugToggle");
            if (toggle != null)
                toggle.SetActive(false);
            Time.timeScale = 2;
            yield return new WaitForSeconds(seconds);
            Time.timeScale = 1;
            yield return null;
        }

        [UnityTest]
        public IEnumerator MidGameClaim()
        {
            yield return Unlock(5);
            SetUp(tier: 3, creek: 3, amos: 6, dollars: 48_600, upgradeLevel: 6);
            yield return Settle(1);
            Click("Floaters now");
            yield return BusiestMoment(4, 40);
            yield return Shot("store_creek_mid");

            // A swipe through the gold: the trail, the catches flying to the counter.
            var creek = Object.FindAnyObjectByType<CreekView>();
            Vector2 size = creek.AreaSize;
            yield return BusiestMoment(3, 30);
            Vector2 from = new Vector2(size.x * 0.05f, size.y * 0.62f);
            Vector2 to = new Vector2(size.x * 0.95f, size.y * 0.38f);
            for (int k = 1; k <= 8; k++)
            {
                creek.Sweep(Vector2.Lerp(from, to, (k - 1) / 8f), Vector2.Lerp(from, to, k / 8f));
                yield return null;
            }
            yield return new WaitForSeconds(0.12f);
            yield return Shot("store_swipe");
            yield return Settle(1);

            Click("UpgradesButton");
            yield return null;
            yield return Shot("store_upgrades");
            Click("Close");
            yield return null;

            Click("MapButton");
            yield return null;
            yield return Shot("store_map");
        }

        [UnityTest]
        public IEnumerator LateGameClaim()
        {
            yield return Unlock(19);
            SetUp(tier: 9, creek: 18, amos: 20, dollars: 7.3e13, upgradeLevel: 12);
            yield return Settle(1);
            yield return BusiestMoment(4, 40);
            yield return Shot("store_creek_late");
        }

        [UnityTest]
        public IEnumerator CrewCandidates()
        {
            yield return Unlock(4);
            SetUp(tier: 2, creek: 3, amos: 4, dollars: 2.1e7, upgradeLevel: 4);
            Click("MapButton");
            yield return null;
            ClickIn("Silver Fork", "Action");
            yield return null;
            yield return Settle(0.5f);
            yield return Shot("store_crew");
        }

        [UnityTest]
        public IEnumerator AwayHaul()
        {
            yield return Unlock(3);
            SetUp(tier: 1, creek: 2, amos: 5, dollars: 12_400, upgradeLevel: 4);
            yield return Settle(1);
            Click("Away 2h");
            yield return null;
            yield return WaitFor(() => GameObject.Find("Claim") != null, 15);
            yield return new WaitForSeconds(11);
            yield return Shot("store_away");
        }
    }
}
