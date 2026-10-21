using System;

namespace NuggetCreek.Core
{
    /// <summary>
    /// Analytics hooks (design doc 13.4): the rules emit events where they happen, the
    /// platform layer adds <see cref="CommonParameters"/> and sends them on.
    /// </summary>
    public sealed partial class GameSession
    {
        static readonly Feature[] Features = (Feature[])Enum.GetValues(typeof(Feature));

        public IGameEvents Events { get; set; } = NoGameEvents.Instance;

        /// <summary>This session's counts for session_end; restarted by <see cref="EndSessionParameters"/>.</summary>
        public SessionTally Tally { get; private set; } = new SessionTally();

        void Emit(string name, params (string Key, object Value)[] parameters) => Events.Emit(name, parameters);

        /// <summary>Counts a cold start; returns the new session number.</summary>
        public int BeginSession()
        {
            Progress.Sessions++;
            Tally = new SessionTally();
            return Progress.Sessions;
        }

        /// <summary>The snapshot every event carries (13.4.2), taken when the event is sent.</summary>
        public (string Key, object Value)[] CommonParameters() => new (string, object)[]
        {
            ("creek", Progress.RegionIndex + 1),
            ("tier", Progress.TierIndex + 1),
            ("prestige_n", Progress.Rebirths),
            ("crew_n", CrewHiredCount),
            ("amos_lvl", Progress.AmosLevel),
            ("guild_lvl", Progress.GuildLevel),
            ("gem_bal", Progress.Gems),
            ("dollar_log10", EventValues.Log10(Progress.Dollars)),
            ("session_n", Progress.Sessions),
            ("play_mins", (long)(Progress.PlaySeconds / 60)),
        };

        /// <summary>session_end's own parameters; starts a fresh tally for the next foreground stretch.</summary>
        public (string Key, object Value)[] EndSessionParameters(double durationSeconds)
        {
            SessionTally t = Tally;
            Tally = new SessionTally();
            return new (string, object)[]
            {
                ("duration_s", (long)Math.Round(durationSeconds)),
                ("catches_n", t.ManualCatches),
                ("nuggets_n", t.Nuggets),
                ("upgrades_n", t.Upgrades),
                ("floaters_missed", t.FloatersMissed),
                ("manual_log10", EventValues.Log10(t.ManualDollars)),
                ("idle_log10", EventValues.Log10(t.IdleDollars)),
                ("chest_log10", EventValues.Log10(t.ChestDollars)),
                ("event_log10", EventValues.Log10(t.EventDollars)),
                ("offline_log10", EventValues.Log10(t.OfflineDollars)),
            };
        }

        /// <summary>Sends feature_unlock once per feature, the first time its lock opens (9.1).</summary>
        public void CheckFeatureUnlocks()
        {
            if (IntroSkipped)
                return;
            foreach (Feature feature in Features)
            {
                int bit = 1 << (int)feature;
                if ((Progress.FeaturesAnnounced & bit) != 0 || !IsUnlocked(feature))
                    continue;
                Progress.FeaturesAnnounced |= bit;
                Emit("feature_unlock", ("feature", EventValues.Snake(feature.ToString())));
            }
        }

        const double AnalyticsCheckSeconds = 5;
        double analyticsCheckDue = AnalyticsCheckSeconds;

        /// <summary>Play minutes since <paramref name="mark"/>, which moves to now.</summary>
        long MinutesSince(ref double mark)
        {
            long minutes = (long)Math.Max(0, (Progress.PlaySeconds - mark) / 60);
            mark = Progress.PlaySeconds;
            return minutes;
        }

        /// <summary>Every few seconds of play: wall_hit and prestige_offer_shown, each once a claim.</summary>
        void TickAnalytics(double deltaSeconds)
        {
            analyticsCheckDue -= deltaSeconds;
            if (analyticsCheckDue > 0)
                return;
            analyticsCheckDue = AnalyticsCheckSeconds;
            CheckWall();
            if (!Progress.ClaimOfferSent && RebirthSuggested)
            {
                Progress.ClaimOfferSent = true;
                Emit("prestige_offer_shown", ("run_mins", (long)((Progress.PlaySeconds - Progress.ClaimStartPlaySeconds) / 60)),
                    ("pp_gain", ClaimXp), ("day_h", Hours(HoursToNextTarget)));
            }
        }

        /// <summary>
        /// wall_hit (13.4.3): the next creek, or the next tier once every creek is open, is more
        /// than <see cref="EconomyConfig.WallHitHours"/> of active play away; once per creek a claim.
        /// eta_h is that active-play estimate, day_h the typical-day one the new-claim suggestion uses.
        /// </summary>
        void CheckWall()
        {
            int bit = 1 << Math.Min(Progress.RegionIndex, 30);
            if ((Progress.WallsHit & bit) != 0)
                return;
            BigNumber? cost = HasNextRegion ? NextRegionCost : HasNextTier ? NextTierCost : null;
            BigNumber rate = IncomePerSecond;
            if (!cost.HasValue || Progress.Dollars >= cost.Value || rate.IsZero)
                return;
            double hours = ((cost.Value - Progress.Dollars) / rate).ToDouble() / 3600;
            if (hours <= Config.WallHitHours)
                return;
            Progress.WallsHit |= bit;
            string target = HasNextRegion ? "creek_" + (Progress.RegionsUnlocked + 1) : "tier_" + (Progress.TierIndex + 2);
            Emit("wall_hit", ("target", target), ("eta_h", Hours(hours)), ("day_h", Hours(HoursToNextTarget)));
        }

        /// <summary>Hours to one decimal, capped so infinity never reaches analytics.</summary>
        static double Hours(double hours) => Math.Round(Math.Min(hours, 1e6), 1);

        void EmitCandidates(string outcome, int gemCost)
        {
            foreach (int member in Progress.CrewCandidates)
                Emit("crew_candidate", ("member", GameCatalog.Crew[member].Id), ("outcome", outcome), ("gem_cost", gemCost));
        }
    }
}
