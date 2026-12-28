using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Pure TEXTURE-ON-HAND shit coating (ZERO separate blob/pad models, ZERO X-ray ghosting!):
    /// - Clones ONLY the actual Gorilla hand polygons from the currently active Gorilla SkinnedMeshRenderer
    ///   (`gorilla_new`, `gorilla_nhd`, or `gorilla_skl`) at an exact scale-proof +1.2mm offset.
    /// - Uses Gorilla Tag's own `GorillaTag/UberShader` alpha-cutout recipe (`_USE_TEXTURE` + `_ALPHATEST_ON`,
    ///   `Cull Back`, `ZWrite On`, real Gorilla Tag lighting & shadows!) so your REAL gorilla hand fur shows
    ///   through cleanly everywhere uncoated, and the shit literally looks painted directly onto the hand skin!
    /// - Dynamically adjusts `_Cutoff` as shit runs out or gets licked off, progressively breaking the coating
    ///   from full messy palm/fingers -> patchy streaks -> tiny fingertip smudges!
    /// </summary>
    public class HandStainController : MonoBehaviour
    {
        public static HandStainController Instance { get; private set; }

        private class HandTextureShell
        {
            public GameObject Root;
            public SkinnedMeshRenderer Renderer;
            public SkinnedMeshRenderer SourceSkin;
            public Mesh ClonedHandMesh;
            public Material InstanceMat;

            public void SetLevel(float level, bool active)
            {
                if (Renderer == null || InstanceMat == null) return;
                bool show = active && level > 0.015f;
                if (Renderer.enabled != show) Renderer.enabled = show;
                if (!show) return;

                // Raise _Cutoff from 0.14 (heavily slathered palm, fingers, knuckles & back) up to 0.84 (fingertip smudges) as level drops!
                float cutoff = Mathf.Lerp(0.84f, 0.14f, Mathf.Clamp01(level));
                if (InstanceMat.HasProperty("_Cutoff")) InstanceMat.SetFloat("_Cutoff", cutoff);
            }

            public void Destroy()
            {
                if (ClonedHandMesh != null) UnityEngine.Object.Destroy(ClonedHandMesh);
                if (InstanceMat != null) UnityEngine.Object.Destroy(InstanceMat);
                if (Root != null) UnityEngine.Object.Destroy(Root);
            }
        }

        private class HandStainVisual
        {
            public float Level;    // 0 = clean, 1 = heavily covered
            public float Wetness;  // 0 = dry, 1 = freshly licked spit-wet hand
            public float LastSentLevel = -1f;
            public float NextSendTime;
            public float DripTimer;
            public float WetDripTimer;
            public float TouchCooldown;
            public float WipeSoundCooldown;
            public float WipeHapticCooldown;
            public bool NotifiedFullWet;
            public Vector3 PrevPalmPos;
            public bool HasPrevPalmPos;

            public HandTextureShell Shell;
            public float LastRebuildTryTime = -10f;
        }

        private readonly HandStainVisual _localLeft = new HandStainVisual();
        private readonly HandStainVisual _localRight = new HandStainVisual();
        private readonly Dictionary<long, HandStainVisual> _remoteHands = new Dictionary<long, HandStainVisual>();

        public float LeftHandStain => _localLeft.Level;
        public float RightHandStain => _localRight.Level;
        public float LeftHandWetness => _localLeft.Wetness;
        public float RightHandWetness => _localRight.Wetness;
        public bool IsLocalWetWipingNow { get; private set; }
        public string WetWipeTargetLabel { get; private set; } = "";

        public bool IsHandWetWiping(bool isLeft)
        {
            HandStainVisual slot = isLeft ? _localLeft : _localRight;
            bool holding = HandGrabController.Instance != null
                && (isLeft ? HandGrabController.Instance.IsHoldingLeft : HandGrabController.Instance.IsHoldingRight);
            return !holding && slot.Wetness > 0.05f && slot.Level < 0.78f;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            IsLocalWetWipingNow = false;
            WetWipeTargetLabel = "";

            if (!Plugin.IsModActiveNow)
            {
                SetVisualActive(_localLeft, false);
                SetVisualActive(_localRight, false);
                return;
            }

            float dt = Time.deltaTime;
            UpdateLocalHand(_localLeft, isLeft: true, dt);
            UpdateLocalHand(_localRight, isLeft: false, dt);
        }

        private void UpdateLocalHand(HandStainVisual slot, bool isLeft, float dt)
        {
            VRRig localRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;
            RigHelper.MappedRigBones bones = localRig != null ? RigHelper.GetMappedBones(localRig) : RigHelper.GetLocalMappedBones();
            Transform handBone = bones != null ? (isLeft ? bones.HandL : bones.HandR) : RigHelper.GetLocalHandBone(isLeft);
            if (handBone == null) return;

            Vector3 palmWorldPos = handBone.TransformPoint(RigHelper.GetPalmStainLocalPos(isLeft));
            Vector3 fingerTipWorldPos = handBone.TransformPoint(new Vector3(isLeft ? -0.028f : 0.028f, 0.120f, 0.004f));

            float handSpeed = 0f;
            if (slot.HasPrevPalmPos && dt > 0.0005f)
            {
                handSpeed = Vector3.Distance(palmWorldPos, slot.PrevPalmPos) / dt;
            }
            slot.PrevPalmPos = palmWorldPos;
            slot.HasPrevPalmPos = true;

            if (slot.TouchCooldown > 0f) slot.TouchCooldown -= dt;
            if (slot.WipeSoundCooldown > 0f) slot.WipeSoundCooldown -= dt;
            if (slot.WipeHapticCooldown > 0f) slot.WipeHapticCooldown -= dt;

            // Evaporate spit wetness naturally (~7.4s idle instead of lasting forever!)
            if (slot.Wetness > 0f)
            {
                slot.Wetness = Mathf.Max(0f, slot.Wetness - 0.135f * dt);
                if (slot.Wetness <= 0.18f) slot.NotifiedFullWet = false;
            }

            bool isHolding = HandGrabController.Instance != null
                && (isLeft ? HandGrabController.Instance.IsHoldingLeft : HandGrabController.Instance.IsHoldingRight);
            bool wetWiping = !isHolding && slot.Wetness > 0.05f && slot.Level < 0.78f;

            if (wetWiping && slot.Wetness > 0.20f)
            {
                slot.WetDripTimer -= dt;
                if (slot.WetDripTimer <= 0f)
                {
                    slot.WetDripTimer = UnityEngine.Random.Range(0.55f, 1.15f);
                    FxPool.EmitLickSplash(fingerTipWorldPos, Vector3.down);
                }
            }

            // 1. SPIT-WET HAND FLOOR / WALL / PLAYER STAIN & SMEAR WIPING!
            if (wetWiping && (SplatEffect.ActiveSplats.Count > 0 || SmearStroke.ActiveStrokes.Count > 0))
            {
                float lickRate = ModConfig.LickSpeed != null ? ModConfig.LickSpeed.Value : 0.55f;
                float motionBoost = Mathf.Clamp(0.85f + handSpeed * 1.65f, 0.85f, 2.5f);
                float cleanStep = lickRate * dt * 1.55f * motionBoost;
                bool wipedAnything = false;
                bool finishedAny = false;
                string wipeLabel = "Wiping Floor/Wall";

                for (int i = SmearStroke.ActiveStrokes.Count - 1; i >= 0; i--)
                {
                    SmearStroke st = SmearStroke.ActiveStrokes[i];
                    if (st == null) continue;
                    bool hitP = st.ApplyRubAtWorldPoint(palmWorldPos, 0.21f, cleanStep * 1.55f, bypassCreationGrace: true, emitCleanSplash: true, out _, out _);
                    bool hitT = st != null && st.ApplyRubAtWorldPoint(fingerTipWorldPos, 0.19f, cleanStep * 1.45f, bypassCreationGrace: true, emitCleanSplash: !hitP, out _, out _);
                    if (hitP || hitT)
                    {
                        wipedAnything = true;
                        wipeLabel = st != null && st.IsPlayerSmear ? "Wiping Player Face" : "Wiping Smear";
                    }
                }

                SplatEffect target = FindWipeableStainNearHand(palmWorldPos, fingerTipWorldPos, 0.195f);
                if (target != null)
                {
                    finishedAny = target.ApplyLick(cleanStep, palmWorldPos, fromNetwork: false);
                    wipedAnything = true;
                    wipeLabel = target.IsPlayerStain ? "Wiping Player Stain" : "Wiping Floor/Wall";
                }

                if (wipedAnything)
                {
                    // Spit wears off quickly while scrubbing (~2.1s per lick) AND the wiped shit transfers straight onto your hand!
                    slot.Wetness = Mathf.Max(0f, slot.Wetness - 0.46f * dt);
                    float dirtGain = (0.44f * dt * motionBoost) + (finishedAny ? 0.16f : 0f);
                    slot.Level = Mathf.Min(0.88f, slot.Level + dirtGain);
                    slot.TouchCooldown = 0.35f;
                    if (slot.Level >= 0.78f)
                    {
                        slot.Wetness = 0f;
                        slot.NotifiedFullWet = false;
                    }

                    IsLocalWetWipingNow = true;
                    WetWipeTargetLabel = wipeLabel;

                    if (!finishedAny && slot.WipeSoundCooldown <= 0f)
                    {
                        slot.WipeSoundCooldown = 0.34f;
                        ModAssets.PlayRandomSoundAt(ModAssets.LickClips, palmWorldPos, 0.96f, 1.20f, 0.60f);
                    }
                    if (slot.WipeHapticCooldown <= 0f && GorillaTagger.Instance != null)
                    {
                        slot.WipeHapticCooldown = 0.06f;
                        float hap = Mathf.Clamp(0.11f + handSpeed * 0.08f, 0.11f, 0.24f);
                        GorillaTagger.Instance.StartVibration(isLeft, hap, 0.045f);
                    }
                }
            }

            // 2. Touching a bucket shit pile or existing stain smears shit onto that hand!
            if (slot.TouchCooldown <= 0f)
            {
                bool touchedBucket = false;

                if (BucketManager.Instance != null)
                {
                    var buckets = BucketManager.Instance.Buckets;
                    for (int i = 0; i < buckets.Count; i++)
                    {
                        ShitBucket b = buckets[i];
                        if (b != null && b.gameObject.activeInHierarchy && b.IsHandTouchingShitPile(palmWorldPos))
                        {
                            touchedBucket = true;
                            AddLocalHandStain(isLeft, 0.94f, playSound: slot.Level < 0.5f);
                            break;
                        }
                    }
                }

                if (!touchedBucket && !wetWiping && SplatEffect.ActiveSplats.Count > 0)
                {
                    for (int i = 0; i < SplatEffect.ActiveSplats.Count; i++)
                    {
                        SplatEffect s = SplatEffect.ActiveSplats[i];
                        if (s == null || s.Cleanliness >= 0.80f || s.IsSmear) continue;
                        float r = 0.11f + (s.PileCount > 1 ? s.PileRadius * 0.45f : 0f);
                        if (s.DistanceSqToPile(palmWorldPos) <= r * r)
                        {
                            AddLocalHandStain(isLeft, 0.72f, playSound: slot.Level < 0.45f);
                            break;
                        }
                    }
                }
            }

            UpdateVisualAttachment(slot, localRig, isLeft);

            if (slot.Level > 0.42f)
            {
                slot.DripTimer -= dt;
                if (slot.DripTimer <= 0f)
                {
                    slot.DripTimer = UnityEngine.Random.Range(1.4f, 2.8f);
                    FxPool.EmitDrip(palmWorldPos, 0.48f);
                }
            }

            if (Time.time >= slot.NextSendTime && Mathf.Abs(slot.Level - slot.LastSentLevel) >= 0.14f)
            {
                slot.LastSentLevel = slot.Level;
                slot.NextSendTime = Time.time + 0.35f;
                if (NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastHandStain(isLeft, slot.Level);
                }
            }
        }

        private static SplatEffect FindWipeableStainNearHand(Vector3 palmPos, Vector3 fingerTipPos, float radius)
        {
            SplatEffect best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < SplatEffect.ActiveSplats.Count; i++)
            {
                SplatEffect s = SplatEffect.ActiveSplats[i];
                if (s == null || s.Cleanliness >= 1f) continue;

                float dSqPalm = s.DistanceSqToPile(palmPos);
                float dSqTip = s.DistanceSqToPile(fingerTipPos);
                float dSq = dSqPalm < dSqTip ? dSqPalm : dSqTip;
                float effR = radius + (s.PileCount > 1 ? s.PileRadius * 0.55f : 0f);
                if (dSq < effR * effR && dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = s;
                }
            }
            return best;
        }

        public void AddLocalHandStain(bool isLeft, float amount, bool playSound = false)
        {
            HandStainVisual slot = isLeft ? _localLeft : _localRight;
            float prev = slot.Level;
            slot.Level = Mathf.Clamp01(Mathf.Max(slot.Level, amount));
            if (slot.Level > 0.28f)
            {
                slot.Wetness = 0f;
                slot.NotifiedFullWet = false;
            }
            slot.TouchCooldown = 0.40f;

            VRRig localRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;
            UpdateVisualAttachment(slot, localRig, isLeft);

            Transform handBone = RigHelper.GetLocalHandBone(isLeft);
            if (handBone != null && playSound && slot.Level > prev + 0.1f)
            {
                Vector3 palmPos = handBone.TransformPoint(RigHelper.GetPalmStainLocalPos(isLeft));
                ModAssets.PlayRandomSoundAt(ModAssets.WetFlopClips, palmPos, 1.02f, 1.22f, 0.48f);
                if (GorillaTagger.Instance != null)
                {
                    GorillaTagger.Instance.StartVibration(isLeft, 0.18f, 0.05f);
                }
            }
        }

        public void ConsumeStainFromSmear(bool isLeft, float amount)
        {
            HandStainVisual slot = isLeft ? _localLeft : _localRight;
            if (slot.Level <= 0.14f) return;
            slot.Level = Mathf.Max(0.14f, slot.Level - amount);
        }

        public bool TryLickLocalHands(
            Vector3 headPos,
            Vector3 headFwd,
            Vector3 mouthPos,
            float cleanAmount,
            bool desktopForce,
            out Vector3 lickedHandPos,
            out bool lickedLeft,
            out bool finishedClean)
        {
            lickedHandPos = Vector3.zero;
            lickedLeft = false;
            finishedClean = false;

            if (TryLickSingleHand(_localLeft, isLeft: true, headPos, headFwd, mouthPos, cleanAmount, desktopForce, out lickedHandPos, out finishedClean))
            {
                lickedLeft = true;
                return true;
            }
            if (TryLickSingleHand(_localRight, isLeft: false, headPos, headFwd, mouthPos, cleanAmount, desktopForce, out lickedHandPos, out finishedClean))
            {
                lickedLeft = false;
                return true;
            }
            return false;
        }

        public bool TryLickCleanHandToWet(
            Vector3 headPos,
            Vector3 headFwd,
            Vector3 mouthPos,
            float wetAmount,
            bool desktopForce,
            out Vector3 handPos,
            out bool wasLeft,
            out bool justBecameReady)
        {
            handPos = Vector3.zero;
            wasLeft = false;
            justBecameReady = false;

            if (TryWetSingleCleanHand(_localLeft, isLeft: true, headPos, headFwd, mouthPos, wetAmount, desktopForce, out handPos, out justBecameReady))
            {
                wasLeft = true;
                return true;
            }
            if (TryWetSingleCleanHand(_localRight, isLeft: false, headPos, headFwd, mouthPos, wetAmount, desktopForce, out handPos, out justBecameReady))
            {
                wasLeft = false;
                return true;
            }
            return false;
        }

        private bool TryWetSingleCleanHand(
            HandStainVisual slot,
            bool isLeft,
            Vector3 headPos,
            Vector3 headFwd,
            Vector3 mouthPos,
            float wetAmount,
            bool desktopForce,
            out Vector3 handPos,
            out bool justBecameReady)
        {
            handPos = Vector3.zero;
            justBecameReady = false;
            if (slot.Level > 0.08f) return false;
            if (HandGrabController.Instance != null && (isLeft ? HandGrabController.Instance.IsHoldingLeft : HandGrabController.Instance.IsHoldingRight))
                return false;
            if (slot.Wetness >= 0.99f) return false;

            Transform handBone = RigHelper.GetLocalHandBone(isLeft);
            if (handBone == null) return false;

            if (!desktopForce && !IsHandAtMouth(handBone, isLeft, headPos, headFwd, mouthPos, maxDist: 0.155f, out handPos))
            {
                return false;
            }
            if (desktopForce)
            {
                handPos = handBone.TransformPoint(RigHelper.GetPalmStainLocalPos(isLeft));
            }

            float prev = slot.Wetness;
            slot.Wetness = Mathf.Clamp01(slot.Wetness + wetAmount);
            if (!slot.NotifiedFullWet && prev < 0.72f && slot.Wetness >= 0.72f)
            {
                slot.NotifiedFullWet = true;
                justBecameReady = true;
            }

            FxPool.EmitLickSplash(handPos, (mouthPos - handPos).normalized);
            return true;
        }

        private bool TryLickSingleHand(
            HandStainVisual slot,
            bool isLeft,
            Vector3 headPos,
            Vector3 headFwd,
            Vector3 mouthPos,
            float cleanAmount,
            bool desktopForce,
            out Vector3 handPos,
            out bool finishedClean)
        {
            handPos = Vector3.zero;
            finishedClean = false;
            if (slot.Level <= 0.01f) return false;

            Transform handBone = RigHelper.GetLocalHandBone(isLeft);
            if (handBone == null) return false;

            if (!desktopForce && !IsHandAtMouth(handBone, isLeft, headPos, headFwd, mouthPos, maxDist: 0.155f, out handPos))
            {
                return false;
            }
            if (desktopForce)
            {
                handPos = handBone.TransformPoint(RigHelper.GetPalmStainLocalPos(isLeft));
            }

            slot.Level = Mathf.Clamp01(slot.Level - cleanAmount);
            VRRig localRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;
            UpdateVisualAttachment(slot, localRig, isLeft);
            FxPool.EmitLickSplash(handPos, (mouthPos - handPos).normalized);

            if (slot.Level <= 0.01f)
            {
                slot.Level = 0f;
                slot.Wetness = 0.80f;
                slot.NotifiedFullWet = true;
                slot.LastSentLevel = 0f;
                finishedClean = true;
                UpdateVisualAttachment(slot, localRig, isLeft);
                if (NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastHandStain(isLeft, 0f);
                }
            }
            return true;
        }

        private static bool IsHandAtMouth(Transform handBone, bool isLeft, Vector3 headPos, Vector3 headFwd, Vector3 mouthPos, float maxDist, out Vector3 contactPos)
        {
            Vector3 palm = handBone.TransformPoint(RigHelper.GetPalmStainLocalPos(isLeft));
            Vector3 mid = handBone.TransformPoint(new Vector3(isLeft ? -0.042f : 0.042f, 0.088f, 0.005f));
            Vector3 tip = handBone.TransformPoint(new Vector3(isLeft ? -0.028f : 0.028f, 0.125f, 0.005f));

            float dPalm = (mouthPos - palm).sqrMagnitude;
            float dMid = (mouthPos - mid).sqrMagnitude;
            float dTip = (mouthPos - tip).sqrMagnitude;

            float bestSq = dPalm;
            contactPos = palm;
            if (dMid < bestSq) { bestSq = dMid; contactPos = mid; }
            if (dTip < bestSq) { bestSq = dTip; contactPos = tip; }

            if (bestSq > maxDist * maxDist) return false;
            if (Vector3.Dot(headFwd, (contactPos - headPos).normalized) < 0.35f) return false;
            return true;
        }

        public void CleanLocalHandsInstant()
        {
            _localLeft.Level = 0f;
            _localRight.Level = 0f;
            _localLeft.Wetness = 0f;
            _localRight.Wetness = 0f;
            _localLeft.NotifiedFullWet = false;
            _localRight.NotifiedFullWet = false;
            SetVisualActive(_localLeft, false);
            SetVisualActive(_localRight, false);
            if (NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastHandStain(true, 0f);
                NetworkSync.Instance.BroadcastHandStain(false, 0f);
            }
        }

        public void SetRemoteHandStain(int actorNumber, bool isLeft, float level)
        {
            long key = ((long)actorNumber << 1) | (isLeft ? 1L : 0L);
            if (level <= 0.02f)
            {
                if (_remoteHands.TryGetValue(key, out HandStainVisual old))
                {
                    DestroyVisuals(old);
                    _remoteHands.Remove(key);
                }
                return;
            }

            VRRig rig = RigHelper.FindRigByActorNumber(actorNumber);
            if (rig == null) return;

            if (!_remoteHands.TryGetValue(key, out HandStainVisual slot))
            {
                slot = new HandStainVisual();
                _remoteHands[key] = slot;
            }

            slot.Level = Mathf.Clamp01(level);
            UpdateVisualAttachment(slot, rig, isLeft);
        }

        public void ClearAllRemoteHands()
        {
            foreach (var kv in _remoteHands)
            {
                DestroyVisuals(kv.Value);
            }
            _remoteHands.Clear();
        }

        private void UpdateVisualAttachment(HandStainVisual slot, VRRig rig, bool isLeft)
        {
            if (slot.Level <= 0.015f || rig == null)
            {
                SetVisualActive(slot, false);
                return;
            }

            SkinnedMeshRenderer activeSkin = FindActiveGorillaSkin(rig);
            if (activeSkin == null)
            {
                SetVisualActive(slot, false);
                return;
            }

            // Build (or rebuild if Gorilla Tag switched between gorilla_new / gorilla_nhd / gorilla_skl!)
            if (slot.Shell == null || slot.Shell.Root == null || slot.Shell.SourceSkin != activeSkin)
            {
                if (Time.time - slot.LastRebuildTryTime < 0.5f && slot.Shell == null) return;
                slot.LastRebuildTryTime = Time.time;

                if (slot.Shell != null)
                {
                    slot.Shell.Destroy();
                    slot.Shell = null;
                }

                slot.Shell = BuildHandTextureShell(rig, activeSkin, isLeft);
            }

            if (slot.Shell != null)
            {
                slot.Shell.SetLevel(slot.Level, active: true);
            }
        }

        private static SkinnedMeshRenderer FindActiveGorillaSkin(VRRig rig)
        {
            if (rig == null) return null;

            // Prefer rig.mainSkin if it's currently active & readable
            if (rig.mainSkin != null && rig.mainSkin.enabled && rig.mainSkin.gameObject.activeInHierarchy
                && rig.mainSkin.sharedMesh != null && rig.mainSkin.sharedMesh.isReadable)
            {
                return rig.mainSkin;
            }

            // Otherwise find whichever active Gorilla body skin (gorilla_nhd / gorilla_new / gorilla_skl) is rendering!
            SkinnedMeshRenderer[] skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            for (int i = 0; i < skins.Length; i++)
            {
                SkinnedMeshRenderer smr = skins[i];
                if (smr == null || !smr.enabled || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                if (smr.bones == null || smr.bones.Length < 20) continue;
                string n = smr.gameObject.name;
                if (n.IndexOf("gorilla", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return smr;
                }
            }

            return rig.mainSkin;
        }

        private static HandTextureShell BuildHandTextureShell(VRRig rig, SkinnedMeshRenderer srcSkin, bool isLeft)
        {
            Mesh src = srcSkin.sharedMesh;
            Transform[] bones = srcSkin.bones;
            Matrix4x4[] bindposes = src.bindposes;
            BoneWeight[] srcWeights = src.boneWeights;
            Vector3[] srcVerts = src.vertices;
            Vector3[] srcNormals = src.normals;

            if (src == null || !src.isReadable || bones == null || bindposes == null
                || srcWeights == null || srcVerts == null || srcVerts.Length == 0 || srcWeights.Length != srcVerts.Length)
            {
                return null;
            }

            bool[] isTargetHandBone = new bool[bones.Length];
            int mainHandBoneIdx = -1;
            int foundCount = 0;
            for (int b = 0; b < bones.Length; b++)
            {
                if (bones[b] == null) continue;
                if (IsHandBoneName(bones[b].name, isLeft))
                {
                    isTargetHandBone[b] = true;
                    foundCount++;
                    if (mainHandBoneIdx < 0 && bones[b].name.IndexOf("hand", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        mainHandBoneIdx = b;
                    }
                }
            }
            if (foundCount == 0) return null;
            if (mainHandBoneIdx < 0)
            {
                for (int b = 0; b < bones.Length; b++) { if (isTargetHandBone[b]) { mainHandBoneIdx = b; break; } }
            }

            // Extract ONLY this hand's triangles from the real Gorilla mesh!
            List<int> newTris = new List<int>(512);
            Dictionary<int, int> remap = new Dictionary<int, int>(256);
            List<int> oldIndices = new List<int>(256);

            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                int[] tris = src.GetTriangles(sub);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                    int b0 = GetPrimaryBoneIndex(srcWeights[i0]);
                    int b1 = GetPrimaryBoneIndex(srcWeights[i1]);
                    int b2 = GetPrimaryBoneIndex(srcWeights[i2]);

                    if ((b0 >= 0 && b0 < isTargetHandBone.Length && isTargetHandBone[b0])
                        || (b1 >= 0 && b1 < isTargetHandBone.Length && isTargetHandBone[b1])
                        || (b2 >= 0 && b2 < isTargetHandBone.Length && isTargetHandBone[b2]))
                    {
                        newTris.Add(MapVertex(i0, remap, oldIndices));
                        newTris.Add(MapVertex(i1, remap, oldIndices));
                        newTris.Add(MapVertex(i2, remap, oldIndices));
                    }
                }
            }

            if (newTris.Count < 3 || oldIndices.Count == 0) return null;

            ModAssets.EnsureInitialized();

            // First pass: transform every hand vertex into EXACT rig/hand.L or rig/hand.R OPEN-HAND REST-POSE meters!
            // Using (canonicalHand.worldToLocal * bones[mainHand].localToWorld * handBind) automatically handles
            // BOTH 1x gorilla_new AND 100x gorilla_nhd AND any bone axis rotation, while staying 100% immune to fist-curl!
            int vc = oldIndices.Count;
            Matrix4x4 handBind = bindposes[mainHandBoneIdx];
            Transform canonicalHand = RigHelper.GetRigHandBone(rig, isLeft);
            Matrix4x4 restToCanonical;
            if (canonicalHand != null)
            {
                restToCanonical = canonicalHand.worldToLocalMatrix * bones[mainHandBoneIdx].localToWorldMatrix * handBind;
            }
            else
            {
                float s = Mathf.Max(0.01f, Mathf.Abs(bones[mainHandBoneIdx].lossyScale.x));
                restToCanonical = Matrix4x4.Scale(Vector3.one * s) * handBind;
            }

            Vector3[] restMeters = new Vector3[vc];
            float minY = float.MaxValue, maxY = float.MinValue;

            for (int i = 0; i < vc; i++)
            {
                Vector3 rp = restToCanonical.MultiplyPoint3x4(srcVerts[oldIndices[i]]);
                restMeters[i] = rp;
                if (rp.y < minY) minY = rp.y;
                if (rp.y > maxY) maxY = rp.y;
            }

            float ySpan = Mathf.Max(0.04f, maxY - minY);
            bool hasNormals = srcNormals != null && srcNormals.Length == srcVerts.Length;

            // CRITICAL: gorilla_new has flat-shaded SPLIT normals (690 verts for 320 tris)!
            // Weld/average normals across all coincident vertices (quantized in exact real-world meters!)
            // BEFORE pushing outward so creases & finger knuckles NEVER crack/explode!
            Dictionary<long, Vector3> weldedNormals = new Dictionary<long, Vector3>(vc);
            for (int i = 0; i < vc; i++)
            {
                int oldIdx = oldIndices[i];
                Vector3 n = hasNormals ? srcNormals[oldIdx].normalized : Vector3.up;
                long posKey = QuantizeMetersKey(restMeters[i]);
                if (weldedNormals.TryGetValue(posKey, out Vector3 acc))
                    weldedNormals[posKey] = acc + n;
                else
                    weldedNormals[posKey] = n;
            }

            Vector3[] verts = new Vector3[vc];
            Vector3[] norms = new Vector3[vc];
            Vector2[] uvs = new Vector2[vc];
            BoneWeight[] weights = new BoneWeight[vc];
            Vector3 palmAxis = isLeft ? Vector3.left : Vector3.right;

            for (int i = 0; i < vc; i++)
            {
                int oldIdx = oldIndices[i];
                Vector3 v = srcVerts[oldIdx];
                Vector3 origN = hasNormals ? srcNormals[oldIdx].normalized : Vector3.up;
                long posKey = QuantizeMetersKey(restMeters[i]);
                Vector3 smoothN = weldedNormals.TryGetValue(posKey, out Vector3 sumN) && sumN.sqrMagnitude > 1e-6f
                    ? sumN.normalized
                    : origN;

                BoneWeight bw = srcWeights[oldIdx];
                int pb = Mathf.Clamp(GetPrimaryBoneIndex(bw), 0, bones.Length - 1);

                // EXACT scale-proof 2.2mm outward push along welded smooth normal so even 90-deg knuckles clear z-fighting!
                float worldPerMeshUnit = (bones[pb].localToWorldMatrix * bindposes[pb]).MultiplyVector(smoothN).magnitude;
                float pushMesh = 0.0022f / Mathf.Max(1e-5f, worldPerMeshUnit);

                verts[i] = v + smoothN * pushMesh;
                norms[i] = origN;
                weights[i] = bw;

                // All-around zero-stretch UV unwrap (ZERO centerPalm skew, ZERO seam!):
                // U repeats smoothly across palm, back & sides; V runs wrist (0) -> dipped fingertips (1)
                // with a gentle normal-based palm bias so palm is heaviest while knuckles & back are clearly dirty too!
                float rawV = Mathf.Clamp01((restMeters[i].y - minY) / ySpan);
                Vector3 canonN = restToCanonical.MultiplyVector(smoothN);
                float palmSide = canonN.sqrMagnitude > 1e-6f
                    ? Mathf.Clamp01(Vector3.Dot(canonN.normalized, palmAxis) * 0.5f + 0.5f)
                    : 0.5f;
                float vLo = Mathf.Lerp(0.00f, 0.14f, palmSide);
                float vHi = Mathf.Lerp(0.90f, 1.00f, palmSide);
                float vCoord = Mathf.Lerp(vLo, vHi, rawV);
                float uCoord = (restMeters[i].z + restMeters[i].x * 0.45f) * 5.2f;
                uvs[i] = new Vector2(uCoord, vCoord);
            }

            Mesh mesh = new Mesh { name = isLeft ? "LeftHandShitTexMesh" : "RightHandShitTexMesh" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
            mesh.triangles = newTris.ToArray();
            mesh.RecalculateBounds();

            Material mat = new Material(ModAssets.HandShitCutoutMat);

            GameObject go = new GameObject(isLeft ? "LeftHandShitTexture" : "RightHandShitTexture");
            go.transform.SetParent(srcSkin.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            // Always put on Layer 0 (Default) so first-person VR camera, mirrors & third-person ALWAYS render it!
            go.layer = 0;

            SkinnedMeshRenderer smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = bones;
            smr.rootBone = srcSkin.rootBone;
            smr.sharedMaterial = mat;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
            smr.updateWhenOffscreen = true;
            smr.enabled = false;

            if (Plugin.Log != null)
            {
                Plugin.Log.LogInfo($"[HandStain] Built {(isLeft ? "Left" : "Right")} all-around hand shit shell on {srcSkin.gameObject.name} (srcLayer={srcSkin.gameObject.layer}, {vc} verts, {weldedNormals.Count} welded, y=[{minY:F3}..{maxY:F3}], shader={mat.shader.name}).");
            }

            return new HandTextureShell
            {
                Root = go,
                Renderer = smr,
                SourceSkin = srcSkin,
                ClonedHandMesh = mesh,
                InstanceMat = mat
            };
        }

        private static long QuantizeMetersKey(Vector3 metersPos)
        {
            const float mul = 2000f; // Exact 0.5mm grid in real-world meters on ALL Gorilla skins!
            long x = Mathf.RoundToInt(metersPos.x * mul) + 100000;
            long y = Mathf.RoundToInt(metersPos.y * mul) + 100000;
            long z = Mathf.RoundToInt(metersPos.z * mul) + 100000;
            return (x << 40) ^ (y << 20) ^ z;
        }

        private static bool IsHandBoneName(string name, bool isLeft)
        {
            if (string.IsNullOrEmpty(name)) return false;
            bool sideMatch = isLeft
                ? (name.IndexOf(".L", StringComparison.OrdinalIgnoreCase) >= 0)
                : (name.IndexOf(".R", StringComparison.OrdinalIgnoreCase) >= 0);
            if (!sideMatch) return false;

            return name.IndexOf("hand", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("palm", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("index", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("middle", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("thumb", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int GetPrimaryBoneIndex(BoneWeight bw)
        {
            int best = bw.boneIndex0;
            float w = bw.weight0;
            if (bw.weight1 > w) { w = bw.weight1; best = bw.boneIndex1; }
            if (bw.weight2 > w) { w = bw.weight2; best = bw.boneIndex2; }
            if (bw.weight3 > w) { best = bw.boneIndex3; }
            return best;
        }

        private static int MapVertex(int oldIdx, Dictionary<int, int> remap, List<int> list)
        {
            if (remap.TryGetValue(oldIdx, out int idx)) return idx;
            idx = list.Count;
            remap[oldIdx] = idx;
            list.Add(oldIdx);
            return idx;
        }

        private static void SetVisualActive(HandStainVisual slot, bool active)
        {
            if (slot != null && slot.Shell != null)
            {
                slot.Shell.SetLevel(active ? slot.Level : 0f, active);
            }
        }

        private static void DestroyVisuals(HandStainVisual slot)
        {
            if (slot != null && slot.Shell != null)
            {
                slot.Shell.Destroy();
                slot.Shell = null;
            }
        }

        private void OnDestroy()
        {
            DestroyVisuals(_localLeft);
            DestroyVisuals(_localRight);
            ClearAllRemoteHands();
        }
    }
}
