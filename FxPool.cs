using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Zero-allocation pooled particle & audio manager for 120Hz VR performance.
    /// Uses 4 shared world-space ParticleSystems and an 8-voice AudioSource ring buffer
    /// so splats, drips, licks, odor wisps, and sounds create ZERO GameObjects at runtime.
    /// </summary>
    public class FxPool : MonoBehaviour
    {
        public static FxPool Instance { get; private set; }

        private const int AudioPoolSize = 8;
        private AudioSource[] _audioPool;
        private int _audioCursor;

        private ParticleSystem _splatterChunksPs;
        private ParticleSystem _coloredChunksPs;
        private ParticleSystem _dripsPs;
        private ParticleSystem _lickSplashPs;
        private ParticleSystem _odorWispPs;

        private ParticleSystem.EmitParams _emitParams;

        private void Awake()
        {
            Instance = this;
            InitializeAudioPool();
        }

        private void InitializeAudioPool()
        {
            _audioPool = new AudioSource[AudioPoolSize];
            for (int i = 0; i < AudioPoolSize; i++)
            {
                GameObject go = new GameObject($"ShitAudioVoice_{i}");
                go.transform.SetParent(transform, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0.88f;
                src.minDistance = 1.4f;
                src.maxDistance = 22f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                _audioPool[i] = src;
            }
        }

        private void EnsureParticleSystems()
        {
            if (_splatterChunksPs != null) return;
            ModAssets.EnsureInitialized();

            // 1. Shared 3D Mesh Wet Splatter Chunks
            _splatterChunksPs = CreateSharedSystem("Pool_3DSplatterChunks", 96, useMesh: true, ModAssets.SplatterChunkMesh, ModAssets.ShitChunkParticleMat);
            var splatMain = _splatterChunksPs.main;
            splatMain.gravityModifier = 1.15f;
            splatMain.startRotation3D = true;
            var splatSize = _splatterChunksPs.sizeOverLifetime;
            splatSize.enabled = true;
            splatSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.25f));

            // 1b. Shared 3D Mesh Color-Matched Shit Chunks (for Paintbrawl Shit Mode)
            _coloredChunksPs = CreateSharedSystem("Pool_3DColoredShitChunks", 96, useMesh: true, ModAssets.SplatterChunkMesh, ModAssets.TintableChunkParticleMat);
            var colMain = _coloredChunksPs.main;
            colMain.gravityModifier = 1.15f;
            colMain.startRotation3D = true;
            var colSize = _coloredChunksPs.sizeOverLifetime;
            colSize.enabled = true;
            colSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.25f));

            // 2. Shared 3D Falling Wet Drips (from walls, player faces, and dirty hands)
            _dripsPs = CreateSharedSystem("Pool_3DWetDrips", 48, useMesh: true, ModAssets.SplatterChunkMesh, ModAssets.ShitChunkParticleMat);
            var dripMain = _dripsPs.main;
            dripMain.gravityModifier = 0.95f;
            var dripSize = _dripsPs.sizeOverLifetime;
            dripSize.enabled = true;
            dripSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.9f, 1f, 0.35f));

            // 3. Shared Wet Lick / Saliva Micro-Splash
            _lickSplashPs = CreateSharedSystem("Pool_LickSplash", 32, useMesh: false, null, ModAssets.SalivaParticleMat);
            var lickMain = _lickSplashPs.main;
            lickMain.gravityModifier = 0.85f;
            var lickCol = _lickSplashPs.colorOverLifetime;
            lickCol.enabled = true;
            Gradient lickGrad = new Gradient();
            lickGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
            lickCol.color = lickGrad;

            // 4. Shared Subtle Desaturated Odor Wisps (for buckets & fresh stains — NOT neon green!)
            _odorWispPs = CreateSharedSystem("Pool_OdorWisps", 48, useMesh: false, null, ModAssets.StinkWispMat);
            var wispMain = _odorWispPs.main;
            wispMain.gravityModifier = -0.02f;
            var wispCol = _odorWispPs.colorOverLifetime;
            wispCol.enabled = true;
            Gradient wispGrad = new Gradient();
            wispGrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.42f, 0.44f, 0.24f), 0f), new GradientColorKey(new Color(0.35f, 0.34f, 0.22f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.16f, 0.28f), new GradientAlphaKey(0f, 1f) });
            wispCol.color = wispGrad;
            var wispSize = _odorWispPs.sizeOverLifetime;
            wispSize.enabled = true;
            wispSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 1.85f));
        }

        private ParticleSystem CreateSharedSystem(string name, int maxParticles, bool useMesh, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;

            var em = ps.emission;
            em.enabled = false;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            if (useMesh && mesh != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Mesh;
                psr.mesh = mesh;
            }
            else
            {
                psr.renderMode = ParticleSystemRenderMode.Billboard;
            }
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
            return ps;
        }

        public static void EmitSplatterBurst(Vector3 pos, Vector3 normal, int count, float speedScale = 1f, Color? overrideColor = null)
        {
            if (Instance == null) return;
            Instance.EnsureParticleSystems();

            Vector3 n = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
            Vector3 t1 = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 t2 = Vector3.Cross(n, t1);

            ParticleSystem targetPs = overrideColor.HasValue ? Instance._coloredChunksPs : Instance._splatterChunksPs;
            Color baseCol = overrideColor ?? Color.white;

            int clamped = Mathf.Clamp(count, 2, 18);
            for (int i = 0; i < clamped; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                // Fan chunks mostly radially along the hit surface + slight bounce away from normal
                float radial = Random.Range(0.75f, 2.8f) * speedScale;
                float outward = Random.Range(0.25f, 1.35f) * speedScale;
                Vector3 vel = (t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang)) * radial + n * outward;

                Instance._emitParams.ResetPosition();
                Instance._emitParams.position = pos + n * 0.015f;
                Instance._emitParams.velocity = vel;
                Instance._emitParams.startSize = Random.Range(0.45f, 1.35f);
                Instance._emitParams.startLifetime = Random.Range(0.28f, 0.65f);
                if (overrideColor.HasValue)
                {
                    float shade = Random.Range(0.68f, 1.05f);
                    Instance._emitParams.startColor = new Color(
                        Mathf.Clamp01(baseCol.r * shade),
                        Mathf.Clamp01(baseCol.g * shade),
                        Mathf.Clamp01(baseCol.b * shade),
                        1f);
                }
                else
                {
                    Instance._emitParams.startColor = Color.Lerp(
                        new Color(0.26f, 0.14f, 0.05f, 1f),
                        new Color(0.16f, 0.08f, 0.025f, 1f),
                        Random.value);
                }
                Instance._emitParams.rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                Instance._emitParams.angularVelocity3D = Random.insideUnitSphere * 420f;
                targetPs.Emit(Instance._emitParams, 1);
            }
        }

        public static void EmitDrip(Vector3 pos, float sizeMul = 1f, Color? overrideColor = null)
        {
            if (Instance == null) return;
            Instance.EnsureParticleSystems();

            ParticleSystem targetPs = overrideColor.HasValue ? Instance._coloredChunksPs : Instance._dripsPs;
            Instance._emitParams.ResetPosition();
            Instance._emitParams.position = pos + Random.insideUnitSphere * 0.025f;
            Instance._emitParams.velocity = new Vector3(Random.Range(-0.08f, 0.08f), -Random.Range(0.15f, 0.45f), Random.Range(-0.08f, 0.08f));
            Instance._emitParams.startSize = Random.Range(0.32f, 0.62f) * sizeMul;
            Instance._emitParams.startLifetime = Random.Range(0.35f, 0.72f);
            if (overrideColor.HasValue)
            {
                Color c = overrideColor.Value;
                Instance._emitParams.startColor = new Color(c.r * 0.85f, c.g * 0.85f, c.b * 0.85f, 1f);
            }
            else
            {
                Instance._emitParams.startColor = new Color(0.22f, 0.115f, 0.04f, 1f);
            }
            Instance._emitParams.rotation3D = Vector3.zero;
            Instance._emitParams.angularVelocity3D = Random.insideUnitSphere * 120f;
            targetPs.Emit(Instance._emitParams, 1);
        }

        public static void EmitLickSplash(Vector3 pos, Vector3 normal)
        {
            if (Instance == null) return;
            Instance.EnsureParticleSystems();

            Vector3 n = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
            for (int i = 0; i < 3; i++)
            {
                Instance._emitParams.ResetPosition();
                Instance._emitParams.position = pos + Random.insideUnitSphere * 0.025f;
                Instance._emitParams.velocity = (n * 0.45f + Random.insideUnitSphere * 0.65f);
                Instance._emitParams.startSize = Random.Range(0.014f, 0.030f);
                Instance._emitParams.startLifetime = Random.Range(0.14f, 0.28f);
                Instance._emitParams.startColor = i == 0
                    ? new Color(0.86f, 0.92f, 0.96f, 0.55f)
                    : new Color(0.30f, 0.16f, 0.06f, 0.72f);
                Instance._lickSplashPs.Emit(Instance._emitParams, 1);
            }
        }

        public static void EmitOdorWisp(Vector3 pos, float radius = 0.12f)
        {
            if (Instance == null) return;
            Instance.EnsureParticleSystems();

            Vector2 ring = Random.insideUnitCircle * radius;
            Instance._emitParams.ResetPosition();
            Instance._emitParams.position = pos + new Vector3(ring.x, 0.02f, ring.y);
            Instance._emitParams.velocity = new Vector3(Random.Range(-0.06f, 0.06f), Random.Range(0.14f, 0.26f), Random.Range(-0.06f, 0.06f));
            Instance._emitParams.startSize = Random.Range(0.12f, 0.22f);
            Instance._emitParams.startLifetime = Random.Range(1.2f, 2.0f);
            Instance._emitParams.startColor = new Color(0.42f, 0.45f, 0.24f, 0.18f);
            Instance._emitParams.rotation3D = new Vector3(0f, 0f, Random.Range(0f, 360f));
            Instance._odorWispPs.Emit(Instance._emitParams, 1);
        }

        /// <summary>
        /// Tactile bucket landing burst: radial dust/mist ring at the floor contact + a small wet brown slosh from the rim!
        /// </summary>
        public static void EmitBucketSpawnBurst(Vector3 basePos, Vector3 up, float scale = 1f)
        {
            if (Instance == null) return;
            Instance.EnsureParticleSystems();

            Vector3 n = up.sqrMagnitude > 0.001f ? up.normalized : Vector3.up;
            Vector3 t1 = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 t2 = Vector3.Cross(n, t1);

            // 1. Subtle ground impact dust ring radiating outward around the bucket base
            const int dustCount = 10;
            for (int i = 0; i < dustCount; i++)
            {
                float ang = (i / (float)dustCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                Vector3 rad = t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang);
                Instance._emitParams.ResetPosition();
                Instance._emitParams.position = basePos + rad * (0.20f * scale) + n * (0.03f * scale);
                Instance._emitParams.velocity = rad * (Random.Range(0.55f, 1.05f) * scale) + n * Random.Range(0.08f, 0.24f);
                Instance._emitParams.startSize = Random.Range(0.13f, 0.22f) * scale;
                Instance._emitParams.startLifetime = Random.Range(0.35f, 0.58f);
                Instance._emitParams.startColor = new Color(0.68f, 0.64f, 0.55f, 0.34f);
                Instance._emitParams.rotation3D = new Vector3(0f, 0f, Random.Range(0f, 360f));
                Instance._odorWispPs.Emit(Instance._emitParams, 1);
            }

            // 2. Small wet shit slosh droplets popping gently out of the open bucket mouth on landing!
            Vector3 mouthPos = basePos + n * (0.41f * scale);
            for (int i = 0; i < 6; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector3 rad = t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang);
                Instance._emitParams.ResetPosition();
                Instance._emitParams.position = mouthPos + rad * (Random.Range(0.03f, 0.13f) * scale);
                Instance._emitParams.velocity = rad * Random.Range(0.32f, 0.85f) + n * Random.Range(0.65f, 1.35f);
                Instance._emitParams.startSize = Random.Range(0.45f, 0.85f) * Mathf.Clamp(scale, 0.65f, 1.4f);
                Instance._emitParams.startLifetime = Random.Range(0.28f, 0.52f);
                Instance._emitParams.startColor = Color.Lerp(
                    new Color(0.26f, 0.14f, 0.05f, 1f),
                    new Color(0.16f, 0.08f, 0.025f, 1f),
                    Random.value);
                Instance._emitParams.rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                Instance._emitParams.angularVelocity3D = Random.insideUnitSphere * 340f;
                Instance._splatterChunksPs.Emit(Instance._emitParams, 1);
            }
        }

        public static void PlaySoundAt(AudioClip clip, Vector3 position, float pitchMin = 0.92f, float pitchMax = 1.10f, float volumeMul = 1f)
        {
            if (clip == null || Instance == null || Instance._audioPool == null) return;
            float vol = (ModConfig.SoundVolume != null ? ModConfig.SoundVolume.Value : 0.85f) * volumeMul;
            if (vol <= 0.001f) return;

            AudioSource src = Instance._audioPool[Instance._audioCursor];
            Instance._audioCursor = (Instance._audioCursor + 1) % AudioPoolSize;
            if (src == null) return;

            src.transform.position = position;
            src.pitch = Random.Range(pitchMin, pitchMax);
            src.volume = Mathf.Clamp01(vol);
            src.clip = clip;
            src.Play();
        }
    }
}
