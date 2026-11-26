using NeonDrift.Core;
using NeonDrift.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>District select: 4x3 grid of cards with goal, best score, stars and lock state.</summary>
    public class LevelSelectScreen : UIScreen
    {
        class Card
        {
            public RectTransform Root;
            public UIButton Button;
            public Text Best;
            public Image[] Stars;
            public GameObject Lock;
        }

        readonly Card[] _cards;
        readonly Text _total;

        const int Columns = 4;
        static readonly Vector2 CardSize = new Vector2(400f, 236f);

        public LevelSelectScreen(UIManager ui) : base(ui, "LevelSelect")
        {
            UIFactory.FullScreen(Root, "Dim", SpriteGen.White, Palette.WithAlpha(Palette.Night, 0.72f));
            Text title = UIFactory.Label(Root, "SELECT DISTRICT", UIFactory.Title, 84, Palette.Text, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1200f, 110f));
            UIFactory.Glow(title, Palette.WithAlpha(Palette.Magenta, 0.8f), 4f);
            UIFactory.Button(Root, "BACK", new Vector2(0f, 1f), new Vector2(60f, -60f), new Vector2(260f, 90f), Palette.Cyan, () => UI.ShowMainMenu(), SpriteGen.ChevronLeft, 40);

            RectTransform starBox = UIFactory.Rect("Stars", Root, new Vector2(1f, 1f), new Vector2(-60f, -60f), new Vector2(300f, 90f));
            Image star = UIFactory.Image(starBox, "Star", SpriteGen.Star, Palette.Yellow);
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            star.rectTransform.sizeDelta = new Vector2(66f, 66f);
            star.rectTransform.anchoredPosition = new Vector2(40f, 0f);
            _total = UIFactory.Label(starBox, "", UIFactory.Title, 52, Palette.Text, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(86f, 0f), new Vector2(220f, 80f));

            _cards = new Card[LevelCatalog.Count];
            RectTransform grid = UIFactory.Rect("Grid", Root, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(Columns * (CardSize.x + 30f), 3f * (CardSize.y + 30f)));
            grid.pivot = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < _cards.Length; i++) _cards[i] = BuildCard(grid, i);

            RectTransform hints = UIFactory.Rect("Hints", Root, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(640f, 50f));
            UIFactory.KeyCap(hints, "1-9", new Vector2(0f, 0.5f), new Vector2(120f, 0f), 44f);
            UIFactory.Label(hints, "Quick select", UIFactory.Semi, 28, Palette.TextDim, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(200f, 0f), new Vector2(200f, 44f));
            UIFactory.KeyCap(hints, "ESC", new Vector2(0f, 0.5f), new Vector2(400f, 0f), 44f);
            UIFactory.Label(hints, "Back", UIFactory.Semi, 28, Palette.TextDim, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(480f, 0f), new Vector2(120f, 44f));
        }

        Card BuildCard(RectTransform grid, int index)
        {
            LevelDef def = LevelCatalog.Get(index);
            int col = index % Columns, row = index / Columns;
            Vector2 pos = new Vector2(15f + col * (CardSize.x + 30f), -15f - row * (CardSize.y + 30f));
            RectTransform root = UIFactory.Panel(grid, "Card" + index, new Vector2(0f, 1f), pos, CardSize, def.NeonA);
            Image hit = root.Find("Fill").GetComponent<Image>();
            hit.raycastTarget = true;

            Text num = UIFactory.Label(root, (index + 1).ToString("00"), UIFactory.Title, 76, def.NeonA, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(140f, 90f));
            UIFactory.DropShadow(num);
            UIFactory.Label(root, def.Name.ToUpperInvariant(), UIFactory.Title, 36, Palette.Text, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(150f, -24f), new Vector2(240f, 44f));
            UIFactory.Label(root, def.GoalTitle, UIFactory.Semi, 24, def.NeonB, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(150f, -70f), new Vector2(240f, 34f));
            Text best = UIFactory.Label(root, "", UIFactory.Semi, 24, Palette.TextDim, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(24f, 22f), new Vector2(220f, 34f));

            Image[] stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                Image st = UIFactory.Image(root, "Star" + s, SpriteGen.Star, Color.white);
                st.rectTransform.anchorMin = st.rectTransform.anchorMax = new Vector2(1f, 0f);
                st.rectTransform.sizeDelta = new Vector2(46f, 46f);
                st.rectTransform.anchoredPosition = new Vector2(-150f + s * 52f, 42f);
                stars[s] = st;
            }

            RectTransform lockRoot = UIFactory.Rect("Lock", root);
            UIFactory.Stretch(lockRoot);
            Image shade = UIFactory.Image(lockRoot, "Shade", SpriteGen.RoundedRect, new Color(0.02f, 0.01f, 0.06f, 0.78f));
            UIFactory.Stretch(shade.rectTransform);
            Image lockIcon = UIFactory.Image(lockRoot, "Icon", SpriteGen.Lock, Palette.TextDim);
            lockIcon.rectTransform.sizeDelta = new Vector2(90f, 90f);

            UIButton button = root.gameObject.AddComponent<UIButton>();
            button.Glow = root.Find("Glow").GetComponent<Image>();
            int captured = index;
            button.OnClick = () => UI.StartLevel(captured);
            return new Card { Root = root, Button = button, Best = best, Stars = stars, Lock = lockRoot.gameObject };
        }

        protected override void OnShow()
        {
            _total.text = SaveSystem.TotalStars + " / " + LevelCatalog.Count * 3;
            for (int i = 0; i < _cards.Length; i++)
            {
                Card c = _cards[i];
                bool unlocked = i <= SaveSystem.Data.UnlockedLevel;
                c.Lock.SetActive(!unlocked);
                c.Button.Interactable = unlocked;
                int stars = SaveSystem.Data.Stars[i];
                for (int s = 0; s < 3; s++) c.Stars[s].color = s < stars ? Palette.Yellow : new Color(1f, 1f, 1f, 0.15f);
                int best = SaveSystem.Data.BestScores[i];
                c.Best.text = best > 0 ? "BEST  " + LevelDef.Format(best) : "";
                c.Button.Pop(0.8f - i * 0.02f);
            }
        }

        public override void Tick(float dt)
        {
            int n = GameInput.NumberPressed();
            if (n > 0 && n - 1 < _cards.Length && _cards[n - 1].Button.Interactable) _cards[n - 1].Button.Click();
        }
    }
}
