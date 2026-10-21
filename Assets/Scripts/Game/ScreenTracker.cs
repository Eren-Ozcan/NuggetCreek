using System;
using System.Collections.Generic;
using NuggetCreek.Core;

namespace NuggetCreek.Game
{
    /// <summary>
    /// Which screen the player is looking at, for analytics: the topmost open panel or modal,
    /// or "creek" when none is. Checked every frame; each change sends screen_view
    /// (Firebase's recommended event) naming the screen left behind and how long it was up,
    /// so the time spent on each screen and the paths between them can be read off the events.
    /// The current screen is also a key on every crash report.
    /// </summary>
    public sealed class ScreenTracker
    {
        public const string Main = "creek";

        readonly IGameEvents events;
        readonly List<(string Name, Func<bool> IsOpen)> screens = new List<(string, Func<bool>)>();
        readonly Func<bool> tutorialActive;
        float shownAt;

        public string Current { get; private set; }

        /// <summary>Seconds the current screen has been up.</summary>
        public float CurrentSeconds(float now) => now - shownAt;

        /// <param name="tutorialActive">An Old Pete lesson is playing over the screen (sent as tutorial=1).</param>
        public ScreenTracker(IGameEvents events, Func<bool> tutorialActive)
        {
            this.events = events;
            this.tutorialActive = tutorialActive;
        }

        /// <summary>Adds a screen; add them topmost first, the first open one wins.</summary>
        public ScreenTracker Add(string name, Func<bool> isOpen)
        {
            screens.Add((name, isOpen));
            return this;
        }

        /// <summary>The app went to the background: the next tick sends the screen again as a fresh start.</summary>
        public void Reset() => Current = null;

        /// <param name="now">Real seconds since start (unscaled, keeps running under a paused game).</param>
        public void Tick(float now)
        {
            string shown = Main;
            foreach ((string name, Func<bool> isOpen) in screens)
            {
                if (isOpen())
                {
                    shown = name;
                    break;
                }
            }
            if (shown == Current)
                return;
            string previous = Current ?? "";
            long previousSeconds = Current == null ? 0 : (long)Math.Round(now - shownAt);
            Current = shown;
            shownAt = now;
            events.Emit("screen_view", ("screen_name", shown), ("screen_class", shown == Main ? "main" : "panel"),
                ("prev_screen", previous), ("prev_secs", previousSeconds), ("tutorial", tutorialActive() ? 1 : 0));
            FirebaseServices.SetCrashKey("screen", shown);
        }
    }
}
