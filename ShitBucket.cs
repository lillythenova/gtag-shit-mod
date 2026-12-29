using UnityEngine;

namespace ShitBucketMod
{
    public class ShitBucket : MonoBehaviour
    {
        public string BucketId { get; private set; }
        public string Label { get; set; }
        public float BucketScale { get; private set; } = 1f;
        public float FillLevel { get; private set; } = 1f;

        public bool HasShit => FillLevel > 0.01f;
        public bool IsFull => FillLevel >= 0.999f;

        private const float FillPerScoop = 1f / 20f;
        private const float RefillRatePerSecond = 0.25f;
        private const float MinSlurryY = 0.055f;
        private const float MaxSlurryY = 0.375f;

        private Transform _visualRoot;
        private Transform _handleTransform;
        private Transform _slurryTransform;
        private Transform[] _topLogs;
        private float _squishTimer;
        private float _wispTimer;
        private Vector3 _baseSlurryScale = Vector3.one;

        // Standing-in-bucket shitting refill state
        private bool _wasRefilling;
        private float _refillDropTimer;
        private float _nextRefillNetSyncTime;

        // Crisp drop-in, floor impact squash-bounce, slurry slosh & handle clatter animation (runs on child _visualRoot
        // so root transform.position stays 100% grounded for save/load & networking even mid-animation!)
        private bool _spawnAnimActive;
        private float _spawnAnimTime;
        private bool _spawnImpactFired;
        private const float DropPhaseDuration = 0.13f;
        private const float TotalSpawnDuration = 0.42f;

        public Vector3 GrabCenter => transform.position + transform.up * (0.40f * BucketScale);
        public Vector3 SlurryTopWorldPos => transform.position + transform.up * ((Mathf.Lerp(MinSlurryY, MaxSlurryY, FillLevel) + 0.045f) * BucketScale);

        public static ShitBucket Create(string id, string label, Vector3 position, Quaternion rotation, float scale, bool playSpawnAnim = false)
        {
            ModAssets.EnsureInitialized();

            float clampedScale = Mathf.Clamp(scale, 0.35f, 2.5f);
            GameObject root = new GameObject($"ShitBucket_{id}");
            root.transform.position = position;
            root.transform.rotation = rotation;
            root.transform.localScale = Vector3.one * clampedScale;

            ShitBucket bucket = root.AddComponent<ShitBucket>();
            bucket.BucketId = id;
            bucket.Label = string.IsNullOrEmpty(label) ? "Shit Bucket" : label;
            bucket.BucketScale = clampedScale;
            bucket.FillLevel = 1f;
            bucket._wispTimer = Random.Range(0.2f, 1.0f);
            bucket.BuildVisuals();
            bucket.ApplyFillVisual();

            if (playSpawnAnim)
            {
                bucket.TriggerSpawnAnimation();
            }
            return bucket;
        }

        private void BuildVisuals()
        {
            GameObject visRoot = new GameObject("VisualRoot");
            visRoot.transform.SetParent(transform, false);
            _visualRoot = visRoot.transform;

            // Galvanized bucket body (inner wall radius at y=0.36 is 0.241m)
            GameObject shell = new GameObject("BucketShell");
            shell.transform.SetParent(_visualRoot, false);
            shell.AddComponent<MeshFilter>().sharedMesh = ModAssets.BucketShellMesh;
            MeshRenderer shellMr = shell.AddComponent<MeshRenderer>();
            shellMr.sharedMaterial = ModAssets.BucketMetalMat;
            shellMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Rolled steel rim
            GameObject rim = new GameObject("BucketRim");
            rim.transform.SetParent(_visualRoot, false);
            rim.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            rim.AddComponent<MeshFilter>().sharedMesh = ModAssets.BucketRimMesh;
            MeshRenderer rimMr = rim.AddComponent<MeshRenderer>();
            rimMr.sharedMaterial = ModAssets.BucketRimMat;
            rimMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Wire bail handle resting slightly tilted
            GameObject handle = new GameObject("BucketHandle");
            handle.transform.SetParent(_visualRoot, false);
            handle.transform.localPosition = new Vector3(0f, 0.39f, 0f);
            handle.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            handle.AddComponent<MeshFilter>().sharedMesh = ModAssets.BucketHandleMesh;
            MeshRenderer handleMr = handle.AddComponent<MeshRenderer>();
            handleMr.sharedMaterial = ModAssets.BucketRimMat;
            handleMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _handleTransform = handle.transform;

            // Wet dark slurry matched angle-for-angle (20-seg) at r=0.2485: +4.5mm past inner wall (zero gap!) & 7.9mm inside outer wall (zero side clip!)
            GameObject slurry = new GameObject("ShitSlurry");
            slurry.transform.SetParent(_visualRoot, false);
            slurry.transform.localPosition = new Vector3(0f, MaxSlurryY, 0f);
            slurry.AddComponent<MeshFilter>().sharedMesh = ModAssets.BucketSlurryMesh;
            MeshRenderer slurryMr = slurry.AddComponent<MeshRenderer>();
            slurryMr.sharedMaterial = ModAssets.ShitDarkMat;
            slurryMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _slurryTransform = slurry.transform;

            // Curled realistic turds heaped neatly inside the top opening (kept well inside r <= 0.16m so nothing ever pokes out the sides!)
            Vector3[] logPos =
            {
                new Vector3(0.038f, 0.072f, 0.025f),
                new Vector3(-0.042f, 0.070f, -0.028f),
                new Vector3(0.005f, 0.105f, -0.005f),
                new Vector3(-0.022f, 0.082f, 0.042f)
            };
            Vector3[] logRot =
            {
                new Vector3(12f, 28f, 8f),
                new Vector3(-10f, 118f, -8f),
                new Vector3(6f, 68f, 14f),
                new Vector3(-12f, -38f, 10f)
            };
            _topLogs = new Transform[logPos.Length];
            for (int i = 0; i < logPos.Length; i++)
            {
                GameObject log = new GameObject($"ShitLog_{i}");
                log.transform.SetParent(slurry.transform, false);
                log.transform.localPosition = logPos[i];
                log.transform.localRotation = Quaternion.Euler(logRot[i]);
                log.transform.localScale = Vector3.one * (i == 2 ? 0.88f : 0.90f);
                log.AddComponent<MeshFilter>().sharedMesh = ModAssets.RealisticTurdMesh;
                MeshRenderer mr = log.AddComponent<MeshRenderer>();
                mr.sharedMaterial = (i % 2 == 0) ? ModAssets.ShitMainMat : ModAssets.ShitDarkMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _topLogs[i] = log.transform;
            }
        }

        private void ApplyFillVisual()
        {
            if (_slurryTransform == null) return;

            bool show = HasShit;
            if (_slurryTransform.gameObject.activeSelf != show)
            {
                _slurryTransform.gameObject.SetActive(show);
            }
            if (!show) return;

            // Match exact tapered bucket inner radius rInner(y) so slurry stays watertight with ZERO side or bottom clipping at every fill height!
            float localY = Mathf.Lerp(MinSlurryY, MaxSlurryY, FillLevel);
            float rInner = Mathf.Lerp(0.173f, 0.253f, Mathf.Clamp01((localY - 0.02f) / 0.40f));
            float xzScale = (rInner + 0.0045f) / 0.2485f;
            float yScale = Mathf.Lerp(0.45f, 1.0f, FillLevel);

            _baseSlurryScale = new Vector3(xzScale, yScale, xzScale);
            _slurryTransform.localPosition = new Vector3(0f, localY, 0f);
            if (_squishTimer <= 0f)
            {
                _slurryTransform.localScale = _baseSlurryScale;
            }

            if (_topLogs != null)
            {
                float logVis = Mathf.Clamp01((FillLevel - 0.10f) / 0.55f);
                for (int i = 0; i < _topLogs.Length; i++)
                {
                    if (_topLogs[i] == null) continue;
                    bool showLog = logVis > 0.04f;
                    if (_topLogs[i].gameObject.activeSelf != showLog) _topLogs[i].gameObject.SetActive(showLog);
                    if (showLog)
                    {
                        float baseS = (i == 2 ? 0.88f : 0.90f) * Mathf.Lerp(0.45f, 1.0f, logVis);
                        _topLogs[i].localScale = Vector3.one * baseS;
                    }
                }
            }
        }

        public void TriggerSpawnAnimation()
        {
            _spawnAnimActive = true;
            _spawnAnimTime = 0f;
            _spawnImpactFired = false;
            ApplySpawnPose(0f);
        }

        private void ApplySpawnPose(float t)
        {
            if (_visualRoot == null) return;

            if (t < DropPhaseDuration)
            {
                float u = Mathf.Clamp01(t / DropPhaseDuration);
                float dropCurve = 1f - u * u; // Gravity acceleration downward!
                float popScale = Mathf.Lerp(0.56f, 1.0f, Mathf.SmoothStep(0f, 1f, u));
                float stretchY = Mathf.Lerp(0.95f, 1.09f, u);
                float pinchXZ = 1f / Mathf.Sqrt(stretchY);

                _visualRoot.localPosition = new Vector3(0f, dropCurve * 0.34f, 0f);
                _visualRoot.localScale = new Vector3(popScale * pinchXZ, popScale * stretchY, popScale * pinchXZ);
                if (_handleTransform != null)
                {
                    _handleTransform.localRotation = Quaternion.Euler(Mathf.Lerp(74f, 62f, u), 0f, 0f);
                }
            }
            else
            {
                if (!_spawnImpactFired)
                {
                    _spawnImpactFired = true;
                    _squishTimer = 0.28f;
                    ModAssets.PlayRandomSoundAt(ModAssets.PlaceBucketClips, transform.position, 0.92f, 1.08f, 0.88f);
                    FxPool.EmitBucketSpawnBurst(transform.position, transform.up, BucketScale);
                }

                float u = Mathf.Clamp01((t - DropPhaseDuration) / (TotalSpawnDuration - DropPhaseDuration));
                // Heavy galvanized metal squash-and-stretch damped rebound on landing
                float damp = Mathf.Exp(-u * 5.4f);
                float wave = Mathf.Sin(u * Mathf.PI * 2.4f);
                float squashY = 1f - 0.15f * damp * Mathf.Cos(u * Mathf.PI * 2.0f) + 0.05f * damp * wave;
                float bulgeXZ = 1f / Mathf.Sqrt(Mathf.Max(0.75f, squashY));

                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localScale = new Vector3(bulgeXZ, squashY, bulgeXZ);

                if (_handleTransform != null)
                {
                    // Wire bail handle clatters down with realistic damped overshoot!
                    float handleAngle = 32f + 34f * Mathf.Exp(-u * 4.8f) * Mathf.Cos(u * Mathf.PI * 2.2f);
                    _handleTransform.localRotation = Quaternion.Euler(handleAngle, 0f, 0f);
                }
            }
        }

        public bool IsHandInGrabRange(Vector3 handPos, float extraGrabRadius)
        {
            float r = extraGrabRadius + 0.22f * BucketScale;
            return (handPos - GrabCenter).sqrMagnitude <= r * r;
        }

        public bool IsHandTouchingShitPile(Vector3 handPos)
        {
            if (!HasShit) return false;
            float r = 0.23f * BucketScale;
            return (handPos - SlurryTopWorldPos).sqrMagnitude <= r * r;
        }

        public bool TryScoop()
        {
            if (!HasShit)
            {
                // Hollow metallic clank so you immediately know the bucket is empty!
                ModAssets.PlayRandomSoundAt(ModAssets.PlaceBucketClips, GrabCenter, 1.28f, 1.48f, 0.45f);
                return false;
            }

            FillLevel = Mathf.Clamp01(FillLevel - FillPerScoop);
            if (FillLevel < 0.02f) FillLevel = 0f;

            ApplyFillVisual();
            _squishTimer = 0.24f;
            ModAssets.PlayRandomSoundAt(ModAssets.ScoopClips, SlurryTopWorldPos, 0.90f, 1.12f, 0.92f);
            FxPool.EmitSplatterBurst(SlurryTopWorldPos, transform.up, 5, 0.45f);

            if (NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastBucketFill(this, forceReliable: true);
            }
            return true;
        }

        public void SetFillFromNetwork(float newFill)
        {
            float prev = FillLevel;
            FillLevel = Mathf.Clamp01(newFill);
            if (FillLevel < 0.015f) FillLevel = 0f;
            ApplyFillVisual();

            if (FillLevel > prev + 0.03f)
            {
                _squishTimer = 0.22f;
                Vector3 top = SlurryTopWorldPos;
                ModAssets.PlayRandomSoundAt(ModAssets.WetFlopClips, top, 0.78f, 1.02f, 0.65f);
                FxPool.EmitSplatterBurst(top, transform.up, 5, 0.42f);
            }
        }

        public void TriggerRefillPlopImpact()
        {
            _squishTimer = 0.22f;
            Vector3 top = SlurryTopWorldPos;
            ModAssets.PlayRandomSoundAt(ModAssets.WetFlopClips, top, 0.76f, 1.04f, 0.78f);
            FxPool.EmitSplatterBurst(top, transform.up, 6, 0.45f);
            FxPool.EmitOdorWisp(top, 0.12f * BucketScale);
        }

        public void SetScale(float newScale)
        {
            BucketScale = Mathf.Clamp(newScale, 0.35f, 2.5f);
            transform.localScale = Vector3.one * BucketScale;
        }

        private void UpdateRefillFromStandingPlayer(float dt)
        {
            if (!Plugin.IsModActiveNow || IsFull)
            {
                _wasRefilling = false;
                return;
            }

            if (!TryGetLocalButtWorldPos(out Vector3 buttPos))
            {
                _wasRefilling = false;
                return;
            }

            Vector3 delta = buttPos - transform.position;
            float upDist = Vector3.Dot(delta, transform.up);
            Vector3 horiz = delta - transform.up * upDist;

            float standRadius = Mathf.Max(0.26f, 0.36f * BucketScale);
            bool insideBucket = horiz.sqrMagnitude <= standRadius * standRadius
                && upDist >= -0.18f * BucketScale
                && upDist <= 1.25f * BucketScale;

            if (!insideBucket)
            {
                _wasRefilling = false;
                return;
            }

            if (!_wasRefilling)
            {
                _wasRefilling = true;
                _refillDropTimer = 0.04f;
            }

            FillLevel = Mathf.Min(1f, FillLevel + RefillRatePerSecond * dt);
            ApplyFillVisual();

            _refillDropTimer -= dt;
            if (_refillDropTimer <= 0f)
            {
                _refillDropTimer = Random.Range(0.26f, 0.38f);
                SpawnRefillDropFromButt(buttPos);

                if (GorillaTagger.Instance != null)
                {
                    GorillaTagger.Instance.StartVibration(true, 0.12f, 0.06f);
                    GorillaTagger.Instance.StartVibration(false, 0.12f, 0.06f);
                }
            }

            if (IsFull)
            {
                _wasRefilling = false;
                TriggerRefillPlopImpact();
                ModAssets.PlayRandomSoundAt(ModAssets.SplatClips, SlurryTopWorldPos, 0.84f, 1.02f, 0.85f);
                if (GorillaTagger.Instance != null)
                {
                    GorillaTagger.Instance.StartVibration(true, 0.28f, 0.09f);
                    GorillaTagger.Instance.StartVibration(false, 0.28f, 0.09f);
                }
                if (NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastBucketFill(this, forceReliable: true);
                }
            }
            else if (Time.time >= _nextRefillNetSyncTime)
            {
                _nextRefillNetSyncTime = Time.time + 0.42f;
                if (NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastBucketFill(this, forceReliable: false);
                }
            }
        }

        private void SpawnRefillDropFromButt(Vector3 buttPos)
        {
            Vector3 target = SlurryTopWorldPos;
            Vector3 start = buttPos + new Vector3(Random.Range(-0.04f, 0.04f), 0f, Random.Range(-0.04f, 0.04f));
            // If standing super low right inside the rim, lift drop slightly above slurry so it visibly falls in!
            if (Vector3.Dot(start - target, transform.up) < 0.08f)
            {
                start = target + transform.up * (0.14f * BucketScale);
            }

            GameObject go = new GameObject("BucketRefillTurdDrop");
            go.transform.position = start;
            go.transform.rotation = Random.rotation;
            go.transform.localScale = Vector3.one * (Mathf.Clamp(BucketScale, 0.65f, 1.35f) * Random.Range(0.55f, 0.78f));
            go.AddComponent<MeshFilter>().sharedMesh = ModAssets.RealisticTurdMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Random.value > 0.45f ? ModAssets.ShitMainMat : ModAssets.ShitDarkMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            BucketRefillDrop drop = go.AddComponent<BucketRefillDrop>();
            drop.Init(this, target);
        }

        private static bool TryGetLocalButtWorldPos(out Vector3 buttPos)
        {
            RigHelper.MappedRigBones bones = RigHelper.GetLocalMappedBones();
            if (bones != null && bones.BodyPivot != null)
            {
                buttPos = bones.BodyPivot.TransformPoint(new Vector3(0f, -0.34f, -0.02f));
                return true;
            }
            if (GorillaTagger.Instance != null && GorillaTagger.Instance.bodyCollider != null)
            {
                buttPos = GorillaTagger.Instance.bodyCollider.transform.position - Vector3.up * 0.14f;
                return true;
            }
            if (BucketManager.TryGetPlayerHead(out Vector3 headPos, out _))
            {
                buttPos = headPos - Vector3.up * 0.46f;
                return true;
            }
            buttPos = Vector3.zero;
            return false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_spawnAnimActive)
            {
                _spawnAnimTime += dt;
                if (_spawnAnimTime >= TotalSpawnDuration)
                {
                    _spawnAnimActive = false;
                    if (_visualRoot != null)
                    {
                        _visualRoot.localPosition = Vector3.zero;
                        _visualRoot.localScale = Vector3.one;
                    }
                    if (_handleTransform != null)
                    {
                        _handleTransform.localRotation = Quaternion.Euler(32f, 0f, 0f);
                    }
                }
                else
                {
                    ApplySpawnPose(_spawnAnimTime);
                }
            }

            UpdateRefillFromStandingPlayer(dt);

            if (_squishTimer > 0f && _slurryTransform != null && _slurryTransform.gameObject.activeSelf)
            {
                _squishTimer -= dt;
                float t = Mathf.Clamp01(_squishTimer / 0.24f);
                float bounce = Mathf.Sin(t * Mathf.PI);
                // Vertical-only scoop/impact squish so slurry stays watertight against inner wall and NEVER clips outside!
                _slurryTransform.localScale = new Vector3(
                    _baseSlurryScale.x,
                    _baseSlurryScale.y * (1f - 0.14f * bounce),
                    _baseSlurryScale.z);
            }
            else if (_slurryTransform != null && _slurryTransform.gameObject.activeSelf && _slurryTransform.localScale != _baseSlurryScale)
            {
                _slurryTransform.localScale = _baseSlurryScale;
            }

            if (FillLevel > 0.08f)
            {
                _wispTimer -= dt;
                if (_wispTimer <= 0f)
                {
                    _wispTimer = Random.Range(0.75f, 1.35f);
                    FxPool.EmitOdorWisp(SlurryTopWorldPos, 0.14f * BucketScale);
                }
            }
        }
    }

    internal class BucketRefillDrop : MonoBehaviour
    {
        private ShitBucket _bucket;
        private Vector3 _targetPos;
        private float _velY;
        private float _age;
        private Vector3 _spin;

        public void Init(ShitBucket bucket, Vector3 targetPos)
        {
            _bucket = bucket;
            _targetPos = targetPos;
            _velY = -1.2f;
            _spin = Random.insideUnitSphere * 340f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > 0.8f || _bucket == null)
            {
                Destroy(gameObject);
                return;
            }

            _targetPos = _bucket.SlurryTopWorldPos;
            _velY -= 11.5f * dt;
            Vector3 p = transform.position;
            p.x = Mathf.MoveTowards(p.x, _targetPos.x, 1.6f * dt);
            p.z = Mathf.MoveTowards(p.z, _targetPos.z, 1.6f * dt);
            p.y += _velY * dt;
            transform.position = p;
            transform.Rotate(_spin * dt, Space.World);

            if (p.y <= _targetPos.y)
            {
                _bucket.TriggerRefillPlopImpact();
                Destroy(gameObject);
            }
        }
    }
}
