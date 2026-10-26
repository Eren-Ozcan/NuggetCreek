using UnityEngine;
using UnityEngine.UI;

namespace NuggetCreek.Game.UI
{
    /// <summary>
    /// The purchase moment on a buy button: the button and its picture punch, the row flashes,
    /// sparks fly out of the button and a short label ("Lv 6") rises from it. Holding the button
    /// restarts the pop on every repeat, so a burst of buys reads as a burst.
    /// </summary>
    public sealed class BuyPop : MonoBehaviour
    {
        const float Seconds = 0.45f;
        const float FlashSeconds = 0.4f;
        const float TextSeconds = 0.8f;
        const float TextRise = 90;
        const int SparkCount = 8;
        const float SparkSpeed = 520;
        const float SparkSize = 34;

        sealed class Spark
        {
            public Image Image;
            public Vector2 Velocity;
            public float Spin;
        }

        RectTransform button;
        RectTransform layer;
        RectTransform picture;
        Image flash;
        Text label;
        Spark[] sparks;
        Vector2 origin;
        Color sparkColor;
        float age = -1;
        float flashAlpha;

        /// <summary>
        /// <paramref name="layer"/> holds the sparks and the label (a row or a card).
        /// <paramref name="flashOn"/> gets a soft flash behind its contents; null for none.
        /// </summary>
        public static BuyPop Attach(RectTransform button, RectTransform layer, RectTransform flashOn = null, RectTransform picture = null)
        {
            BuyPop pop = button.gameObject.AddComponent<BuyPop>();
            pop.button = button;
            pop.layer = layer;
            pop.picture = picture;
            if (flashOn != null)
            {
                pop.flash = Ui.Image("BuyFlash", flashOn, Color.clear, Ui.Rounded);
                pop.flash.type = Image.Type.Sliced;
                pop.flash.raycastTarget = false;
                pop.flash.rectTransform.Fill();
                // First child: drawn over the row's background, under its text and picture.
                pop.flash.rectTransform.SetAsFirstSibling();
                pop.flash.enabled = false;
            }
            pop.enabled = false;
            return pop;
        }

        /// <summary>Plays the pop. <paramref name="text"/> rises from the button; null for none.</summary>
        public void Play(string text, Color color, float flashStrength = 0.55f)
        {
            if (!gameObject.activeInHierarchy)
                return;
            EnsureParts();
            age = 0;
            sparkColor = color;
            flashAlpha = flashStrength;
            origin = layer.InverseTransformPoint(button.TransformPoint(button.rect.center));

            for (int i = 0; i < sparks.Length; i++)
            {
                // Evenly around the circle with a little jitter, so repeats do not look stamped.
                float angle = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2 / sparks.Length;
                float speed = SparkSpeed * Random.Range(0.7f, 1.1f);
                sparks[i].Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                sparks[i].Spin = Random.Range(-360f, 360f);
                sparks[i].Image.rectTransform.anchoredPosition = origin;
                sparks[i].Image.enabled = true;
            }

            label.text = text ?? "";
            label.enabled = !string.IsNullOrEmpty(text);
            label.rectTransform.SetAsLastSibling();
            if (flash != null)
                flash.enabled = true;
            enabled = true;
            Apply();
        }

        void EnsureParts()
        {
            if (sparks != null)
                return;
            sparks = new Spark[SparkCount];
            for (int i = 0; i < SparkCount; i++)
            {
                Image image = Ui.Image("BuySpark", layer, Color.clear, Ui.Sparkle);
                image.raycastTarget = false;
                image.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(SparkSize, SparkSize));
                image.enabled = false;
                sparks[i] = new Spark { Image = image };
            }
            label = Ui.Label("BuyText", layer, "", 40, TextAnchor.MiddleCenter, Palette.TextLight, FontStyle.Bold);
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(260, 60));
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.55f);
            outline.effectDistance = new Vector2(2, -2);
            label.enabled = false;
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            Apply();
            if (age >= TextSeconds && age >= Seconds)
                Stop();
        }

        void OnDisable()
        {
            if (age >= 0)
                Stop();
        }

        void Apply()
        {
            float buttonScale = Motion.Punch(age, Seconds * 0.8f, 1.14f);
            button.localScale = new Vector3(buttonScale, buttonScale, 1);
            if (picture != null)
            {
                float pictureScale = Motion.Punch(age, Seconds, 1.22f);
                picture.localScale = new Vector3(pictureScale, pictureScale, 1);
                picture.localRotation = Quaternion.Euler(0, 0, Motion.Shake(Seconds - age, Seconds, 6));
            }

            if (flash != null)
            {
                float k = Mathf.Clamp01(age / FlashSeconds);
                Color c = Palette.Highlight;
                c.a = flashAlpha * (1 - k) * (1 - k);
                flash.color = c;
            }

            float s = Mathf.Clamp01(age / Seconds);
            for (int i = 0; i < sparks.Length; i++)
            {
                Spark spark = sparks[i];
                RectTransform rt = spark.Image.rectTransform;
                // Fast out, easing to a stop: distance follows 1 - (1 - s)^2.
                float travel = Seconds * (1 - (1 - s) * (1 - s)) / 2;
                rt.anchoredPosition = origin + spark.Velocity * travel;
                rt.localRotation = Quaternion.Euler(0, 0, spark.Spin * age);
                float size = Mathf.Lerp(1.2f, 0.2f, s);
                rt.localScale = new Vector3(size, size, 1);
                Color c = sparkColor;
                c.a = 1 - s * s;
                spark.Image.color = c;
            }

            if (label.enabled)
            {
                float t = Mathf.Clamp01(age / TextSeconds);
                float pop = Motion.EaseOutBack(Mathf.Clamp01(age / 0.18f));
                label.rectTransform.anchoredPosition = origin + new Vector2(0, 40 + TextRise * (1 - (1 - t) * (1 - t)));
                label.rectTransform.localScale = new Vector3(pop, pop, 1);
                Color c = Palette.TextLight;
                c.a = t < 0.55f ? 1 : 1 - (t - 0.55f) / 0.45f;
                label.color = c;
            }
        }

        void Stop()
        {
            age = -1;
            button.localScale = Vector3.one;
            if (picture != null)
            {
                picture.localScale = Vector3.one;
                picture.localRotation = Quaternion.identity;
            }
            if (flash != null)
                flash.enabled = false;
            if (sparks != null)
                foreach (Spark spark in sparks)
                    spark.Image.enabled = false;
            if (label != null)
                label.enabled = false;
            enabled = false;
        }
    }
}
