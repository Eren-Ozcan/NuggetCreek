using UnityEngine;

namespace NuggetCreek.Game.UI
{
    /// <summary>
    /// Keeps a full-size rect clear of camera cutouts and rounded corners. The app draws under
    /// them, so backgrounds stay full screen while titles and controls sit in one of these.
    /// </summary>
    public sealed class SafeArea : MonoBehaviour
    {
        /// <summary>Safe part of the screen as fractions; set by tests, null reads the device.</summary>
        public static Rect? Override { get; set; }

        /// <summary>The safe part of the screen, 0 to 1 from the bottom-left corner.</summary>
        public static Rect Fractions
        {
            get
            {
                if (Override.HasValue)
                    return Override.Value;
                Rect safe = Screen.safeArea;
                if (Screen.width <= 0 || Screen.height <= 0 || safe.width <= 0 || safe.height <= 0)
                    return new Rect(0, 0, 1, 1);
                return Rect.MinMaxRect(Mathf.Clamp01(safe.xMin / Screen.width), Mathf.Clamp01(safe.yMin / Screen.height),
                    Mathf.Clamp01(safe.xMax / Screen.width), Mathf.Clamp01(safe.yMax / Screen.height));
            }
        }

        /// <summary>Height lost at the top of a full-screen rect, in its own units.</summary>
        public static float Top(RectTransform fullScreen) => (1 - Fractions.yMax) * fullScreen.rect.height;

        /// <summary>Height lost at the bottom of a full-screen rect, in its own units.</summary>
        public static float Bottom(RectTransform fullScreen) => Fractions.yMin * fullScreen.rect.height;

        Rect applied = new Rect(0, 0, 1, 1);

        void OnEnable() => Apply();

        void Update() => Apply();

        void Apply()
        {
            Rect safe = Fractions;
            if (safe == applied)
                return;
            applied = safe;
            var rt = (RectTransform)transform;
            rt.anchorMin = safe.min;
            rt.anchorMax = safe.max;
        }
    }
}
