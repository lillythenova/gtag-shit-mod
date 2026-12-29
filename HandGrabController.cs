using System;
using System.Collections.Generic;
using GorillaLocomotion;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Handles grabbing shit directly inside the gorilla controller palm (parented to BodyDockPositions)
    /// with responsive peak-velocity VR throwing, automatic hand staining, and synced remote held visuals.
    /// </summary>
    public class HandGrabController : MonoBehaviour
    {
        public static HandGrabController Instance { get; private set; }

        private class HandSlot
        {
            public bool IsLeft;
            public bool PrevGrip;
            public bool PrevTrigger;
            public int GrabSource; // 0 = none, 1 = Grip, 2 = Trigger
            public GameObject HeldTurd;
            public FloppyShitBody HeldFloppy;
            public float HeldScale = 1f;
            public float HeldEatenProgress;

            // Tight 6-sample (~50-65ms) history to capture peak wrist flick velocity without smearing!
            private const int HistorySize = 6;
            private readonly Vector3[] _posHistory = new Vector3[HistorySize];
            private readonly float[] _timeHistory = new float[HistorySize];
            private int _idx;
            private int _count;

            public void RecordPosition(Vector3 worldPos, float now)
            {
                if (!RigHelper.IsFinite(worldPos)) return;
                _posHistory[_idx] = worldPos;
                _timeHistory[_idx] = now;
                _idx = (_idx + 1) % HistorySize;
                if (_count < HistorySize) _count++;
            }

            public Vector3 ComputeThrowVelocity(Vector3 currentPos, float now)
            {
                // Compute instantaneous segment velocities and take peak recent velocity (weighted toward release frame)
                Vector3 bestVel = Vector3.zero;
                float bestMagSq = 0f;

                if (_count >= 2)
                {
                    int newest = (_idx - 1 + HistorySize) % HistorySize;
                    for (int step = 1; step < _count; step++)
                    {
                        int prev = (newest - step + HistorySize) % HistorySize;
                        float dt = _timeHistory[newest] - _timeHistory[prev];
                        if (dt < 0.006f || dt > 0.09f) continue;

                        Vector3 v = (_posHistory[newest] - _posHistory[prev]) / dt;
                        if (!RigHelper.IsFinite(v)) continue;
                        float magSq = v.sqrMagnitude;
                        if (magSq > bestMagSq)
                        {
                            bestMagSq = magSq;
                            bestVel = v;
                        }
                    }
                }

                // Cross-check with Gorilla Tag's built-in velocity tracker (short 0.055s window so flicks stay crisp)
                try
                {
                    if (GTPlayer.Instance != null)
                    {
                        var tracker = GTPlayer.Instance.GetHandVelocityTracker(IsLeft);
                        if (tracker != null)
                        {
                            Vector3 gtVel = tracker.GetAverageVelocity(true, 0.055f, false);
                            if (RigHelper.IsFinite(gtVel) && gtVel.sqrMagnitude > bestMagSq)
                            {
                                bestVel = gtVel;
                            }
                        }
                    }
                }
                catch (Exception) { }

                return RigHelper.IsFinite(bestVel) ? bestVel : Vector3.zero;
            }

            public void DropHeldVisual()
            {
                if (HeldTurd != null)
                {
                    Destroy(HeldTurd);
                    HeldTurd = null;
                    HeldFloppy = null;
                    HeldEatenProgress = 0f;
                }
                GrabSource = 0;
            }
        }

        private readonly HandSlot _left = new HandSlot { IsLeft = true };
        private readonly HandSlot _right = new HandSlot { IsLeft = false };
        private readonly Dictionary<long, GameObject> _remoteHeldTurds = new Dictionary<long, GameObject>();
        private float _nextRemoteCleanupTime;

        public bool IsHoldingLeft => _left.HeldTurd != null;
        public bool IsHoldingRight => _right.HeldTurd != null;
        public float LeftHeldScale => _left.HeldScale;
        public float RightHeldScale => _right.HeldScale;
        public float GetHeldRemaining(bool isLeft)
        {
            HandSlot slot = isLeft ? _left : _right;
            return slot.HeldTurd != null ? Mathf.Clamp01(1f - slot.HeldEatenProgress) : 0f;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (!Plugin.IsModActiveNow)
            {
                ReleaseSilent(_left);
                ReleaseSilent(_right);
                return;
            }

            // Don't scoop shit with the right hand while VR Placement Laser Mode is active
            bool placementBlocksRight = PlacementController.Instance != null && PlacementController.Instance.PlacementModeActive;

            UpdateHand(_left, blockScoop: false);
            UpdateHand(_right, blockScoop: placementBlocksRight);

            if (_remoteHeldTurds.Count > 0 && Time.time >= _nextRemoteCleanupTime)
            {
                _nextRemoteCleanupTime = Time.time + 1.0f;
                PruneInactiveRemoteHeld();
            }
        }

        private void PruneInactiveRemoteHeld()
        {
            List<long> stale = null;
            foreach (var kv in _remoteHeldTurds)
            {
                if (kv.Value == null || !kv.Value.activeInHierarchy)
                {
                    if (stale == null) stale = new List<long>();
                    stale.Add(kv.Key);
                }
            }
            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    long k = stale[i];
                    if (_remoteHeldTurds.TryGetValue(k, out GameObject go) && go != null) Destroy(go);
                    _remoteHeldTurds.Remove(k);
                }
            }
        }

        private void ReleaseSilent(HandSlot slot)
        {
            if (slot.HeldTurd != null)
            {
                slot.DropHeldVisual();
                if (NetworkSync.Instance != null) NetworkSync.Instance.BroadcastHoldState(slot.IsLeft, false, 1f);
            }
        }

        private void UpdateHand(HandSlot slot, bool blockScoop)
        {
            Transform handBone = RigHelper.GetLocalHandBone(slot.IsLeft);
            if (handBone == null) return;

            Vector3 palmWorldPos = handBone.TransformPoint(RigHelper.GetFistHoldLocalPos(slot.IsLeft));
            slot.RecordPosition(palmWorldPos, Time.time);

            GetGrabInputs(slot.IsLeft, out bool gripDown, out bool triggerDown);
            GrabInputMode mode = ModConfig.GrabButton != null ? ModConfig.GrabButton.Value : GrabInputMode.Grip;

            bool freshGrip = gripDown && !slot.PrevGrip;
            bool freshTrigger = triggerDown && !slot.PrevTrigger;

            bool wantsScoop = false;
            int scoopSource = 0;
            if (mode == GrabInputMode.Grip)
            {
                wantsScoop = freshGrip;
                scoopSource = 1;
            }
            else if (mode == GrabInputMode.Trigger)
            {
                wantsScoop = freshTrigger;
                scoopSource = 2;
            }
            else
            {
                // Either mode: a fresh press of EITHER button scoops even if the other finger is already resting on its button!
                if (freshGrip) { wantsScoop = true; scoopSource = 1; }
                else if (freshTrigger) { wantsScoop = true; scoopSource = 2; }
            }

            bool holdingStillPressed;
            if (mode == GrabInputMode.Grip)
            {
                holdingStillPressed = gripDown;
            }
            else if (mode == GrabInputMode.Trigger)
            {
                holdingStillPressed = triggerDown;
            }
            else
            {
                // Release immediately when the button that actually grabbed the shit is let go!
                holdingStillPressed = slot.GrabSource == 1 ? gripDown : (slot.GrabSource == 2 ? triggerDown : (gripDown || triggerDown));
            }

            // Scoop shit directly into the closed gorilla fist when pressing grab near a bucket (OR a stacked poop pile!)
            if (!blockScoop && wantsScoop && slot.HeldTurd == null)
            {
                ShitBucket bucket = null;
                if (BucketManager.Instance != null)
                {
                    float grabRadius = ModConfig.GrabRadius != null ? ModConfig.GrabRadius.Value : 0.45f;
                    bucket = BucketManager.Instance.FindNearestBucketInRange(palmWorldPos, grabRadius);
                }

                if (bucket != null)
                {
                    if (bucket.TryScoop())
                    {
                        ScoopShitIntoPalm(slot, handBone, bucket.BucketScale, scoopSource);
                    }
                    else if (GorillaTagger.Instance != null)
                    {
                        GorillaTagger.Instance.StartVibration(slot.IsLeft, 0.12f, 0.04f);
                    }
                }
                else
                {
                    SplatEffect pile = SplatEffect.FindScoopablePileInRange(palmWorldPos, 0.24f);
                    if (pile != null && pile.TryScoopFromPile())
                    {
                        ScoopShitIntoPalm(slot, handBone, 1.0f, scoopSource);
                    }
                }
            }
            // Throw immediately whenever the holding button is released (never trapped by stale WasGrabbing state!)
            else if (!holdingStillPressed && slot.HeldTurd != null)
            {
                ThrowHeldShit(slot, handBone);
            }

            slot.PrevGrip = gripDown;
            slot.PrevTrigger = triggerDown;
        }

        private void ScoopShitIntoPalm(HandSlot slot, Transform handBone, float bucketScale, int grabSource)
        {
            ModAssets.EnsureInitialized();
            SnowballBlockPatch.ClearActiveSnowballInHand(slot.IsLeft);

            float s = Mathf.Clamp(bucketScale, 0.72f, 1.40f);
            GameObject turd = new GameObject(slot.IsLeft ? "HeldShit_LeftFist" : "HeldShit_RightFist");

            // Parent DIRECTLY to rig/hand.L or rig/hand.R at exact level0 in-fist coordinates (HoldableHand.L/R)!
            turd.transform.SetParent(handBone, false);
            turd.transform.localPosition = RigHelper.GetFistHoldLocalPos(slot.IsLeft);
            turd.transform.localRotation = RigHelper.GetFistHoldLocalRot(slot.IsLeft);
            turd.transform.localScale = Vector3.one * s;

            turd.AddComponent<MeshFilter>();
            MeshRenderer mr = turd.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ModAssets.ShitMainMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            FloppyShitBody floppy = turd.AddComponent<FloppyShitBody>();
            floppy.IsHeld = true;
            floppy.InitializeFromMesh(ModAssets.RealisticTurdMesh);
            floppy.TriggerImpactFlop(Vector3.up, 0.55f);

            slot.HeldTurd = turd;
            slot.HeldFloppy = floppy;
            slot.HeldScale = s;
            slot.HeldEatenProgress = 0f;
            slot.GrabSource = grabSource;

            // Touching shit immediately stains this hand!
            if (HandStainController.Instance != null)
            {
                HandStainController.Instance.AddLocalHandStain(slot.IsLeft, 0.90f, playSound: false);
            }

            if (GorillaTagger.Instance != null)
            {
                GorillaTagger.Instance.StartVibration(slot.IsLeft, 0.42f, 0.10f);
            }

            if (NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastHoldState(slot.IsLeft, true, s);
            }
        }

        private void ThrowHeldShit(HandSlot slot, Transform handBone)
        {
            Vector3 palmWorldPos = handBone.TransformPoint(RigHelper.GetFistHoldLocalPos(slot.IsLeft));
            Vector3 launchPos = slot.HeldTurd != null ? slot.HeldTurd.transform.position : palmWorldPos;
            if (!RigHelper.IsFinite(launchPos)) launchPos = palmWorldPos;
            float scale = slot.HeldScale * Mathf.Clamp(1f - slot.HeldEatenProgress * 0.55f, 0.45f, 1f);
            slot.DropHeldVisual();

            Vector3 handWorldVel = slot.ComputeThrowVelocity(palmWorldPos, Time.time);
            float mult = ModConfig.ThrowForceMultiplier != null ? ModConfig.ThrowForceMultiplier.Value : 1.15f;

            // handWorldVel is already in world space — scale only relative arm swing so body velocity isn't double-counted!
            Vector3 bodyVel = Vector3.zero;
            try
            {
                if (GTPlayer.Instance != null && RigHelper.IsFinite(GTPlayer.Instance.InstantaneousVelocity))
                    bodyVel = GTPlayer.Instance.InstantaneousVelocity;
            }
            catch (Exception) { }

            Vector3 relArmVel = handWorldVel - bodyVel;
            Vector3 launchVel = relArmVel * mult + bodyVel;

            // Gentle hand release drops straight down right where your hand is so you can place & pile up shit cleanly!
            if (relArmVel.sqrMagnitude < 0.45f && bodyVel.sqrMagnitude < 0.45f)
            {
                launchVel = handWorldVel * 0.5f + Vector3.down * 0.35f;
            }
            if (!RigHelper.IsFinite(launchVel)) launchVel = Vector3.down * 0.5f;
            launchVel = Vector3.ClampMagnitude(launchVel, 30f);

            ShitProjectile.Launch(launchPos, launchVel, scale, isLocalThrow: true, wasLeftHand: slot.IsLeft);

            if (GorillaTagger.Instance != null)
            {
                GorillaTagger.Instance.StartVibration(slot.IsLeft, 0.22f, 0.05f);
            }

            if (NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastHoldState(slot.IsLeft, false, 1f);
                NetworkSync.Instance.BroadcastThrowShit(launchPos, launchVel, scale, slot.IsLeft);
            }
        }

        public void ConsumeHeldFromSmear(bool isLeft, float amount)
        {
            HandSlot slot = isLeft ? _left : _right;
            if (slot.HeldTurd == null) return;

            slot.HeldEatenProgress += amount;
            float remain = Mathf.Clamp01(1f - slot.HeldEatenProgress);
            // Visibly squish, flatten, and grind the turd down into a tiny nub as you smear it away!
            float lenScale = Mathf.Lerp(0.16f, 1.0f, Mathf.Pow(remain, 0.80f));
            float thickScale = Mathf.Lerp(0.14f, 1.0f, Mathf.Pow(remain, 1.15f));
            slot.HeldTurd.transform.localScale = new Vector3(
                slot.HeldScale * thickScale,
                slot.HeldScale * thickScale * Mathf.Lerp(0.65f, 1.0f, remain),
                slot.HeldScale * lenScale);

            if (slot.HeldEatenProgress >= 1f)
            {
                slot.DropHeldVisual();
                if (NetworkSync.Instance != null) NetworkSync.Instance.BroadcastHoldState(slot.IsLeft, false, 1f);
            }
        }

        public bool TryLickHeldShit(Vector3 headPos, Vector3 headFwd, Vector3 mouthPos, float amount)
        {
            if (TryLickSlot(_left, headPos, headFwd, mouthPos, amount)) return true;
            if (TryLickSlot(_right, headPos, headFwd, mouthPos, amount)) return true;
            return false;
        }

        private bool TryLickSlot(HandSlot slot, Vector3 headPos, Vector3 headFwd, Vector3 mouthPos, float amount)
        {
            if (slot.HeldTurd == null) return false;
            Vector3 turdPos = slot.HeldTurd.transform.position;

            // Tight mouth proximity (<= 12cm) + must actually be in front of your face!
            if ((turdPos - mouthPos).sqrMagnitude > 0.12f * 0.12f) return false;
            if (Vector3.Dot(headFwd, (turdPos - headPos).normalized) < 0.50f) return false;

            slot.HeldEatenProgress += amount;
            float remain = Mathf.Clamp01(1f - slot.HeldEatenProgress);
            slot.HeldTurd.transform.localScale = Vector3.one * (slot.HeldScale * Mathf.Max(0.22f, remain));
            FxPool.EmitLickSplash(turdPos, (mouthPos - turdPos).normalized);

            if (slot.HeldEatenProgress >= 1f)
            {
                ModAssets.PlayRandomSoundAt(ModAssets.CleanWipeClips, mouthPos, 0.95f, 1.12f, 0.78f);
                slot.DropHeldVisual();
                if (NetworkSync.Instance != null) NetworkSync.Instance.BroadcastHoldState(slot.IsLeft, false, 1f);
            }
            return true;
        }

        public void SetRemoteHeldState(int actorNumber, bool isLeft, bool isHolding, float scale)
        {
            long key = ((long)actorNumber << 1) | (isLeft ? 1L : 0L);
            if (!isHolding)
            {
                if (_remoteHeldTurds.TryGetValue(key, out GameObject existing))
                {
                    if (existing != null) Destroy(existing);
                    _remoteHeldTurds.Remove(key);
                }
                return;
            }

            VRRig rig = RigHelper.FindRigByActorNumber(actorNumber);
            if (rig == null) return;
            Transform handBone = RigHelper.GetRigHandBone(rig, isLeft);
            if (handBone == null) return;

            if (_remoteHeldTurds.TryGetValue(key, out GameObject old) && old != null)
            {
                old.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.65f, 1.45f);
                return;
            }

            ModAssets.EnsureInitialized();
            GameObject turd = new GameObject($"RemoteHeldShit_{actorNumber}_{(isLeft ? "L" : "R")}");
            turd.transform.SetParent(handBone, false);
            turd.transform.localPosition = RigHelper.GetFistHoldLocalPos(isLeft);
            turd.transform.localRotation = RigHelper.GetFistHoldLocalRot(isLeft);
            turd.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.65f, 1.45f);
            turd.AddComponent<MeshFilter>().sharedMesh = ModAssets.RealisticTurdMesh;
            MeshRenderer mr = turd.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ModAssets.ShitMainMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _remoteHeldTurds[key] = turd;
        }

        public void ClearRemoteHeldForThrow(int actorNumber, Vector3 throwPos, bool hasHandFlag, bool isLeft)
        {
            if (hasHandFlag)
            {
                SetRemoteHeldState(actorNumber, isLeft, false, 1f);
                return;
            }

            long keyL = ((long)actorNumber << 1) | 1L;
            long keyR = ((long)actorNumber << 1);
            bool hasL = _remoteHeldTurds.TryGetValue(keyL, out GameObject goL) && goL != null;
            bool hasR = _remoteHeldTurds.TryGetValue(keyR, out GameObject goR) && goR != null;

            if (hasL && hasR)
            {
                float dL = (goL.transform.position - throwPos).sqrMagnitude;
                float dR = (goR.transform.position - throwPos).sqrMagnitude;
                SetRemoteHeldState(actorNumber, dL <= dR, false, 1f);
            }
            else if (hasL)
            {
                SetRemoteHeldState(actorNumber, true, false, 1f);
            }
            else if (hasR)
            {
                SetRemoteHeldState(actorNumber, false, false, 1f);
            }
        }

        public void ClearAllRemoteHeld()
        {
            foreach (var kv in _remoteHeldTurds)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _remoteHeldTurds.Clear();
        }

        private static void GetGrabInputs(bool isLeft, out bool gripDown, out bool triggerDown)
        {
            if (ControllerInputPoller.instance == null)
            {
                gripDown = false;
                triggerDown = false;
                return;
            }
            float grip = isLeft ? ControllerInputPoller.instance.leftControllerGripFloat : ControllerInputPoller.instance.rightControllerGripFloat;
            float index = isLeft ? ControllerInputPoller.instance.leftControllerIndexFloat : ControllerInputPoller.instance.rightControllerIndexFloat;
            gripDown = grip > 0.52f;
            triggerDown = index > 0.52f;
        }

        private void OnDestroy()
        {
            _left.DropHeldVisual();
            _right.DropHeldVisual();
            ClearAllRemoteHeld();
        }
    }
}
