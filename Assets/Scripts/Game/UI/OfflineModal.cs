using System;
using NuggetCreek.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NuggetCreek.Game.UI
{
    /// <summary>
    /// "Welcome back" modal (design doc 3.3). Claim is always enabled; the x2 button follows
    /// <see cref="RewardedDoubleButton"/> so a late ad fill turns it Ready on its own.
    /// </summary>
    public sealed class OfflineModal
    {
        readonly GameSession session;
        readonly IRewardedAds ads;
        readonly RectTransform root;
        readonly Text body;
        readonly Text amount;
        readonly Text capLine;
        readonly Button upgradeAmos;
        readonly Button claim;
        readonly Button doubleButton;
        readonly Text doubleLabel;
        readonly Button okButton;
        readonly RectTransform card;
        readonly RectTransform portrait;
        readonly Image glow;
        readonly Text capLabel;
        readonly RectTransform capFill;

        const float CardWidth = 940;
        /// <summary>With the Train Amos row, without it, and with only a line of text.</summary>
        const float CappedHeight = 1230;
        const float PlainHeight = 1060;
        const float WaitingHeight = 560;
        const float PopSeconds = 0.35f;
        const float CountSeconds = 0.9f;
        float shownAt = -1;
        float capShare;

        RewardedDoubleButton machine;
        OfflineResult result;
        bool hasResult;
        bool hidden;

        public bool IsOpen => root.gameObject.activeSelf;

        /// <summary>A result is waiting to be claimed (the modal may be hidden behind Upgrades).</summary>
        public bool HasUnclaimed => hasResult;

        public event Action UpgradeAmosRequested;

        /// <summary>Claimed without watching an ad; arms the late double chip.</summary>
        public event Action<BigNumber> ClaimedWithoutAd;

        public event Action Claimed;

        /// <summary>OK on "Your haul is waiting": the player goes on playing until trusted time arrives.</summary>
        public event Action Deferred;

        public OfflineModal(GameSession session, IRewardedAds ads, Transform canvas)
        {
            this.session = session;
            this.ads = ads;
            ads.Loaded += () => machine?.NotifyAdLoaded();

            root = Ui.Image("OfflineModal", canvas, Palette.Dim).rectTransform.Fill();
            card = Ui.Panel("Card", root, Palette.Card).rectTransform
                .Box(new Vector2(0.5f, 0.5f), new Vector2(CardWidth, CappedHeight), new Vector2(0, -60));

            // Header band with Amos leaning out over it: the haul is his news.
            RectTransform header = Ui.Panel("Header", card, Palette.Button).rectTransform
                .Place(new Vector2(0, 1), Vector2.one, new Vector2(0, -190), Vector2.zero);
            Text title = Ui.Title("Title", header, "WELCOME BACK!", 60, Palette.TextLight);
            title.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(300, 10), new Vector2(-30, 0));
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 36;
            title.resizeTextMaxSize = 60;

            portrait = Ui.Panel("Portrait", card, Palette.Driftwood).rectTransform
                .Box(new Vector2(0, 1), new Vector2(270, 270), new Vector2(30, 120));
            Image face = Ui.Image("Face", portrait, Color.white, Art.Portrait("amos"));
            face.preserveAspect = true;
            face.raycastTarget = false;
            face.rectTransform.Fill(14);
            if (face.sprite == null)
                face.color = Palette.Amos;

            body = Ui.Label("Body", card, "", 38, TextAnchor.MiddleCenter, Palette.TextLight);
            body.rectTransform.Place(new Vector2(0, 1), Vector2.one, new Vector2(40, -320), new Vector2(-40, -200));

            // A dark well and a soft glow behind the number, so the haul is the brightest thing on the card.
            Ui.Panel("Well", card, Palette.Well).rectTransform
                .Place(new Vector2(0, 1), Vector2.one, new Vector2(50, -480), new Vector2(-50, -330));
            glow = Ui.Image("Glow", card, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.35f), Ui.Glow);
            glow.raycastTarget = false;
            glow.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(760, 260), new Vector2(0, -280));
            amount = Ui.Label("Amount", card, "", 120, TextAnchor.MiddleCenter, Palette.Gold, FontStyle.Bold);
            amount.rectTransform.Place(new Vector2(0, 1), Vector2.one, new Vector2(20, -480), new Vector2(-20, -320));
            amount.resizeTextForBestFit = true;
            amount.resizeTextMinSize = 60;
            amount.resizeTextMaxSize = 120;
            var outline = amount.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.Pine;
            outline.effectDistance = new Vector2(3, -3);

            doubleButton = Ui.Button("Double", card, "", Palette.Ad, PressDouble, out doubleLabel, 36);
            doubleButton.AsRect().Box(new Vector2(0.5f, 1), new Vector2(840, 200), new Vector2(0, -510));
            doubleLabel.supportRichText = true;

            // How long Amos worked against how long he can: the reason to train him.
            capLabel = Ui.Label("CapBarLabel", card, "", 32, TextAnchor.MiddleLeft, Palette.TextLight, FontStyle.Bold);
            capLabel.rectTransform.Place(new Vector2(0, 1), Vector2.one, new Vector2(60, -790), new Vector2(-60, -740));
            RectTransform bar = Ui.Panel("CapBar", card, Palette.Well).rectTransform
                .Place(new Vector2(0, 1), Vector2.one, new Vector2(60, -840), new Vector2(-60, -800));
            capFill = Ui.Panel("Fill", bar, Palette.Gem).rectTransform;
            capFill.Place(Vector2.zero, new Vector2(0, 1));

            capLine = Ui.Label("CapLine", card, "", 30, TextAnchor.MiddleCenter, Palette.TextLight);
            capLine.rectTransform.Place(new Vector2(0, 1), Vector2.one, new Vector2(40, -900), new Vector2(-40, -845));

            upgradeAmos = Ui.Button("UpgradeAmos", card, "Train Amos", Palette.Button, () => UpgradeAmosRequested?.Invoke(), out _, 36);
            upgradeAmos.AsRect().Box(new Vector2(0.5f, 1), new Vector2(460, Ui.TapHeight), new Vector2(0, -905));

            claim = Ui.Button("Claim", card, "Claim", Palette.ButtonAlt, Claim, out _, 40);
            claim.AsRect().Box(new Vector2(0.5f, 0), new Vector2(520, 120), new Vector2(0, 40));

            okButton = Ui.Button("Ok", card, "OK", Palette.ButtonAlt, Defer, out _, 44);
            okButton.AsRect().Box(new Vector2(0.5f, 0), new Vector2(420, 140), new Vector2(0, 40));

            Close();
        }

        /// <summary>Trusted time has not arrived yet: show a preview, allow no payout.</summary>
        public void ShowChecking(OfflineResult preview)
        {
            hasResult = false;
            machine = null;
            hidden = false;
            card.sizeDelta = new Vector2(CardWidth, WaitingHeight);
            card.localScale = Vector3.one;
            root.SetActive(true);
            body.SetText($"You were away {TextFormat.Duration(preview.ElapsedSeconds)}.\nChecking the time...");
            amount.SetText("");
            capLine.SetText("");
            SetCapBar(false);
            shownAt = -1;
            upgradeAmos.SetActive(false);
            claim.SetActive(false);
            doubleButton.SetActive(false);
            okButton.SetActive(false);
        }

        /// <summary>Trusted time never came: the haul waits for a connection.</summary>
        public void ShowWaitingForConnection()
        {
            if (!IsOpen || hasResult)
                return;
            body.SetText("Your haul is waiting.\nConnect to the internet to collect it.");
            okButton.SetActive(true);
        }

        public void Show(OfflineResult payable)
        {
            result = payable;
            hasResult = true;
            hidden = false;
            root.SetActive(true);

            body.SetText($"You were away {TextFormat.Duration(payable.ElapsedSeconds)}.\nAmos kept panning:");
            amount.SetText(NumberFormat.Dollars(BigNumber.Zero));
            bool capped = payable.CapReached;
            double capSeconds = session.OfflineCapSeconds;
            string cap = NumberFormat.Hours(capSeconds / 3600);
            capLine.SetText(capped ? $"Amos stopped at {cap}. Train him to keep digging longer." : "");
            capShare = capSeconds > 0 ? Mathf.Clamp01((float)(payable.ElapsedSeconds / capSeconds)) : 1;
            capLabel.SetText($"Away {TextFormat.Duration(Math.Min(payable.ElapsedSeconds, capSeconds))} / {cap} max");
            SetCapBar(true);
            // The Train Amos row only shows when he hit his cap; without it the card is shorter.
            card.sizeDelta = new Vector2(CardWidth, capped ? CappedHeight : PlainHeight);
            shownAt = Time.unscaledTime;
            upgradeAmos.SetActive(capped);
            claim.SetActive(true);
            doubleButton.SetActive(true);
            okButton.SetActive(false);

            machine = new RewardedDoubleButton(session.Economy.Config);
            machine.Open(ads.IsLoaded, ads.IsOnline);
            if (!ads.IsLoaded)
                ads.Load();
        }

        /// <summary>Temporarily hides the modal while Upgrades is open (one modal layer at a time).</summary>
        public void Hide()
        {
            hidden = true;
            root.SetActive(false);
        }

        public void Unhide()
        {
            if (hidden && hasResult)
                root.SetActive(true);
            hidden = false;
        }

        void SetCapBar(bool on)
        {
            capLabel.SetActive(on);
            capFill.parent.gameObject.SetActive(on);
            glow.SetActive(on);
        }

        /// <summary>The card pops in, the haul counts up and the bar fills; Amos and the glow breathe.</summary>
        void Animate()
        {
            if (shownAt < 0)
                return;
            float t = Time.unscaledTime - shownAt;
            float pop = Motion.EaseOutBack(Mathf.Clamp01(t / PopSeconds));
            card.localScale = new Vector3(pop, pop, 1);

            float k = Mathf.Clamp01((t - PopSeconds * 0.6f) / CountSeconds);
            float eased = 1 - (1 - k) * (1 - k) * (1 - k);
            amount.SetText(NumberFormat.Dollars(k >= 1 ? result.Amount : result.Amount * BigNumber.FromDouble(eased)));
            float landed = k >= 1 ? Motion.Punch(t - PopSeconds * 0.6f - CountSeconds, 0.3f, 1.12f) : 1;
            amount.rectTransform.localScale = new Vector3(landed, landed, 1);

            capFill.anchorMax = new Vector2(capShare * eased, 1);
            float breathe = Motion.Bob(Time.unscaledTime, 0.03f);
            portrait.localScale = new Vector3(breathe, breathe, 1);
            portrait.localRotation = Quaternion.Euler(0, 0, 3 * Mathf.Sin(Time.unscaledTime * 1.6f));
            Color c = glow.color;
            c.a = 0.25f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.4f);
            glow.color = c;
        }

        public void Tick(float deltaTime)
        {
            if (!IsOpen)
                return;
            if (hasResult)
                Animate();
            if (machine == null)
                return;
            machine.Tick(deltaTime);
            machine.NotifyConnection(ads.IsOnline, ads.IsLoaded);
            RefreshDouble();
        }

        void RefreshDouble()
        {
            bool interactable = true;
            switch (machine.State)
            {
                case RewardedButtonState.Ready:
                    doubleLabel.SetText("<size=64>x2  COLLECT</size>\n<size=30>Watch an ad</size>");
                    break;
                case RewardedButtonState.Loading:
                    doubleLabel.SetText($"<size=44>x2  COLLECT</size>\n<size=28>Loading ad... {Mathf.CeilToInt((float)machine.LoadingSecondsLeft)}</size>");
                    interactable = false;
                    break;
                case RewardedButtonState.Unavailable:
                    doubleLabel.SetText("No ad right now\nRetry");
                    break;
                case RewardedButtonState.NoConnection:
                    doubleLabel.SetText("Ads need a connection");
                    interactable = false;
                    break;
                default:
                    doubleLabel.SetText("...");
                    interactable = false;
                    break;
            }
            if (doubleButton.interactable != interactable)
                doubleButton.interactable = interactable;
            if (claim.interactable == (machine.State == RewardedButtonState.Showing))
                claim.interactable = machine.State != RewardedButtonState.Showing;
        }

        void PressDouble()
        {
            if (machine.State == RewardedButtonState.Unavailable)
            {
                machine.Retry();
                ads.Load();
                return;
            }
            if (!machine.Press())
                return;
            ads.Show("offline_double", rewarded =>
            {
                machine.NotifyShowFinished(rewarded);
                if (rewarded && session.ClaimOffline(result, 2))
                    Finish();
            });
        }

        void Claim()
        {
            if (!hasResult || !session.ClaimOffline(result, 1))
                return;
            bool adWasReady = machine != null && machine.State == RewardedButtonState.Ready;
            BigNumber claimed = result.Amount;
            Finish();
            if (!adWasReady)
                ClaimedWithoutAd?.Invoke(claimed);
        }

        void Finish()
        {
            hasResult = false;
            Close();
            Claimed?.Invoke();
        }

        /// <summary>Back closes only a card with nothing to collect; a haul takes a decision.</summary>
        public void Back()
        {
            if (okButton.gameObject.activeInHierarchy)
                Defer();
        }

        void Defer()
        {
            Close();
            Deferred?.Invoke();
        }

        void Close()
        {
            hidden = false;
            shownAt = -1;
            card.localScale = Vector3.one;
            machine = null;
            root.SetActive(false);
        }
    }
}
