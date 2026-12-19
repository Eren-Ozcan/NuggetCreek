using System;
using System.Collections.Generic;

namespace NuggetCreek.Core
{
    /// <summary>
    /// Everything a save file holds. Plain data: rules live in <see cref="GameSession"/>,
    /// serialization lives in the platform layer.
    /// </summary>
    public sealed class PlayerProgress
    {
        public BigNumber Dollars = BigNumber.Zero;

        /// <summary>Lifetime Dollars earned this claim; feeds Prospecting XP.</summary>
        public BigNumber TotalEarned = BigNumber.Zero;

        /// <summary>Region the player is panning in (0-based).</summary>
        public int RegionIndex;

        /// <summary>Number of unlocked regions; region 0 is always unlocked.</summary>
        public int RegionsUnlocked = 1;

        /// <summary>Highest sluice tier owned (0-based).</summary>
        public int TierIndex;

        /// <summary>Owned levels, indexed like <see cref="GameCatalog.Upgrades"/>.</summary>
        public int[] UpgradeLevels = new int[GameCatalog.Upgrades.Count];

        /// <summary>0 until Amos joins; his level is the offline cap in hours.</summary>
        public int AmosLevel;

        /// <summary>Gold Dust and Nuggets collected by hand, lifetime (onboarding and goals).</summary>
        public long ManualCollected;

        public long ProspectingXp;

        public int Gems;

        /// <summary>Crew levels, indexed like <see cref="GameCatalog.Crew"/>; 0 = not hired.</summary>
        public int[] CrewLevels = new int[GameCatalog.Crew.Count];

        /// <summary>Manual catches per Nugget type, indexed like <see cref="GameCatalog.Nuggets"/>.
        /// Survives prestige (design doc 6.5).</summary>
        public int[] NuggetCatches = new int[GameCatalog.Nuggets.Count];

        /// <summary>Gear levels, indexed like <see cref="GameCatalog.Gear"/>; 0 = not owned.</summary>
        public int[] GearLevels = new int[GameCatalog.Gear.Count];

        /// <summary>Gear index worn in each slot, -1 when empty.</summary>
        public int[] GearSlots = { -1, -1, -1, -1 };

        public bool ThirdGearSlotBought;

        /// <summary>New gear that outranks a worn piece while every slot is full; -1 when there is none to point out.</summary>
        public int GearNotice = -1;

        /// <summary>Set by the IAP pack (phase 3); the greybox keeps it locked.</summary>
        public bool FourthGearSlotOwned;

        /// <summary>Caught creek chests in the tray, not counting the one unlocking.</summary>
        public int ChestsWaiting;

        public bool ChestOpening;

        /// <summary>Unlock time left on the opening chest, counted while the game is open.</summary>
        public double ChestSecondsLeft;

        public int CatchesTowardChest;

        public int ChestsOpened;

        // --- River floaters (design doc 3.1.4) ---

        /// <summary>Creek chests earned by catches that still have to float down and be caught.</summary>
        public int ChestsDue;

        /// <summary>Caught Driftwood Crates and Gem Pouches waiting in the tray.</summary>
        public int CratesWaiting;
        public int PouchesWaiting;

        /// <summary>Play seconds until the next crate or pouch is due; negative until the first is drawn.</summary>
        public double CrateSecondsLeft = -1;
        public double PouchSecondsLeft = -1;

        /// <summary>Gem Pouches put on the water this game day.</summary>
        public int PouchesToday;

        /// <summary>Extra Shifts bought this game day.</summary>
        public int ExtraShiftsToday;

        /// <summary>Guild perk ranks, indexed like <see cref="GameCatalog.Perks"/>.</summary>
        public int[] PerkRanks = new int[GameCatalog.Perks.Count];

        public int GuildLevel;

        /// <summary>Guild XP collected toward the next level.</summary>
        public long GuildXp;

        /// <summary>New claims staked, lifetime.</summary>
        public int Rebirths;

        /// <summary>Most creeks ever open at once; survives rebirth (the free second gear slot).</summary>
        public int BestRegionsUnlocked = 1;

        // --- Daily systems ---

        /// <summary>Last game day seen; -1 until trusted time gives one.</summary>
        public long CurrentDay = -1;

        public long LastStreakClaimDay = -1;

        /// <summary>0-based calendar day the next claim pays.</summary>
        public int StreakIndex;

        /// <summary>Calendar day an ad can restore after one missed day; -1 when none.</summary>
        public int RescueStreakIndex = -1;

        public int[] JobKinds = { 0, 1, 2 };
        public int[] JobProgress = new int[3];
        public bool[] JobClaimed = new bool[3];

        public bool FreeWashUsed;
        public int AdWashes;

        public double BoostMultiplier = 1;

        /// <summary>Trusted UTC second the income boost ends.</summary>
        public double BoostEndUtc;

        /// <summary>Boosts waiting for the running one to end, strongest first; each runs its seconds in turn.</summary>
        public double[] QueuedBoostMultipliers = new double[0];

        public double[] QueuedBoostSeconds = new double[0];

        // --- Onboarding (design doc 9.1) ---

        /// <summary>Bit per <see cref="PeteLine"/> already shown.</summary>
        public int PeteSeen;

        /// <summary>The tutorial's free first candidate hire is spent.</summary>
        public bool FreeHireUsed;

        /// <summary>The second-session gift chest was given.</summary>
        public bool ReturnGiftGiven;

        /// <summary>Bit per <see cref="Feature"/> whose feature_unlock event was sent.</summary>
        public int FeaturesAnnounced;

        // --- Analytics bookkeeping (design doc 13.4.3) ---

        /// <summary>Bit per creek whose wall_hit was sent in this claim.</summary>
        public int WallsHit;

        /// <summary>prestige_offer_shown was sent in this claim.</summary>
        public bool ClaimOfferSent;

        /// <summary><see cref="PlaySeconds"/> at the claim's start, the last tier_up and the last region_unlock.</summary>
        public double ClaimStartPlaySeconds;

        public double LastTierPlaySeconds;

        public double LastRegionPlaySeconds;

        /// <summary>Cold starts so far; the session_n analytics parameter.</summary>
        public int Sessions;

        /// <summary>First game day played; 0 until trusted time gives one.</summary>
        public long FirstDay;

        // --- Shop (design doc 8.2e) ---

        /// <summary>Lifetime real-money spend in USD cents; removes forced ads at the threshold (8.3).</summary>
        public long SpentCents;

        /// <summary>Paid purchases granted, lifetime; gives payer_tier.</summary>
        public int Purchases;

        public bool AdsRemoved;

        /// <summary>The one-time "ads are off" card has not been shown yet.</summary>
        public bool AdsRemovedNoticePending;

        /// <summary>Trusted UTC second the Starter Pack stops selling; 0 until trusted time first arrives.</summary>
        public double StarterEndUtc;

        /// <summary>
        /// Device UTC second the last full screen ad (interstitial or rewarded) opened; the
        /// shared forced-ad cooldown counts from here.
        /// </summary>
        public double LastFullScreenAdUtc;

        // --- Local notifications (design doc 10.1) ---

        /// <summary>Session starts as local day * 24 + hour, last 7 days; gives the player's hour.</summary>
        public int[] SessionHourLog = new int[0];

        /// <summary>Notifications sent per <see cref="NotificationKind"/>; rotates the text.</summary>
        public int[] NotifSent = new int[NotificationKinds];

        /// <summary>Kinds and UTC seconds planned at the last leave; resolved on return.</summary>
        public int[] NotifPendingKinds = new int[0];
        public double[] NotifPendingUtc = new double[0];

        /// <summary>Notifications fired in a row without the player opening one.</summary>
        public int NotifIgnored;

        /// <summary>Cap and daily reminders stay off until this UTC second.</summary>
        public double NotifMutedUntilUtc;

        /// <summary>Times the pre-prompt card was shown (at most 2) and the session of the last.</summary>
        public int NotifAsks;
        public int NotifAskSession;

        public const int NotificationKinds = 7;

        /// <summary>Kinds of daily job (<see cref="DailyJobKind"/>).</summary>
        public const int DailyJobKinds = 8;

        public bool StarterBought;

        /// <summary>New Creek Welcome on sale: 0 none, 1 Small, 2 Large.</summary>
        public int WelcomeOffer;

        public double WelcomeEndUtc;

        /// <summary>Trusted UTC second today's Daily Offer ends.</summary>
        public double DailyOfferEndUtc;

        /// <summary>Game day the Daily Offer was last bought; 0 = never.</summary>
        public long DailyOfferBoughtDay;

        /// <summary>Friday game day of the weekend the packs in WeekendBoughtMask were bought.</summary>
        public long WeekendBoughtId;

        /// <summary>Bit per weekend pack (Small, Medium, Large) bought this weekend.</summary>
        public int WeekendBoughtMask;

        /// <summary>Gold Wash boost time left, counted while the game is open.</summary>
        public double GoldWashSecondsLeft;

        /// <summary>Giant Nuggets bought with Rich Vein and not spawned yet.</summary>
        public int PendingGiantNuggets;

        /// <summary>Most recent store transaction ids, so a purchase is never granted twice.</summary>
        public string[] Transactions = new string[0];

        /// <summary>Crew indices on offer right now; empty when no candidate event is open.</summary>
        public int[] CrewCandidates = new int[0];

        public double CandidateSecondsLeft;

        /// <summary>Index of the active goal in <see cref="GameCatalog.Goals"/>; Count once all are claimed.</summary>
        public int GoalIndex;

        /// <summary>An endless goal's counter when it started (design doc 12.1 screen 5); -1 until one starts.</summary>
        public long GoalBase = -1;

        /// <summary>Seconds of play with the game open, lifetime; gates the first Mother Lode.</summary>
        public double PlaySeconds;

        /// <summary>Manual catches since the last Mother Lode.</summary>
        public int CollectedSinceMotherLode;

        /// <summary>Play seconds since the last Mother Lode.</summary>
        public double SecondsSinceMotherLode;

        /// <summary>Mother Lodes finished, lifetime; sets which ones pay Gems.</summary>
        public int MotherLodesFinished;

        /// <summary>The vein (3.1.1): level and manual catches toward the next one.</summary>
        public int VeinLevel;

        public int VeinStreak;

        /// <summary>Creeks whose boss has floated in during this claim (bit r = creek r); a rebirth clears it.</summary>
        public int BossesMet;

        /// <summary>Manual catches since the player entered the creek or the last boss floated in.</summary>
        public int CatchesTowardBoss;

        // --- Clock readings from the last time the game went to background (OfflineEarnings) ---

        public double LastSeenUtc;
        public double LastDeviceUtc;
        public double LastMonotonicSeconds;

        /// <summary>Device boot time (device UTC minus monotonic) at save; detects reboots.</summary>
        public double LastBootUtc;

        /// <summary>The device's own count of its boots at save; 0 when it is not known.</summary>
        public int LastBootCount;

        // --- Privacy and settings (design doc 14.2, 14.3) ---

        public AgeBand AgeBand;

        /// <summary><see cref="Compliance.TermsVersion"/> the player last accepted; 0 = never.</summary>
        public int TermsAccepted;

        public VibrationMode Vibration = VibrationMode.All;

        /// <summary>Dark outline around every collectible.</summary>
        public bool HighContrast;

        /// <summary>Music and sound effects switch separately (design doc 15.5).</summary>
        public bool MusicOn = true;
        public bool SoundOn = true;

        /// <summary>Brings arrays saved by an older catalog up to the current size.</summary>
        public void Normalize()
        {
            if (Dollars < BigNumber.Zero)
                Dollars = BigNumber.Zero;
            if (TotalEarned < BigNumber.Zero)
                TotalEarned = BigNumber.Zero;
            TierIndex = Math.Max(0, TierIndex);
            AmosLevel = Math.Max(0, AmosLevel);
            ManualCollected = Math.Max(0, ManualCollected);
            ProspectingXp = Math.Max(0, ProspectingXp);
            if (UpgradeLevels == null)
                UpgradeLevels = new int[GameCatalog.Upgrades.Count];
            else if (UpgradeLevels.Length != GameCatalog.Upgrades.Count)
                Array.Resize(ref UpgradeLevels, GameCatalog.Upgrades.Count);
            for (int i = 0; i < UpgradeLevels.Length; i++)
                UpgradeLevels[i] = Math.Max(0, UpgradeLevels[i]);
            if (CrewLevels == null)
                CrewLevels = new int[GameCatalog.Crew.Count];
            else if (CrewLevels.Length != GameCatalog.Crew.Count)
                Array.Resize(ref CrewLevels, GameCatalog.Crew.Count);
            for (int i = 0; i < CrewLevels.Length; i++)
                CrewLevels[i] = Math.Max(0, Math.Min(CrewLevels[i], GameCatalog.CrewMaxLevel));
            if (NuggetCatches == null)
                NuggetCatches = new int[GameCatalog.Nuggets.Count];
            else if (NuggetCatches.Length != GameCatalog.Nuggets.Count)
                Array.Resize(ref NuggetCatches, GameCatalog.Nuggets.Count);
            for (int i = 0; i < NuggetCatches.Length; i++)
                NuggetCatches[i] = Math.Max(0, NuggetCatches[i]);
            if (GearLevels == null)
                GearLevels = new int[GameCatalog.Gear.Count];
            else if (GearLevels.Length != GameCatalog.Gear.Count)
                Array.Resize(ref GearLevels, GameCatalog.Gear.Count);
            for (int i = 0; i < GearLevels.Length; i++)
                GearLevels[i] = Math.Max(0, Math.Min(GearLevels[i], GameCatalog.GearMaxLevel));
            NormalizeGearSlots();
            if (GearNotice < 0 || GearNotice >= GearLevels.Length || GearLevels[GearNotice] == 0)
                GearNotice = -1;
            if (PerkRanks == null)
                PerkRanks = new int[GameCatalog.Perks.Count];
            else if (PerkRanks.Length != GameCatalog.Perks.Count)
                Array.Resize(ref PerkRanks, GameCatalog.Perks.Count);
            for (int i = 0; i < PerkRanks.Length; i++)
                PerkRanks[i] = Math.Max(0, Math.Min(PerkRanks[i], GameCatalog.Perks[i].MaxRank));
            if (JobKinds == null || JobKinds.Length != 3 || Array.Exists(JobKinds, k => k < 0 || k >= DailyJobKinds))
                JobKinds = new[] { 0, 1, 2 };
            if (JobProgress == null || JobProgress.Length != 3)
                JobProgress = new int[3];
            for (int i = 0; i < JobProgress.Length; i++)
                JobProgress[i] = Math.Max(0, JobProgress[i]);
            if (JobClaimed == null || JobClaimed.Length != 3)
                JobClaimed = new bool[3];
            StreakIndex = Math.Max(0, Math.Min(StreakIndex, 29));
            RescueStreakIndex = Math.Max(-1, Math.Min(RescueStreakIndex, 29));
            AdWashes = Math.Max(0, AdWashes);
            BoostMultiplier = Math.Max(1, BoostMultiplier);
            NormalizeBoostQueue();
            GuildLevel = Math.Max(0, GuildLevel);
            GuildXp = Math.Max(0, GuildXp);
            Rebirths = Math.Max(0, Rebirths);
            ChestsWaiting = Math.Max(0, ChestsWaiting);
            ChestSecondsLeft = Math.Max(0, ChestSecondsLeft);
            CatchesTowardChest = Math.Max(0, CatchesTowardChest);
            ChestsOpened = Math.Max(0, ChestsOpened);
            ChestsDue = Math.Max(0, ChestsDue);
            CratesWaiting = Math.Max(0, CratesWaiting);
            PouchesWaiting = Math.Max(0, PouchesWaiting);
            PouchesToday = Math.Max(0, PouchesToday);
            ExtraShiftsToday = Math.Max(0, ExtraShiftsToday);
            if (double.IsNaN(CrateSecondsLeft))
                CrateSecondsLeft = -1;
            if (double.IsNaN(PouchSecondsLeft))
                PouchSecondsLeft = -1;
            CrewCandidates = Array.FindAll(CrewCandidates ?? new int[0],
                index => index >= 0 && index < GameCatalog.Crew.Count && CrewLevels[index] == 0);
            if (CrewCandidates.Length == 0)
                CandidateSecondsLeft = 0;
            Gems = Math.Max(0, Gems);
            SpentCents = Math.Max(0, SpentCents);
            // Saves from before the purchase count: a spend means at least one purchase.
            Purchases = Math.Max(Purchases, SpentCents > 0 ? 1 : 0);
            WelcomeOffer = Math.Max(0, Math.Min(WelcomeOffer, 2));
            WeekendBoughtMask &= 7;
            GoldWashSecondsLeft = Math.Max(0, GoldWashSecondsLeft);
            PendingGiantNuggets = Math.Max(0, PendingGiantNuggets);
            if (Transactions == null)
                Transactions = new string[0];
            PlaySeconds = Math.Max(0, PlaySeconds);
            ClaimStartPlaySeconds = Math.Max(0, Math.Min(ClaimStartPlaySeconds, PlaySeconds));
            LastTierPlaySeconds = Math.Max(0, Math.Min(LastTierPlaySeconds, PlaySeconds));
            LastRegionPlaySeconds = Math.Max(0, Math.Min(LastRegionPlaySeconds, PlaySeconds));
            SessionHourLog = SessionHourLog ?? new int[0];
            if (NotifSent == null || NotifSent.Length != NotificationKinds)
            {
                var sent = new int[NotificationKinds];
                if (NotifSent != null)
                    Array.Copy(NotifSent, sent, Math.Min(NotifSent.Length, sent.Length));
                NotifSent = sent;
            }
            if (NotifPendingKinds == null || NotifPendingUtc == null || NotifPendingKinds.Length != NotifPendingUtc.Length)
            {
                NotifPendingKinds = new int[0];
                NotifPendingUtc = new double[0];
            }
            NotifIgnored = Math.Max(0, NotifIgnored);
            CollectedSinceMotherLode = Math.Max(0, CollectedSinceMotherLode);
            CatchesTowardBoss = Math.Max(0, CatchesTowardBoss);
            SecondsSinceMotherLode = Math.Max(0, SecondsSinceMotherLode);
            MotherLodesFinished = Math.Max(0, MotherLodesFinished);
            VeinLevel = Math.Max(0, VeinLevel);
            VeinStreak = Math.Max(0, VeinStreak);
            // Past the chain the endless goals go on, so there is no upper bound to speak of.
            GoalIndex = Math.Max(0, Math.Min(GoalIndex, 1_000_000));
            RegionsUnlocked = Math.Max(1, Math.Min(RegionsUnlocked, GameCatalog.RegionNames.Count));
            RegionIndex = Math.Max(0, Math.Min(RegionIndex, RegionsUnlocked - 1));
            BestRegionsUnlocked = Math.Max(RegionsUnlocked, Math.Min(BestRegionsUnlocked, GameCatalog.RegionNames.Count));
            if (AgeBand < AgeBand.Unknown || AgeBand > AgeBand.Adult)
                AgeBand = AgeBand.Unknown;
            if (Vibration < VibrationMode.Off || Vibration > VibrationMode.All)
                Vibration = VibrationMode.All;
        }

        /// <summary>Drops broken entries, so each queued boost has a multiplier above 1 and some time.</summary>
        void NormalizeBoostQueue()
        {
            if (QueuedBoostMultipliers == null || QueuedBoostSeconds == null || QueuedBoostMultipliers.Length != QueuedBoostSeconds.Length)
            {
                QueuedBoostMultipliers = new double[0];
                QueuedBoostSeconds = new double[0];
                return;
            }
            var multipliers = new List<double>();
            var seconds = new List<double>();
            for (int i = 0; i < QueuedBoostMultipliers.Length; i++)
            {
                double m = QueuedBoostMultipliers[i];
                double s = QueuedBoostSeconds[i];
                if (m > 1 && s > 0 && !double.IsInfinity(m) && !double.IsInfinity(s))
                {
                    multipliers.Add(m);
                    seconds.Add(s);
                }
            }
            QueuedBoostMultipliers = multipliers.ToArray();
            QueuedBoostSeconds = seconds.ToArray();
        }

        /// <summary>Four slots, each holding owned gear at most once.</summary>
        void NormalizeGearSlots()
        {
            int[] slots = { -1, -1, -1, -1 };
            if (GearSlots != null)
            {
                for (int i = 0; i < Math.Min(slots.Length, GearSlots.Length); i++)
                {
                    int gear = GearSlots[i];
                    if (gear >= 0 && gear < GearLevels.Length && GearLevels[gear] > 0 && Array.IndexOf(slots, gear) < 0)
                        slots[i] = gear;
                }
            }
            GearSlots = slots;
        }
    }
}
