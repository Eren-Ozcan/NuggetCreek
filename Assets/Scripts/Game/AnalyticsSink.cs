using System;
using System.Globalization;
using System.Text;
using NuggetCreek.Core;
using UnityEngine;

namespace NuggetCreek.Game
{
    /// <summary>
    /// Sends the session's events to Firebase with the common snapshot (design doc 13.4.2)
    /// and the time since install. The install time comes from the device clock on first
    /// launch; analytics only, never a payout.
    /// Every event also goes into the crash report's log (its own parameters only), and a
    /// development build prints it whole to the device log under <see cref="LogTag"/>, which
    /// <c>scripts/android-events.sh</c> reads during a playtest.
    /// </summary>
    public sealed class AnalyticsSink : IGameEvents
    {
        const string InstallKey = "nc_install_utc";

        /// <summary>Marks event lines in the device log.</summary>
        public const string LogTag = "[NC-Event]";

        readonly GameSession session;
        readonly double installUtc;
        readonly bool printEvents = Debug.isDebugBuild;
        readonly StringBuilder line = new StringBuilder(256);

        public AnalyticsSink(GameSession session)
        {
            this.session = session;
            double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
            string stored = PlayerPrefs.GetString(InstallKey, "");
            if (!double.TryParse(stored, NumberStyles.Float, CultureInfo.InvariantCulture, out installUtc))
            {
                installUtc = now;
                PlayerPrefs.SetString(InstallKey, now.ToString("R", CultureInfo.InvariantCulture));
            }
        }

        public void Emit(string name, params (string Key, object Value)[] parameters)
        {
            (string Key, object Value)[] common = session.CommonParameters();
            var all = new (string, object)[parameters.Length + common.Length + 2];
            parameters.CopyTo(all, 0);
            common.CopyTo(all, parameters.Length);
            double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
            double sinceInstall = Math.Max(0, now - installUtc);
            all[all.Length - 2] = ("mins_since_install", (long)(sinceInstall / 60));
            all[all.Length - 1] = ("secs_since_install", (long)sinceInstall);
            FirebaseServices.Log(name, all);

            FirebaseServices.Breadcrumb(Format(name, parameters, parameters.Length));
            if (printEvents)
                Debug.Log(LogTag + " " + Format(name, all, all.Length));
        }

        /// <summary>"name key=value key=value" with invariant numbers.</summary>
        string Format(string name, (string Key, object Value)[] parameters, int count)
        {
            line.Clear();
            line.Append(name);
            for (int i = 0; i < count; i++)
            {
                line.Append(' ').Append(parameters[i].Key).Append('=');
                object value = parameters[i].Value;
                if (value is IFormattable formattable)
                    line.Append(formattable.ToString(null, CultureInfo.InvariantCulture));
                else
                    line.Append(value is bool b ? (b ? "1" : "0") : value?.ToString() ?? "");
            }
            return line.ToString();
        }
    }
}
