using System;
using System.Collections.Generic;
using GorillaLocomotion;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Exact bone & skin surface mapping for Gorilla Tag's actual gorilla_new mesh (verified from sharedassets0.assets m_BonesAABB):
    /// - rig/hand.L skin X: [-0.0508 (palm) .. +0.0291 (back)], Y: [-0.0287 .. +0.0965], Z: [-0.0463 .. +0.0579]
    /// - rig/hand.R skin X: [-0.0291 (back) .. +0.0508 (palm)], Y: [-0.0287 .. +0.0965], Z: [-0.0463 .. +0.0579]
    /// - Fingers (f_index.02, f_middle.02, thumb.02) mapped directly so hand shit bends & curls with every finger!
    /// - rig/head sphere center = (0, +0.151, +0.002), r = 0.136m (SpeakerHeadCollider)
    /// - rig/body_pivot torso center = (0, -0.2225, -0.0116), r = 0.142m (BodyTrigger)
    /// </summary>
    public static class RigHelper
    {
        public class MappedRigBones
        {
            public Transform HandL;
            public Transform HandR;
            public Transform Head;
            public Transform BodyPivot;
        }

        private static readonly Dictionary<int, MappedRigBones> BoneCache = new Dictionary<int, MappedRigBones>();

        // Held turd center sits flush against palm skin (±0.051) inside curled fingers without poking out back (±0.029)!
        public static Vector3 GetFistHoldLocalPos(bool isLeft) => new Vector3(isLeft ? -0.066f : 0.066f, 0.062f, 0.006f);
        public static Quaternion GetFistHoldLocalRot(bool isLeft) => Quaternion.Euler(4f, 0f, isLeft ? 0f : 180f);

        // Exact palm skin surface from gorilla_new m_BonesAABB (X = ∓0.0508, Y = +0.046, Z = +0.005)!
        public static Vector3 GetPalmStainLocalPos(bool isLeft) => new Vector3(isLeft ? -0.051f : 0.051f, 0.046f, 0.005f);
        public static Vector3 GetPalmInwardLocalDir(bool isLeft) => isLeft ? Vector3.left : Vector3.right;

        public static Vector3 HeadCenterLocalOffset => new Vector3(0f, 0.130f, 0.025f);
        public static Vector3 BodyCenterLocalOffset => new Vector3(0f, -0.2225f, -0.0116f);
        public static Vector3 HandCenterLocalOffset(bool isLeft) => new Vector3(isLeft ? -0.012f : 0.012f, 0.046f, 0.005f);

        public static MappedRigBones GetMappedBones(VRRig rig)
        {
            if (rig == null) return null;
            int id = rig.GetInstanceID();
            if (BoneCache.TryGetValue(id, out MappedRigBones cached) && cached.HandL != null && cached.HandR != null)
            {
                return cached;
            }

            Transform root = rig.transform;
            Transform handL = root.Find("rig/hand.L")
                              ?? (rig.leftHand != null ? rig.leftHand.rigTarget : null)
                              ?? rig.leftHandTransform;
            Transform handR = root.Find("rig/hand.R")
                              ?? (rig.rightHand != null ? rig.rightHand.rigTarget : null)
                              ?? rig.rightHandTransform;

            MappedRigBones b = new MappedRigBones
            {
                HandL = handL,
                HandR = handR,
                Head = root.Find("rig/head")
                       ?? (rig.head != null ? rig.head.rigTarget : null)
                       ?? rig.headConstraint,
                BodyPivot = root.Find("rig/body_pivot")
                            ?? rig.bodyTransform
                            ?? root
            };

            BoneCache[id] = b;
            return b;
        }

        public static MappedRigBones GetLocalMappedBones()
        {
            if (GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
            {
                return GetMappedBones(GorillaTagger.Instance.offlineVRRig);
            }
            return null;
        }

        public static Transform GetLocalHandBone(bool isLeft)
        {
            MappedRigBones bones = GetLocalMappedBones();
            if (bones != null)
            {
                Transform t = isLeft ? bones.HandL : bones.HandR;
                if (t != null) return t;
            }
            if (GorillaTagger.Instance != null)
            {
                Transform t = isLeft ? GorillaTagger.Instance.leftHandTransform : GorillaTagger.Instance.rightHandTransform;
                if (t != null) return t;
            }
            return GTPlayer.Instance != null ? GTPlayer.Instance.GetHandFollower(isLeft) : null;
        }

        public static Vector3 GetLocalPalmWorldPos(bool isLeft)
        {
            Transform handBone = GetLocalHandBone(isLeft);
            if (handBone == null) return Vector3.zero;
            return handBone.TransformPoint(GetPalmStainLocalPos(isLeft));
        }

        public static Transform GetRigHandBone(VRRig rig, bool isLeft)
        {
            MappedRigBones bones = GetMappedBones(rig);
            if (bones == null) return null;
            return isLeft ? bones.HandL : bones.HandR;
        }

        public static Transform GetRigBoneForZone(VRRig rig, PlayerStainZone zone)
        {
            MappedRigBones bones = GetMappedBones(rig);
            if (bones == null) return rig != null ? rig.transform : null;
            switch (zone)
            {
                case PlayerStainZone.Head: return bones.Head;
                case PlayerStainZone.Body: return bones.BodyPivot;
                case PlayerStainZone.LeftHand: return bones.HandL;
                case PlayerStainZone.RightHand: return bones.HandR;
                default: return rig.transform;
            }
        }

        public static bool IsFinite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);

        public static bool IsFinite(Vector3 v) => IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);

        public static int GetActorNumber(VRRig rig)
        {
            try
            {
                if (rig != null && rig.Creator != null) return rig.Creator.ActorNumber;
            }
            catch (Exception) { }
            return -1;
        }

        public static VRRig FindRigByActorNumber(int actorNumber)
        {
            if (actorNumber < 0) return null;
            try
            {
                if (NetworkSystem.Instance != null && NetworkSystem.Instance.LocalPlayer != null
                    && NetworkSystem.Instance.LocalPlayer.ActorNumber == actorNumber
                    && GorillaTagger.Instance != null)
                {
                    return GorillaTagger.Instance.offlineVRRig;
                }

                var rigs = VRRigCache.ActiveRigs;
                if (rigs == null) return null;
                for (int i = 0; i < rigs.Count; i++)
                {
                    VRRig r = rigs[i];
                    if (r != null && r.Creator != null && r.Creator.ActorNumber == actorNumber) return r;
                }
            }
            catch (Exception) { }
            return null;
        }
    }

    /// <summary>
    /// Viscoelastic wet shit projectile:
    /// - Real gravity & realistic throw arc
    /// - Fast world hits: explosive 3D splatter chunks + wet flush smear + squished plop
    /// - Glancing/wall hits: wet slap & viscous slide leaving smears before slumping down (ZERO rubbery upward bounce!)
    /// - Player hits: leaves a single lightweight form-hugging curved smear on their face/chest/hand,
    ///   while the turd physically smacks off their face and drops wetly to the floor!
    /// </summary>
    public class ShitProjectile : MonoBehaviour
    {
        public static readonly List<ShitProjectile> ActiveProjectiles = new List<ShitProjectile>();

        private static readonly RaycastHit[] CastHits = new RaycastHit[16];
        // Exclude Gorilla Tag non-world/player/cosmetic/equipment layers so throws never stick on players or cosmetics in mid-air.
        private const int NonWorldPlayerLayerMask =
            (1 << 2)  | // IgnoreRaycast
            (1 << 7)  | // GorillaEquipment
            (1 << 8)  | // GorillaBodyCollider
            (1 << 10) | // GorillaHand
            (1 << 11) | // GorillaTrigger
            (1 << 13) | // GorillaHead
            (1 << 14) | // GorillaTagCollider
            (1 << 16) | // GorillaEquipmentContainer
            (1 << 18) | // GorillaInteractable
            (1 << 21) | // GorillaCosmetics
            (1 << 23) | // GorillaThrowable
            (1 << 24) | // GorillaHandSocket
            (1 << 28);  // GorillaSlingshotCollider

        private Vector3 _velocity;
        private Vector3 _spinAxis;
        private float _spinSpeed;
        private float _age;
        private float _scale;
        private bool _isLocalThrow;
        private bool _wasLeftHand;
        private int _throwerActorNumber = -1;
        private bool _hasSmackedPlayer;
        private bool _hasSlidOnce;
        private float _dripTimer;
        private FloppyShitBody _floppyBody;

        private const float ProjectileRadius = 0.055f;
        private const float MaxLifetime = 10f;

        public static ShitProjectile Launch(Vector3 startPos, Vector3 velocity, float scale, bool isLocalThrow, bool wasLeftHand, int throwerActorNumber = -1)
        {
            if (!RigHelper.IsFinite(startPos)) return null;
            if (!RigHelper.IsFinite(velocity)) velocity = Vector3.down * 0.5f;
            velocity = Vector3.ClampMagnitude(velocity, 30f);

            ModAssets.EnsureInitialized();

            // Generous active projectile cap so players can rain shit everywhere without early deletion
            while (ActiveProjectiles.Count >= 64)
            {
                ShitProjectile oldest = ActiveProjectiles[0];
                ActiveProjectiles.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            float clampedScale = RigHelper.IsFinite(scale) ? Mathf.Clamp(scale, 0.55f, 2.0f) : 1f;
            GameObject go = new GameObject("ThrownShit");
            go.transform.position = startPos;
            go.transform.rotation = velocity.sqrMagnitude > 0.05f
                ? Quaternion.LookRotation(velocity.normalized)
                : UnityEngine.Random.rotation;
            go.transform.localScale = Vector3.one * clampedScale;

            go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ModAssets.ShitMainMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            FloppyShitBody floppy = go.AddComponent<FloppyShitBody>();
            floppy.IsHeld = false;
            floppy.InitializeFromMesh(ModAssets.RealisticTurdMesh);
            floppy.ApplyLaunchStretch(velocity);

            if (isLocalThrow && throwerActorNumber < 0)
            {
                try
                {
                    if (NetworkSystem.Instance != null && NetworkSystem.Instance.LocalPlayer != null)
                        throwerActorNumber = NetworkSystem.Instance.LocalPlayer.ActorNumber;
                }
                catch (Exception) { }
            }

            ShitProjectile proj = go.AddComponent<ShitProjectile>();
            proj._velocity = velocity;
            proj._spinAxis = Vector3.Cross(velocity.sqrMagnitude > 0.05f ? velocity.normalized : Vector3.forward, Vector3.up);
            if (proj._spinAxis.sqrMagnitude < 0.01f) proj._spinAxis = Vector3.right;
            proj._spinAxis = (proj._spinAxis.normalized + UnityEngine.Random.insideUnitSphere * 0.35f).normalized;
            proj._spinSpeed = Mathf.Clamp(velocity.magnitude * 38f, 120f, 520f);
            proj._scale = clampedScale;
            proj._isLocalThrow = isLocalThrow;
            proj._wasLeftHand = wasLeftHand;
            proj._throwerActorNumber = throwerActorNumber;
            proj._floppyBody = floppy;
            proj._dripTimer = 0.08f;

            ActiveProjectiles.Add(proj);
            ModAssets.PlayRandomSoundAt(ModAssets.ThrowClips, startPos, 0.90f, 1.12f, 0.78f);
            return proj;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            _age += dt;
            if (_age >= MaxLifetime || !RigHelper.IsFinite(_velocity) || !RigHelper.IsFinite(transform.position))
            {
                Destroy(gameObject);
                return;
            }

            // Realistic gravity + light air drag
            float gravScale = ModConfig.GravityScale != null ? ModConfig.GravityScale.Value : 1.0f;
            _velocity += Physics.gravity * (gravScale * dt);
            _velocity *= Mathf.Clamp01(1f - 0.09f * dt);

            // Subtle mid-air wet droplets trailing off fast throws via pooled FX
            _dripTimer -= dt;
            if (_dripTimer <= 0f && _velocity.sqrMagnitude > 12f)
            {
                _dripTimer = 0.09f;
                FxPool.EmitDrip(transform.position, 0.55f);
            }

            Vector3 prevPos = transform.position;
            Vector3 delta = _velocity * dt;
            float dist = delta.magnitude;
            Vector3 nextPos = prevPos + delta;

            // 1. Check hit against players (only once per throw — afterwards it smacks off and drops to floor!)
            if (!_hasSmackedPlayer && TryHitPlayer(prevPos, nextPos, out VRRig hitRig, out PlayerStainZone zone, out Transform hitBone, out Vector3 hitPoint, out Vector3 hitNormal))
            {
                _hasSmackedPlayer = true;
                HandlePlayerSmack(hitRig, zone, hitBone, hitPoint, hitNormal);
                return;
            }

            // 2. Check landing directly ON TOP of an existing growing shit pile!
            if (dist > 0.0001f && SplatEffect.TryHitWorldPile(prevPos, nextPos, ProjectileRadius * _scale, _age, out SplatEffect hitPile, out Vector3 pileHitPt, out Vector3 pileHitNorm))
            {
                HandlePileImpact(hitPile, pileHitPt, pileHitNorm);
                return;
            }

            // 3. Check collision against map geometry (multi-hit scan skipping ALL player, rig, and cosmetic colliders!)
            if (dist > 0.0001f)
            {
                int mask = GetWorldLayerMask();
                int hitCount = Physics.SphereCastNonAlloc(prevPos, ProjectileRadius * _scale, delta / dist, CastHits, dist, mask, QueryTriggerInteraction.Ignore);
                if (hitCount > 0)
                {
                    int bestIdx = -1;
                    float bestDist = float.MaxValue;
                    for (int i = 0; i < hitCount; i++)
                    {
                        RaycastHit candidate = CastHits[i];
                        if (candidate.collider == null || candidate.collider.isTrigger) continue;
                        // Ignore PhysX initial-overlap garbage (distance == 0 with zero hit point)
                        if (candidate.distance <= 0.0001f && candidate.point == Vector3.zero) continue;
                        if (IsIgnoredProjectileCollider(candidate.collider)) continue;
                        if (candidate.distance < bestDist)
                        {
                            bestDist = candidate.distance;
                            bestIdx = i;
                        }
                    }

                    if (bestIdx >= 0)
                    {
                        HandleWorldImpact(CastHits[bestIdx]);
                        return;
                    }
                }
            }

            transform.position = nextPos;
            transform.Rotate(_spinAxis, _spinSpeed * dt, Space.World);
        }

        private void HandlePlayerSmack(VRRig hitRig, PlayerStainZone zone, Transform hitBone, Vector3 hitPoint, Vector3 hitNormal)
        {
            int targetActor = RigHelper.GetActorNumber(hitRig);
            string stainId = Guid.NewGuid().ToString("N").Substring(0, 8);

            // Local throw is authoritative for spawning & syncing the player stain (remote throw stays visual-only so we never spawn duplicate unsynced stains!)
            if (_isLocalThrow)
            {
                SplatEffect stain = SplatEffect.SpawnOnPlayer(hitBone, hitPoint, hitNormal, zone, targetActor, _scale, stainId, playSound: true);

                if (stain != null && hitBone != null && targetActor >= 0 && NetworkSync.Instance != null)
                {
                    Vector3 localPos = hitBone.InverseTransformPoint(hitPoint);
                    Vector3 localNorm = hitBone.InverseTransformDirection(hitNormal).normalized;
                    NetworkSync.Instance.BroadcastSpawnPlayerStain(stainId, targetActor, zone, localPos, localNorm, _scale);
                }
            }
            else
            {
                ModAssets.PlayRandomSoundAt(ModAssets.SplatClips, hitPoint, 0.88f, 1.14f, 0.95f);

                // If a remote throw hits our own local hand, stain our hand cleanly!
                VRRig localOfflineRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;
                if (hitRig.isOfflineVRRig || hitRig.isMyPlayer || hitRig == localOfflineRig)
                {
                    if (zone == PlayerStainZone.LeftHand && HandStainController.Instance != null)
                        HandStainController.Instance.AddLocalHandStain(true, 0.75f);
                    else if (zone == PlayerStainZone.RightHand && HandStainController.Instance != null)
                        HandStainController.Instance.AddLocalHandStain(false, 0.75f);
                }
            }

            // Realistic 3D brown splatter chunk burst flying off the impact
            FxPool.EmitSplatterBurst(hitPoint, hitNormal, 14, Mathf.Clamp(_velocity.magnitude * 0.16f, 0.75f, 1.5f));

            if (_isLocalThrow && GorillaTagger.Instance != null)
            {
                GorillaTagger.Instance.StartVibration(_wasLeftHand, 0.55f, 0.10f);
            }

            // Physical smack-off: turd loses ~82% momentum and flops heavily downward off their face onto the ground!
            Vector3 tangent = Vector3.ProjectOnPlane(_velocity, hitNormal);
            _velocity = hitNormal * Mathf.Clamp(_velocity.magnitude * 0.12f, 0.35f, 1.4f)
                      + tangent * 0.18f
                      + Vector3.down * 1.1f;
            _spinSpeed *= 0.35f;
            transform.position = hitPoint + hitNormal * (ProjectileRadius * _scale + 0.015f);
            if (_floppyBody != null) _floppyBody.TriggerImpactFlop(hitNormal, 1.35f);
        }

        private void HandleWorldImpact(RaycastHit hit)
        {
            Vector3 hitNormal = hit.normal.sqrMagnitude > 0.001f ? hit.normal.normalized : Vector3.up;
            float speed = _velocity.magnitude;
            float impactCos = speed > 0.01f ? Mathf.Abs(Vector3.Dot(_velocity / speed, hitNormal)) : 1f;
            bool isWall = Mathf.Abs(hitNormal.y) < 0.45f;

            // Glancing/wall hit: realistic wet slap & heavy viscous slide down the wall (NO rubbery upward bounce!)
            if (!_hasSlidOnce && isWall && speed > 2.4f && impactCos < 0.85f)
            {
                _hasSlidOnce = true;

                if (_isLocalThrow)
                {
                    string smearId = Guid.NewGuid().ToString("N").Substring(0, 8);
                    SplatEffect.SpawnOnWorld(hit.point, hitNormal, _scale * 0.90f, include3DChunk: false, customId: smearId, playSound: false);
                    if (NetworkSync.Instance != null)
                    {
                        NetworkSync.Instance.BroadcastSpawnWorldStain(smearId, hit.point, hitNormal, _scale * 0.90f, includePlop: false);
                    }
                }

                ModAssets.PlayRandomSoundAt(ModAssets.WetFlopClips, hit.point, 0.88f, 1.12f, 0.95f);
                FxPool.EmitSplatterBurst(hit.point, hitNormal, 9, Mathf.Clamp(speed * 0.14f, 0.65f, 1.25f));

                // Kill bounce completely — viscous tangential drag + downward slump
                Vector3 tangent = Vector3.ProjectOnPlane(_velocity, hitNormal);
                _velocity = hitNormal * 0.15f + tangent * 0.28f + Vector3.down * 0.85f;
                _spinSpeed *= 0.3f;
                transform.position = hit.point + hitNormal * (ProjectileRadius * _scale + 0.008f);
                if (_floppyBody != null) _floppyBody.TriggerImpactFlop(hitNormal, 1.25f);
                return;
            }

            // Final landing: realistic wet splat/plop onto the surface!
            bool highSpeedSplat = speed > 5.2f;
            float stainScale = _scale * (highSpeedSplat ? 1.12f : 0.95f);
            if (_isLocalThrow)
            {
                string stainId = Guid.NewGuid().ToString("N").Substring(0, 8);
                SplatEffect.SpawnOnWorld(hit.point, hitNormal, stainScale, include3DChunk: true, customId: stainId, playSound: true);

                if (NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastSpawnWorldStain(stainId, hit.point, hitNormal, stainScale, includePlop: true);
                }
            }
            else
            {
                ModAssets.PlayRandomSoundAt(ModAssets.SplatClips, hit.point, 0.88f, 1.14f, 0.82f);
            }

            FxPool.EmitSplatterBurst(hit.point, hitNormal, highSpeedSplat ? 15 : 8, Mathf.Clamp(speed * 0.16f, 0.55f, 1.55f));
            Destroy(gameObject);
        }

        private void HandlePileImpact(SplatEffect pile, Vector3 hitPoint, Vector3 hitNormal)
        {
            float speed = _velocity.magnitude;
            if (_isLocalThrow)
            {
                string stainId = Guid.NewGuid().ToString("N").Substring(0, 8);
                pile.AddToPile(hitPoint, _scale, extraId: stainId, playSound: true);

                if (NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastSpawnWorldStain(stainId, hitPoint, hitNormal, _scale, includePlop: true);
                }
            }
            else
            {
                ModAssets.PlayRandomSoundAt(ModAssets.SplatClips, hitPoint, 0.80f, 1.06f, 0.85f);
            }

            FxPool.EmitSplatterBurst(hitPoint, hitNormal, speed > 4.5f ? 12 : 7, Mathf.Clamp(speed * 0.14f, 0.50f, 1.35f));
            Destroy(gameObject);
        }

        private bool TryHitPlayer(
            Vector3 segStart,
            Vector3 segEnd,
            out VRRig hitRig,
            out PlayerStainZone zone,
            out Transform hitBone,
            out Vector3 hitPoint,
            out Vector3 hitNormal)
        {
            hitRig = null;
            zone = PlayerStainZone.World;
            hitBone = null;
            hitPoint = Vector3.zero;
            hitNormal = Vector3.up;

            try
            {
                var activeRigs = VRRigCache.ActiveRigs;
                if (activeRigs == null) return false;

                VRRig localOfflineRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;
                float projR = ProjectileRadius * _scale;

                for (int i = 0; i < activeRigs.Count; i++)
                {
                    VRRig rig = activeRigs[i];
                    if (rig == null || !rig.gameObject.activeInHierarchy) continue;

                    bool isLocalRig = rig.isOfflineVRRig || rig.isMyPlayer || rig == localOfflineRig;
                    if (_isLocalThrow && isLocalRig) continue;

                    // NEVER let a remote throw smack the thrower's own hand on spawn!
                    if (!_isLocalThrow && _throwerActorNumber >= 0 && rig.Creator != null && rig.Creator.ActorNumber == _throwerActorNumber)
                        continue;

                    float rigScale = Mathf.Max(0.25f, rig.scaleFactor);

                    // 1. EXACT BakeMesh surface hit test on the player's actual animated head, snout, eyes, ears & chest!
                    Vector3 segMid = (segStart + segEnd) * 0.5f;
                    float segHalfLen = (segEnd - segStart).magnitude * 0.5f;
                    if (RigMeshSurfaceHelper.TryFindClosestSurfaceOnRig(
                        rig, segMid, maxSurfaceDist: projR + segHalfLen + 0.045f, skipHands: false,
                        out hitPoint, out hitNormal, out hitBone, out zone))
                    {
                        hitRig = rig;
                        return true;
                    }

                    // Fallback to sphere checks only if a custom skin mesh isn't readable
                    Transform headTf = RigHelper.GetRigBoneForZone(rig, PlayerStainZone.Head);
                    if (headTf != null)
                    {
                        Vector3 headCenter = headTf.TransformPoint(new Vector3(0f, 0.085f, 0.025f));
                        float headR = 0.140f * rigScale;
                        if (SegmentHitsSphere(segStart, segEnd, headCenter, headR + projR, out _, out Vector3 nHead))
                        {
                            hitRig = rig;
                            zone = PlayerStainZone.Head;
                            hitBone = headTf;
                            hitPoint = headCenter + nHead * headR;
                            hitNormal = nHead;
                            return true;
                        }
                    }

                    Transform bodyTf = RigHelper.GetRigBoneForZone(rig, PlayerStainZone.Body);
                    if (bodyTf != null)
                    {
                        Vector3 bodyCenter = bodyTf.TransformPoint(RigHelper.BodyCenterLocalOffset);
                        float bodyR = 0.165f * rigScale;
                        if (SegmentHitsSphere(segStart, segEnd, bodyCenter, bodyR + projR, out _, out Vector3 nBody))
                        {
                            hitRig = rig;
                            zone = PlayerStainZone.Body;
                            hitBone = bodyTf;
                            hitPoint = bodyCenter + nBody * bodyR;
                            hitNormal = nBody;
                            return true;
                        }
                    }

                    // 3. Left & Right Hands — exact Gorilla palm centers from level0 (rig/hand.L/R + (±0.018, 0.072, 0.004))
                    Transform lh = RigHelper.GetRigBoneForZone(rig, PlayerStainZone.LeftHand);
                    if (lh != null)
                    {
                        Vector3 lhCenter = lh.TransformPoint(RigHelper.HandCenterLocalOffset(isLeft: true));
                        float handR = 0.052f * rigScale;
                        if (SegmentHitsSphere(segStart, segEnd, lhCenter, handR + projR, out _, out Vector3 nLH))
                        {
                            hitRig = rig;
                            zone = PlayerStainZone.LeftHand;
                            hitBone = lh;
                            hitPoint = lhCenter + nLH * handR;
                            hitNormal = nLH;
                            return true;
                        }
                    }

                    Transform rh = RigHelper.GetRigBoneForZone(rig, PlayerStainZone.RightHand);
                    if (rh != null)
                    {
                        Vector3 rhCenter = rh.TransformPoint(RigHelper.HandCenterLocalOffset(isLeft: false));
                        float handR = 0.052f * rigScale;
                        if (SegmentHitsSphere(segStart, segEnd, rhCenter, handR + projR, out _, out Vector3 nRH))
                        {
                            hitRig = rig;
                            zone = PlayerStainZone.RightHand;
                            hitBone = rh;
                            hitPoint = rhCenter + nRH * handR;
                            hitNormal = nRH;
                            return true;
                        }
                    }
                }
            }
            catch (Exception) { }

            return false;
        }

        private static bool SegmentHitsSphere(Vector3 a, Vector3 b, Vector3 center, float radius, out Vector3 closest, out Vector3 normal)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float t = lenSq > 1e-6f ? Mathf.Clamp01(Vector3.Dot(center - a, ab) / lenSq) : 0f;
            closest = a + ab * t;
            Vector3 diff = closest - center;
            float dSq = diff.sqrMagnitude;
            if (dSq <= radius * radius)
            {
                normal = dSq > 1e-6f ? diff.normalized : (a - center).normalized;
                if (normal.sqrMagnitude < 1e-4f) normal = Vector3.up;
                return true;
            }
            normal = Vector3.up;
            return false;
        }

        private static int GetWorldLayerMask()
        {
            if (GTPlayer.Instance != null && GTPlayer.Instance.locomotionEnabledLayers.value != 0)
            {
                int filtered = GTPlayer.Instance.locomotionEnabledLayers.value & ~NonWorldPlayerLayerMask;
                if (filtered != 0) return filtered;
            }
            return ~NonWorldPlayerLayerMask;
        }

        private static bool IsIgnoredProjectileCollider(Collider col)
        {
            if (col == null) return true;
            if (((1 << col.gameObject.layer) & NonWorldPlayerLayerMask) != 0) return true;

            if (GTPlayer.Instance != null)
            {
                if (col == GTPlayer.Instance.headCollider || col == GTPlayer.Instance.bodyCollider) return true;
                if (col.transform.IsChildOf(GTPlayer.Instance.transform)) return true;
            }
            if (GorillaTagger.Instance != null)
            {
                if (col == GorillaTagger.Instance.headCollider || col == GorillaTagger.Instance.bodyCollider) return true;
                if (col.transform.IsChildOf(GorillaTagger.Instance.transform)) return true;
                if (GorillaTagger.Instance.offlineVRRig != null && col.transform.IsChildOf(GorillaTagger.Instance.offlineVRRig.transform)) return true;
            }

            // Player hits are handled accurately via TryHitPlayer (BakeMesh) — never spawn floating world splats on ANY VRRig or cosmetic collider!
            if (col.GetComponentInParent<VRRig>() != null) return true;
            if (col.GetComponentInParent<SnowballThrowable>() != null) return true;
            return false;
        }

        private void OnDestroy()
        {
            ActiveProjectiles.Remove(this);
        }
    }
}
