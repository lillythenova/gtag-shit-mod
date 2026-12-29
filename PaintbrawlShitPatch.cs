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

        private const float PaintbrawlSplatLifetime = 30f;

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
                PatchMethod(typeof(SlingshotProjectile), "OnTriggerEnter", prefix: nameof(OnTriggerEnterPrefix));
                PatchMethod(typeof(SlingshotProjectile), "OnCollisionEnter", prefix: nameof(OnCollisionEnterPrefix));
                PatchMethod(typeof(Slingshot), "LateUpdateShared", postfix: nameof(SlingshotLateUpdatePostfix));

                // Also catch player/balloon trigger hits dispatched via SlingshotProjectileHitNotifier on VRRigs!
                Type hitNotifierType = AccessTools.TypeByName("SlingshotProjectileHitNotifier");
                if (hitNotifierType != null)
                {
                    MethodInfo invTrig = AccessTools.Method(hitNotifierType, "InvokeTriggerEnter", new[] { typeof(SlingshotProjectile), typeof(Collider) });
                    if (invTrig != null)
                        _harmony.Patch(invTrig, prefix: new HarmonyMethod(AccessTools.Method(typeof(PaintbrawlShitPatch), nameof(HitNotifierTriggerPrefix))));
                    MethodInfo invHit = AccessTools.Method(hitNotifierType, "InvokeHit", new[] { typeof(SlingshotProjectile), typeof(Collision) });
                    if (invHit != null)
                        _harmony.Patch(invHit, prefix: new HarmonyMethod(AccessTools.Method(typeof(PaintbrawlShitPatch), nameof(HitNotifierCollisionPrefix))));
                }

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

        private static void OnTriggerEnterPrefix(SlingshotProjectile __instance, Collider other)
        {
            TrySplatOnHitCollider(__instance, other, __instance != null ? __instance.transform.position : Vector3.zero);
        }

        private static void OnCollisionEnterPrefix(SlingshotProjectile __instance, Collision collision)
        {
            if (collision == null) return;
            Vector3 hitPt = collision.contactCount > 0 ? collision.GetContact(0).point : (__instance != null ? __instance.transform.position : Vector3.zero);
            TrySplatOnHitCollider(__instance, collision.collider, hitPt);
        }

        private static void HitNotifierTriggerPrefix(Component __instance, SlingshotProjectile projectile, Collider collider)
        {
            if (projectile == null) return;
            Collider targetCol = collider != null ? collider : (__instance != null ? __instance.GetComponent<Collider>() : null);
            if (targetCol != null)
            {
                TrySplatOnHitCollider(projectile, targetCol, projectile.transform.position);
            }
            else if (__instance != null)
            {
                VRRig rig = __instance.GetComponentInParent<VRRig>();
                if (rig != null) TrySplatOnHitRig(projectile, rig, projectile.transform.position);
            }
        }

        private static void HitNotifierCollisionPrefix(Component __instance, SlingshotProjectile projectile, Collision collision)
        {
            if (projectile == null) return;
            Vector3 hitPt = (collision != null && collision.contactCount > 0) ? collision.GetContact(0).point : projectile.transform.position;
            if (collision != null && collision.collider != null)
            {
                TrySplatOnHitCollider(projectile, collision.collider, hitPt);
            }
            else if (__instance != null)
            {
                VRRig rig = __instance.GetComponentInParent<VRRig>();
                if (rig != null) TrySplatOnHitRig(projectile, rig, hitPt);
            }
        }

        private static void TrySplatOnHitCollider(SlingshotProjectile proj, Collider col, Vector3 hitPos)
        {
            if (proj == null || col == null || !IsPaintbrawlShitActive) return;
            try
            {
                VRRig hitRig = ResolveHitRig(col);
                if (hitRig != null) TrySplatOnHitRig(proj, hitRig, hitPos);
            }
            catch (Exception) { }
        }

        private static void TrySplatOnHitRig(SlingshotProjectile proj, VRRig hitRig, Vector3 hitPos)
        {
            if (proj == null || hitRig == null || !hitRig.gameObject.activeInHierarchy || !IsPaintbrawlShitActive) return;
            try
            {
                int ownerActor = proj.projectileOwner != null ? proj.projectileOwner.ActorNumber : -1;
                int hitActor = RigHelper.GetActorNumber(hitRig);
                if (ownerActor >= 0 && hitActor == ownerActor) return;

                PaintbrawlProjectileShitVisual vis = proj.GetComponent<PaintbrawlProjectileShitVisual>();
                if (vis != null && vis.HasSpawnedPlayerSplat) return;

                Color paintCol = ResolveProjectileColorFromInstance(proj);
                if (TrySnapToRigSurface(hitRig, hitPos, maxDist: 1.10f, out Vector3 pt, out Vector3 nm, out Transform bone, out PlayerStainZone zone))
                {
                    SplatEffect.SpawnOnPlayer(bone, pt, nm, zone, hitActor, 0.95f, customId: null, playSound: true, tintColor: paintCol, forcedLifetime: PaintbrawlSplatLifetime);
                    FxPool.EmitSplatterBurst(pt, nm, 14, 1.15f, paintCol);
                    if (vis != null) vis.HasSpawnedPlayerSplat = true;
                }
            }
            catch (Exception) { }
        }

        private static VRRig ResolveHitRig(Collider col)
        {
            if (col == null) return null;
            VRRig rig = col.GetComponentInParent<VRRig>();
            if (rig != null) return rig;

            if (GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
            {
                if (col == GorillaTagger.Instance.headCollider || col == GorillaTagger.Instance.bodyCollider
                    || col.transform.IsChildOf(GorillaTagger.Instance.transform))
                {
                    return GorillaTagger.Instance.offlineVRRig;
                }
            }
            if (GorillaLocomotion.GTPlayer.Instance != null && GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
            {
                if (col == GorillaLocomotion.GTPlayer.Instance.headCollider || col == GorillaLocomotion.GTPlayer.Instance.bodyCollider
                    || col.transform.IsChildOf(GorillaLocomotion.GTPlayer.Instance.transform))
                {
                    return GorillaTagger.Instance.offlineVRRig;
                }
            }
            return null;
        }

        private static bool SpawnImpactEffectPrefix(SlingshotProjectile __instance, GameObject prefab, Vector3 position, Vector3 normal)
        {
            if (__instance == null || !IsPaintbrawlShitActive) return true;
            try
            {
                PaintbrawlProjectileShitVisual vis = __instance.GetComponent<PaintbrawlProjectileShitVisual>();
                if (vis != null && vis.HasSpawnedPlayerSplat)
                {
                    // Already splatted directly onto the hit player in OnTriggerEnter/OnCollisionEnter; just suppress paint burst!
                    return false;
                }

                if (!RigHelper.IsFinite(position)) return true;
                Vector3 n = (RigHelper.IsFinite(normal) && normal.sqrMagnitude > 0.001f) ? normal.normalized : Vector3.up;
                Color paintCol = ResolveProjectileColorFromInstance(__instance);

                int ownerActor = __instance.projectileOwner != null ? __instance.projectileOwner.ActorNumber : -1;
                bool isPlayerHit = prefab != null && prefab == __instance.playerImpactEffectPrefab;
                float rigSearchRadius = isPlayerHit ? 0.90f : 0.36f;

                if (TryFindClosestRigSurface(position, rigSearchRadius, ownerActor, out VRRig hitRig, out Vector3 hitPt, out Vector3 hitNorm, out Transform hitBone, out PlayerStainZone zone))
                {
                    SplatEffect.SpawnOnPlayer(hitBone, hitPt, hitNorm, zone, RigHelper.GetActorNumber(hitRig), 0.95f, customId: null, playSound: true, tintColor: paintCol, forcedLifetime: PaintbrawlSplatLifetime);
                    FxPool.EmitSplatterBurst(hitPt, hitNorm, 14, 1.15f, paintCol);
                    if (vis != null) vis.HasSpawnedPlayerSplat = true;
                    return false;
                }

                SplatEffect.SpawnOnWorld(position, n, 0.92f, include3DChunk: true, customId: null, playSound: true, tintColor: paintCol, forcedLifetime: PaintbrawlSplatLifetime);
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
            float maxRadius,
            int skipActorNumber,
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
                float bestDistSq = maxRadius * maxRadius;
                VRRig localRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;
                bool checkedLocal = false;

                var rigs = VRRigCache.ActiveRigs;
                if (rigs != null)
                {
                    for (int i = 0; i < rigs.Count; i++)
                    {
                        VRRig r = rigs[i];
                        if (r == null || !r.gameObject.activeInHierarchy) continue;
                        if (r == localRig) checkedLocal = true;
                        if (skipActorNumber >= 0 && RigHelper.GetActorNumber(r) == skipActorNumber) continue;

                        if (TrySnapToRigSurface(r, worldPos, maxRadius, out Vector3 pt, out Vector3 nm, out Transform bone, out PlayerStainZone zn))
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

                if (!checkedLocal && localRig != null && localRig.gameObject.activeInHierarchy)
                {
                    int localActor = RigHelper.GetActorNumber(localRig);
                    if (skipActorNumber < 0 || localActor != skipActorNumber)
                    {
                        if (TrySnapToRigSurface(localRig, worldPos, maxRadius, out Vector3 pt, out Vector3 nm, out Transform bone, out PlayerStainZone zn))
                        {
                            float dSq = (pt - worldPos).sqrMagnitude;
                            if (dSq < bestDistSq)
                            {
                                bestDistSq = dSq;
                                hitRig = localRig;
                                hitPt = pt;
                                hitNorm = nm;
                                hitBone = bone;
                                zone = zn;
                            }
                        }
                    }
                }
            }
            catch (Exception) { }
            return hitRig != null && hitBone != null;
        }

        private static bool TrySnapToRigSurface(
            VRRig rig,
            Vector3 worldPos,
            float maxDist,
            out Vector3 hitPt,
            out Vector3 hitNorm,
            out Transform hitBone,
            out PlayerStainZone zone)
        {
            // 1. Prefer exact animated mesh surface projection (head, face, snout, chest, back, arms, hands)
            if (RigMeshSurfaceHelper.TryFindClosestSurfaceOnRig(rig, worldPos, maxDist, skipHands: false, out hitPt, out hitNorm, out hitBone, out zone))
            {
                return true;
            }

            // 2. Fallback to torso/head spheres so balloon/trigger hits slightly off-mesh ALWAYS stick cleanly onto the player!
            float rigScale = Mathf.Max(0.25f, rig.scaleFactor);
            RigHelper.MappedRigBones bones = RigHelper.GetMappedBones(rig);
            if (bones != null)
            {
                Transform headTf = bones.Head;
                Transform bodyTf = bones.BodyPivot;
                float bestDist = maxDist;
                hitBone = null;
                hitPt = worldPos;
                hitNorm = Vector3.up;
                zone = PlayerStainZone.Body;

                if (headTf != null)
                {
                    Vector3 hc = headTf.TransformPoint(RigHelper.HeadCenterLocalOffset);
                    float hr = 0.14f * rigScale;
                    Vector3 d = worldPos - hc;
                    float dist = Mathf.Max(0f, d.magnitude - hr);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        Vector3 n = d.sqrMagnitude > 1e-5f ? d.normalized : headTf.forward;
                        hitBone = headTf;
                        hitNorm = n;
                        hitPt = hc + n * hr;
                        zone = PlayerStainZone.Head;
                    }
                }

                if (bodyTf != null)
                {
                    Vector3 bc = bodyTf.TransformPoint(RigHelper.BodyCenterLocalOffset);
                    float br = 0.165f * rigScale;
                    Vector3 d = worldPos - bc;
                    float dist = Mathf.Max(0f, d.magnitude - br);
                    if (dist < bestDist)
                    {
                        Vector3 n = d.sqrMagnitude > 1e-5f ? d.normalized : bodyTf.forward;
                        hitBone = bodyTf;
                        hitNorm = n;
                        hitPt = bc + n * br;
                        zone = PlayerStainZone.Body;
                    }
                }

                return hitBone != null;
            }

            hitPt = worldPos;
            hitNorm = Vector3.up;
            hitBone = null;
            zone = PlayerStainZone.Body;
            return false;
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
        public bool HasSpawnedPlayerSplat;

        public void ApplyShitVisual(SlingshotProjectile proj, Renderer teamRenderer, Color color)
        {
            ModAssets.EnsureInitialized();
            RestoreOriginal();
            HasSpawnedPlayerSplat = false;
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
            HasSpawnedPlayerSplat = false;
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
