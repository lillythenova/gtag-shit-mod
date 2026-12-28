using System.Collections.Generic;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace ShitBucketMod
{
    /// <summary>
    /// Polished VR Curved Laser + Full-Detail Hologram & Floor Reticle Bucket Placement System:
    /// - Toggle Placement Mode from the GUI, press P on desktop, or press B+Y together in VR.
    /// - Smooth spring-damped full bucket hologram (shell, rolled rim, wire handle, slurry & turds)
    ///   with a slowly rotating floor footprint reticle ring + smooth parabolic VR pointer beam!
    /// - Hold Right Trigger + A together to drop-spawn a bucket at the hologram!
    /// - Hold Left Trigger + X together to delete a highlighted bucket or undo the last placed bucket.
    /// - Desktop: Q/E rotates, [/] scales, F9 places, Backspace undoes. (Right VR thumbstick is NEVER hijacked!)
    /// </summary>
    public class PlacementController : MonoBehaviour
    {
        public static PlacementController Instance { get; private set; }

        public bool PlacementModeActive { get; set; }
        public float PreviewYaw { get; set; }
        public bool HasValidTarget { get; private set; }
        public ShitBucket HighlightedBucket { get; private set; }

        private const int LaserSegments = 14;
        private static readonly RaycastHit[] RayHits = new RaycastHit[16];

        private GameObject _ghostRoot;
        private Transform _ghostBucketVisual;
        private Transform _ghostReticleTf;
        private MeshRenderer _ghostReticleMr;
        private readonly List<MeshRenderer> _ghostShellRenderers = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _ghostSlurryRenderers = new List<MeshRenderer>();
        private GameObject _airDot;
        private LineRenderer _laserLine;

        private Vector3 _targetPos;
        private Quaternion _targetRot = Quaternion.identity;
        private bool _hasSmoothedPose;
        private Vector3 _smoothedPos;
        private Quaternion _smoothedRot = Quaternion.identity;
        private float _smoothedScale = 1f;
        private float _reticleSpinAngle;

        private bool _wasBothSecondaryPressed;
        private bool _wasRightPlaceBtn;
        private bool _wasLeftDeleteBtn;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (!Plugin.IsModActiveNow)
            {
                SetVisualsVisible(false);
                _hasSmoothedPose = false;
                return;
            }

            HandleModeToggleInputs();

            if (!PlacementModeActive)
            {
                SetVisualsVisible(false);
                HighlightedBucket = null;
                HasValidTarget = false;
                _hasSmoothedPose = false;
                return;
            }

            float dt = Time.deltaTime;
            HandleAdjustInputs(dt);
            UpdateAimAndVisuals(dt);
            HandleActionInputs();
        }

        private void HandleModeToggleInputs()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame)
            {
                PlacementModeActive = !PlacementModeActive;
            }

            // VR toggle shortcut: press both B and Y together
            if (ControllerInputPoller.instance != null)
            {
                bool bothSec = ControllerInputPoller.instance.leftControllerSecondaryButton
                            && ControllerInputPoller.instance.rightControllerSecondaryButton;
                if (bothSec && !_wasBothSecondaryPressed)
                {
                    PlacementModeActive = !PlacementModeActive;
                    if (GorillaTagger.Instance != null)
                    {
                        GorillaTagger.Instance.StartVibration(true, 0.25f, 0.08f);
                        GorillaTagger.Instance.StartVibration(false, 0.25f, 0.08f);
                    }
                }
                _wasBothSecondaryPressed = bothSec;
            }
        }

        private void HandleAdjustInputs(float dt)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.isPressed) PreviewYaw -= 110f * dt;
                if (kb.eKey.isPressed) PreviewYaw += 110f * dt;
                if (kb.leftBracketKey.isPressed) AdjustScale(-0.85f * dt);
                if (kb.rightBracketKey.isPressed) AdjustScale(0.85f * dt);
            }

            // Only allow left-stick rotate while holding Left Grip so we NEVER hijack Gorilla Tag's right-stick turning!
            if (ControllerInputPoller.instance != null
                && ControllerInputPoller.instance.leftControllerIsValid
                && ControllerInputPoller.instance.leftControllerGripFloat > 0.6f)
            {
                Vector2 lStick = ControllerInputPoller.instance.leftControllerPrimary2DAxis;
                if (Mathf.Abs(lStick.x) > 0.25f) PreviewYaw += lStick.x * 135f * dt;
                if (Mathf.Abs(lStick.y) > 0.30f) AdjustScale(lStick.y * 0.75f * dt);
            }
        }

        private static void AdjustScale(float delta)
        {
            if (ModConfig.DefaultBucketScale == null) return;
            ModConfig.DefaultBucketScale.Value = Mathf.Clamp(ModConfig.DefaultBucketScale.Value + delta, 0.45f, 2.25f);
        }

        private void UpdateAimAndVisuals(float dt)
        {
            EnsureVisuals();

            if (!TryGetLaserAimRay(out Vector3 rayOrigin, out Vector3 rayDir, out bool isVrRay))
            {
                SetVisualsVisible(false);
                HasValidTarget = false;
                HighlightedBucket = null;
                _hasSmoothedPose = false;
                return;
            }

            HighlightedBucket = BucketManager.Instance != null
                ? BucketManager.Instance.FindBucketHitByRay(rayOrigin, rayDir, 22f)
                : null;

            bool hitSurface = RaycastPlacementSurface(rayOrigin, rayDir, 26f, out RaycastHit hit);
            Vector3 beamEnd = hitSurface ? hit.point : (rayOrigin + rayDir * 9f);
            float pulse = Mathf.Sin(Time.time * 5.0f);

            if (HighlightedBucket != null)
            {
                HasValidTarget = false;
                float bScale = HighlightedBucket.BucketScale * (1.07f + 0.025f * pulse);
                ApplySmoothedGhostPose(HighlightedBucket.transform.position, HighlightedBucket.transform.rotation, bScale, dt, snap: true);

                _ghostRoot.SetActive(true);
                SetGhostMode(deleteMode: true);
                _reticleSpinAngle = (_reticleSpinAngle + 145f * dt) % 360f;
                if (_ghostReticleTf != null)
                {
                    _ghostReticleTf.localRotation = Quaternion.Euler(0f, _reticleSpinAngle, 0f);
                }

                beamEnd = HighlightedBucket.GrabCenter;
            }
            else if (hitSurface)
            {
                bool validSlope = hit.normal.y >= 0.40f;
                Vector3 placePos;
                Vector3 alignNormal;
                if (validSlope)
                {
                    placePos = hit.point;
                    alignNormal = hit.normal;
                }
                else
                {
                    // Aiming at a wall — snap down to the ground right in front of the wall
                    Vector3 offWall = hit.point + hit.normal * 0.34f;
                    placePos = BucketManager.SnapToGround(offWall, offWall.y + 0.35f, 8f, out alignNormal);
                }

                float baseYaw = Mathf.Atan2(-rayDir.x, -rayDir.z) * Mathf.Rad2Deg + PreviewYaw;
                _targetPos = placePos;
                _targetRot = BucketManager.BuildSurfaceAlignedRotation(alignNormal, baseYaw);
                HasValidTarget = true;

                float s = ModConfig.DefaultBucketScale != null ? ModConfig.DefaultBucketScale.Value : 1f;
                ApplySmoothedGhostPose(_targetPos, _targetRot, s, dt, snap: !_hasSmoothedPose);

                _ghostRoot.SetActive(true);
                SetGhostMode(deleteMode: false);

                // Gentle breathing hover & spinning footprint reticle so placement feels crisp and alive!
                if (_ghostBucketVisual != null)
                {
                    float hoverY = 0.012f + 0.008f * pulse;
                    float breath = 1f + 0.014f * pulse;
                    _ghostBucketVisual.localPosition = new Vector3(0f, hoverY, 0f);
                    _ghostBucketVisual.localScale = Vector3.one * breath;
                }
                _reticleSpinAngle = (_reticleSpinAngle + 52f * dt) % 360f;
                if (_ghostReticleTf != null)
                {
                    _ghostReticleTf.localRotation = Quaternion.Euler(0f, _reticleSpinAngle, 0f);
                }

                beamEnd = _smoothedPos + _smoothedRot * (Vector3.up * (0.04f * _smoothedScale));
            }
            else
            {
                HasValidTarget = false;
                _hasSmoothedPose = false;
                _ghostRoot.SetActive(false);
            }

            if (_airDot != null)
            {
                // Only show the subtle tip dot when aiming into open air (when on ground, the floor reticle ring IS the target!)
                bool showAirDot = isVrRay && !hitSurface && HighlightedBucket == null;
                if (_airDot.activeSelf != showAirDot) _airDot.SetActive(showAirDot);
                if (showAirDot) _airDot.transform.position = beamEnd;
            }

            if (_laserLine != null)
            {
                _laserLine.enabled = isVrRay;
                if (isVrRay)
                {
                    UpdateCurvedLaser(rayOrigin, rayDir, beamEnd);
                    Material laserMat = HighlightedBucket != null
                        ? ModAssets.LaserDeleteMat
                        : (HasValidTarget ? ModAssets.LaserValidMat : ModAssets.LaserInvalidMat);
                    _laserLine.sharedMaterial = laserMat;
                    Color beamCol = HighlightedBucket != null
                        ? new Color(1.00f, 0.48f, 0.14f, 0.88f)
                        : (HasValidTarget ? new Color(0.30f, 0.98f, 0.52f, 0.82f) : new Color(0.95f, 0.28f, 0.25f, 0.72f));
                    _laserLine.startColor = beamCol;
                    _laserLine.endColor = beamCol;
                }
            }
        }

        private void ApplySmoothedGhostPose(Vector3 pos, Quaternion rot, float scale, float dt, bool snap)
        {
            if (snap || !_hasSmoothedPose || (pos - _smoothedPos).sqrMagnitude > 4.0f)
            {
                _smoothedPos = pos;
                _smoothedRot = rot;
                _smoothedScale = scale;
                _hasSmoothedPose = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-24f * dt);
                _smoothedPos = Vector3.Lerp(_smoothedPos, pos, k);
                _smoothedRot = Quaternion.Slerp(_smoothedRot, rot, k);
                _smoothedScale = Mathf.Lerp(_smoothedScale, scale, k);
            }

            _ghostRoot.transform.position = _smoothedPos;
            _ghostRoot.transform.rotation = _smoothedRot;
            _ghostRoot.transform.localScale = Vector3.one * _smoothedScale;
        }

        private void UpdateCurvedLaser(Vector3 origin, Vector3 rayDir, Vector3 endPoint)
        {
            float dist = Vector3.Distance(origin, endPoint);
            // Smooth quadratic Bezier arc projecting outward along controller aim then curving gently into the target reticle!
            Vector3 ctrl = origin + rayDir.normalized * Mathf.Min(dist * 0.55f, 4.5f);
            ctrl.y = Mathf.Max(ctrl.y, (origin.y + endPoint.y) * 0.5f + Mathf.Min(0.28f, dist * 0.05f));

            for (int i = 0; i < LaserSegments; i++)
            {
                float t = (float)i / (LaserSegments - 1);
                float omt = 1f - t;
                Vector3 pt = (omt * omt) * origin + (2f * omt * t) * ctrl + (t * t) * endPoint;
                _laserLine.SetPosition(i, pt);
            }
        }

        private void HandleActionInputs()
        {
            bool placePressed = false;
            bool deleteOrUndoPressed = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f9Key.wasPressedThisFrame) placePressed = true;
                if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame) deleteOrUndoPressed = true;
            }

            if (ControllerInputPoller.instance != null)
            {
                // Require the matching trigger and face button together to avoid accidental actions.
                bool rightTrigger = ControllerInputPoller.instance.rightControllerIndexFloat > 0.50f
                                 || ControllerInputPoller.instance.rightControllerTriggerButton;
                bool rightA = ControllerInputPoller.instance.rightControllerPrimaryButton;
                bool rPlace = rightTrigger && rightA;

                bool leftTrigger = ControllerInputPoller.instance.leftControllerIndexFloat > 0.50f
                                || ControllerInputPoller.instance.leftControllerTriggerButton;
                bool leftX = ControllerInputPoller.instance.leftControllerPrimaryButton;
                bool lDel = leftTrigger && leftX;

                if (rPlace && !_wasRightPlaceBtn) placePressed = true;
                if (lDel && !_wasLeftDeleteBtn) deleteOrUndoPressed = true;
                _wasRightPlaceBtn = rPlace;
                _wasLeftDeleteBtn = lDel;
            }

            if (placePressed && BucketManager.Instance != null)
            {
                if (HasValidTarget && HighlightedBucket == null)
                {
                    float s = ModConfig.DefaultBucketScale != null ? ModConfig.DefaultBucketScale.Value : 1f;
                    BucketManager.Instance.PlaceAtPose(_targetPos, _targetRot, s);
                    if (GorillaTagger.Instance != null) GorillaTagger.Instance.StartVibration(false, 0.35f, 0.08f);
                }
                else if (HighlightedBucket == null)
                {
                    // Fallback: if pointing slightly off-surface, place right in front of player instead of silently doing nothing!
                    BucketManager.Instance.PlaceInFrontOfPlayer();
                    if (GorillaTagger.Instance != null) GorillaTagger.Instance.StartVibration(false, 0.25f, 0.06f);
                }
            }
            else if (deleteOrUndoPressed && BucketManager.Instance != null)
            {
                if (HighlightedBucket != null)
                {
                    BucketManager.Instance.RemoveBucket(HighlightedBucket, broadcast: true);
                    HighlightedBucket = null;
                }
                else
                {
                    BucketManager.Instance.UndoLastBucket();
                }
                if (GorillaTagger.Instance != null) GorillaTagger.Instance.StartVibration(true, 0.25f, 0.07f);
            }
        }

        /// <summary>
        /// Used by GUI "Place Where Looking (F9)" — ALWAYS aims from your head/camera (unless Placement Laser Mode is actively on).
        /// </summary>
        public bool TryGetLookOrLaserPlacement(out Vector3 pos, out Quaternion rot, out float scale)
        {
            scale = ModConfig.DefaultBucketScale != null ? ModConfig.DefaultBucketScale.Value : 1f;
            if (HasValidTarget && PlacementModeActive)
            {
                pos = _targetPos;
                rot = _targetRot;
                return true;
            }

            if (BucketManager.TryGetPlayerHead(out Vector3 headPos, out Vector3 headFwd))
            {
                if (RaycastPlacementSurface(headPos + headFwd * 0.25f, headFwd, 26f, out RaycastHit hit))
                {
                    bool validSlope = hit.normal.y >= 0.40f;
                    Vector3 alignNorm;
                    if (validSlope)
                    {
                        pos = hit.point;
                        alignNorm = hit.normal;
                    }
                    else
                    {
                        Vector3 offWall = hit.point + hit.normal * 0.34f;
                        pos = BucketManager.SnapToGround(offWall, offWall.y + 0.35f, 8f, out alignNorm);
                    }
                    float yaw = Mathf.Atan2(-headFwd.x, -headFwd.z) * Mathf.Rad2Deg + PreviewYaw;
                    rot = BucketManager.BuildSurfaceAlignedRotation(alignNorm, yaw);
                    return true;
                }
            }

            pos = Vector3.zero;
            rot = Quaternion.identity;
            return false;
        }

        private static bool RaycastPlacementSurface(Vector3 origin, Vector3 dir, float maxDist, out RaycastHit bestHit)
        {
            if (TryFilteredRaycast(origin, dir, maxDist, BucketManager.GetGroundLayerMask(), out bestHit))
            {
                return true;
            }
            return TryFilteredRaycast(origin, dir, maxDist, ~(1 << 2), out bestHit);
        }

        private static bool TryFilteredRaycast(Vector3 origin, Vector3 dir, float maxDist, int mask, out RaycastHit bestHit)
        {
            bestHit = default;
            int count = Physics.RaycastNonAlloc(origin, dir, RayHits, maxDist, mask, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider col = RayHits[i].collider;
                if (col == null || col.isTrigger || IsIgnoredPlacementCollider(col)) continue;
                if (RayHits[i].distance < closest)
                {
                    closest = RayHits[i].distance;
                    bestHit = RayHits[i];
                    found = true;
                }
            }
            return found;
        }

        private static bool IsIgnoredPlacementCollider(Collider col)
        {
            if (GTPlayer.Instance != null && col.transform.IsChildOf(GTPlayer.Instance.transform)) return true;
            if (GorillaTagger.Instance != null)
            {
                if (col.transform.IsChildOf(GorillaTagger.Instance.transform)) return true;
                if (GorillaTagger.Instance.offlineVRRig != null && col.transform.IsChildOf(GorillaTagger.Instance.offlineVRRig.transform)) return true;
            }
            if (col.GetComponentInParent<VRRig>() != null) return true;
            return false;
        }

        private static bool TryGetLaserAimRay(out Vector3 origin, out Vector3 dir, out bool isVrRay)
        {
            bool vrActive = (ControllerInputPoller.instance != null
                    && (ControllerInputPoller.instance.rightControllerIsValid || ControllerInputPoller.instance.leftControllerIsValid))
                || InputDevices.GetDeviceAtXRNode(XRNode.RightHand).isValid
                || InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;

            if (vrActive)
            {
                Transform ctrl = null;
                if (GTPlayer.Instance != null) ctrl = GTPlayer.Instance.GetControllerTransform(false);
                if (ctrl == null && GorillaTagger.Instance != null) ctrl = GorillaTagger.Instance.rightHandTransform;
                if (ctrl == null) ctrl = RigHelper.GetLocalHandBone(false);
                if (ctrl != null && RigHelper.IsFinite(ctrl.position) && ctrl.forward.sqrMagnitude > 0.01f)
                {
                    origin = ctrl.position + ctrl.forward * 0.06f;
                    dir = ctrl.forward.normalized;
                    isVrRay = true;
                    return true;
                }
            }

            if (BucketManager.TryGetPlayerHead(out Vector3 headPos, out Vector3 headFwd))
            {
                origin = headPos + headFwd * 0.25f;
                dir = headFwd;
                isVrRay = false;
                return true;
            }

            origin = Vector3.zero;
            dir = Vector3.forward;
            isVrRay = false;
            return false;
        }

        private void EnsureVisuals()
        {
            ModAssets.EnsureInitialized();
            if (_ghostRoot != null && _laserLine != null && _airDot != null) return;

            if (_ghostRoot != null) Destroy(_ghostRoot);
            if (_airDot != null) Destroy(_airDot);
            if (_laserLine != null) Destroy(_laserLine.gameObject);

            _ghostRoot = new GameObject("ShitBucketPlacementHologram");
            _ghostRoot.transform.SetParent(transform, false);
            _ghostRoot.layer = 0;

            // 1. Crisp rotating ground footprint reticle ring
            GameObject reticle = new GameObject("GhostReticleRing");
            reticle.transform.SetParent(_ghostRoot.transform, false);
            reticle.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            reticle.AddComponent<MeshFilter>().sharedMesh = ModAssets.PlacementRingMesh;
            _ghostReticleMr = reticle.AddComponent<MeshRenderer>();
            _ghostReticleMr.sharedMaterial = ModAssets.GhostReticleValidMat;
            _ghostReticleMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ghostReticleMr.receiveShadows = false;
            _ghostReticleTf = reticle.transform;

            // 2. Full bucket hologram (Shell + Rolled Rim + Wire Handle + Watertight Slurry + Top Turds!)
            GameObject bucketVis = new GameObject("GhostBucketVisual");
            bucketVis.transform.SetParent(_ghostRoot.transform, false);
            _ghostBucketVisual = bucketVis.transform;

            _ghostShellRenderers.Clear();
            _ghostSlurryRenderers.Clear();

            _ghostShellRenderers.Add(AddGhostPart(_ghostBucketVisual, "GhostShell", ModAssets.BucketShellMesh, Vector3.zero, Quaternion.identity, Vector3.one, ModAssets.GhostValidMat));
            _ghostShellRenderers.Add(AddGhostPart(_ghostBucketVisual, "GhostRim", ModAssets.BucketRimMesh, new Vector3(0f, 0.42f, 0f), Quaternion.identity, Vector3.one, ModAssets.GhostValidMat));
            _ghostShellRenderers.Add(AddGhostPart(_ghostBucketVisual, "GhostHandle", ModAssets.BucketHandleMesh, new Vector3(0f, 0.39f, 0f), Quaternion.Euler(32f, 0f, 0f), Vector3.one, ModAssets.GhostValidMat));

            MeshRenderer slurryMr = AddGhostPart(_ghostBucketVisual, "GhostSlurry", ModAssets.BucketSlurryMesh, new Vector3(0f, 0.375f, 0f), Quaternion.identity, Vector3.one, ModAssets.GhostSlurryValidMat);
            _ghostSlurryRenderers.Add(slurryMr);

            Vector3[] logPos =
            {
                new Vector3(0.038f, 0.447f, 0.025f),
                new Vector3(-0.042f, 0.445f, -0.028f),
                new Vector3(0.005f, 0.480f, -0.005f)
            };
            Vector3[] logRot =
            {
                new Vector3(12f, 28f, 8f),
                new Vector3(-10f, 118f, -8f),
                new Vector3(6f, 68f, 14f)
            };
            for (int i = 0; i < logPos.Length; i++)
            {
                _ghostSlurryRenderers.Add(AddGhostPart(_ghostBucketVisual, $"GhostTurd_{i}", ModAssets.RealisticTurdMesh, logPos[i], Quaternion.Euler(logRot[i]), Vector3.one * 0.88f, ModAssets.GhostSlurryValidMat));
            }

            // Subtle open-air laser tip dot (only visible when aiming at sky/out-of-range)
            _airDot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _airDot.name = "ShitBucketLaserAirDot";
            _airDot.transform.SetParent(transform, false);
            _airDot.layer = 0;
            Destroy(_airDot.GetComponent<Collider>());
            _airDot.transform.localScale = Vector3.one * 0.030f;
            MeshRenderer airMr = _airDot.GetComponent<MeshRenderer>();
            airMr.sharedMaterial = ModAssets.LaserInvalidMat;
            airMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            airMr.receiveShadows = false;

            GameObject laserObj = new GameObject("ShitBucketPlacementLaser");
            laserObj.transform.SetParent(transform, false);
            laserObj.layer = 0;
            _laserLine = laserObj.AddComponent<LineRenderer>();
            _laserLine.positionCount = LaserSegments;
            _laserLine.widthMultiplier = 1f;
            _laserLine.startWidth = 0.011f;
            _laserLine.endWidth = 0.0035f;
            _laserLine.useWorldSpace = true;
            _laserLine.numCapVertices = 4;
            _laserLine.sharedMaterial = ModAssets.LaserValidMat;
            _laserLine.startColor = new Color(0.30f, 0.98f, 0.52f, 0.82f);
            _laserLine.endColor = new Color(0.30f, 0.98f, 0.52f, 0.82f);
            _laserLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _laserLine.receiveShadows = false;
        }

        private static MeshRenderer AddGhostPart(Transform parent, string name, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        private void SetGhostMode(bool deleteMode)
        {
            Material shellMat = deleteMode ? ModAssets.GhostDeleteMat : ModAssets.GhostValidMat;
            Material slurryMat = deleteMode ? ModAssets.GhostDeleteMat : ModAssets.GhostSlurryValidMat;
            Material reticleMat = deleteMode ? ModAssets.GhostReticleDeleteMat : ModAssets.GhostReticleValidMat;

            for (int i = 0; i < _ghostShellRenderers.Count; i++)
            {
                if (_ghostShellRenderers[i] != null) _ghostShellRenderers[i].sharedMaterial = shellMat;
            }
            for (int i = 0; i < _ghostSlurryRenderers.Count; i++)
            {
                if (_ghostSlurryRenderers[i] != null) _ghostSlurryRenderers[i].sharedMaterial = slurryMat;
            }
            if (_ghostReticleMr != null) _ghostReticleMr.sharedMaterial = reticleMat;
        }

        private void SetVisualsVisible(bool visible)
        {
            if (_ghostRoot != null && _ghostRoot.activeSelf != visible) _ghostRoot.SetActive(visible);
            if (_airDot != null && _airDot.activeSelf != visible) _airDot.SetActive(visible);
            if (_laserLine != null && _laserLine.enabled != visible) _laserLine.enabled = visible;
        }

        private void OnDestroy()
        {
            if (_ghostRoot != null) Destroy(_ghostRoot);
            if (_airDot != null) Destroy(_airDot);
        }
    }
}
