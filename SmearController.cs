using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Continuous 3D shit smearing + physical rub-away controller:
    /// - Smears continuous raised 3D + textured fecal ribbons onto walls, floors, trees, mirrors,
    ///   AND other players' curved faces, heads, chests, backs, and hands!
    /// - Smears NEVER die on a timer — instead, ANY player (you or other gorillas in the room)
    ///   physically rubs them away spot-by-spot when running/climbing/rubbing over them (or wiping their own face!),
    ///   and a spit-wet licked hand wipes them off 5x faster!
    /// </summary>
    public class SmearController : MonoBehaviour
    {
        public static SmearController Instance { get; private set; }

        private class SmearHandState
        {
            public bool IsLeft;
            public bool HasLastPos;
            public Vector3 LastPalmPos;
            public Vector3 LastNodeWorldPos;
            public bool HasLastNode;
            public SmearStroke ActiveStroke;
            public float LastContactTime;
            public float NextSoundTime;
            public float NextHapticTime;
            public float NextNetSendTime;
            public float StrokeFreshness = 1f;
            public float LastSpeed;
            public bool WasSmearingThisFrame;
        }

        private class RemoteRubTracker
        {
            public bool HasPrev;
            public Vector3 PrevHandL;
            public Vector3 PrevHandR;
            public Vector3 PrevBody;
        }

        private readonly SmearHandState _left = new SmearHandState { IsLeft = true };
        private readonly SmearHandState _right = new SmearHandState { IsLeft = false };
        private readonly Dictionary<int, RemoteRubTracker> _remoteRubTrackers = new Dictionary<int, RemoteRubTracker>();

        private Vector3 _prevLocalBodyPos;
        private bool _hasPrevLocalBody;
        private float _nextDryRubSoundTime;
        private float _nextPooledRigCleanupTime;

        private const float MinNodeSpacingWorld = 0.050f;
        private const float MinNodeSpacingPlayer = 0.032f;
        private const float MinSmearSpeed = 0.055f;
        private const float StrokeBreakTimeout = 0.26f;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (!Plugin.IsModActiveNow)
            {
                ResetHand(_left);
                ResetHand(_right);
                return;
            }

            float dt = Mathf.Max(0.001f, Time.deltaTime);
            bool placementBlocksRight = PlacementController.Instance != null && PlacementController.Instance.PlacementModeActive;

            UpdateHandSmear(_left, dt);
            if (!placementBlocksRight)
            {
                UpdateHandSmear(_right, dt);
            }
            else
            {
                ResetHand(_right);
            }

            // Physical rub-away: ANY player rubbing/running/climbing over smears & splats rubs them away!
            UpdatePhysicalRubAway(dt);

            // Clean up player stains/smears attached to pooled VRRigs that deactivated when a player left the room
            if (Time.time >= _nextPooledRigCleanupTime)
            {
                _nextPooledRigCleanupTime = Time.time + 1.0f;
                CleanupInactivePlayerStains();
            }
        }

        private static void CleanupInactivePlayerStains()
        {
            for (int i = SmearStroke.ActiveStrokes.Count - 1; i >= 0; i--)
            {
                SmearStroke s = SmearStroke.ActiveStrokes[i];
                if (s != null && s.IsPlayerSmear && (s.AttachedBone == null || !s.AttachedBone.gameObject.activeInHierarchy))
                {
                    Destroy(s.gameObject);
                }
            }
            for (int i = SplatEffect.ActiveSplats.Count - 1; i >= 0; i--)
            {
                SplatEffect sp = SplatEffect.ActiveSplats[i];
                if (sp != null && sp.IsPlayerStain && (sp.AttachedRigBone == null || !sp.AttachedRigBone.gameObject.activeInHierarchy))
                {
                    Destroy(sp.gameObject);
                }
            }
        }

        private static void ResetHand(SmearHandState state)
        {
            state.ActiveStroke = null;
            state.HasLastNode = false;
            state.WasSmearingThisFrame = false;
        }

        private void UpdateHandSmear(SmearHandState state, float dt)
        {
            state.WasSmearingThisFrame = false;

            Transform handBone = RigHelper.GetLocalHandBone(state.IsLeft);
            if (handBone == null) return;

            Vector3 palmPos = handBone.TransformPoint(RigHelper.GetPalmStainLocalPos(state.IsLeft));
            Vector3 fingerTipPos = handBone.TransformPoint(new Vector3(state.IsLeft ? -0.028f : 0.028f, 0.118f, 0.004f));
            Vector3 palmNormal = handBone.TransformDirection(RigHelper.GetPalmInwardLocalDir(state.IsLeft)).normalized;

            if (!state.HasLastPos)
            {
                state.LastPalmPos = palmPos;
                state.HasLastPos = true;
                return;
            }

            Vector3 moveDelta = palmPos - state.LastPalmPos;
            float speed = moveDelta.magnitude / dt;
            state.LastPalmPos = palmPos;
            state.LastSpeed = speed;

            bool holding = HandGrabController.Instance != null
                && (state.IsLeft ? HandGrabController.Instance.IsHoldingLeft : HandGrabController.Instance.IsHoldingRight);

            // A spit-wet licked hand WIPES stains clean — never smears!
            if (!holding && HandStainController.Instance != null && HandStainController.Instance.IsHandWetWiping(state.IsLeft))
            {
                ResetHand(state);
                return;
            }

            float handStain = HandStainController.Instance != null
                ? (state.IsLeft ? HandStainController.Instance.LeftHandStain : HandStainController.Instance.RightHandStain)
                : 0f;

            // Require holding shit OR messy hand (>= 15%) to smear — as handStain drops 0.40 -> 0.15 it visibly breaks up & runs dry!
            if (!holding && handStain < 0.15f)
            {
                ResetHand(state);
                return;
            }

            // Break stroke if hand was lifted off surfaces for too long
            if (state.ActiveStroke != null && Time.time - state.LastContactTime > StrokeBreakTimeout)
            {
                state.ActiveStroke = null;
                state.HasLastNode = false;
            }

            if (speed < MinSmearSpeed)
            {
                return;
            }

            Vector3 wipeDir = moveDelta.normalized;

            // 1. PRIORITY: Smear directly onto OTHER PLAYERS' faces, heads, chests, backs, and hands!
            if (TrySmearRemotePlayer(state, palmPos, fingerTipPos, wipeDir, holding, handStain, speed))
            {
                state.WasSmearingThisFrame = true;
                return;
            }

            // 2. Smear lit 3D streaks across world walls, floors, trees, mirrors, tables!
            if (TryFindSurfaceContact(handBone.position, palmPos, fingerTipPos, palmNormal, out Vector3 hitPoint, out Vector3 hitNormal))
            {
                state.LastContactTime = Time.time;
                state.WasSmearingThisFrame = true;

                float supply = GetCurrentSupply(state.IsLeft, holding, handStain);
                // Keep stamps closely overlapping when wet (0.05m) so feathered ends blend seamlessly; widen slightly when running dry!
                float dynamicSpacing = Mathf.Lerp(0.075f, MinNodeSpacingWorld, Mathf.SmoothStep(0.0f, 0.45f, supply));

                bool continueExisting = state.ActiveStroke != null
                    && !state.ActiveStroke.IsPlayerSmear
                    && !state.ActiveStroke.IsFull
                    && state.HasLastNode
                    && (hitPoint - state.LastNodeWorldPos).sqrMagnitude <= 0.34f * 0.34f
                    && Vector3.Dot(state.ActiveStroke.LastNodeWorldNormal, hitNormal) > 0.22f;

                if (continueExisting && (hitPoint - state.LastNodeWorldPos).sqrMagnitude < dynamicSpacing * dynamicSpacing)
                {
                    return;
                }

                ComputeSmearProfile(holding, supply, isPlayer: false, out float width, out float alpha);

                if (continueExisting)
                {
                    state.ActiveStroke.AppendWorldPoint(hitPoint, hitNormal, wipeDir, width, supply, alpha);
                }
                else
                {
                    state.ActiveStroke = SmearStroke.CreateOnWorld(hitPoint, hitNormal, wipeDir, width, supply, alpha);
                }

                state.LastNodeWorldPos = hitPoint;
                state.HasLastNode = true;

                if (NetworkSync.Instance != null && (!continueExisting || Time.time >= state.NextNetSendTime))
                {
                    state.NextNetSendTime = Time.time + 0.25f;
                    NetworkSync.Instance.BroadcastAppendWorldSmear(state.ActiveStroke.StrokeId, hitPoint, hitNormal, wipeDir, width, supply, alpha);
                }

                OnSmearNodeAdded(state, hitPoint, holding, speed, supply);
            }
            else if (state.ActiveStroke != null && Time.time - state.LastContactTime > 0.12f)
            {
                state.ActiveStroke = null;
                state.HasLastNode = false;
            }
        }

        private bool TrySmearRemotePlayer(
            SmearHandState state,
            Vector3 palmPos,
            Vector3 fingerTipPos,
            Vector3 wipeDir,
            bool holding,
            float handStain,
            float speed)
        {
            try
            {
                var rigs = VRRigCache.ActiveRigs;
                if (rigs == null) return false;
                VRRig localRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;

                for (int i = 0; i < rigs.Count; i++)
                {
                    VRRig rig = rigs[i];
                    if (rig == null || !rig.gameObject.activeInHierarchy) continue;
                    if (rig.isOfflineVRRig || rig.isMyPlayer || rig == localRig) continue;

                    RigHelper.MappedRigBones bones = RigHelper.GetMappedBones(rig);
                    if (bones == null) continue;

                    // 1. EXACT BakeMesh surface snapping onto the remote player's ACTUAL animated face, snout, eyes,
                    //    ears, forehead, chest, back, shoulders & arms — ZERO floating or buried smears!
                    bool hitSurface = RigMeshSurfaceHelper.TryFindClosestSurfaceOnRig(
                        rig, palmPos, maxSurfaceDist: 0.11f, skipHands: true,
                        out Vector3 hitPt, out Vector3 hitNorm, out Transform hitBone, out PlayerStainZone hitZone);

                    if (!hitSurface)
                    {
                        hitSurface = RigMeshSurfaceHelper.TryFindClosestSurfaceOnRig(
                            rig, fingerTipPos, maxSurfaceDist: 0.105f, skipHands: true,
                            out hitPt, out hitNorm, out hitBone, out hitZone);
                    }

                    if (hitSurface && hitBone != null)
                    {
                        ApplyPlayerSmearNode(state, rig, hitBone, hitZone, hitPt, hitNorm, wipeDir, holding, handStain, speed);
                        return true;
                    }

                    // 2. Left & Right Hands (high-five / grab someone with shit hands -> coats their hand!)
                    float rigScale = Mathf.Max(0.25f, rig.scaleFactor);
                    if (TryTouchRemoteHand(bones.HandL, isLeftTarget: true, rigScale, palmPos, fingerTipPos, out Vector3 lhPos, out _))
                    {
                        int actor = RigHelper.GetActorNumber(rig);
                        if (actor >= 0 && HandStainController.Instance != null)
                            HandStainController.Instance.SetRemoteHandStain(actor, true, 0.92f);
                        OnSmearNodeAdded(state, lhPos, holding, Mathf.Max(speed, 1.0f), GetCurrentSupply(state.IsLeft, holding, handStain));
                        return true;
                    }

                    if (TryTouchRemoteHand(bones.HandR, isLeftTarget: false, rigScale, palmPos, fingerTipPos, out Vector3 rhPos, out _))
                    {
                        int actor = RigHelper.GetActorNumber(rig);
                        if (actor >= 0 && HandStainController.Instance != null)
                            HandStainController.Instance.SetRemoteHandStain(actor, false, 0.92f);
                        OnSmearNodeAdded(state, rhPos, holding, Mathf.Max(speed, 1.0f), GetCurrentSupply(state.IsLeft, holding, handStain));
                        return true;
                    }
                }
            }
            catch (Exception) { }
            return false;
        }

        private static bool TryTouchRemoteHand(Transform handTf, bool isLeftTarget, float rigScale, Vector3 palmPos, Vector3 fingerTipPos, out Vector3 hitPos, out Vector3 hitNorm)
        {
            hitPos = Vector3.zero;
            hitNorm = Vector3.up;
            if (handTf == null) return false;

            Vector3 center = handTf.TransformPoint(RigHelper.HandCenterLocalOffset(isLeftTarget));
            float surfR = 0.058f * rigScale;
            float touchR = surfR + 0.085f;
            float touchRSq = touchR * touchR;

            Vector3 dPalm = palmPos - center;
            Vector3 dTip = fingerTipPos - center;
            Vector3 best = dPalm.sqrMagnitude < dTip.sqrMagnitude ? dPalm : dTip;
            if (best.sqrMagnitude > touchRSq || best.sqrMagnitude < 1e-6f) return false;

            hitNorm = best.normalized;
            hitPos = center + hitNorm * (surfR + 0.004f);
            return true;
        }

        private void ApplyPlayerSmearNode(
            SmearHandState state,
            VRRig targetRig,
            Transform bone,
            PlayerStainZone zone,
            Vector3 worldPos,
            Vector3 worldNorm,
            Vector3 wipeDir,
            bool holding,
            float handStain,
            float speed)
        {
            state.LastContactTime = Time.time;

            float supply = GetCurrentSupply(state.IsLeft, holding, handStain);
            float dynamicSpacing = Mathf.Lerp(0.075f, MinNodeSpacingPlayer, Mathf.SmoothStep(0.0f, 0.55f, supply));

            bool continueExisting = state.ActiveStroke != null
                && state.ActiveStroke.AttachedBone == bone
                && !state.ActiveStroke.IsFull
                && state.HasLastNode
                && (worldPos - state.LastNodeWorldPos).sqrMagnitude <= 0.24f * 0.24f;

            if (continueExisting && (worldPos - state.LastNodeWorldPos).sqrMagnitude < dynamicSpacing * dynamicSpacing)
            {
                return;
            }

            ComputeSmearProfile(holding, supply, isPlayer: true, out float width, out float alpha);
            if (zone == PlayerStainZone.LeftHand || zone == PlayerStainZone.RightHand)
            {
                width *= 0.70f;
            }

            int actor = RigHelper.GetActorNumber(targetRig);
            if (continueExisting)
            {
                state.ActiveStroke.AppendWorldPoint(worldPos, worldNorm, wipeDir, width, supply, alpha);
            }
            else
            {
                state.ActiveStroke = SmearStroke.CreateOnPlayer(bone, zone, actor, worldPos, worldNorm, wipeDir, width, supply, alpha);
            }

            state.LastNodeWorldPos = worldPos;
            state.HasLastNode = true;

            if (actor >= 0 && NetworkSync.Instance != null && (!continueExisting || Time.time >= state.NextNetSendTime))
            {
                state.NextNetSendTime = Time.time + 0.25f;
                Vector3 localPos = bone.InverseTransformPoint(worldPos);
                Vector3 localNorm = bone.InverseTransformDirection(worldNorm).normalized;
                Vector3 localWipe = bone.InverseTransformDirection(wipeDir).normalized;
                NetworkSync.Instance.BroadcastAppendPlayerSmear(state.ActiveStroke.StrokeId, actor, zone, localPos, localNorm, localWipe, width, supply, alpha);
            }

            OnSmearNodeAdded(state, worldPos, holding, Mathf.Max(speed, 1.0f), supply);
        }

        private static float GetCurrentSupply(bool isLeft, bool holding, float handStain)
        {
            if (holding && HandGrabController.Instance != null)
            {
                return HandGrabController.Instance.GetHeldRemaining(isLeft);
            }
            return Mathf.Clamp01(Mathf.InverseLerp(0.14f, 0.94f, handStain));
        }

        private static void ComputeSmearProfile(bool holding, float supply, bool isPlayer, out float width, out float alpha)
        {
            float s = Mathf.Clamp01(supply);
            float wCurve = Mathf.Pow(s, 0.72f);
            float aCurve = Mathf.Pow(s, 0.65f);

            if (holding)
            {
                width = Mathf.Lerp(isPlayer ? 0.045f : 0.052f, isPlayer ? 0.125f : 0.155f, wCurve);
                alpha = Mathf.Lerp(0.28f, 0.96f, aCurve);
            }
            else
            {
                width = Mathf.Lerp(isPlayer ? 0.038f : 0.044f, isPlayer ? 0.105f : 0.130f, wCurve);
                alpha = Mathf.Lerp(0.24f, 0.90f, aCurve);
            }
        }

        private void OnSmearNodeAdded(SmearHandState state, Vector3 pos, bool holding, float speed, float supply)
        {
            if (holding)
            {
                if (HandGrabController.Instance != null)
                    HandGrabController.Instance.ConsumeHeldFromSmear(state.IsLeft, 0.0065f);
                // Keep hand messy while turd has plenty left, but don't force 95% once turd is nearly empty!
                if (HandStainController.Instance != null && supply > 0.25f)
                    HandStainController.Instance.AddLocalHandStain(state.IsLeft, Mathf.Lerp(0.65f, 0.95f, supply), playSound: false);
            }
            else if (HandStainController.Instance != null)
            {
                HandStainController.Instance.ConsumeStainFromSmear(state.IsLeft, 0.011f);
            }

            if (Time.time >= state.NextSoundTime)
            {
                state.NextSoundTime = Time.time + Mathf.Lerp(0.32f, 0.22f, supply);
                // Running dry sounds quieter & slightly higher/drier!
                float vol = Mathf.Clamp(0.24f + speed * 0.14f, 0.24f, 0.62f) * Mathf.Lerp(0.38f, 1.0f, supply);
                float pitchLo = Mathf.Lerp(1.12f, 0.90f, supply);
                float pitchHi = Mathf.Lerp(1.34f, 1.15f, supply);
                ModAssets.PlayRandomSoundAt(ModAssets.WetFlopClips, pos, pitchLo, pitchHi, vol);
            }

            if (Time.time >= state.NextHapticTime && GorillaTagger.Instance != null)
            {
                state.NextHapticTime = Time.time + 0.06f;
                GorillaTagger.Instance.StartVibration(state.IsLeft, Mathf.Lerp(0.05f, 0.15f, supply), 0.045f);
            }
        }

        /// <summary>
        /// Physical rub-away pass: smears & splats don't magically vanish on a timer —
        /// people physically rub them away when running/climbing over smeared floors & walls,
        /// brushing against smeared surfaces, or wiping their hands over smeared faces & chests!
        /// </summary>
        private void UpdatePhysicalRubAway(float dt)
        {
            if (SmearStroke.ActiveStrokes.Count == 0 && SplatEffect.ActiveSplats.Count == 0) return;

            // 1. Local bare hands rubbing dry (when NOT holding shit, NOT actively smearing, and NOT wet-wiping)
            UpdateLocalDryHandRub(_left, dt);
            UpdateLocalDryHandRub(_right, dt);

            // 2. Local body brushing/sliding past floor or wall smears
            RigHelper.MappedRigBones localBones = RigHelper.GetLocalMappedBones();
            if (localBones != null && localBones.BodyPivot != null)
            {
                Vector3 bodyPos = localBones.BodyPivot.TransformPoint(RigHelper.BodyCenterLocalOffset);
                if (_hasPrevLocalBody)
                {
                    float bodySpeed = Vector3.Distance(bodyPos, _prevLocalBodyPos) / dt;
                    if (bodySpeed > 0.55f)
                    {
                        float wear = Mathf.Clamp(bodySpeed * 0.11f, 0.05f, 0.35f) * dt;
                        RubAllAtPoint(bodyPos, 0.21f, wear, skipStroke: null, out _, out _);
                    }
                }
                _prevLocalBodyPos = bodyPos;
                _hasPrevLocalBody = true;
            }

            // 3. ALL remote players running over smeared floors, climbing smeared walls, or rubbing their own smeared faces!
            try
            {
                var rigs = VRRigCache.ActiveRigs;
                if (rigs == null) return;
                VRRig localRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;

                for (int i = 0; i < rigs.Count; i++)
                {
                    VRRig rig = rigs[i];
                    if (rig == null || !rig.gameObject.activeInHierarchy) continue;
                    if (rig.isOfflineVRRig || rig.isMyPlayer || rig == localRig) continue;

                    RigHelper.MappedRigBones b = RigHelper.GetMappedBones(rig);
                    if (b == null) continue;

                    int id = rig.GetInstanceID();
                    if (!_remoteRubTrackers.TryGetValue(id, out RemoteRubTracker tracker))
                    {
                        tracker = new RemoteRubTracker();
                        _remoteRubTrackers[id] = tracker;
                    }

                    Vector3 hl = b.HandL != null ? b.HandL.TransformPoint(RigHelper.GetPalmStainLocalPos(true)) : Vector3.zero;
                    Vector3 hr = b.HandR != null ? b.HandR.TransformPoint(RigHelper.GetPalmStainLocalPos(false)) : Vector3.zero;
                    Vector3 bd = b.BodyPivot != null ? b.BodyPivot.TransformPoint(RigHelper.BodyCenterLocalOffset) : rig.transform.position;

                    if (tracker.HasPrev)
                    {
                        if (b.HandL != null)
                        {
                            float sp = Vector3.Distance(hl, tracker.PrevHandL) / dt;
                            if (sp > 0.14f)
                            {
                                RubAllAtPoint(hl, 0.145f, Mathf.Clamp(sp * 0.28f, 0.08f, 0.72f) * dt, skipStroke: null, out _, out _);
                            }
                        }
                        if (b.HandR != null)
                        {
                            float sp = Vector3.Distance(hr, tracker.PrevHandR) / dt;
                            if (sp > 0.14f)
                            {
                                RubAllAtPoint(hr, 0.145f, Mathf.Clamp(sp * 0.28f, 0.08f, 0.72f) * dt, skipStroke: null, out _, out _);
                            }
                        }
                        float bodySp = Vector3.Distance(bd, tracker.PrevBody) / dt;
                        if (bodySp > 0.45f)
                        {
                            RubAllAtPoint(bd, 0.21f, Mathf.Clamp(bodySp * 0.13f, 0.06f, 0.40f) * dt, skipStroke: null, out _, out _);
                        }
                    }

                    tracker.PrevHandL = hl;
                    tracker.PrevHandR = hr;
                    tracker.PrevBody = bd;
                    tracker.HasPrev = true;
                }
            }
            catch (Exception) { }
        }

        private void UpdateLocalDryHandRub(SmearHandState state, float dt)
        {
            if (state.WasSmearingThisFrame) return;

            bool holding = HandGrabController.Instance != null
                && (state.IsLeft ? HandGrabController.Instance.IsHoldingLeft : HandGrabController.Instance.IsHoldingRight);
            if (holding) return;

            if (HandStainController.Instance != null && HandStainController.Instance.IsHandWetWiping(state.IsLeft))
                return; // Wet-wiping handles 5x faster spit cleaning cleanly!

            Transform handBone = RigHelper.GetLocalHandBone(state.IsLeft);
            if (handBone == null || !state.HasLastPos) return;

            Vector3 palmPos = handBone.TransformPoint(RigHelper.GetPalmStainLocalPos(state.IsLeft));
            float speed = state.LastSpeed;
            if (speed < 0.14f) return;

            float wear = Mathf.Clamp(speed * 0.65f, 0.18f, 1.35f) * dt;
            if (RubAllAtPoint(palmPos, 0.165f, wear, skipStroke: state.ActiveStroke, out float freshRemoved, out Vector3 rubPos))
            {
                // Rubbing/cleaning shit with a bare hand visibly transfers shit right onto your hand!
                if (HandStainController.Instance != null)
                {
                    float cur = state.IsLeft ? HandStainController.Instance.LeftHandStain : HandStainController.Instance.RightHandStain;
                    float gain = Mathf.Max(freshRemoved * 1.45f, 0.34f * dt);
                    if (cur < 0.85f && gain > 0.001f)
                    {
                        HandStainController.Instance.AddLocalHandStain(state.IsLeft, Mathf.Min(0.85f, cur + gain), playSound: false);
                    }
                }

                if (Time.time >= _nextDryRubSoundTime)
                {
                    _nextDryRubSoundTime = Time.time + 0.45f;
                    ModAssets.PlayRandomSoundAt(ModAssets.WetFlopClips, rubPos, 1.05f, 1.25f, 0.25f);
                }
            }
        }

        private static bool RubAllAtPoint(Vector3 pos, float radius, float wearAmount, SmearStroke skipStroke, out float totalFreshRemoved, out Vector3 lastPos)
        {
            totalFreshRemoved = 0f;
            lastPos = pos;
            bool hitAny = false;

            for (int i = SmearStroke.ActiveStrokes.Count - 1; i >= 0; i--)
            {
                SmearStroke s = SmearStroke.ActiveStrokes[i];
                if (s == null || s == skipStroke) continue;
                if (s.ApplyRubAtWorldPoint(pos, radius, wearAmount, bypassCreationGrace: false, emitCleanSplash: false, out float removed, out Vector3 nodePos))
                {
                    totalFreshRemoved += removed;
                    lastPos = nodePos;
                    hitAny = true;
                }
            }

            for (int i = SplatEffect.ActiveSplats.Count - 1; i >= 0; i--)
            {
                SplatEffect sp = SplatEffect.ActiveSplats[i];
                if (sp == null || sp.Cleanliness >= 1f) continue;
                float effR = radius + (sp.PileCount > 1 ? sp.PileRadius * 0.5f : 0f);
                if (sp.DistanceSqToPile(pos) <= effR * effR)
                {
                    sp.ApplyRubWear(wearAmount * 0.65f, pos);
                    totalFreshRemoved += wearAmount * 0.4f;
                    lastPos = sp.PileTopWorldPos;
                    hitAny = true;
                }
            }

            return hitAny;
        }

        private static bool TryFindSurfaceContact(Vector3 wristPos, Vector3 palmPos, Vector3 fingerTipPos, Vector3 palmNormal, out Vector3 hitPoint, out Vector3 hitNormal)
        {
            int mask = BucketManager.GetGroundLayerMask();

            // 1. Wrist straight through palm (pressing palm flat against walls, floors, tables, trees)
            Vector3 wristToPalm = palmPos - wristPos;
            float wpLen = wristToPalm.magnitude;
            if (wpLen > 0.005f && Physics.Raycast(wristPos, wristToPalm / wpLen, out RaycastHit h1, wpLen + 0.105f, mask, QueryTriggerInteraction.Ignore))
            {
                hitPoint = h1.point;
                hitNormal = h1.normal;
                return true;
            }

            // 2. Outward from palm face (wiping palm sideways across a wall or mirror)
            if (Physics.Raycast(palmPos - palmNormal * 0.04f, palmNormal, out RaycastHit h2, 0.135f, mask, QueryTriggerInteraction.Ignore))
            {
                hitPoint = h2.point;
                hitNormal = h2.normal;
                return true;
            }

            // 3. Downward from palm & fingertips (smearing along floors, ramps, tree branches)
            if (Physics.Raycast(palmPos + Vector3.up * 0.04f, Vector3.down, out RaycastHit h3, 0.145f, mask, QueryTriggerInteraction.Ignore))
            {
                hitPoint = h3.point;
                hitNormal = h3.normal;
                return true;
            }

            if (Physics.Raycast(fingerTipPos - palmNormal * 0.03f, palmNormal, out RaycastHit h4, 0.115f, mask, QueryTriggerInteraction.Ignore))
            {
                hitPoint = h4.point;
                hitNormal = h4.normal;
                return true;
            }

            hitPoint = Vector3.zero;
            hitNormal = Vector3.up;
            return false;
        }
    }
}
