using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShitBucketMod
{
    /// <summary>
    /// Smart VR & desktop licking system (zero first-person tongue):
    /// - You ACTUALLY have to put dirty hands/turds right to your mouth (~13cm), in front of your face,
    ///   with your dirty palm turned toward your mouth (rubbing your hand across your mouth cleans faster!).
    /// - For wall/floor/player stains, your mouth must be genuinely close (~17cm default), facing the stain,
    ///   and on the front side of the surface (walking past a stain or turning away never accidentally licks it!).
    /// </summary>
    public class LickController : MonoBehaviour
    {
        public static LickController Instance { get; private set; }
        public static int TotalStainsLicked { get; set; }
        public static int TotalHandsLickedClean { get; set; }

        public bool IsLocalLickingNow { get; private set; }
        public string LocalLickTargetLabel { get; private set; } = "";

        private float _localSlurpCooldown;
        private bool _wasLocalLicking;
        private Vector3 _prevLickedHandPos;
        private bool _hadPrevLickedHand;
        private Vector3 _prevHeadPos;
        private Vector3 _prevHeadFwd;
        private bool _hasPrevHead;
        private readonly Dictionary<int, float> _remoteSlurpCooldowns = new Dictionary<int, float>();

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (!Plugin.IsModActiveNow)
            {
                IsLocalLickingNow = false;
                LocalLickTargetLabel = "";
                _hadPrevLickedHand = false;
                return;
            }

            float dt = Time.deltaTime;
            if (_localSlurpCooldown > 0f) _localSlurpCooldown -= dt;

            UpdateLocalLicking(dt);
            UpdateRemotePlayerLicking(dt);
        }

        private void UpdateLocalLicking(float dt)
        {
            bool wasLickingBefore = _wasLocalLicking;
            IsLocalLickingNow = false;
            LocalLickTargetLabel = "";

            if (!TryGetLocalMouthPose(out Vector3 headPos, out Vector3 mouthPos, out Vector3 headFwd))
            {
                _wasLocalLicking = false;
                return;
            }

            // Head-motion licking boost: moving/bobbing your face while licking a wall or player licks 2x faster!
            float headMotionBoost = 1f;
            if (_hasPrevHead && dt > 0.0005f)
            {
                float headLin = Vector3.Distance(headPos, _prevHeadPos) / dt;
                float headAng = Vector3.Angle(headFwd, _prevHeadFwd) / dt;
                headMotionBoost = Mathf.Clamp(0.90f + headLin * 1.4f + headAng * 0.012f, 0.90f, 2.2f);
            }
            _prevHeadPos = headPos;
            _prevHeadFwd = headFwd;
            _hasPrevHead = true;

            float lickRadius = ModConfig.LickRadius != null ? ModConfig.LickRadius.Value : 0.21f;
            float lickRate = ModConfig.LickSpeed != null ? ModConfig.LickSpeed.Value : 0.55f;

            Keyboard kb = Keyboard.current;
            bool desktopLickHeld = kb != null && kb.lKey.isPressed;

            // 1. Priority: lick dirty hands when brought to your mouth (palm, fingers, OR fingertips — rubbing across mouth cleans 2.5x faster!)
            if (HandStainController.Instance != null)
            {
                float motionBoost = 1f;
                if (_hadPrevLickedHand)
                {
                    Vector3 curL = RigHelper.GetLocalPalmWorldPos(true);
                    Vector3 curR = RigHelper.GetLocalPalmWorldPos(false);
                    Vector3 closer = (curL - mouthPos).sqrMagnitude < (curR - mouthPos).sqrMagnitude ? curL : curR;
                    float rubSpeed = Vector3.Distance(closer, _prevLickedHandPos) / Mathf.Max(0.001f, dt);
                    motionBoost = Mathf.Clamp(0.95f + rubSpeed * 2.2f, 0.95f, 2.6f);
                }

                if (HandStainController.Instance.TryLickLocalHands(headPos, headFwd, mouthPos, lickRate * dt * 1.15f * motionBoost, desktopForce: false, out Vector3 handPos, out bool wasLeft, out bool handClean))
                {
                    IsLocalLickingNow = true;
                    _wasLocalLicking = true;
                    LocalLickTargetLabel = wasLeft ? "Left Hand" : "Right Hand";
                    _prevLickedHandPos = handPos;
                    _hadPrevLickedHand = true;

                    if (handClean)
                    {
                        TotalHandsLickedClean++;
                        ModAssets.PlayRandomSoundAt(ModAssets.CleanWipeClips, handPos, 0.95f, 1.12f, 0.85f);
                        if (GorillaTagger.Instance != null) GorillaTagger.Instance.StartVibration(wasLeft, 0.28f, 0.08f);
                    }
                    else
                    {
                        PlayLocalLickFeedback(handPos, wasLeft, onlyOneHand: true, immediate: !wasLickingBefore);
                    }
                    return;
                }
            }
            _hadPrevLickedHand = false;

            // 2. Lick held turd when brought right to your lips (<= 13.5cm & in front of face)
            if (HandGrabController.Instance != null && HandGrabController.Instance.TryLickHeldShit(headPos, headFwd, mouthPos, lickRate * dt * 1.25f))
            {
                IsLocalLickingNow = true;
                _wasLocalLicking = true;
                LocalLickTargetLabel = "Held Shit";
                PlayLocalLickFeedback(mouthPos, false, onlyOneHand: false, immediate: !wasLickingBefore);
                return;
            }

            // 3. Lick nearby wall/floor/player stains ONLY when your mouth is genuinely close & facing the stain!
            SplatEffect target = FindLickableStainAtMouth(headPos, headFwd, mouthPos, lickRadius);

            // 4. Desktop L key fallback: lick aimed stain/smear/player-face within 2.8m OR lick your own dirty hands
            if (target == null && desktopLickHeld)
            {
                target = FindLookedAtStain(mouthPos, headFwd, 2.8f);
                if (target == null && TryLickLookedAtSmearStroke(mouthPos, headFwd, 2.8f, lickRate * dt * 1.5f, out Vector3 aimedSmearPos, out bool aimedPlayer))
                {
                    IsLocalLickingNow = true;
                    _wasLocalLicking = true;
                    LocalLickTargetLabel = aimedPlayer ? "Player Smear" : "Smear";
                    PlayLocalLickFeedback(aimedSmearPos, false, onlyOneHand: false, immediate: !wasLickingBefore);
                    return;
                }
                if (target == null && HandStainController.Instance != null
                    && HandStainController.Instance.TryLickLocalHands(headPos, headFwd, mouthPos, lickRate * dt * 1.25f, desktopForce: true, out Vector3 dHandPos, out bool dLeft, out bool dClean))
                {
                    IsLocalLickingNow = true;
                    _wasLocalLicking = true;
                    LocalLickTargetLabel = dLeft ? "Left Hand" : "Right Hand";
                    if (dClean)
                    {
                        TotalHandsLickedClean++;
                        ModAssets.PlayRandomSoundAt(ModAssets.CleanWipeClips, dHandPos, 0.95f, 1.12f, 0.85f);
                    }
                    else
                    {
                        PlayLocalLickFeedback(dHandPos, dLeft, onlyOneHand: true, immediate: !wasLickingBefore);
                    }
                    return;
                }
            }

            if (target != null)
            {
                IsLocalLickingNow = true;
                _wasLocalLicking = true;
                LocalLickTargetLabel = target.IsPlayerStain ? "Player Stain" : (target.PileCount > 1 ? "Shit Pile" : "Surface Stain");
                target.ApplyLick(lickRate * dt * headMotionBoost, mouthPos, fromNetwork: false);
                PlayLocalLickFeedback(target.PileTopWorldPos, false, onlyOneHand: false, immediate: !wasLickingBefore);
                return;
            }

            // 4b. Lick continuous lit 3D SmearStrokes directly with your mouth when close & facing the smear!
            if (TryLickNearbySmearStroke(headPos, headFwd, mouthPos, lickRadius, lickRate * dt * 1.55f * headMotionBoost, ignoreAttachedToRig: null, out Vector3 smearedPos, out bool wasPlayerSmear))
            {
                IsLocalLickingNow = true;
                _wasLocalLicking = true;
                LocalLickTargetLabel = wasPlayerSmear ? "Player Smear" : "Smear";
                PlayLocalLickFeedback(smearedPos, false, onlyOneHand: false, immediate: !wasLickingBefore);
                return;
            }

            // Clean hands are NOT lickable — only dirty hands (step 1) or held shit (step 2) can be licked!
            _wasLocalLicking = false;
        }

        private void PlayLocalLickFeedback(Vector3 pos, bool specificLeft, bool onlyOneHand, bool immediate = false)
        {
            if (!immediate && _localSlurpCooldown > 0f) return;
            _localSlurpCooldown = 0.42f;

            ModAssets.PlayRandomSoundAt(ModAssets.LickClips, pos, 0.90f, 1.14f, 0.85f);
            if (GorillaTagger.Instance != null)
            {
                if (onlyOneHand)
                {
                    GorillaTagger.Instance.StartVibration(specificLeft, 0.16f, 0.055f);
                }
                else
                {
                    GorillaTagger.Instance.StartVibration(true, 0.10f, 0.045f);
                    GorillaTagger.Instance.StartVibration(false, 0.10f, 0.045f);
                }
            }
        }

        private void UpdateRemotePlayerLicking(float dt)
        {
            if (ModConfig.AllowRemotePlayersToLick == null || !ModConfig.AllowRemotePlayersToLick.Value) return;
            if (SplatEffect.ActiveSplats.Count == 0 && SmearStroke.ActiveStrokes.Count == 0) return;

            float lickRadius = Mathf.Min(0.22f, (ModConfig.LickRadius != null ? ModConfig.LickRadius.Value : 0.17f) + 0.03f);
            float lickRate = ModConfig.LickSpeed != null ? ModConfig.LickSpeed.Value : 0.55f;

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

                    Transform headTf = RigHelper.GetRigBoneForZone(rig, PlayerStainZone.Head);
                    Vector3 headPos = headTf != null ? headTf.TransformPoint(RigHelper.HeadCenterLocalOffset) : rig.transform.position;
                    Vector3 headFwd = headTf != null ? headTf.forward : rig.transform.forward;
                    Vector3 mouthPos = rig.GetMouthPosition();

                    SplatEffect stain = FindLickableStainAtMouth(headPos, headFwd, mouthPos, lickRadius, ignoreAttachedToRig: rig);
                    bool lickedSomething = false;
                    if (stain != null)
                    {
                        stain.ApplyLick(lickRate * dt, mouthPos, fromNetwork: true);
                        lickedSomething = true;
                    }
                    else if (TryLickNearbySmearStroke(headPos, headFwd, mouthPos, lickRadius, lickRate * dt * 1.35f, ignoreAttachedToRig: rig, out _, out _))
                    {
                        lickedSomething = true;
                    }
                    if (!lickedSomething) continue;

                    int rigId = rig.GetInstanceID();
                    if (!_remoteSlurpCooldowns.TryGetValue(rigId, out float nextTime) || Time.time >= nextTime)
                    {
                        _remoteSlurpCooldowns[rigId] = Time.time + 0.56f;
                        ModAssets.PlayRandomSoundAt(ModAssets.LickClips, mouthPos, 0.88f, 1.16f, 0.70f);
                    }
                }
            }
            catch (Exception) { }
        }

        public void TriggerDesktopQuickLick()
        {
            if (!Plugin.IsModActiveNow) return;
            if (!TryGetLocalMouthPose(out Vector3 headPos, out Vector3 mouthPos, out Vector3 headFwd)) return;

            if (HandStainController.Instance != null
                && HandStainController.Instance.TryLickLocalHands(headPos, headFwd, mouthPos, 0.38f, desktopForce: true, out Vector3 handPos, out _, out bool cleaned))
            {
                if (cleaned)
                {
                    TotalHandsLickedClean++;
                    ModAssets.PlayRandomSoundAt(ModAssets.CleanWipeClips, handPos, 0.95f, 1.12f, 0.78f);
                }
                else
                {
                    ModAssets.PlayRandomSoundAt(ModAssets.LickClips, handPos, 0.90f, 1.14f, 0.88f);
                }
                return;
            }

            SplatEffect target = FindLookedAtStain(mouthPos, headFwd, 3.8f);
            if (target != null)
            {
                target.ApplyLick(0.38f, mouthPos, fromNetwork: false);
                ModAssets.PlayRandomSoundAt(ModAssets.LickClips, target.transform.position, 0.90f, 1.14f, 0.88f);
                return;
            }

            if (TryLickLookedAtSmearStroke(mouthPos, headFwd, 3.8f, 0.55f, out Vector3 smearPos, out _))
            {
                ModAssets.PlayRandomSoundAt(ModAssets.LickClips, smearPos, 0.90f, 1.14f, 0.88f);
            }
        }

        private static bool TryLickLookedAtSmearStroke(Vector3 origin, Vector3 forward, float maxDist, float cleanAmount, out Vector3 hitPos, out bool isPlayerSmear)
        {
            hitPos = Vector3.zero;
            isPlayerSmear = false;
            if (SmearStroke.ActiveStrokes.Count == 0) return false;

            // Sample along look ray to find the closest smear ribbon node we're aiming at
            SmearStroke bestStroke = null;
            Vector3 bestNode = Vector3.zero;
            float bestDist = float.MaxValue;

            for (float d = 0.25f; d <= maxDist; d += 0.25f)
            {
                Vector3 probe = origin + forward * d;
                for (int i = 0; i < SmearStroke.ActiveStrokes.Count; i++)
                {
                    SmearStroke s = SmearStroke.ActiveStrokes[i];
                    if (s == null) continue;
                    if (s.TryFindClosestVisibleNode(probe, 0.32f, out Vector3 nodePos, out _, out _))
                    {
                        float trueDist = Vector3.Distance(origin, nodePos);
                        if (trueDist < bestDist)
                        {
                            bestDist = trueDist;
                            bestStroke = s;
                            bestNode = nodePos;
                        }
                    }
                }
                if (bestStroke != null) break;
            }

            if (bestStroke == null) return false;
            isPlayerSmear = bestStroke.IsPlayerSmear;
            hitPos = bestNode;
            bestStroke.ApplyRubAtWorldPoint(bestNode, 0.24f, cleanAmount, bypassCreationGrace: true, emitCleanSplash: true, out _, out _);
            return true;
        }

        private static bool TryLickNearbySmearStroke(
            Vector3 headPos,
            Vector3 headFwd,
            Vector3 mouthPos,
            float maxRadius,
            float cleanAmount,
            VRRig ignoreAttachedToRig,
            out Vector3 lickedPos,
            out bool isPlayerSmear)
        {
            lickedPos = Vector3.zero;
            isPlayerSmear = false;
            if (SmearStroke.ActiveStrokes.Count == 0) return false;

            SmearStroke best = null;
            Vector3 bestNodePos = Vector3.zero;
            float bestDistSq = maxRadius * maxRadius;

            for (int i = 0; i < SmearStroke.ActiveStrokes.Count; i++)
            {
                SmearStroke s = SmearStroke.ActiveStrokes[i];
                if (s == null) continue;
                if (ignoreAttachedToRig != null && s.AttachedBone != null && s.AttachedBone.IsChildOf(ignoreAttachedToRig.transform))
                    continue;

                if (!s.TryFindClosestVisibleNode(mouthPos, maxRadius, out Vector3 nodePos, out Vector3 nodeNorm, out float dSq))
                    continue;
                if (dSq >= bestDistSq) continue;

                // Must actually face the smear & be on its front side
                Vector3 headToNode = (nodePos - headPos).normalized;
                if (Vector3.Dot(headFwd, headToNode) < 0.50f) continue;

                if (nodeNorm.sqrMagnitude > 0.01f && dSq > 0.0004f)
                {
                    Vector3 nodeToMouth = (mouthPos - nodePos) / Mathf.Sqrt(dSq);
                    if (Vector3.Dot(nodeNorm, nodeToMouth) < -0.15f) continue;
                }

                bestDistSq = dSq;
                best = s;
                bestNodePos = nodePos;
            }

            if (best == null) return false;

            isPlayerSmear = best.IsPlayerSmear;
            lickedPos = bestNodePos;
            best.ApplyRubAtWorldPoint(bestNodePos, maxRadius * 1.15f, cleanAmount, bypassCreationGrace: true, emitCleanSplash: true, out _, out _);
            return true;
        }

        private static SplatEffect FindLickableStainAtMouth(Vector3 headPos, Vector3 headFwd, Vector3 mouthPos, float maxRadius, VRRig ignoreAttachedToRig = null)
        {
            SplatEffect best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < SplatEffect.ActiveSplats.Count; i++)
            {
                SplatEffect s = SplatEffect.ActiveSplats[i];
                if (s == null || s.Cleanliness >= 1f) continue;

                if (ignoreAttachedToRig != null && s.AttachedRigBone != null && s.AttachedRigBone.IsChildOf(ignoreAttachedToRig.transform))
                {
                    continue;
                }

                Vector3 stainPos = s.PileCount > 1 ? s.PileTopWorldPos : s.transform.position;
                Vector3 mouthToStain = stainPos - mouthPos;
                float dSq = s.PileCount > 1 ? s.DistanceSqToPile(mouthPos) : mouthToStain.sqrMagnitude;
                float effMaxR = maxRadius + (s.PileCount > 1 ? s.PileRadius * 0.5f : 0f);
                if (dSq > effMaxR * effMaxR || dSq > bestDistSq) continue;

                // 1. Face must actually be looking/pointing toward the stain (not walking past with back/side turned!)
                Vector3 headToStain = (stainPos - headPos).normalized;
                if (Vector3.Dot(headFwd, headToStain) < 0.52f) continue;

                // 2. Mouth must be on the front side of the stain surface (can't lick through the back of a wall)
                Vector3 stainNormal = s.SurfaceNormalWorld;
                float mLenSq = mouthToStain.sqrMagnitude;
                if (stainNormal.sqrMagnitude > 0.01f && mLenSq > 0.0004f)
                {
                    Vector3 stainToMouth = -mouthToStain / Mathf.Sqrt(mLenSq);
                    if (Vector3.Dot(stainNormal, stainToMouth) < -0.15f) continue;
                }

                bestDistSq = dSq;
                best = s;
            }
            return best;
        }

        private static SplatEffect FindLookedAtStain(Vector3 origin, Vector3 forward, float maxDist)
        {
            SplatEffect best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < SplatEffect.ActiveSplats.Count; i++)
            {
                SplatEffect s = SplatEffect.ActiveSplats[i];
                if (s == null || s.Cleanliness >= 1f) continue;

                Vector3 to = s.transform.position - origin;
                float dist = to.magnitude;
                if (dist > maxDist || dist < 0.01f) continue;

                float dot = Vector3.Dot(forward, to / dist);
                if (dot < 0.78f) continue;

                float score = dist * (1.25f - dot);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            return best;
        }

        private static bool TryGetLocalMouthPose(out Vector3 headPos, out Vector3 mouthPos, out Vector3 fwd)
        {
            Transform headTf = null;
            if (GorillaTagger.Instance != null && GorillaTagger.Instance.headCollider != null)
            {
                headTf = GorillaTagger.Instance.headCollider.transform;
            }
            else if (Camera.main != null)
            {
                headTf = Camera.main.transform;
            }

            if (headTf == null)
            {
                headPos = Vector3.zero;
                mouthPos = Vector3.zero;
                fwd = Vector3.forward;
                return false;
            }

            headPos = headTf.position;
            fwd = headTf.forward;
            // Exact VR lips/mouth position right below the headset lenses
            mouthPos = headPos + fwd * 0.115f - headTf.up * 0.085f;
            return true;
        }
    }
}
