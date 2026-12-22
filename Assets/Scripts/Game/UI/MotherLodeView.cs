using System;
using NuggetCreek.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NuggetCreek.Game.UI
{
    /// <summary>
    /// Mother Lode event over the creek (design doc 3.4): the screen darkens, a boulder rolls in
    /// from the top-left corner and across the creek to the bottom-right one, the longest way
    /// over the screen, and every swipe across it is a hit. The boulder cracks and then shatters as the damage
    /// grows. Pays when the timer runs out and closes at once; the creek shows the haul, no dialog.
    /// </summary>
    public sealed class MotherLodeView
    {
        const float BoulderSize = 440;
        /// <summary>Title, timer and boss bar under the money card.</summary>
        const float LabelsHeight = 310;
        /// <summary>The hits and the prompt over the bottom buttons.</summary>
        const float PromptHeight = 180;
        const float BossBarInset = 6;
        const float HitPulseSeconds = 0.12f;
        const float StagePulseSeconds = 0.3f;
        /// <summary>How much faster the boulder moves at the corners than in the middle, where most hits land.</summary>
        const float CornerRush = 0.6f;
        static readonly string[] BoulderSprites = { "MotherLode/boulder_0", "MotherLode/boulder_1", "MotherLode/boulder_2" };

        readonly GameSession session;
        readonly RectTransform root;
        readonly RectTransform boulder;
        readonly Image boulderImage;
        readonly Sprite[] boulders = new Sprite[3];
        readonly Text timer;
        readonly Text combo;
        readonly Text hits;
        readonly Text prompt;
        readonly Text title;
        readonly Image bossBar;
        readonly Text bossLabel;
        readonly RectTransform bossBarBack;
        readonly float topInset;
        readonly float bottomInset;

        MotherLodeRun run;
        Vector2? lastPointer;
        bool pointerInside;
        float pulse;
        float stagePulse;
        int stage;
        float runSeconds;

        public bool IsActive => root.gameObject.activeSelf;

        /// <summary>Raised once a run is paid and the view has closed, with the run and the Dollars it paid.</summary>
        public event Action<MotherLodeRun, BigNumber> Finished;

        /// <param name="topInset">Screen kept by the controls at the top; the labels start under it.</param>
        /// <param name="sideInset">Width kept by the button columns down both sides; the labels stay between them.</param>
        /// <param name="bottomInset">Screen kept by the controls at the bottom; the hits and the prompt sit over it.</param>
        public MotherLodeView(GameSession session, Transform canvas, RectTransform area, float topInset = 0, float sideInset = 0, float bottomInset = 0)
        {
            this.topInset = topInset;
            this.bottomInset = bottomInset;
            this.session = session;
            root = Ui.Image("MotherLode", canvas, Palette.Backdrop).rectTransform;
            root.Place(area.anchorMin, area.anchorMax, area.offsetMin, area.offsetMax);
            // The boulder starts and ends past the edges; it must not spill over the bars.
            root.gameObject.AddComponent<RectMask2D>();

            RectTransform page = Ui.SafePage(root);
            title = Ui.Title("Title", page, "MOTHER LODE!", 64, Palette.Gold);
            float side = Mathf.Max(30, sideInset);
            title.rectTransform.Place(new Vector2(0, 1), Vector2.one, new Vector2(side, -140 - topInset), new Vector2(-side, -30 - topInset));
            // The wide heading font on a narrow phone; shrink rather than spill.
            FitInto(title, 36);
            timer = Ui.Label("Timer", page, "", 44, TextAnchor.MiddleCenter, Palette.TextLight, FontStyle.Bold);
            timer.rectTransform.Place(new Vector2(0, 1), Vector2.one, new Vector2(0, -220 - topInset), new Vector2(0, -140 - topInset));

            // Boss health (design doc 3.4.1): shrinks as the combo hits land.
            bossBarBack = Ui.Panel("BossBar", page, Palette.Text).rectTransform;
            float barSide = Mathf.Max(80, sideInset);
            bossBarBack.Place(new Vector2(0, 1), Vector2.one, new Vector2(barSide, -294 - topInset), new Vector2(-barSide, -230 - topInset));
            // Red: yellow is kept for gold.
            bossBar = Ui.Panel("Health", bossBarBack, Palette.Badge);
            bossBar.rectTransform.Fill(BossBarInset);
            bossLabel = Ui.Label("BossLabel", bossBarBack, "", 32, TextAnchor.MiddleCenter, Palette.TextLight, FontStyle.Bold);
            bossLabel.rectTransform.Fill();

            for (int i = 0; i < boulders.Length; i++)
                boulders[i] = Art.Get(BoulderSprites[i]);
            boulderImage = Ui.Icon("Boulder", root, boulders[0], Palette.Nugget);
            boulder = boulderImage.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(BoulderSize, BoulderSize), new Vector2(0, 40));
            combo = Ui.Label("Combo", boulder, "", 110, TextAnchor.MiddleCenter, Palette.TextLight, FontStyle.Bold);
            combo.rectTransform.Fill();
            // The combo sits on the rock art; an outline keeps it readable.
            var outline = combo.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.Ink(0.85f);
            outline.effectDistance = new Vector2(4, -4);

            hits = Ui.Label("Hits", page, "", 40, TextAnchor.MiddleCenter, Palette.TextLight, FontStyle.Bold);
            hits.rectTransform.Place(Vector2.zero, new Vector2(1, 0), new Vector2(0, bottomInset + 100), new Vector2(0, bottomInset + PromptHeight));
            prompt = Ui.Label("Prompt", page, "Swipe back and forth across the boulder!", 40, TextAnchor.MiddleCenter, Palette.TextLight);
            prompt.rectTransform.Place(Vector2.zero, new Vector2(1, 0), new Vector2(40, bottomInset + 20), new Vector2(-40, bottomInset + 100));

            root.SetActive(false);
        }

        /// <summary>Shrinks a label from its size down to <paramref name="minSize"/> until its text fits its box.</summary>
        static void FitInto(Text label, int minSize)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minSize;
            label.resizeTextMaxSize = label.fontSize;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        public void Begin(MotherLodeRun newRun)
        {
            run = newRun;
            runSeconds = Mathf.Max(0.1f, (float)run.SecondsLeft);
            lastPointer = null;
            pointerInside = false;
            root.SetActive(true);
            boulder.SetActive(true);
            SetRunLabelsActive(true);
            stage = 0;
            stagePulse = 0;
            SetBoulder(0);
            bossBarBack.SetActive(run.IsBossFight);
            // A boss needs no heading: its health bar says what it is.
            title.SetActive(!run.IsBossFight);
            title.SetText("MOTHER LODE!");
            RefreshLabels();
        }

        public void Tick(float deltaTime)
        {
            if (!IsActive || run == null || run.IsPaid)
                return;

            run.Tick(deltaTime);
            PlaceBoulder();
            HandleSwipe();
            pulse = Mathf.Max(0, pulse - deltaTime);
            stagePulse = Mathf.Max(0, stagePulse - deltaTime);
            int damageStage = DamageStage();
            if (damageStage > stage)
            {
                stage = damageStage;
                stagePulse = StagePulseSeconds;
                SetBoulder(stage);
            }
            float scale = 1 + 0.08f * (pulse / HitPulseSeconds) + 0.03f * Mathf.Sin(Time.time * 6)
                + 0.12f * (stagePulse / StagePulseSeconds);
            boulder.localScale = Vector3.one * scale;
            boulder.localRotation = Quaternion.Euler(0, 0, 4 * (pulse / HitPulseSeconds) * Mathf.Sin(Time.time * 60));
            RefreshLabels();

            if (run.IsOver)
                Finish();
        }

        /// <summary>Pays a run that is still going (app sent to background); the haul is shown on return.</summary>
        public void FinishNow()
        {
            if (IsActive && run != null && !run.IsPaid)
                Finish();
        }

        void Finish()
        {
            MotherLodeRun paid = run;
            BigNumber reward = session.FinishMotherLode(paid);
            Sound.Play(Sfx.VeinEnd);
            root.SetActive(false);
            run = null;
            Finished?.Invoke(paid, reward);
        }

        /// <summary>
        /// Boulder damage: 0 whole, 1 cracked, 2 shattered. A boss boulder follows its health;
        /// a plain Mother Lode follows the best combo, so the rock never heals when a combo drops.
        /// </summary>
        int DamageStage()
        {
            float damage;
            if (run.IsBossFight)
                damage = run.BossHealth > 0 ? Mathf.Clamp01((float)(run.BossDamage / run.BossHealth)) : 0;
            else
                damage = run.MaxCombo > 1 ? (run.PeakCombo - 1f) / (run.MaxCombo - 1) : 0;
            return damage >= 2f / 3 ? 2 : damage >= 1f / 3 ? 1 : 0;
        }

        void SetBoulder(int damageStage)
        {
            Sprite sprite = boulders[damageStage];
            if (sprite != null)
                boulderImage.sprite = sprite;
        }

        void SetRunLabelsActive(bool active)
        {
            timer.SetActive(active);
            hits.SetActive(active);
            prompt.SetActive(active);
        }

        void RefreshLabels()
        {
            timer.SetText($"{Mathf.CeilToInt((float)run.SecondsLeft)}s");
            combo.SetText($"x{run.Combo}");
            hits.SetText($"{run.Hits} hits");
            if (run.IsBossFight)
            {
                float left = 1 - Mathf.Clamp01((float)(run.BossDamage / run.BossHealth));
                bossBar.SetActive(left > 0);
                // Never narrower than its own round ends.
                bossBar.rectTransform.anchorMax = new Vector2(Mathf.Max(0.1f, left), 1);
                bossLabel.SetText($"BOSS  {Mathf.CeilToInt(left * 100)}%");
            }
        }

        /// <summary>
        /// From just past the left edge, under the timer, to just past the right edge, over the
        /// bottom buttons: quick at the ends, slow through the middle. The controls draw over the
        /// event, so a path through the corners would hide the boulder and its combo.
        /// </summary>
        void PlaceBoulder()
        {
            float t = 1 - Mathf.Clamp01((float)run.SecondsLeft / runSeconds);
            float along = t + CornerRush * Mathf.Sin(2 * Mathf.PI * t) / (2 * Mathf.PI);
            Vector2 half = root.rect.size / 2;
            float reach = BoulderSize * 0.35f;
            float top = half.y - topInset - SafeArea.Top(root) - LabelsHeight - BoulderSize / 2;
            float bottom = -half.y + bottomInset + SafeArea.Bottom(root) + PromptHeight + BoulderSize / 2;
            var from = new Vector2(-half.x - reach, top);
            var to = new Vector2(half.x + reach, Mathf.Min(top, bottom));
            var drift = new Vector2(0, 30 * Mathf.Sin(t * Mathf.PI * 3));
            boulder.anchoredPosition = Vector2.Lerp(from, to, along) + drift;
        }

        void HandleSwipe()
        {
            if (!(PointerInput.Pressed() is Vector2 screen))
            {
                lastPointer = null;
                pointerInside = false;
                return;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 point);
            Vector2 from = lastPointer ?? point;
            lastPointer = point;

            Vector2 center = boulder.anchoredPosition + (Vector2)root.rect.center;
            float radius = BoulderSize / 2;
            // A fast swipe can cross the whole boulder between two frames; the segment still counts.
            bool crossed = DistanceToSegment(center, from, point) <= radius;
            if (crossed && !pointerInside)
            {
                run.Hit();
                Sound.VeinHit(run.Combo);
                pulse = HitPulseSeconds;
            }
            pointerInside = Vector2.Distance(center, point) <= radius;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared < 0.0001f)
                return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
