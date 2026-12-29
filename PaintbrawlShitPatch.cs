using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Purely client-sided Paintbrawl visual swap:
    /// When enabled in the mod GUI during Paintbrawl (regular or modded), replaces paintballs in the slingshot pouch,
    /// flying paintballs, and paint impact splashes with sculpted 3D shit tinted to the EXACT same color as the paint!
    /// Zero network traffic, zero gameplay/hit-detection changes.
    /// </summary>
    public static class PaintbrawlShitPatch
    {
        private static Harmony _harmony;

        private static readonly FieldInfo ProjTeamColorField = AccessTools.Field(typeof(SlingshotProjectile), "teamColor");
        private static readonly FieldInfo ProjTeamRendererField = AccessTools.Field(typeof(SlingshotProjectile), "teamRenderer");
        private static readonly FieldInfo SlingshotDummyField = AccessTools.Field(typeof(Slingshot), "dummyProjectile");
        private static readonly FieldInfo SlingshotRigField = AccessTools.Field(typeof(Slingshot), "myRig");
        private static readonly FieldInfo BalloonsTeamColorField = AccessTools.Field(typeof(PaintbrawlBalloons), "teamColor");

        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly MaterialPropertyBlock SharedPropBlock = new MaterialPropertyBlock();

        public static bool IsPaintbrawlShitActive
        {
            get
            {
                if (!Plugin.IsModActiveNow) return false;
                if (ModConfig.PaintbrawlShitMode == null || !ModConfig.PaintbrawlShitMode.Value) return false;
                return GorillaGameManager.instance is GorillaPaintbrawlManager;
            }
        }

        public static void Apply()
        {
            if (_harmony != null) return;
            try
            {
                _harmony = new Harmony(Plugin.PluginGuid + ".paintbrawlshit");

                PatchMethod(typeof(SlingshotProjectile), "ApplyTeamModelAndColor", postfix: nameof(ApplyTeamModelAndColorPostfix));
                PatchMethod(typeof(SlingshotProjectile), "Launch", postfix: nameof(LaunchPostfix));
                PatchMethod(typeof(SlingshotProjectile), "Deactivate", postfix: nameof(DeactivatePostfix));
                PatchMethod(typeof(SlingshotProjectile), "SpawnImpactEffect", prefix: nameof(SpawnImpactEffectPrefix));
                PatchMethod(typeof(Slingshot), "LateUpdateShared", postfix: nameof(SlingshotLateUpdatePostfix));

                if (Plugin.Log != null) Plugin.Log.LogInfo("[PaintbrawlShitPatch] Ready — client-sided Paintbrawl shit mode hooked.");
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogWarning($"[PaintbrawlShitPatch] Could not apply some patches: {ex.Message}");
            }
        }

        private static void PatchMethod(Type targetType, string methodName, string prefix = null, string postfix = null)
        {
            MethodInfo original = AccessTools.Method(targetType, methodName);
            if (original == null) return;
            HarmonyMethod pre = prefix != null ? new HarmonyMethod(AccessTools.Method(typeof(PaintbrawlShitPatch), prefix)) : null;
            HarmonyMethod post = postfix != null ? new HarmonyMethod(AccessTools.Method(typeof(PaintbrawlShitPatch), postfix)) : null;
            _harmony.Patch(original, prefix: pre, postfix: post);
        }

        private static Color ResolveProjectileColor(SlingshotProjectile proj, bool blueTeam, bool orangeTeam, bool shouldOverrideColor, Color overrideColor)
        {
            if (proj != null && ProjTeamColorField != null)
            {
                try
                {
                    object val = ProjTeamColorField.GetValue(proj);
                    if (val is Color tc && tc.a > 0.05f) return new Color(tc.r, tc.g, tc.b, 1f);
                }
                catch (Exception) { }
            }

            if (shouldOverrideColor) return new Color(overrideColor.r, overrideColor.g, overrideColor.b, 1f);
            if (proj != null)
            {
                if (blueTeam) return new Color(proj.blueColor.r, proj.blueColor.g, proj.blueColor.b, 1f);
                if (orangeTeam) return new Color(proj.orangeColor.r, proj.orangeColor.g, proj.orangeColor.b, 1f);
                return new Color(proj.defaultColor.r, proj.defaultColor.g, proj.defaultColor.b, 1f);
            }
            return new Color(0.28f, 0.15f, 0.06f, 1f);
        }

        private static Color ResolveProjectileColorFromInstance(SlingshotProjectile proj)
        {
            if (proj != null && ProjTeamColorField != null)
            {
                try
                {
                    object val = ProjTeamColorField.GetValue(proj);
                    if (val is Color tc && tc.a > 0.05f) return new Color(tc.r, tc.g, tc.b, 1f);
                }
                catch (Exception) { }
            }
            return proj != null ? new Color(proj.defaultColor.r, proj.defaultColor.g, proj.defaultColor.b, 1f) : Color.white;
        }

        private static Color ResolveSlingshotColor(Slingshot slingshot, GameObject dummy)
        {
            VRRig rig = null;
            if (SlingshotRigField != null)
            {
                try { rig = SlingshotRigField.GetValue(slingshot) as VRRig; } catch (Exception) { }
            }

            // 1. Exact team/FFA color from the player's own PaintbrawlBalloons component
            if (rig != null)
            {
                PaintbrawlBalloons balloons = rig.GetComponentInChildren<PaintbrawlBalloons>(true);
                if (balloons != null && BalloonsTeamColorField != null)
                {
                    try
                    {
                        object val = BalloonsTeamColorField.GetValue(balloons);
                        if (val is Color bc && bc.a > 0.05f && (bc.r + bc.g + bc.b) > 0.02f)
                            return new Color(bc.r, bc.g, bc.b, 1f);
                    }
                    catch (Exception) { }
                }

                // 2. Team lookup on GorillaPaintbrawlManager
                if (GorillaGameManager.instance is GorillaPaintbrawlManager pbMgr && rig.Creator != null)
                {
                    if (pbMgr.OnBlueTeam(rig.Creator)) return new Color(0.10f, 0.48f, 1.0f, 1f);
                    if (pbMgr.OnRedTeam(rig.Creator)) return new Color(1.0f, 0.40f, 0.08f, 1f);
                }
            }

            // 3. Read color directly off the dummy projectile's own renderer if set
            if (dummy != null)
            {
                Renderer r = dummy.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    SharedPropBlock.Clear();
                    r.GetPropertyBlock(SharedPropBlock);
                    Color pbc = SharedPropBlock.GetColor(BaseColorPropId);
                    if (pbc.a > 0.05f) return new Color(pbc.r, pbc.g, pbc.b, 1f);
                    pbc = SharedPropBlock.GetColor(ColorPropId);
                    if (pbc.a > 0.05f) return new Color(pbc.r, pbc.g, pbc.b, 1f);
                    if (r.sharedMaterial != null)
                    {
                        Color mc = r.sharedMaterial.HasProperty(BaseColorPropId) ? r.sharedMaterial.GetColor(BaseColorPropId) : r.sharedMaterial.color;
                        if (mc.a > 0.05f) return new Color(mc.r, mc.g, mc.b, 1f);
                    }
                }
            }

            // 4. Fallback to rig player color
            if (rig != null)
            {
                Color pc = rig.playerColor;
                if ((pc.r + pc.g + pc.b) > 0.02f) return new Color(pc.r, pc.g, pc.b, 1f);
            }
            return new Color(0.95f, 0.45f, 0.12f, 1f);
        }

        private static void ApplyTeamModelAndColorPostfix(
            SlingshotProjectile __instance,
            bool blueTeam,
            bool orangeTeam,
            bool shouldOverrideColor,
            Color overrideColor)
        {
            if (__instance == null) return;
            try
            {
                PaintbrawlProjectileShitVisual vis = __instance.GetComponent<PaintbrawlProjectileShitVisual>();
                if (!IsPaintbrawlShitActive)
                {
                    if (vis != null) vis.RestoreOriginal();
                    return;
                }

                if (vis == null) vis = __instance.gameObject.AddComponent<PaintbrawlProjectileShitVisual>();
                Color paintCol = ResolveProjectileColor(__instance, blueTeam, orangeTeam, shouldOverrideColor, overrideColor);
                Renderer teamRend = ProjTeamRendererField != null ? ProjTeamRendererField.GetValue(__instance) as Renderer : null;
                vis.ApplyShitVisual(__instance, teamRend, paintCol);
            }
            catch (Exception) { }
        }

        private static void LaunchPostfix(SlingshotProjectile __instance, Vector3 position)
        {
            if (__instance == null || !IsPaintbrawlShitActive) return;
            try
            {
                if (RigHelper.IsFinite(position))
                {
                    ModAssets.PlayRandomSoundAt(ModAssets.ThrowClips, position, 0.95f, 1.22f, 0.45f);
                }
            }
            catch (Exception) { }
        }

        private static void DeactivatePostfix(SlingshotProjectile __instance)
        {
            if (__instance == null) return;
            try
            {
                PaintbrawlProjectileShitVisual vis = __instance.GetComponent<PaintbrawlProjectileShitVisual>();
                if (vis != null) vis.RestoreOriginal();
            }
            catch (Exception) { }
        }

        private static bool SpawnImpactEffectPrefix(SlingshotProjectile __instance, GameObject prefab, Vector3 position, Vector3 normal)
        {
            if (__instance == null || !IsPaintbrawlShitActive) return true;
            try
            {
                if (!RigHelper.IsFinite(position)) return true;
                Vector3 n = (RigHelper.IsFinite(normal) && normal.sqrMagnitude > 0.001f) ? normal.normalized : Vector3.up;
                Color paintCol = ResolveProjectileColorFromInstance(__instance);

                bool isPlayerHit = prefab != null && prefab == __instance.playerImpactEffectPrefab;
                bool spawnedOnPlayer = false;

                if (isPlayerHit)
                {
                    if (TryFindClosestRigSurface(position, out VRRig hitRig, out Vector3 hitPt, out Vector3 hitNorm, out Transform hitBone, out PlayerStainZone zone))
                    {
                        SplatEffect.SpawnOnPlayer(hitBone, hitPt, hitNorm, zone, RigHelper.GetActorNumber(hitRig), 0.90f, customId: null, playSound: true, tintColor: paintCol);
                        spawnedOnPlayer = true;
                    }
                }

                if (!spawnedOnPlayer)
                {
                    SplatEffect.SpawnOnWorld(position, n, 0.92f, include3DChunk: true, customId: null, playSound: true, tintColor: paintCol);
                }

                FxPool.EmitSplatterBurst(position, n, 14, 1.15f, paintCol);
                return false;
            }
            catch (Exception)
            {
                return true;
            }
        }

        private static void SlingshotLateUpdatePostfix(Slingshot __instance)
        {
            if (__instance == null || SlingshotDummyField == null) return;
            try
            {
                GameObject dummy = SlingshotDummyField.GetValue(__instance) as GameObject;
                if (dummy == null) return;

                PaintbrawlDummyShitVisual vis = dummy.GetComponent<PaintbrawlDummyShitVisual>();
                if (!IsPaintbrawlShitActive)
                {
                    if (vis != null && vis.IsSwapped) vis.RestoreOriginal();
                    return;
                }

                if (!dummy.activeInHierarchy) return;
                if (vis == null) vis = dummy.AddComponent<PaintbrawlDummyShitVisual>();
                Color paintCol = ResolveSlingshotColor(__instance, dummy);
                vis.ApplyShitVisual(paintCol);
            }
            catch (Exception) { }
        }

        private static bool TryFindClosestRigSurface(
            Vector3 worldPos,
            out VRRig hitRig,
            out Vector3 hitPt,
            out Vector3 hitNorm,
            out Transform hitBone,
            out PlayerStainZone zone)
        {
            hitRig = null;
            hitPt = worldPos;
            hitNorm = Vector3.up;
            hitBone = null;
            zone = PlayerStainZone.Body;

            try
            {
                var rigs = VRRigCache.ActiveRigs;
                if (rigs == null) return false;

                float bestDistSq = 0.45f * 0.45f;
                for (int i = 0; i < rigs.Count; i++)
                {
                    VRRig r = rigs[i];
                    if (r == null || !r.gameObject.activeInHierarchy) continue;
                    if (RigMeshSurfaceHelper.TryFindClosestSurfaceOnRig(r, worldPos, 0.45f, skipHands: false, out Vector3 pt, out Vector3 nm, out Transform bone, out PlayerStainZone zn))
                    {
                        float dSq = (pt - worldPos).sqrMagnitude;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            hitRig = r;
                            hitPt = pt;
                            hitNorm = nm;
                            hitBone = bone;
                            zone = zn;
                        }
                    }
                }
            }
            catch (Exception) { }
            return hitRig != null && hitBone != null;
        }

        internal static void ApplyTint(MeshRenderer mr, Color color)
        {
            if (mr == null) return;
            SharedPropBlock.Clear();
            SharedPropBlock.SetColor(ColorPropId, color);
            SharedPropBlock.SetColor(BaseColorPropId, color);
            mr.SetPropertyBlock(SharedPropBlock);
        }
    }

    internal class PaintbrawlProjectileShitVisual : MonoBehaviour
    {
        private GameObject _turdObj;
        private MeshRenderer _turdMr;
        private Renderer[] _hiddenRenderers;
        private bool[] _wasEnabled;
        private Color _color;
        private Vector3 _spinAxis;
        private float _dripTimer;
        private bool _active;

        public void ApplyShitVisual(SlingshotProjectile proj, Renderer teamRenderer, Color color)
        {
            ModAssets.EnsureInitialized();
            RestoreOriginal();
            _color = color;

            // Hide only currently-active original paintball renderers so RestoreOriginal never turns on wrong-team balls!
            _hiddenRenderers = new[] { proj.defaultBall, proj.orangeBall, proj.blueBall, teamRenderer };
            _wasEnabled = new bool[_hiddenRenderers.Length];
            for (int i = 0; i < _hiddenRenderers.Length; i++)
            {
                Renderer r = _hiddenRenderers[i];
                if (r != null && r.enabled)
                {
                    _wasEnabled[i] = true;
                    r.enabled = false;
                }
            }

            if (_turdObj == null)
            {
                _turdObj = new GameObject("PaintbrawlShitTurd");
                _turdObj.transform.SetParent(transform, false);
                _turdObj.transform.localPosition = Vector3.zero;
                _turdObj.AddComponent<MeshFilter>().sharedMesh = ModAssets.RealisticTurdMesh;
                _turdMr = _turdObj.AddComponent<MeshRenderer>();
                _turdMr.sharedMaterial = ModAssets.TintableShitMat;
                _turdMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            float parentScale = Mathf.Max(0.02f, Mathf.Abs(transform.lossyScale.x));
            float localScale = parentScale < 0.35f ? (0.85f / parentScale) : 0.85f;
            _turdObj.transform.localScale = Vector3.one * localScale;
            _turdObj.SetActive(true);
            PaintbrawlShitPatch.ApplyTint(_turdMr, color);
            _spinAxis = UnityEngine.Random.onUnitSphere;
            _dripTimer = 0.08f;
            _active = true;
        }

        public void RestoreOriginal()
        {
            if (_turdObj != null && _turdObj.activeSelf) _turdObj.SetActive(false);
            if (_hiddenRenderers != null && _wasEnabled != null)
            {
                for (int i = 0; i < _hiddenRenderers.Length; i++)
                {
                    if (_wasEnabled[i] && _hiddenRenderers[i] != null)
                    {
                        _hiddenRenderers[i].enabled = true;
                    }
                    _wasEnabled[i] = false;
                }
            }
            _active = false;
        }

        private void Update()
        {
            if (!_active || _turdObj == null) return;
            if (!PaintbrawlShitPatch.IsPaintbrawlShitActive)
            {
                RestoreOriginal();
                return;
            }

            float dt = Time.deltaTime;
            _turdObj.transform.Rotate(_spinAxis, 360f * dt, Space.Self);
            _dripTimer -= dt;
            if (_dripTimer <= 0f)
            {
                _dripTimer = 0.11f;
                FxPool.EmitDrip(transform.position, 0.55f, _color);
            }
        }
    }

    internal class PaintbrawlDummyShitVisual : MonoBehaviour
    {
        private GameObject _turdObj;
        private MeshRenderer _turdMr;
        private Renderer[] _origRenderers;
        private bool[] _wasEnabled;
        private Color _lastColor;
        public bool IsSwapped { get; private set; }

        public void ApplyShitVisual(Color color)
        {
            ModAssets.EnsureInitialized();

            if (_origRenderers == null)
            {
                _origRenderers = GetComponentsInChildren<Renderer>(true);
                _wasEnabled = new bool[_origRenderers.Length];
            }

            if (_turdObj == null)
            {
                _turdObj = new GameObject("PaintbrawlDummyShit");
                _turdObj.transform.SetParent(transform, false);
                _turdObj.transform.localPosition = Vector3.zero;
                _turdObj.transform.localRotation = Quaternion.Euler(15f, 35f, 0f);
                _turdObj.AddComponent<MeshFilter>().sharedMesh = ModAssets.RealisticTurdMesh;
                _turdMr = _turdObj.AddComponent<MeshRenderer>();
                _turdMr.sharedMaterial = ModAssets.TintableShitMat;
                _turdMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            for (int i = 0; i < _origRenderers.Length; i++)
            {
                Renderer r = _origRenderers[i];
                if (r != null && r != _turdMr && r.enabled)
                {
                    _wasEnabled[i] = true;
                    r.enabled = false;
                }
            }

            float parentScale = Mathf.Max(0.02f, Mathf.Abs(transform.lossyScale.x));
            float localScale = parentScale < 0.35f ? (0.62f / parentScale) : 0.62f;
            _turdObj.transform.localScale = Vector3.one * localScale;

            if (!_turdObj.activeSelf) _turdObj.SetActive(true);
            if (!IsSwapped || !ColorsClose(_lastColor, color))
            {
                _lastColor = color;
                PaintbrawlShitPatch.ApplyTint(_turdMr, color);
            }
            IsSwapped = true;
        }

        public void RestoreOriginal()
        {
            if (_turdObj != null && _turdObj.activeSelf) _turdObj.SetActive(false);
            if (_origRenderers != null && _wasEnabled != null)
            {
                for (int i = 0; i < _origRenderers.Length; i++)
                {
                    if (_wasEnabled[i] && _origRenderers[i] != null && _origRenderers[i] != _turdMr)
                    {
                        _origRenderers[i].enabled = true;
                    }
                    _wasEnabled[i] = false;
                }
            }
            IsSwapped = false;
        }

        private static bool ColorsClose(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;
        }
    }
}
