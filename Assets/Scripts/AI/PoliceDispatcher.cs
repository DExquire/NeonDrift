using System.Collections.Generic;
using NeonDrift.Core;
using NeonDrift.Vehicle;
using NeonDrift.World;
using UnityEngine;

namespace NeonDrift.AI
{
    /// <summary>
    /// Spawns and recycles police according to the heat level, assigns box-in roles by distance,
    /// drops roadblocks ahead of the player (heat 3+) and calls in the helicopter (heat 4+).
    /// </summary>
    public class PoliceDispatcher : MonoBehaviour
    {
        const float SpawnMin = 55f;
        const float SpawnMax = 100f;
        const float DespawnDistance = 160f;
        const float RoadblockInterval = 24f;
        const float RoadblockLifetime = 35f;

        class Roadblock
        {
            public GameObject Root;
            public float Age;
        }

        CityLayout _layout;
        CarController _player;
        HeatSystem _heat;
        float _delay;
        float _spawnTimer;
        float _roleTimer;
        float _roadblockTimer;
        bool _xFirstToggle;
        Helicopter _helicopter;
        readonly List<PoliceBot> _chasers = new List<PoliceBot>();
        readonly List<Roadblock> _roadblocks = new List<Roadblock>();

        public bool Running { get; set; }
        public bool PlayerSpotted { get { return _helicopter != null && _helicopter.PlayerSpotted; } }

        public void Init(CityLayout layout, CarController player, HeatSystem heat, float delay)
        {
            _layout = layout;
            _player = player;
            _heat = heat;
            _delay = delay;
            _roadblockTimer = RoadblockInterval * 0.5f;
            Running = true;
        }

        void Update()
        {
            if (!Running || _player == null) return;
            float dt = Time.deltaTime;
            if (_delay > 0f) { _delay -= dt; return; }

            _chasers.RemoveAll(c => c == null || !c.IsActive);
            DespawnFar();

            _spawnTimer -= dt;
            if (_chasers.Count < _heat.MaxCops && _spawnTimer <= 0f)
            {
                if (SpawnChaser()) _spawnTimer = Mathf.Lerp(5f, 1.5f, (_heat.Level - 1) / 4f);
                else _spawnTimer = 0.5f;
            }

            float speed = _heat.CopSpeed;
            for (int i = 0; i < _chasers.Count; i++) _chasers[i].Car.SpeedMultiplier = PlayerSpotted ? speed * 1.06f : speed;

            _roleTimer -= dt;
            if (_roleTimer <= 0f)
            {
                _roleTimer = 1.5f;
                AssignRoles();
            }

            UpdateRoadblocks(dt);

            if (_heat.HelicopterEnabled && _helicopter == null)
                _helicopter = Helicopter.Create(transform, _player.transform);
        }

        bool SpawnChaser()
        {
            Vector3 p = _player.transform.position;
            Vector3 heading = _player.Body.velocity;
            heading.y = 0f;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                Vector2Int n = new Vector2Int(Random.Range(0, _layout.Nodes), Random.Range(0, _layout.Nodes));
                Vector3 pos = _layout.NodePosition(n);
                float d = Vector3.Distance(pos, p);
                if (d < SpawnMin || d > SpawnMax) continue;
                // Prefer spawning behind or beside the player so cops chase rather than appear in the windshield.
                if (heading.sqrMagnitude > 25f && Vector3.Dot((pos - p).normalized, heading.normalized) > 0.6f && attempt < 16) continue;
                if (Physics.CheckSphere(pos + Vector3.up, 3f, Layers.CarMask, QueryTriggerInteraction.Ignore)) continue;

                Vector3 to = p - pos;
                to.y = 0f;
                Quaternion rot = Quaternion.LookRotation(Mathf.Abs(to.x) > Mathf.Abs(to.z) ? new Vector3(Mathf.Sign(to.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(to.z)));
                PoliceBot bot = CreateCop(pos + Vector3.up * 0.05f, rot, false);
                _chasers.Add(bot);
                return true;
            }
            return false;
        }

        PoliceBot CreateCop(Vector3 pos, Quaternion rot, bool parked)
        {
            CarController car = CarFactory.BuildPolice(transform, _heat.CopSpeed);
            car.Teleport(pos, rot);
            PoliceBot bot = car.gameObject.AddComponent<PoliceBot>();
            bot.Parked = parked;
            _xFirstToggle = !_xFirstToggle;
            bot.Init(_player, _layout, _xFirstToggle);
            if (!parked) car.Body.velocity = rot * Vector3.forward * 12f;
            return bot;
        }

        void DespawnFar()
        {
            Vector3 p = _player.transform.position;
            for (int i = _chasers.Count - 1; i >= 0; i--)
            {
                if (Vector3.Distance(_chasers[i].transform.position, p) < DespawnDistance) continue;
                Destroy(_chasers[i].gameObject);
                _chasers.RemoveAt(i);
            }
        }

        int CompareDistance(PoliceBot a, PoliceBot b)
        {
            Vector3 p = _player.transform.position;
            return (a.transform.position - p).sqrMagnitude.CompareTo((b.transform.position - p).sqrMagnitude);
        }

        void AssignRoles()
        {
            _chasers.Sort(CompareDistance);
            for (int i = 0; i < _chasers.Count; i++)
            {
                PoliceBot.Role role = PoliceBot.Role.Rammer;
                if (i == 1) role = PoliceBot.Role.FlankLeft;
                else if (i == 2) role = PoliceBot.Role.FlankRight;
                else if (i == 3) role = PoliceBot.Role.CutOff;
                _chasers[i].AssignedRole = role;
            }
        }

        void UpdateRoadblocks(float dt)
        {
            for (int i = _roadblocks.Count - 1; i >= 0; i--)
            {
                Roadblock rb = _roadblocks[i];
                rb.Age += dt;
                bool far = rb.Root == null || Vector3.Distance(rb.Root.transform.position, _player.transform.position) > DespawnDistance;
                if (rb.Age > RoadblockLifetime || far)
                {
                    if (rb.Root != null) Destroy(rb.Root);
                    _roadblocks.RemoveAt(i);
                }
            }
            if (!_heat.RoadblocksEnabled) return;
            _roadblockTimer -= dt;
            if (_roadblockTimer > 0f) return;
            _roadblockTimer = RoadblockInterval;
            SpawnRoadblock();
        }

        void SpawnRoadblock()
        {
            Vector3 v = _player.Body.velocity;
            v.y = 0f;
            if (v.magnitude < 8f) return;
            Vector3 dir = Mathf.Abs(v.x) > Mathf.Abs(v.z) ? new Vector3(Mathf.Sign(v.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(v.z));
            Vector2Int node = _layout.NearestNode(_player.transform.position + dir * 60f);
            Vector3 center = _layout.NodePosition(node) - dir * (CityLayout.RoadWidth * 0.5f + 4f);
            float d = Vector3.Distance(center, _player.transform.position);
            if (d < 35f || Vector3.Dot(center - _player.transform.position, dir) < 0f) return;

            GameObject root = new GameObject("Roadblock");
            root.transform.SetParent(transform, false);
            root.transform.position = center;
            Vector3 across = new Vector3(dir.z, 0f, -dir.x);
            Quaternion carRot = Quaternion.LookRotation(across);
            for (int side = -1; side <= 1; side += 2)
            {
                PoliceBot bot = CreateCop(center + across * side * 2.6f + Vector3.up * 0.05f, side < 0 ? carRot : carRot * Quaternion.Euler(0f, 180f, 0f), true);
                bot.transform.SetParent(root.transform, true);
                bot.Car.Body.mass = 4000f;
            }
            float yaw = Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg;
            PropFactory.Create(PropKind.Fence, center + across * 6.2f - dir * 1.5f, yaw + 90f, root.transform, Palette.Red);
            PropFactory.Create(PropKind.Fence, center - across * 6.2f - dir * 1.5f, yaw + 90f, root.transform, Palette.PoliceBlue);
            PropFactory.Create(PropKind.Barrel, center - dir * 3.5f, 0f, root.transform, Palette.Red);
            _roadblocks.Add(new Roadblock { Root = root });
        }

        /// <summary>Distance-weighted proximity (0..1) of the nearest active cop, for the siren volume.</summary>
        public float SirenProximity()
        {
            if (_player == null) return 0f;
            float best = 0f;
            Vector3 p = _player.transform.position;
            for (int i = 0; i < PoliceBot.All.Count; i++)
            {
                PoliceBot b = PoliceBot.All[i];
                if (!b.IsActive) continue;
                float k = 1f - Mathf.Clamp01(Vector3.Distance(b.transform.position, p) / 70f);
                best = Mathf.Max(best, k);
            }
            return best;
        }
    }
}
