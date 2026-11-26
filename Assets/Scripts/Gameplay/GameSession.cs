using System;
using System.Collections;
using NeonDrift.AI;
using NeonDrift.Audio;
using NeonDrift.Core;
using NeonDrift.Rendering;
using NeonDrift.Vehicle;
using NeonDrift.World;
using UnityEngine;

namespace NeonDrift.Gameplay
{
    /// <summary>
    /// Runs one level: builds the district, spawns the player, drives heat/police, scores drifts, smashes
    /// and wrecks, tracks the goal and decides win/lose exactly once. Also owns the menu attract mode.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public enum State { Menu, Countdown, Playing, Ended }

        const float BustTime = 3f;
        const float BustRadius = 7.5f;
        const int TokenPoints = 500;
        const int CopPoints = 1000;
        const int WinBonus = 2000;

        public static GameSession Instance { get; private set; }

        public State Current { get; private set; }
        public LevelDef Level { get; private set; }
        public int LevelIndex { get; private set; }
        public int Score { get; private set; }
        public float Elapsed { get; private set; }
        public float BustProgress01 { get { return Mathf.Clamp01(_bustTimer / BustTime); } }
        public CarController Player { get; private set; }
        public CarHealth PlayerHealth { get; private set; }
        public DriftScorer Drift { get; private set; }
        public HeatSystem Heat { get; private set; }
        public int TokensCollected { get; private set; }
        public int TokensTotal { get; private set; }
        public bool HasObjectiveMarker { get; private set; }
        public Vector3 ObjectiveMarker { get; private set; }
        public bool Spotted { get { return _dispatcher != null && _dispatcher.PlayerSpotted; } }

        /// <summary>text, world position, colour, scale</summary>
        public event Action<string, Vector3, Color, float> Popup;
        public event Action<string, Color> Banner;
        public event Action<int> CountdownTick;
        public event Action<float> PlayerHit;
        public event Action<LevelResult> LevelEnded;

        Transform _world;
        CityLayout _layout;
        PoliceDispatcher _dispatcher;
        EscapeZone _escape;
        float _bustTimer;
        int _props, _cops;
        bool _wasNitro;
        bool _escaped;

        void Awake()
        {
            Instance = this;
            Heat = new HeatSystem();
            Heat.LevelChanged += OnHeatLevel;
            Destructible.Smashed += OnPropSmashed;
            Token.Collected += OnToken;
            EscapeZone.Reached += OnEscape;
            PoliceBot.Wrecked += OnCopWrecked;
        }

        void OnDestroy()
        {
            Destructible.Smashed -= OnPropSmashed;
            Token.Collected -= OnToken;
            EscapeZone.Reached -= OnEscape;
            PoliceBot.Wrecked -= OnCopWrecked;
        }

        // ---------------- lifecycle ----------------

        public void ShowAttract()
        {
            StopAllCoroutines();
            ClearWorld();
            Current = State.Menu;
            LevelDef def = LevelCatalog.Get(UnityEngine.Random.Range(0, LevelCatalog.Count));
            _layout = CityBuilder.Build(def, _world, true);
            CameraRig.Instance.Attract(_layout.Center, _layout.Size * 0.3f);
            AudioManager.Instance.StopDriving();
        }

        public void StartLevel(int index)
        {
            StopAllCoroutines();
            ClearWorld();
            LevelIndex = Mathf.Clamp(index, 0, LevelCatalog.Count - 1);
            Level = LevelCatalog.Get(LevelIndex);
            Score = 0;
            Elapsed = 0f;
            _bustTimer = 0f;
            _props = 0;
            _cops = 0;
            _escaped = false;
            TokensCollected = 0;
            TokensTotal = 0;
            HasObjectiveMarker = false;

            _layout = CityBuilder.Build(Level, _world, true);

            Player = CarFactory.BuildPlayer(_world, PaintCatalog.Current);
            Player.Teleport(_layout.StartPosition + Vector3.up * 0.05f, Quaternion.Euler(0f, _layout.StartYaw, 0f));
            Player.gameObject.AddComponent<PlayerDriver>();
            Player.InputEnabled = false;
            Player.Nitro01 = 0.35f;
            PlayerHealth = Player.GetComponent<CarHealth>();
            PlayerHealth.Damaged += OnPlayerDamaged;
            PlayerHealth.Wrecked += OnPlayerWrecked;
            PlayerHealth.WallHitFactor = 0.9f;
            Drift = Player.gameObject.AddComponent<DriftScorer>();
            Drift.ChainBanked += OnChainBanked;
            Drift.ChainLost += OnChainLost;

            Heat.Reset(Level.StartHeat, Level.HeatRate);
            _dispatcher = _world.gameObject.AddComponent<PoliceDispatcher>();
            _dispatcher.Init(_layout, Player, Heat, Level.CopDelay);
            _dispatcher.Running = false;

            SetupGoal();
            CameraRig.Instance.Follow(Player.transform, true);
            StartCoroutine(Countdown());
        }

        public void Restart()
        {
            StartLevel(LevelIndex);
        }

        void ClearWorld()
        {
            TimeControl.Instance.ResetAll();
            if (_world != null)
            {
                _world.gameObject.SetActive(false);
                Destroy(_world.gameObject);
            }
            NeonLights.Clear();
            _world = new GameObject("World").transform;
            Player = null;
            PlayerHealth = null;
            Drift = null;
            _dispatcher = null;
            _escape = null;
        }

        void SetupGoal()
        {
            System.Random rng = new System.Random(Level.Seed * 7 + 3);
            if (Level.Goal == GoalType.Tokens)
            {
                TokensTotal = Mathf.RoundToInt(Level.Target);
                int placed = 0, guard = 0;
                while (placed < TokensTotal && guard++ < 500)
                {
                    Vector3 dir;
                    Vector3 p = _layout.RandomRoadPoint(rng, out dir);
                    if (Vector3.Distance(p, _layout.StartPosition) < 30f) continue;
                    if (Physics.CheckSphere(p + Vector3.up, 4f, 1 << Layers.Prop, QueryTriggerInteraction.Collide)) continue;
                    Token.Create(_world, p, Palette.NeonSet[placed % Palette.NeonSet.Length]);
                    placed++;
                }
                TokensTotal = placed;
            }
            else if (Level.Goal == GoalType.Escape)
            {
                Vector2Int far = new Vector2Int(Level.Blocks, Level.Blocks);
                Vector3 pos = _layout.NodePosition(far);
                _escape = EscapeZone.Create(_world, pos, Palette.Lime);
                HasObjectiveMarker = true;
                ObjectiveMarker = pos;
            }
        }

        IEnumerator Countdown()
        {
            Current = State.Countdown;
            yield return new WaitForSeconds(0.6f);
            for (int i = 3; i >= 1; i--)
            {
                if (CountdownTick != null) CountdownTick(i);
                AudioManager.PlaySfx(Sfx.Countdown);
                yield return new WaitForSeconds(0.75f);
            }
            if (CountdownTick != null) CountdownTick(0);
            AudioManager.PlaySfx(Sfx.Go);
            Player.InputEnabled = true;
            _dispatcher.Running = true;
            Current = State.Playing;
        }

        // ---------------- per frame ----------------

        void Update()
        {
            if (Player == null) return;
            UpdateFeedback();
            if (Current != State.Playing) return;

            float dt = Time.deltaTime;
            Elapsed += dt;
            Heat.Tick(dt, Spotted);
            UpdateBust(dt);
            UpdateObjectiveMarker();
            CheckGoal();
        }

        void UpdateFeedback()
        {
            if (Current == State.Ended)
            {
                AudioManager.Instance.StopDriving();
                CameraRig.Instance.SetDriveState(0f, 0f);
                return;
            }
            float throttle = Player.InputEnabled ? Mathf.Clamp01(Mathf.Abs(Player.Controls.Throttle)) : 0f;
            float drift = Player.IsDrifting ? Mathf.Clamp01(0.4f + Mathf.Abs(Player.SlipAngle) / 60f) : 0f;
            float siren = _dispatcher != null ? _dispatcher.SirenProximity() : 0f;
            AudioManager.Instance.SetDriving(Player.Speed01, throttle, drift, siren);
            CameraRig.Instance.SetDriveState(Player.Speed01, Player.NitroActive ? 1f : 0f);

            if (Player.NitroActive && !_wasNitro)
            {
                AudioManager.PlaySfx(Sfx.Whoosh, 0.8f);
                CameraRig.Instance.AddTrauma(0.15f);
            }
            _wasNitro = Player.NitroActive;
        }

        void UpdateBust(float dt)
        {
            int near = 0, active = 0;
            Vector3 p = Player.transform.position;
            for (int i = 0; i < PoliceBot.All.Count; i++)
            {
                PoliceBot b = PoliceBot.All[i];
                if (b == null || !b.IsActive) continue;
                active++;
                if ((b.transform.position - p).sqrMagnitude < BustRadius * BustRadius) near++;
            }
            bool surrounded = near > 0 && Player.Speed < 2.5f && near >= Mathf.Min(2, active);
            _bustTimer = surrounded ? _bustTimer + dt : Mathf.Max(0f, _bustTimer - dt * 2f);
            if (_bustTimer >= BustTime) EndLevel(false, "BUSTED");
        }

        void UpdateObjectiveMarker()
        {
            if (Level.Goal != GoalType.Tokens) return;
            float best = float.MaxValue;
            HasObjectiveMarker = false;
            Vector3 p = Player.transform.position;
            for (int i = 0; i < Token.Active.Count; i++)
            {
                float d = (Token.Active[i].transform.position - p).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                ObjectiveMarker = Token.Active[i].transform.position;
                HasObjectiveMarker = true;
            }
        }

        void CheckGoal()
        {
            switch (Level.Goal)
            {
                case GoalType.Score: if (Score >= Level.Target) EndLevel(true, "TARGET SCORE"); break;
                case GoalType.Survive: if (Elapsed >= Level.Target) EndLevel(true, "SURVIVED"); break;
                case GoalType.DriftDistance: if (Drift.TotalMeters >= Level.Target) EndLevel(true, "DRIFT KING"); break;
                case GoalType.Tokens: if (TokensCollected >= TokensTotal) EndLevel(true, "ALL TOKENS"); break;
                case GoalType.Escape: if (_escaped) EndLevel(true, "ESCAPED"); break;
            }
            if (Current == State.Playing && Level.TimeLimit > 0f && Elapsed >= Level.TimeLimit) EndLevel(false, "TIME UP");
        }

        /// <summary>0..1 goal completion for the HUD bar.</summary>
        public float GoalProgress01
        {
            get
            {
                if (Level == null) return 0f;
                switch (Level.Goal)
                {
                    case GoalType.Score: return Score / Level.Target;
                    case GoalType.Survive: return Elapsed / Level.Target;
                    case GoalType.DriftDistance: return Drift != null ? Drift.TotalMeters / Level.Target : 0f;
                    case GoalType.Tokens: return TokensTotal > 0 ? TokensCollected / (float)TokensTotal : 0f;
                    default:
                        if (Player == null || _layout == null) return 0f;
                        float total = Vector3.Distance(_layout.StartPosition, ObjectiveMarker);
                        return 1f - Vector3.Distance(Player.transform.position, ObjectiveMarker) / Mathf.Max(1f, total);
                }
            }
        }

        public string GoalProgressText
        {
            get
            {
                if (Level == null) return "";
                switch (Level.Goal)
                {
                    case GoalType.Score: return LevelDef.Format(Score) + " / " + LevelDef.Format(Level.Target);
                    case GoalType.Survive: return "SURVIVE  " + Mathf.CeilToInt(Mathf.Max(0f, Level.Target - Elapsed)) + "s";
                    case GoalType.DriftDistance: return LevelDef.Format(Drift != null ? Drift.TotalMeters : 0f) + " / " + LevelDef.Format(Level.Target) + " m";
                    case GoalType.Tokens: return "TOKENS  " + TokensCollected + " / " + TokensTotal;
                    default:
                        return Player != null ? "ZONE  " + Mathf.RoundToInt(Vector3.Distance(Player.transform.position, ObjectiveMarker)) + " m" : "";
                }
            }
        }

        /// <summary>Remaining time in timed levels, or -1.</summary>
        public float TimeLeft { get { return Level != null && Level.TimeLimit > 0f ? Mathf.Max(0f, Level.TimeLimit - Elapsed) : -1f; } }

        // ---------------- scoring events ----------------

        void AddScore(int points, string label, Vector3 pos, Color color, float scale)
        {
            if (Current != State.Playing || points <= 0) return;
            Score += points;
            if (Popup != null) Popup(label + " +" + LevelDef.Format(points), pos, color, scale);
        }

        float Multiplier { get { return Drift != null ? Drift.Multiplier : 1f; } }

        void OnChainBanked(int points, float mult)
        {
            if (Player == null) return;
            AddScore(points, "DRIFT x" + mult.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), Player.transform.position + Vector3.up * 2f, Palette.Cyan, Mathf.Clamp(0.9f + points / 6000f, 0.9f, 1.6f));
        }

        void OnChainLost(int lost)
        {
            if (Player == null || Current != State.Playing || lost <= 0) return;
            if (Popup != null) Popup("CHAIN LOST", Player.transform.position + Vector3.up * 2f, Palette.Red, 1.1f);
        }

        void OnPropSmashed(Destructible prop, CarController car)
        {
            AudioManager.PlaySfx(Sfx.Smash, 0.7f, UnityEngine.Random.Range(0.85f, 1.2f));
            if (car != Player || Current != State.Playing) return;
            _props++;
            Heat.Add(0.025f);
            CameraRig.Instance.AddTrauma(prop.Kind == PropKind.LampPost ? 0.25f : 0.08f);
            int pts = Mathf.RoundToInt(prop.Points * Multiplier);
            AddScore(pts, prop.Kind.ToString().ToUpperInvariant(), prop.transform.position + Vector3.up * 1.5f, Palette.Yellow, 0.75f);
        }

        void OnToken(Token token)
        {
            if (Current != State.Playing) return;
            TokensCollected++;
            AudioManager.PlaySfx(Sfx.Token);
            AddScore(TokenPoints, "TOKEN", token.transform.position + Vector3.up * 2f, Palette.Lime, 1f);
        }

        void OnEscape()
        {
            if (Current == State.Playing) _escaped = true;
        }

        void OnCopWrecked(PoliceBot bot)
        {
            AudioManager.PlaySfx(Sfx.Explosion, 0.9f);
            if (Current != State.Playing) return;
            _cops++;
            Heat.Add(0.3f);
            TimeControl.Instance.HitStop(0.08f);
            AddScore(Mathf.RoundToInt(CopPoints * Multiplier), "COP WRECKED", bot.transform.position + Vector3.up * 2.5f, Palette.Magenta, 1.3f);
        }

        void OnHeatLevel(int level)
        {
            if (Current != State.Playing) return;
            AudioManager.PlaySfx(Sfx.Alarm, 0.8f);
            string extra = level == 3 ? "  ROADBLOCKS" : level == 4 ? "  HELICOPTER" : "";
            if (Banner != null) Banner("HEAT LEVEL " + level + extra, Palette.Red);
        }

        void OnPlayerDamaged(float amount, Vector3 point, bool fromPolice)
        {
            AudioManager.PlaySfx(Sfx.Crash, Mathf.Clamp01(0.4f + amount / 25f), UnityEngine.Random.Range(0.9f, 1.1f));
            CameraRig.Instance.AddTrauma(Mathf.Clamp01(amount / 28f) + 0.1f);
            if (amount > 8f) TimeControl.Instance.HitStop(0.06f);
            if (amount > 6f && Drift != null) Drift.Break();
            if (PlayerHit != null) PlayerHit(amount);
        }

        void OnPlayerWrecked(CarHealth health)
        {
            FxPool.Explosion(health.transform.position);
            AudioManager.PlaySfx(Sfx.Explosion);
            CameraRig.Instance.AddTrauma(1f);
            EndLevel(false, "WRECKED");
        }

        // ---------------- end ----------------

        void EndLevel(bool won, string reason)
        {
            if (Current != State.Playing) return;
            if (won && Drift != null) Drift.Bank();
            if (won) AddScore(WinBonus + Mathf.RoundToInt(PlayerHealth.Health01 * 3000f), "CLEAR BONUS", Player.transform.position + Vector3.up * 3f, Palette.Lime, 1.4f);
            Current = State.Ended;
            Player.InputEnabled = false;
            if (Drift != null) Drift.Enabled = false;
            _dispatcher.Running = false;

            int stars = 0;
            if (won) stars = 1 + (Score >= Level.Star2Score ? 1 : 0) + (Score >= Level.Star3Score ? 1 : 0);
            LevelResult result = new LevelResult
            {
                LevelIndex = LevelIndex,
                Won = won,
                Reason = reason,
                Score = Score,
                Stars = stars,
                DriftMeters = Drift != null ? Drift.TotalMeters : 0f,
                PropsSmashed = _props,
                CopsWrecked = _cops,
                BestMultiplier = Drift != null ? Drift.BestMultiplier : 1f,
                Time = Elapsed
            };
            result.NewBest = SaveSystem.RecordResult(LevelIndex, stars, Score, LevelCatalog.Count) && won;

            if (Banner != null) Banner(reason, won ? Palette.Lime : Palette.Red);
            TimeControl.Instance.SlowMotion(0.3f, 1.2f);
            StartCoroutine(FinishAfterDelay(result));
        }

        IEnumerator FinishAfterDelay(LevelResult result)
        {
            yield return new WaitForSecondsRealtime(1.6f);
            AudioManager.Instance.StopDriving();
            AudioManager.PlaySfx(result.Won ? Sfx.Win : Sfx.Lose);
            if (LevelEnded != null) LevelEnded(result);
        }
    }
}
