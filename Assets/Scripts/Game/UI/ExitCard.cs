using System;
using UnityEngine;
using UnityEngine.UI;

namespace NuggetCreek.Game.UI
{
    /// <summary>Asked when Back is pressed on the creek itself (design doc 12.2).</summary>
    public sealed class ExitCard
    {
        readonly RectTransform root;

        public bool IsOpen => root.gameObject.activeSelf;

        /// <summary>The player wants to leave the game.</summary>
        public event Action Leave;

        public ExitCard(Transform canvas)
        {
            root = Ui.Image("ExitCard", canvas, Palette.Dim).rectTransform.Fill();
            RectTransform card = Ui.Panel("Card", root, Palette.Card).rectTransform
                .Box(new Vector2(0.5f, 0.5f), new Vector2(900, 520));
            Text title = Ui.Title("Title", card, "LEAVE THE CREEK?", 52, Palette.TextLight);
            title.rectTransform.Place(new Vector2(0, 1), Vector2.one, new Vector2(40, -140), new Vector2(-40, -40));
            Text line = Ui.Label("Line", card, "Your progress is saved.", 40, TextAnchor.MiddleCenter, Palette.TextSoft);
            line.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(50, 200), new Vector2(-50, -150));
            Ui.Button("ExitLeave", card, "Leave", Palette.ButtonAlt, () =>
                {
                    Close();
                    Leave?.Invoke();
                }, out _, 40).AsRect()
                .Place(Vector2.zero, new Vector2(0.5f, 0), new Vector2(40, 40), new Vector2(-15, 170));
            Ui.Button("ExitStay", card, "Stay", Palette.Button, Close, out _, 40).AsRect()
                .Place(new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(15, 40), new Vector2(-40, 170));
            root.SetActive(false);
        }

        public void Open() => root.SetActive(true);

        public void Close() => root.SetActive(false);
    }
}
