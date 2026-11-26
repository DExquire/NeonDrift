using NeonDrift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>Pause overlay: resume, restart, settings, district select, main menu.</summary>
    public class PauseScreen : UIScreen
    {
        readonly Text _info;

        public PauseScreen(UIManager ui) : base(ui, "Pause")
        {
            UIFactory.FullScreen(Root, "Dim", SpriteGen.White, Palette.WithAlpha(Palette.Night, 0.7f));
            RectTransform panel = UIFactory.Panel(Root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 860f), Palette.Magenta);
            Text title = UIFactory.Label(panel, "PAUSED", UIFactory.Title, 86, Palette.Text, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 110f));
            UIFactory.Glow(title, Palette.WithAlpha(Palette.Magenta, 0.9f), 4f);
            _info = UIFactory.Label(panel, "", UIFactory.Semi, 30, Palette.TextDim, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(600f, 40f));

            Vector2 a = new Vector2(0.5f, 1f);
            Vector2 size = new Vector2(500f, 96f);
            UIFactory.Button(panel, "RESUME", a, new Vector2(0f, -210f), size, Palette.Lime, () => UI.Resume(), SpriteGen.Play);
            UIFactory.Button(panel, "RESTART", a, new Vector2(0f, -330f), size, Palette.Yellow, () => UI.Restart(), SpriteGen.Restart);
            UIFactory.Button(panel, "SETTINGS", a, new Vector2(0f, -450f), size, Palette.Purple, () => UI.OpenSettings(this), SpriteGen.Gear);
            UIFactory.Button(panel, "DISTRICTS", a, new Vector2(0f, -570f), size, Palette.Cyan, () => UI.ShowLevelSelect(), SpriteGen.Grid);
            UIFactory.Button(panel, "MAIN MENU", a, new Vector2(0f, -690f), size, Palette.Red, () => UI.ShowMainMenu(), SpriteGen.Home);

            RectTransform hints = UIFactory.Rect("Hints", panel, new Vector2(0.5f, 0f), new Vector2(0f, -70f), new Vector2(520f, 50f));
            UIFactory.KeyCap(hints, "ESC", new Vector2(0f, 0.5f), new Vector2(40f, 0f), 44f);
            UIFactory.Label(hints, "Resume", UIFactory.Semi, 28, Palette.TextDim, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(124f, 0f), new Vector2(140f, 44f));
            UIFactory.KeyCap(hints, "R", new Vector2(0f, 0.5f), new Vector2(280f, 0f), 44f);
            UIFactory.Label(hints, "Restart", UIFactory.Semi, 28, Palette.TextDim, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(340f, 0f), new Vector2(140f, 44f));
        }

        protected override void OnShow()
        {
            _info.text = "DISTRICT " + (UI.Session.LevelIndex + 1) + "  -  " + UI.Session.Level.GoalTitle;
        }

        public override void Tick(float dt)
        {
            if (GameInput.RestartPressed) UI.Restart();
        }
    }
}
