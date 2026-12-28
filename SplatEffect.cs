using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShitBucketMod
{
    public enum PlayerStainZone : byte
    {
        World = 0,
        Head = 1,
        Body = 2,
        LeftHand = 3,
        RightHand = 4
    }

    /// <summary>
    /// Ultra-optimized 3D lickable & stackable shit splat / growing poop mound:
    /// - Throwing or gently dropping shit onto the same spot physically PILES UP into a taller, wider 3D poop mountain!
    /// - On players: combined 3D splat mesh that can also pile up thicker (up to 4 layers) when hit repeatedly in the same spot.
    /// - Licking, spit-wet hand wiping, or people rubbing over a pile peels it down cleanly layer by layer.
    /// - Shared materials & meshes + MaterialPropertyBlock = zero material clones and 120Hz VR performance even with 1,000+ splats.
    /// </summary>
    public class SplatEffect : MonoBehaviour
    {
        public static readonly List<SplatEffect> ActiveSplats = new List<SplatEffect>();

        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly MaterialPropertyBlock SharedPropBlock = new MaterialPropertyBlock();

        private const int MaxWorldPileLayers = 40;
        private const int MaxWorldVisualLumps = 22;
        private const int MaxPlayerPileLayers = 4;

        public string StainId { get; private set; }
        public float Cleanliness { get; private set; } // 0 = fresh stain/pile, 1 = completely cleaned
        public bool IsPlayerStain => Zone != PlayerStainZone.World;
        public bool IsSmear { get; private set; }
        public PlayerStainZone Zone { get; private set; }
        public Transform AttachedRigBone => _attachedParent;
        public int TargetActorNumber { get; private set; } = -1;
        public Vector3 SurfaceNormalWorld => _attachedParent != null ? _attachedParent.TransformDirection(_localNormal) : _worldNormal;

        public int PileCount { get; private set; } = 1;
        public float PileHeight { get; private set; } = 0.045f;
        public float PileRadius { get; private set; } = 0.155f;
        public Vector3 PileTopWorldPos => transform.position + SurfaceNormalWorld * (PileHeight * Mathf.Clamp01(1f - Cleanliness * 0.85f));

        public float DistanceSqToPile(Vector3 worldPoint)
        {
            Vector3 a = transform.position;
            Vector3 b = PileTopWorldPos;
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-5f) return (worldPoint - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector3.Dot(worldPoint - a, ab) / lenSq);
            return (worldPoint - (a + ab * t)).sqrMagnitude;
        }

        private struct NestledTurd
        {
            public Transform Transform;
            public float Angle;       // azimuth around mound
            public float RadialFrac;  // 0 = crown peak, 0.82 = lower slope
            public float YawOffset;   // tangent curl alignment
            public float PitchJitter;
            public Vector3 BaseScale;
        }

        private readonly List<NestledTurd> _pileLumps = new List<NestledTurd>();
        private readonly List<string> _aliasIds = new List<string>();
        private Transform _decalTransform;

        private float _age;
        private float _lifetime;
        private float _baseScale = 1f;
        private Vector3 _targetScale;
        private Transform _attachedParent;
        private Transform _splat3DTransform;
        private MeshRenderer _smearRenderer;
        private Vector3 _localNormal = Vector3.forward;

        private float _wobbleAmp;
        private float _wobblePhase;
        private bool _isVerticalWall;
        private float _oozeDistance;
        private float _dripTimer;
        private float _wispTimer;
        private Vector3 _worldNormal;
        private bool _settled;

        public static SplatEffect SpawnOnWorld(Vector3 point, Vector3 normal, float scale = 1f, bool include3DChunk = true, string customId = null, bool playSound = true)
        {
            Vector3 n = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;

            // If another 3D poop pile already exists right at this spot, PILE ON TOP OF IT!
            if (include3DChunk)
            {
                SplatEffect existingPile = FindNearbyWorldPile(point, n, scale);
                if (existingPile != null)
                {
                    existingPile.AddToPile(point, scale, customId, playSound);
                    return existingPile;
                }
            }

            return SpawnInternal(
                point + n * 0.005f,
                Quaternion.LookRotation(n),
                null,
                n,
                scale,
                PlayerStainZone.World,
                targetActorNumber: -1,
                include3DChunk: include3DChunk,
                customId: customId,
                playSound: playSound);
        }

        public static SplatEffect SpawnOnPlayer(
            Transform rigBone,
            Vector3 worldHitPoint,
            Vector3 worldNormal,
            PlayerStainZone zone,
            int targetActorNumber,
            float scale = 1f,
            string customId = null,
            bool playSound = true)
        {
            Vector3 n = worldNormal.sqrMagnitude > 0.001f ? worldNormal.normalized : Vector3.forward;

            // Stack onto an existing nearby splat on the same player bone (up to 4 layers!)
            SplatEffect existingOnBone = FindNearbyPlayerPile(rigBone, worldHitPoint);
            if (existingOnBone != null)
            {
                existingOnBone.AddToPile(worldHitPoint, scale * 0.65f, customId, playSound);
                return existingOnBone;
            }

            float zoneScaleMul;
            switch (zone)
            {
                case PlayerStainZone.Head: zoneScaleMul = 0.68f; break;
                case PlayerStainZone.Body: zoneScaleMul = 0.80f; break;
                case PlayerStainZone.LeftHand:
                case PlayerStainZone.RightHand: zoneScaleMul = 0.45f; break;
                default: zoneScaleMul = 0.72f; break;
            }

            return SpawnInternal(
                worldHitPoint + n * 0.003f,
                Quaternion.LookRotation(n),
                rigBone,
                n,
                scale * zoneScaleMul,
                zone,
                targetActorNumber: targetActorNumber,
                include3DChunk: true,
                customId: customId,
                playSound: playSound);
        }

        public static SplatEffect FindNearbyWorldPile(Vector3 worldPoint, Vector3 worldNormal, float incomingScale)
        {
            SplatEffect best = null;
            float bestPlaneDistSq = float.MaxValue;

            for (int i = 0; i < ActiveSplats.Count; i++)
            {
                SplatEffect s = ActiveSplats[i];
                if (s == null || s.IsPlayerStain || s.IsSmear || s._splat3DTransform == null || s.Cleanliness >= 0.85f) continue;

                // Must be on roughly the same floor/slope/wall orientation
                if (Vector3.Dot(s._worldNormal, worldNormal) < 0.55f) continue;

                Vector3 delta = worldPoint - s.transform.position;
                float heightAlongN = Vector3.Dot(delta, s._worldNormal);
                if (heightAlongN < -0.14f || heightAlongN > s.PileHeight + 0.34f) continue;

                Vector3 inPlane = delta - s._worldNormal * heightAlongN;
                float mergeR = Mathf.Max(0.24f * incomingScale, s.PileRadius * 1.25f);
                float pSq = inPlane.sqrMagnitude;
                if (pSq <= mergeR * mergeR && pSq < bestPlaneDistSq)
                {
                    bestPlaneDistSq = pSq;
                    best = s;
                }
            }
            return best;
        }

        private static SplatEffect FindNearbyPlayerPile(Transform bone, Vector3 worldPoint)
        {
            if (bone == null) return null;
            for (int i = 0; i < ActiveSplats.Count; i++)
            {
                SplatEffect s = ActiveSplats[i];
                if (s == null || !s.IsPlayerStain || s.IsSmear || s._attachedParent != bone || s.Cleanliness >= 0.85f) continue;
                if (s.PileCount >= MaxPlayerPileLayers) continue;
                if ((s.transform.position - worldPoint).sqrMagnitude <= 0.13f * 0.13f)
                {
                    return s;
                }
            }
            return null;
        }

        /// <summary>
        /// Checks whether a falling/thrown shit projectile collides directly with the growing 3D dome of an existing world pile!
        /// </summary>
        public static bool TryHitWorldPile(
            Vector3 segStart,
            Vector3 segEnd,
            float projRadius,
            out SplatEffect hitPile,
            out Vector3 hitPoint,
            out Vector3 hitNormal)
        {
            hitPile = null;
            hitPoint = Vector3.zero;
            hitNormal = Vector3.up;

            Vector3 ab = segEnd - segStart;
            float lenSq = ab.sqrMagnitude;
            float bestT = float.MaxValue;

            for (int i = 0; i < ActiveSplats.Count; i++)
            {
                SplatEffect s = ActiveSplats[i];
                if (s == null || s.IsPlayerStain || s.IsSmear || s._splat3DTransform == null || s.Cleanliness >= 0.85f) continue;

                // Only intercept taller piles (or close drops right onto a mound) so flat ground hits still align cleanly
                float domeR = Mathf.Max(s.PileRadius * 0.92f, s.PileHeight * 0.62f);
                Vector3 center = s.transform.position + s._worldNormal * (s.PileHeight * 0.48f);
                float testR = domeR + projRadius;

                float t = lenSq > 1e-6f ? Mathf.Clamp01(Vector3.Dot(center - segStart, ab) / lenSq) : 0f;
                Vector3 closest = segStart + ab * t;
                Vector3 diff = closest - center;
                float dSq = diff.sqrMagnitude;
                if (dSq <= testR * testR && t < bestT)
                {
                    bestT = t;
                    hitPile = s;
                    Vector3 n = dSq > 1e-5f ? diff.normalized : s._worldNormal;
                    hitNormal = Vector3.Slerp(n, s._worldNormal, 0.45f).normalized;
                    hitPoint = center + n * domeR;
                }
            }

            return hitPile != null;
        }

        /// <summary>
        /// Finds a scoopable poop pile (>= 2 stacked layers) within hand reach!
        /// </summary>
        public static SplatEffect FindScoopablePileInRange(Vector3 handPos, float reach)
        {
            SplatEffect best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < ActiveSplats.Count; i++)
            {
                SplatEffect s = ActiveSplats[i];
                if (s == null || s.IsPlayerStain || s.IsSmear || s.PileCount < 2 || s.Cleanliness >= 0.70f) continue;
                float r = reach + s.PileRadius;
                float dSq = (handPos - s.PileTopWorldPos).sqrMagnitude;
                if (dSq <= r * r && dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = s;
                }
            }
            return best;
        }

        /// <summary>
        /// Scoops one layer off a growing poop pile back into your hand!
        /// </summary>
        public bool TryScoopFromPile()
        {
            if (PileCount < 2) return false;
            PileCount--;

            if (_pileLumps.Count > 0)
            {
                int last = _pileLumps.Count - 1;
                if (_pileLumps[last].Transform != null) Destroy(_pileLumps[last].Transform.gameObject);
                _pileLumps.RemoveAt(last);
            }

            RecalculatePileDimensions();
            _wobbleAmp = 0.24f;
            _settled = false;
            ApplyVisualCleanliness();
            ModAssets.PlayRandomSoundAt(ModAssets.ScoopClips, PileTopWorldPos, 0.90f, 1.12f, 0.85f);
            FxPool.EmitSplatterBurst(PileTopWorldPos, _worldNormal, 5, 0.45f);
            return true;
        }

        /// <summary>
        /// Stacks another turd physically ONTO this poop mound:
        /// - Swells the heavy grounded PileMoundMesh along a realistic volume-conserving curve (r ~ N^0.34, h ~ N^0.42)
        /// - Nestles coiled un-stretched turds halfway INTO the mound's curved surface (aligned to the slope!)
        ///   so growing piles look like a real heavy slumped shit pile — ZERO floating discs or stretched saucers!
        /// </summary>
        public void AddToPile(Vector3 worldHitPoint, float incomingScale, string extraId = null, bool playSound = true)
        {
            if (!string.IsNullOrEmpty(extraId) && extraId != StainId && !_aliasIds.Contains(extraId))
            {
                _aliasIds.Add(extraId);
            }

            int maxLayers = IsPlayerStain ? MaxPlayerPileLayers : MaxWorldPileLayers;
            PileCount = Mathf.Min(maxLayers, PileCount + 1);
            Cleanliness = Mathf.Max(0f, Cleanliness - 0.55f);
            _age = Mathf.Min(_age, 1.0f);
            _wobbleAmp = 0.24f;
            _settled = false;

            // Upgrade world base dome to the sculpted heavy PileMoundMesh as soon as it becomes a pile!
            if (!IsPlayerStain && _splat3DTransform != null && _splat3DTransform != transform)
            {
                MeshFilter mf = _splat3DTransform.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != ModAssets.PileMoundMesh)
                {
                    mf.sharedMesh = ModAssets.PileMoundMesh;
                }
            }

            int maxVisualLumps = IsPlayerStain ? (MaxPlayerPileLayers - 1) : MaxWorldVisualLumps;
            if (_pileLumps.Count < maxVisualLumps)
            {
                ModAssets.EnsureInitialized();
                int idx = _pileLumps.Count;
                Vector3 localHit = transform.InverseTransformPoint(worldHitPoint);

                // Golden-angle spiral distribution biased gently toward where the new turd landed!
                float goldenAng = (idx + 1) * 2.399963f;
                float hitAng = (localHit.x * localHit.x + localHit.y * localHit.y > 0.0004f)
                    ? Mathf.Atan2(localHit.y, localHit.x)
                    : goldenAng;
                float finalAng = Mathf.LerpAngle(goldenAng * Mathf.Rad2Deg, hitAng * Mathf.Rad2Deg, 0.35f) * Mathf.Deg2Rad;

                // Place coiled turds from lower skirt inward toward crown as pile grows (looks like real coiled heap!)
                float radialFrac = IsPlayerStain
                    ? Mathf.Clamp(0.45f - idx * 0.12f, 0.08f, 0.50f)
                    : Mathf.Clamp(0.76f * (1f - (idx % 6) * 0.13f) + UnityEngine.Random.Range(-0.08f, 0.08f), 0.08f, 0.78f);

                GameObject lump = new GameObject($"PileTurd_{idx + 1}");
                lump.transform.SetParent(transform, false);

                if (IsPlayerStain)
                {
                    lump.AddComponent<MeshFilter>().sharedMesh = ModAssets.Splat3DMesh;
                }
                else
                {
                    lump.AddComponent<MeshFilter>().sharedMesh = ModAssets.RealisticTurdMesh;
                }

                MeshRenderer mr = lump.AddComponent<MeshRenderer>();
                mr.sharedMaterial = (idx % 2 == 0) ? ModAssets.ShitMainMat : ModAssets.ShitDarkMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                float sc = Mathf.Clamp(incomingScale, 0.70f, 1.30f);
                Vector3 baseScale = IsPlayerStain
                    ? Vector3.one * (sc * Mathf.Lerp(0.65f, 0.45f, idx / 3f))
                    : new Vector3(sc * UnityEngine.Random.Range(0.85f, 1.12f), sc * UnityEngine.Random.Range(0.78f, 1.00f), sc * UnityEngine.Random.Range(0.85f, 1.15f));

                _pileLumps.Add(new NestledTurd
                {
                    Transform = lump.transform,
                    Angle = finalAng,
                    RadialFrac = radialFrac,
                    YawOffset = UnityEngine.Random.Range(-22f, 22f),
                    PitchJitter = UnityEngine.Random.Range(-10f, 10f),
                    BaseScale = baseScale
                });
            }

            RecalculatePileDimensions();
            ApplyVisualCleanliness();

            if (playSound)
            {
                ModAssets.PlayRandomSoundAt(ModAssets.SplatClips, PileTopWorldPos, 0.80f, 1.06f, 0.95f);
            }
        }

        private void RecalculatePileDimensions()
        {
            if (IsPlayerStain)
            {
                PileHeight = (0.042f + (PileCount - 1) * 0.015f) * _baseScale;
                PileRadius = (0.12f + (PileCount - 1) * 0.014f) * _baseScale;
                RepositionNestledTurds(PileRadius, PileHeight);
                return;
            }

            // Realistic volume-conserving growth: wide grounded slumped mound (NEVER a skinny tower!)
            // N=1 -> r=0.145m, h=0.052m | N=4 -> r=0.23m, h=0.093m | N=10 -> r=0.32m, h=0.137m | N=25 -> r=0.43m, h=0.20m
            float rMul = Mathf.Pow(Mathf.Max(1, PileCount), 0.34f);
            float hMul = Mathf.Pow(Mathf.Max(1, PileCount), 0.42f);

            PileRadius = 0.145f * _baseScale * rMul;
            PileHeight = 0.052f * _baseScale * hMul;

            // Keep root transform UN-STRETCHED (Vector3.one on world piles!) so nested turds NEVER distort into flat saucers!
            _targetScale = Vector3.one;
            if (_decalTransform != null)
            {
                float dec = _baseScale * rMul * 1.15f;
                _decalTransform.localScale = new Vector3(dec, dec, 1f);
            }
            if (_splat3DTransform != null && _splat3DTransform != transform)
            {
                _splat3DTransform.localScale = new Vector3(_baseScale * rMul, _baseScale * rMul, _baseScale * hMul);
            }

            RepositionNestledTurds(PileRadius, PileHeight);
        }

        private void RepositionNestledTurds(float moundR, float moundH)
        {
            for (int i = 0; i < _pileLumps.Count; i++)
            {
                NestledTurd nt = _pileLumps[i];
                if (nt.Transform == null) continue;

                float r = nt.RadialFrac * moundR * 0.78f;
                float x = Mathf.Cos(nt.Angle) * r;
                float y = Mathf.Sin(nt.Angle) * r;

                // Exact mound dome surface height at radialFrac, sunk 8mm INTO the mound so it merges seamlessly!
                float domeProfile = Mathf.Pow(Mathf.Clamp01(1f - nt.RadialFrac * nt.RadialFrac), 0.78f);
                float z = IsPlayerStain
                    ? (0.016f + i * 0.012f)
                    : Mathf.Max(0.008f, moundH * domeProfile - 0.008f);

                nt.Transform.localPosition = new Vector3(x, y, z);

                if (IsPlayerStain)
                {
                    nt.Transform.localRotation = Quaternion.Euler(nt.PitchJitter, nt.YawOffset * 0.5f, nt.Angle * Mathf.Rad2Deg);
                }
                else
                {
                    // Orient RealisticTurdMesh (which runs along local +Z) TANGENT around the curved mound slope!
                    Vector3 tangent = new Vector3(-Mathf.Sin(nt.Angle), Mathf.Cos(nt.Angle), 0f);
                    // Tilt slightly along radial slope so it drapes naturally over the mound!
                    float slopeTilt = Mathf.Atan2(moundH * 1.25f * nt.RadialFrac, Mathf.Max(0.05f, moundR)) * Mathf.Rad2Deg;
                    Vector3 radialOut = new Vector3(Mathf.Cos(nt.Angle), Mathf.Sin(nt.Angle), 0f);
                    Vector3 surfNormal = (Vector3.forward + radialOut * Mathf.Tan(slopeTilt * Mathf.Deg2Rad * 0.55f)).normalized;

                    Vector3 dir = Quaternion.AngleAxis(nt.YawOffset, surfNormal) * tangent;
                    nt.Transform.localRotation = Quaternion.LookRotation(dir, surfNormal) * Quaternion.Euler(nt.PitchJitter, 0f, 0f);
                }
            }
        }

        public static SplatEffect SpawnSmearOnWorld(Vector3 point, Vector3 normal, Vector3 wipeDir, float scale = 1f, string customId = null)
        {
            Vector3 n = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
            Vector3 up = Vector3.ProjectOnPlane(wipeDir, n);
            if (up.sqrMagnitude < 0.0001f) up = Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.forward;
            up.Normalize();

            return SpawnSmearInternal(
                point + n * 0.006f,
                Quaternion.LookRotation(n, up),
                null,
                n,
                scale,
                PlayerStainZone.World,
                targetActorNumber: -1,
                customId: customId);
        }

        public static SplatEffect SpawnSmearOnPlayer(
            Transform rigBone,
            Vector3 worldPoint,
            Vector3 worldNormal,
            Vector3 wipeDir,
            PlayerStainZone zone,
            int targetActorNumber,
            float scale = 0.75f,
            string customId = null)
        {
            Vector3 n = worldNormal.sqrMagnitude > 0.001f ? worldNormal.normalized : Vector3.forward;
            Vector3 up = Vector3.ProjectOnPlane(wipeDir, n);
            if (up.sqrMagnitude < 0.0001f) up = Vector3.up;
            up.Normalize();

            return SpawnSmearInternal(
                worldPoint + n * 0.004f,
                Quaternion.LookRotation(n, up),
                rigBone,
                n,
                scale,
                zone,
                targetActorNumber: targetActorNumber,
                customId: customId);
        }

        private static SplatEffect SpawnSmearInternal(
            Vector3 worldPos,
            Quaternion worldRot,
            Transform parent,
            Vector3 worldNormal,
            float scale,
            PlayerStainZone zone,
            int targetActorNumber,
            string customId)
        {
            ModAssets.EnsureInitialized();

            if (!string.IsNullOrEmpty(customId))
            {
                SplatEffect dup = FindById(customId);
                if (dup != null) return dup;
            }

            int maxSplats = ModConfig.MaxSplats != null ? Mathf.Max(50, ModConfig.MaxSplats.Value) : 1000;
            while (ActiveSplats.Count >= maxSplats)
            {
                SplatEffect oldest = ActiveSplats[0];
                ActiveSplats.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            string id = string.IsNullOrEmpty(customId) ? Guid.NewGuid().ToString("N").Substring(0, 8) : customId;
            bool isPlayer = zone != PlayerStainZone.World;

            GameObject go = new GameObject(isPlayer ? $"PlayerSmear_{id}" : $"WorldSmear_{id}");
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            if (parent != null) go.transform.SetParent(parent, true);

            go.AddComponent<MeshFilter>().sharedMesh = ModAssets.SmearStreakQuadMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ModAssets.SmearStreakMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            SplatEffect splat = go.AddComponent<SplatEffect>();
            splat.StainId = id;
            splat.IsSmear = true;
            splat.Zone = zone;
            splat.TargetActorNumber = targetActorNumber;
            splat._baseScale = scale;
            splat._attachedParent = parent;
            splat._smearRenderer = mr;
            splat._worldNormal = worldNormal;
            splat._localNormal = parent != null ? parent.InverseTransformDirection(worldNormal).normalized : worldNormal;
            splat._isVerticalWall = false;
            splat._wobbleAmp = 0f;
            splat._lifetime = ModConfig.SplatDuration != null ? Mathf.Max(4f, ModConfig.SplatDuration.Value) : 30f;
            splat._dripTimer = 999f;
            splat._wispTimer = 999f;

            Vector3 desired = Vector3.one * scale;
            if (parent != null)
            {
                Vector3 pScale = parent.lossyScale;
                desired = new Vector3(
                    desired.x / Mathf.Max(0.05f, Mathf.Abs(pScale.x)),
                    desired.y / Mathf.Max(0.05f, Mathf.Abs(pScale.y)),
                    desired.z / Mathf.Max(0.05f, Mathf.Abs(pScale.z)));
            }
            splat._targetScale = desired;
            go.transform.localScale = desired;
            splat._settled = true;
            splat.ApplyVisualCleanliness();

            ActiveSplats.Add(splat);
            return splat;
        }

        public static SplatEffect FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < ActiveSplats.Count; i++)
            {
                SplatEffect s = ActiveSplats[i];
                if (s == null) continue;
                if (s.StainId == id || s._aliasIds.Contains(id)) return s;
            }
            return null;
        }

        private static SplatEffect SpawnInternal(
            Vector3 worldPos,
            Quaternion worldRot,
            Transform parent,
            Vector3 worldNormal,
            float scale,
            PlayerStainZone zone,
            int targetActorNumber,
            bool include3DChunk,
            string customId,
            bool playSound)
        {
            ModAssets.EnsureInitialized();

            if (!string.IsNullOrEmpty(customId))
            {
                SplatEffect dup = FindById(customId);
                if (dup != null) return dup;
            }

            int maxSplats = ModConfig.MaxSplats != null ? Mathf.Max(50, ModConfig.MaxSplats.Value) : 1000;
            while (ActiveSplats.Count >= maxSplats)
            {
                SplatEffect oldest = ActiveSplats[0];
                ActiveSplats.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            string id = string.IsNullOrEmpty(customId) ? Guid.NewGuid().ToString("N").Substring(0, 8) : customId;
            bool isPlayer = zone != PlayerStainZone.World;

            GameObject go = new GameObject(isPlayer ? $"Player3DSplat_{id}" : $"World3DSplat_{id}");
            go.transform.position = worldPos;
            go.transform.rotation = worldRot * Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

            if (parent != null)
            {
                go.transform.SetParent(parent, true);
            }

            Transform splat3DTf = null;
            Transform decalTf = null;
            MeshRenderer smearMr = null;

            float sizeJitter = UnityEngine.Random.Range(0.92f, 1.12f);
            float effScale = scale * sizeJitter;

            if (isPlayer)
            {
                go.AddComponent<MeshFilter>().sharedMesh = ModAssets.Splat3DMesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ModAssets.ShitMainMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                splat3DTf = go.transform;
            }
            else
            {
                // Separate child decal + child 3D mound so root stays un-stretched (Vector3.one) when piling!
                GameObject decalGo = new GameObject("StainDecal");
                decalGo.transform.SetParent(go.transform, false);
                decalGo.transform.localScale = new Vector3(effScale, effScale, 1f);
                decalGo.AddComponent<MeshFilter>().sharedMesh = ModAssets.WorldStainQuadMesh;
                smearMr = decalGo.AddComponent<MeshRenderer>();
                smearMr.sharedMaterial = ModAssets.StainDecalMat;
                smearMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smearMr.receiveShadows = false;
                decalTf = decalGo.transform;

                if (include3DChunk)
                {
                    GameObject chunk3D = new GameObject("Splat3D");
                    chunk3D.transform.SetParent(go.transform, false);
                    chunk3D.transform.localPosition = new Vector3(0f, 0f, 0.002f);
                    chunk3D.transform.localScale = Vector3.one * effScale;
                    chunk3D.AddComponent<MeshFilter>().sharedMesh = ModAssets.Splat3DMesh;
                    MeshRenderer mr = chunk3D.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = ModAssets.ShitMainMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    splat3DTf = chunk3D.transform;
                }
            }

            SplatEffect splat = go.AddComponent<SplatEffect>();
            splat.StainId = id;
            splat.Zone = zone;
            splat.TargetActorNumber = targetActorNumber;
            splat._baseScale = effScale;
            splat.PileCount = 1;
            splat.PileHeight = (include3DChunk ? 0.048f : 0.010f) * effScale;
            splat.PileRadius = 0.148f * effScale;
            splat._attachedParent = parent;
            splat._splat3DTransform = splat3DTf;
            splat._decalTransform = decalTf;
            splat._smearRenderer = smearMr;
            splat._worldNormal = worldNormal;
            splat._localNormal = parent != null ? parent.InverseTransformDirection(worldNormal).normalized : worldNormal;
            splat._isVerticalWall = !isPlayer && Mathf.Abs(worldNormal.y) < 0.45f;
            splat._wobbleAmp = include3DChunk ? 0.26f : 0.10f;
            splat._lifetime = ModConfig.SplatDuration != null ? Mathf.Max(4f, ModConfig.SplatDuration.Value) : 30f;
            splat._dripTimer = UnityEngine.Random.Range(0.3f, 1.0f);
            splat._wispTimer = UnityEngine.Random.Range(0.9f, 2.0f);

            Vector3 desired = isPlayer ? (Vector3.one * effScale) : Vector3.one;
            if (parent != null)
            {
                Vector3 pScale = parent.lossyScale;
                desired = new Vector3(
                    desired.x / Mathf.Max(0.05f, Mathf.Abs(pScale.x)),
                    desired.y / Mathf.Max(0.05f, Mathf.Abs(pScale.y)),
                    desired.z / Mathf.Max(0.05f, Mathf.Abs(pScale.z)));
            }
            splat._targetScale = desired;
            go.transform.localScale = desired * 0.35f;
            splat.ApplyVisualCleanliness();

            ActiveSplats.Add(splat);

            if (playSound)
            {
                ModAssets.PlayRandomSoundAt(ModAssets.SplatClips, worldPos, 0.88f, 1.14f, isPlayer ? 1.05f : 0.88f);
            }

            return splat;
        }

        /// <summary>
        /// Physically rubs away a splat or poop pile when players run/climb/wipe over it (no mouth-slurp sound).
        /// </summary>
        public bool ApplyRubWear(float wearAmount, Vector3 rubPos)
        {
            if (Cleanliness >= 1f) return false;
            if (_age < 0.70f) return false;

            float pileFactor = 1f + (PileCount - 1) * 0.28f;
            Cleanliness = Mathf.Clamp01(Cleanliness + wearAmount / pileFactor);
            _settled = false;
            ApplyVisualCleanliness();

            if (Cleanliness >= 1f)
            {
                LickController.TotalStainsLicked++;
                Destroy(gameObject);
                return true;
            }
            return false;
        }

        public bool ApplyLick(float cleanAmount, Vector3 mouthPos, bool fromNetwork = false)
        {
            if (Cleanliness >= 1f) return false;

            // Bigger piles naturally take proportionally more licking/wiping and peel down layer-by-layer!
            float pileFactor = 1f + (PileCount - 1) * 0.28f;
            Cleanliness = Mathf.Clamp01(Cleanliness + cleanAmount / pileFactor);
            _settled = false;
            _wobbleAmp = Mathf.Max(_wobbleAmp, 0.14f);

            ApplyVisualCleanliness();
            FxPool.EmitLickSplash(PileTopWorldPos, SurfaceNormalWorld);

            if (Cleanliness >= 1f)
            {
                ModAssets.PlayRandomSoundAt(ModAssets.CleanWipeClips, transform.position, 0.95f, 1.12f, 0.78f);
                LickController.TotalStainsLicked++;

                if (!fromNetwork && NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastLickStain(StainId, 1f);
                }

                Destroy(gameObject);
                return true;
            }

            if (!fromNetwork && NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastLickStain(StainId, Cleanliness);
            }
            return false;
        }

        public void SetCleanlinessFromNetwork(float newCleanliness)
        {
            Cleanliness = Mathf.Clamp01(newCleanliness);
            _settled = false;
            ApplyVisualCleanliness();
            if (Cleanliness >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyVisualCleanliness()
        {
            // Peel nestled pile turds away smoothly from top/outermost inward as Cleanliness goes 0 -> 0.72!
            int lumpCount = _pileLumps.Count;
            if (lumpCount > 0)
            {
                float pileRemain = Mathf.Clamp01(1f - Cleanliness / 0.72f);
                float visibleFloat = pileRemain * lumpCount;
                for (int i = 0; i < lumpCount; i++)
                {
                    Transform lt = _pileLumps[i].Transform;
                    if (lt == null) continue;
                    float lumpT = Mathf.Clamp01(visibleFloat - i);
                    if (lumpT <= 0.02f)
                    {
                        if (lt.gameObject.activeSelf) lt.gameObject.SetActive(false);
                    }
                    else
                    {
                        if (!lt.gameObject.activeSelf) lt.gameObject.SetActive(true);
                        lt.localScale = _pileLumps[i].BaseScale * Mathf.Lerp(0.35f, 1f, lumpT);
                    }
                }
            }

            // On world surfaces: 3D base mound shrinks smoothly (0 -> 0.80), then smear decal fades (0 -> 1)
            if (_smearRenderer != null)
            {
                if (_splat3DTransform != null && _splat3DTransform != transform)
                {
                    float cutoff = lumpCount > 0 ? 0.82f : 0.55f;
                    float lumpLeft = Mathf.Clamp01(1f - Cleanliness / cutoff);
                    if (lumpLeft <= 0.02f)
                    {
                        if (_splat3DTransform.gameObject.activeSelf) _splat3DTransform.gameObject.SetActive(false);
                    }
                    else
                    {
                        if (!_splat3DTransform.gameObject.activeSelf) _splat3DTransform.gameObject.SetActive(true);
                        float rMul = Mathf.Pow(Mathf.Max(1, PileCount), 0.34f);
                        float hMul = Mathf.Pow(Mathf.Max(1, PileCount), 0.42f);
                        _splat3DTransform.localScale = new Vector3(
                            _baseScale * rMul * Mathf.Lerp(0.55f, 1f, lumpLeft),
                            _baseScale * rMul * Mathf.Lerp(0.55f, 1f, lumpLeft),
                            _baseScale * hMul * lumpLeft);
                    }
                }

                float alpha = Mathf.Clamp01(1f - Cleanliness) * 0.94f;
                Color c = new Color(0.26f, 0.135f, 0.045f, alpha);
                SharedPropBlock.Clear();
                SharedPropBlock.SetColor(ColorPropId, c);
                SharedPropBlock.SetColor(BaseColorPropId, c);
                _smearRenderer.SetPropertyBlock(SharedPropBlock);
            }
        }

        public static void ClearAll()
        {
            for (int i = ActiveSplats.Count - 1; i >= 0; i--)
            {
                if (ActiveSplats[i] != null) Destroy(ActiveSplats[i].gameObject);
            }
            ActiveSplats.Clear();
            SmearStroke.ClearAll();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;

            if (_age < 10f && Cleanliness < 0.65f && (_isVerticalWall || IsPlayerStain))
            {
                _dripTimer -= dt;
                if (_dripTimer <= 0f)
                {
                    _dripTimer = UnityEngine.Random.Range(0.95f, 2.2f);
                    FxPool.EmitDrip(transform.position, IsPlayerStain ? 0.60f : 0.80f);
                }
            }

            if (!IsPlayerStain && _splat3DTransform != null && _splat3DTransform.gameObject.activeSelf && (_age < 18f || PileCount >= 3))
            {
                _wispTimer -= dt;
                if (_wispTimer <= 0f)
                {
                    _wispTimer = UnityEngine.Random.Range(1.4f, 2.6f);
                    FxPool.EmitOdorWisp(PileTopWorldPos, 0.08f + Mathf.Min(0.14f, (PileCount - 1) * 0.015f));
                }
            }

            bool stayUntilLicked = ModConfig.StainsStayUntilLicked == null || ModConfig.StainsStayUntilLicked.Value;
            if (!stayUntilLicked && _age > _lifetime - 0.6f)
            {
                float shrink = Mathf.Clamp01((_lifetime - _age) / 0.6f);
                transform.localScale = _targetScale * shrink;
                if (_age >= _lifetime) Destroy(gameObject);
                return;
            }

            if (_settled) return;

            bool oozing = false;
            if (_isVerticalWall && _oozeDistance < 0.055f && Cleanliness < 0.6f)
            {
                float step = dt * 0.045f * (1f - _oozeDistance / 0.055f);
                _oozeDistance += step;
                transform.position += Vector3.down * step;
                oozing = true;
            }

            float cleanXY = IsPlayerStain ? Mathf.Lerp(1f, 0.15f, Cleanliness) : Mathf.Lerp(1f, 0.72f, Cleanliness);
            float cleanZ = IsPlayerStain ? Mathf.Lerp(1f, 0.05f, Cleanliness) : 1f;

            if (_age < 0.09f)
            {
                float t = _age / 0.09f;
                transform.localScale = _targetScale * Mathf.Lerp(0.35f, 1.06f, t);
                return;
            }

            if (_wobbleAmp > 0.004f)
            {
                _wobblePhase += dt * 20f;
                _wobbleAmp = Mathf.MoveTowards(_wobbleAmp, 0f, dt * 0.52f);
                float j = Mathf.Sin(_wobblePhase) * _wobbleAmp;
                transform.localScale = new Vector3(
                    _targetScale.x * cleanXY * (1f + j * 0.22f),
                    _targetScale.y * cleanXY * (1f + _oozeDistance * 1.8f) * (1f - j * 0.18f),
                    _targetScale.z * cleanZ * (1f - j * 0.30f));
            }
            else if (!oozing)
            {
                transform.localScale = new Vector3(
                    _targetScale.x * cleanXY,
                    _targetScale.y * cleanXY * (1f + _oozeDistance * 1.8f),
                    _targetScale.z * cleanZ);
                _settled = true;
            }
        }

        private void OnDestroy()
        {
            ActiveSplats.Remove(this);
        }
    }
}
