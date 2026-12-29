using System;
using UnityEngine;

namespace ShitBucketMod
{
    public static class ModAssets
    {
        public static bool Initialized { get; private set; }

        // Materials
        public static Material BucketMetalMat { get; private set; }
        public static Material BucketRimMat { get; private set; }
        public static Material ShitMainMat { get; private set; }
        public static Material ShitDarkMat { get; private set; }
        public static Material TintableShitMat { get; private set; }
        public static Material TintableChunkParticleMat { get; private set; }
        private static readonly System.Collections.Generic.Dictionary<int, Material> TintedShitMatCache = new System.Collections.Generic.Dictionary<int, Material>();
        public static Material ShitChunkParticleMat { get; private set; }
        public static Material StainDecalMat { get; private set; }
        public static Material TintableStainDecalMat { get; private set; }
        public static Material[] SmearWetMats { get; private set; }
        public static Material[] SmearMidMats { get; private set; }
        public static Material[] SmearDryMats { get; private set; }
        public static Material HandShitCutoutMat { get; private set; }
        public static Material GhostValidMat { get; private set; }
        public static Material GhostDeleteMat { get; private set; }
        public static Material GhostSlurryValidMat { get; private set; }
        public static Material GhostReticleValidMat { get; private set; }
        public static Material GhostReticleDeleteMat { get; private set; }
        public static Material LaserValidMat { get; private set; }
        public static Material LaserDeleteMat { get; private set; }
        public static Material LaserInvalidMat { get; private set; }
        public static Material StinkWispMat { get; private set; }
        public static Material SalivaParticleMat { get; private set; }

        // Meshes
        public static Mesh BucketShellMesh { get; private set; }
        public static Mesh BucketRimMesh { get; private set; }
        public static Mesh BucketHandleMesh { get; private set; }
        public static Mesh BucketSlurryMesh { get; private set; }
        public static Mesh RealisticTurdMesh { get; private set; }
        public static Mesh SplatterChunkMesh { get; private set; }
        public static Mesh Splat3DMesh { get; private set; }
        public static Mesh PileMoundMesh { get; private set; }
        public static Mesh WorldStainQuadMesh { get; private set; }
        public static Mesh SmearUnitQuadMesh { get; private set; }
        public static Mesh SmearCurvedFaceQuadMesh { get; private set; }
        public static Mesh PlacementRingMesh { get; private set; }
        public static Mesh[] SoftSmearBlobMeshes { get; private set; }
        public static Mesh[] SoftSmearBlobCurvedMeshes { get; private set; }

        // Embedded foley AudioClips (populated by SoundBank)
        public static AudioClip[] ScoopClips { get; private set; }
        public static AudioClip[] ThrowClips { get; private set; }
        public static AudioClip[] SplatClips { get; private set; }
        public static AudioClip[] WetFlopClips { get; private set; }
        public static AudioClip[] LickClips { get; private set; }
        public static AudioClip[] CleanWipeClips { get; private set; }
        public static AudioClip[] PlaceBucketClips { get; private set; }

        public static void EnsureInitialized()
        {
            if (Initialized
                && BucketShellMesh != null
                && PlacementRingMesh != null
                && ShitMainMat != null
                && TintableShitMat != null
                && LaserValidMat != null
                && GhostValidMat != null
                && HandShitCutoutMat != null)
            {
                return;
            }
            Initialized = true;

            Texture2D whiteTex = Persist(CreateSolidWhiteTexture());
            Texture2D metalTex = Persist(CreateGalvanizedMetalTexture(256, 256));
            Texture2D shitMainTex = Persist(CreateOrganicFecalTexture(256, 256, 101,
                new Color(0.27f, 0.145f, 0.055f),
                new Color(0.145f, 0.075f, 0.025f)));
            Texture2D shitDarkTex = Persist(CreateOrganicFecalTexture(256, 256, 307,
                new Color(0.20f, 0.105f, 0.038f),
                new Color(0.105f, 0.052f, 0.018f)));
            Texture2D shitNeutralTex = Persist(CreateOrganicFecalTexture(256, 256, 521,
                new Color(1.00f, 1.00f, 1.00f),
                new Color(0.65f, 0.65f, 0.65f)));

            Texture2D stainTex = Persist(CreateRealisticStainTexture(256));
            Texture2D handCutoutTex = Persist(CreateHandShitCutoutTexture(256));
            Texture2D wispTex = Persist(CreateSoftWispTexture(128));
            Texture2D dropTex = Persist(CreateSoftDropTexture(64));

            BucketMetalMat = Persist(CreateSurfaceMaterial(new Color(0.76f, 0.78f, 0.80f), metalTex));
            BucketRimMat = Persist(CreateSurfaceMaterial(new Color(0.56f, 0.59f, 0.62f), metalTex));

            ShitMainMat = Persist(CreateSurfaceMaterial(Color.white, shitMainTex));
            ShitDarkMat = Persist(CreateSurfaceMaterial(Color.white, shitDarkTex));
            TintableShitMat = Persist(CreateSurfaceMaterial(Color.white, shitNeutralTex));
            TintableChunkParticleMat = Persist(CreateParticleMaterial(shitNeutralTex));
            ShitChunkParticleMat = Persist(CreateSurfaceMaterial(new Color(0.25f, 0.13f, 0.045f), shitDarkTex));

            StainDecalMat = Persist(CreateStainMaterial(new Color(0.26f, 0.135f, 0.045f, 0.94f), stainTex));
            TintableStainDecalMat = Persist(CreateStainMaterial(Color.white, stainTex));
            SmearWetMats = new[]
            {
                Persist(CreateSmearBrushMat(Persist(CreateSmearBrushTexture(144, tier: 0, seed: 0.0f)))),
                Persist(CreateSmearBrushMat(Persist(CreateSmearBrushTexture(144, tier: 0, seed: 5.1f)))),
                Persist(CreateSmearBrushMat(Persist(CreateSmearBrushTexture(144, tier: 0, seed: 11.7f))))
            };
            SmearMidMats = new[]
            {
                Persist(CreateSmearBrushMat(Persist(CreateSmearBrushTexture(144, tier: 1, seed: 2.3f)))),
                Persist(CreateSmearBrushMat(Persist(CreateSmearBrushTexture(144, tier: 1, seed: 8.9f))))
            };
            SmearDryMats = new[]
            {
                Persist(CreateSmearBrushMat(Persist(CreateSmearBrushTexture(144, tier: 2, seed: 4.1f)))),
                Persist(CreateSmearBrushMat(Persist(CreateSmearBrushTexture(144, tier: 2, seed: 13.4f))))
            };
            HandShitCutoutMat = Persist(CreateUberCutoutMaterial(handCutoutTex, cutoff: 0.5f));

            GhostValidMat = Persist(CreateTransparentColorMat(new Color(0.24f, 0.90f, 0.44f, 0.34f), whiteTex));
            GhostSlurryValidMat = Persist(CreateTransparentColorMat(new Color(0.38f, 0.65f, 0.24f, 0.48f), whiteTex));
            GhostDeleteMat = Persist(CreateTransparentColorMat(new Color(1.00f, 0.42f, 0.14f, 0.46f), whiteTex));
            GhostReticleValidMat = Persist(CreateTransparentColorMat(new Color(0.32f, 1.00f, 0.54f, 0.84f), whiteTex));
            GhostReticleDeleteMat = Persist(CreateTransparentColorMat(new Color(1.00f, 0.44f, 0.14f, 0.90f), whiteTex));
            LaserValidMat = Persist(CreateTransparentColorMat(new Color(0.30f, 0.98f, 0.52f, 0.82f), whiteTex));
            LaserDeleteMat = Persist(CreateTransparentColorMat(new Color(1.00f, 0.48f, 0.14f, 0.88f), whiteTex));
            LaserInvalidMat = Persist(CreateTransparentColorMat(new Color(0.95f, 0.28f, 0.25f, 0.72f), whiteTex));

            StinkWispMat = Persist(CreateParticleMaterial(wispTex));
            SalivaParticleMat = Persist(CreateParticleMaterial(dropTex));

            // Lean procedural meshes optimized for 120Hz VR (all marked HideAndDontSave so room UnloadUnusedAssets never destroys them!)
            BucketShellMesh = Persist(BuildBucketShellMesh(20, 0.185f, 0.265f, 0.42f));
            BucketRimMesh = Persist(BuildTorusMesh(20, 8, 0.27f, 0.020f));
            BucketHandleMesh = Persist(BuildHandleArcMesh(14, 6, 0.278f, 0.010f));
            // Exact 20-seg match with BucketShellMesh: r=0.2485 sits +4.5mm past inner wall & 7.9mm inside outer wall.
            BucketSlurryMesh = Persist(BuildSlurrySurfaceMesh(20, 8, 0.2485f, 0.088f));

            RealisticTurdMesh = Persist(BuildRealisticTurdMesh(10, 14, 0.031f, 0.155f));
            SplatterChunkMesh = Persist(BuildOrganicChunkMesh(6, 5, 0.020f));
            Splat3DMesh = Persist(BuildCombined3DSplatMesh(18, 0.145f, 0.046f, concaveBack: 0.012f));
            PileMoundMesh = Persist(BuildPileMoundMesh(22, 10, 0.145f, 0.052f));
            WorldStainQuadMesh = Persist(BuildFlatQuadMesh(0.38f));
            SmearUnitQuadMesh = Persist(BuildRectQuadMesh(1.0f, 1.0f));
            SmearCurvedFaceQuadMesh = Persist(BuildCurvedFaceSmearQuadMesh(3, 3, 1.0f, 1.0f, 0.045f));
            PlacementRingMesh = Persist(BuildPlacementReticleMesh(32, innerR: 0.245f, outerR: 0.295f));
            SoftSmearBlobMeshes = new[]
            {
                Persist(BuildSoftSmearBlobMesh(0, 22, 7, peakZ: 0.0062f, bendDepth: 0f)),
                Persist(BuildSoftSmearBlobMesh(1, 22, 7, peakZ: 0.0058f, bendDepth: 0f)),
                Persist(BuildSoftSmearBlobMesh(2, 22, 7, peakZ: 0.0066f, bendDepth: 0f))
            };
            SoftSmearBlobCurvedMeshes = new[]
            {
                Persist(BuildSoftSmearBlobMesh(0, 22, 7, peakZ: 0.0050f, bendDepth: 0.0085f)),
                Persist(BuildSoftSmearBlobMesh(1, 22, 7, peakZ: 0.0046f, bendDepth: 0.0085f)),
                Persist(BuildSoftSmearBlobMesh(2, 22, 7, peakZ: 0.0054f, bendDepth: 0.0085f))
            };
        }

        private static T Persist<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) obj.hideFlags = HideFlags.HideAndDontSave;
            return obj;
        }

        /// <summary>
        /// Returns a cached GorillaTag/UberShader shit material tinted directly on the Material (_BaseColor & _Color)
        /// so SRP Batcher NEVER ignores the paint color! Quantized to 6-bit RGB so a full Paintbrawl room caches <= ~10 mats.
        /// </summary>
        public static Material GetTintedShitMaterial(Color color)
        {
            EnsureInitialized();
            int rq = Mathf.Clamp(Mathf.RoundToInt(color.r * 63f), 0, 63);
            int gq = Mathf.Clamp(Mathf.RoundToInt(color.g * 63f), 0, 63);
            int bq = Mathf.Clamp(Mathf.RoundToInt(color.b * 63f), 0, 63);
            int key = (rq << 12) | (gq << 6) | bq;

            if (TintedShitMatCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Color c = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);
            Material mat = Persist(new Material(TintableShitMat));
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            TintedShitMatCache[key] = mat;
            return mat;
        }

        private static Texture2D CreateSolidWhiteTexture()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color[] px = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public static void OverrideRealAudioClips(
            AudioClip[] scoop,
            AudioClip[] throwClips,
            AudioClip[] splat,
            AudioClip[] flop,
            AudioClip[] lick,
            AudioClip[] clean,
            AudioClip[] bucket)
        {
            if (scoop != null && scoop.Length > 0) ScoopClips = scoop;
            if (throwClips != null && throwClips.Length > 0) ThrowClips = throwClips;
            if (splat != null && splat.Length > 0) SplatClips = splat;
            if (flop != null && flop.Length > 0) WetFlopClips = flop;
            if (lick != null && lick.Length > 0) LickClips = lick;
            if (clean != null && clean.Length > 0) CleanWipeClips = clean;
            if (bucket != null && bucket.Length > 0) PlaceBucketClips = bucket;
        }

        private static Shader FindLitShader()
        {
            string[] candidates =
            {
                "GorillaTag/UberShader",
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Simple Lit",
                "Standard",
                "Sprites/Default"
            };
            foreach (string name in candidates)
            {
                Shader s = Shader.Find(name);
                if (s != null) return s;
            }
            return Shader.Find("Hidden/Internal-Colored");
        }

        private static Material CreateSurfaceMaterial(Color tint, Texture2D albedo)
        {
            Shader shader = FindLitShader();
            Material mat = new Material(shader);
            mat.hideFlags = HideFlags.HideAndDontSave;
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);

            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
                // ONLY enable _USE_TEXTURE — verified compiled variant in GorillaTag/UberShader.
                mat.EnableKeyword("_USE_TEXTURE");
            }

            return mat;
        }

        /// <summary>
        /// Exact Gorilla Tag compiled cutout material recipe (matching CircleFullNonSRP pid=121 in sharedassets0.assets):
        /// Uses GorillaTag/UberShaderNonSRP + all 4 verified cutout keywords, Cull Back (zero X-ray!), ZWrite On,
        /// _ColorSource=1 (Texture), _TransparencyMode=1 (Cutout), and dynamic _Cutoff dissolve!
        /// </summary>
        private static Material CreateUberCutoutMaterial(Texture2D tex, float cutoff)
        {
            Shader shader = Shader.Find("GorillaTag/UberShaderNonSRP")
                            ?? Shader.Find("GorillaTag/UberShader")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Unlit/Transparent Cutout")
                            ?? FindLitShader();
            Material mat = new Material(shader);
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                mat.EnableKeyword("_USE_TEXTURE");
            }
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_UV_SOURCE__UV0");
            mat.EnableKeyword("_GT_BASE_MAP_ATLAS_SLICE_SOURCE__PROPERTY");
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_AlphaToMask")) mat.SetFloat("_AlphaToMask", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
            if (mat.HasProperty("_TransparencyMode")) mat.SetInt("_TransparencyMode", 1);
            if (mat.HasProperty("_ColorSource")) mat.SetInt("_ColorSource", 1);
            if (mat.HasProperty("_UVSource")) mat.SetInt("_UVSource", 0);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", 1f);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", 0f);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = 2450;
            return mat;
        }

        private static Material CreateSmearBrushMat(Texture2D tex)
        {
            Material mat = CreateStainMaterial(Color.white, tex);
            mat.renderQueue = 3006;
            return mat;
        }

        private static Material CreateStainMaterial(Color tint, Texture2D tex)
        {
            Shader s = Shader.Find("Sprites/Default")
                       ?? Shader.Find("Universal Render Pipeline/Unlit")
                       ?? Shader.Find("UI/Default")
                       ?? FindLitShader();
            Material mat = new Material(s);
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (tex != null)
            {
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }
            mat.renderQueue = 3005;
            return mat;
        }

        private static Material CreateTransparentColorMat(Color color, Texture2D whiteTex)
        {
            Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? FindLitShader();
            Material mat = new Material(s);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (whiteTex != null)
            {
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", whiteTex);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", whiteTex);
            }
            mat.renderQueue = 3010;
            return mat;
        }

        private static Material CreateParticleMaterial(Texture2D tex)
        {
            Shader s = Shader.Find("Sprites/Default")
                       ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                       ?? Shader.Find("Particles/Standard Unlit")
                       ?? FindLitShader();
            Material mat = new Material(s);
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (tex != null)
            {
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }
            return mat;
        }

        // =================== HIGH-RES PROCEDURAL TEXTURES & NORMAL MAPS ===================

        private static float Fbm(float x, float y, float seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            for (int o = 0; o < 4; o++)
            {
                sum += Mathf.PerlinNoise(x * freq + seed * (o + 1) * 3.7f, y * freq + seed * (o + 1) * 5.3f) * amp;
                freq *= 2.05f;
                amp *= 0.5f;
            }
            return sum;
        }

        private static Texture2D CreateGalvanizedMetalTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < h; y++)
            {
                float ridge = 0.92f + 0.05f * Mathf.Sin(y * 0.22f);
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float v = (float)y / h;
                    float spangle = Mathf.Floor(Fbm(u * 14f, v * 14f, 2.3f) * 6f) / 6f;
                    float brush = Mathf.PerlinNoise(u * 6f, v * 48f);
                    float grime = Mathf.Clamp01((0.18f - v) * 3.5f) * Fbm(u * 9f, v * 9f, 7.1f);
                    float val = Mathf.Clamp01(ridge * (0.76f + 0.16f * spangle + 0.10f * brush));

                    Color metal = new Color(val * 0.96f, val * 0.98f, val * 1.02f, 1f);
                    Color dirt = new Color(0.24f, 0.17f, 0.10f, 1f);
                    tex.SetPixel(x, y, Color.Lerp(metal, dirt, grime * 0.55f));
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateOrganicFecalTexture(int w, int h, int seed, Color midBrown, Color deepBrown)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            Color warmEarthy = Color.Lerp(midBrown, new Color(0.38f, 0.24f, 0.08f), 0.35f);
            Color wetHighlight = Color.Lerp(midBrown, new Color(0.55f, 0.39f, 0.22f), 0.42f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float v = (float)y / h;

                    float macroLump = Fbm(u * 5.5f, v * 5.5f, seed * 0.13f);
                    float microBump = Fbm(u * 18f, v * 12f, seed * 0.37f);
                    float crease = Mathf.Abs(Mathf.PerlinNoise(u * 9f + seed, v * 3.5f + seed) - 0.5f) * 2f;
                    float fiber = Mathf.PerlinNoise(u * 26f + 1.4f, v * 6f + 8.1f);

                    float elev = Mathf.Clamp01(macroLump * 0.52f + microBump * 0.30f + crease * 0.18f);

                    Color c = Color.Lerp(deepBrown, midBrown, Mathf.SmoothStep(0.18f, 0.72f, elev));
                    c = Color.Lerp(c, warmEarthy, Mathf.Clamp01((fiber - 0.55f) * 1.6f) * 0.32f);

                    if (elev > 0.72f)
                    {
                        float sheen = Mathf.Clamp01((elev - 0.72f) / 0.25f);
                        c = Color.Lerp(c, wetHighlight, sheen * 0.28f);
                    }

                    float speck = Mathf.PerlinNoise(u * 38f + seed * 1.7f, v * 38f + seed * 2.9f);
                    if (speck > 0.87f && elev > 0.45f)
                    {
                        c = Color.Lerp(c, new Color(0.52f, 0.40f, 0.13f), (speck - 0.87f) * 3.8f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRealisticStainTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float half = (size - 1) * 0.5f;

            // Deterministic radiating splatter streaks
            Vector2[] splatDrops =
            {
                new Vector2(0.58f, 0.24f), new Vector2(-0.55f, 0.36f), new Vector2(0.32f, -0.62f),
                new Vector2(-0.42f, -0.50f), new Vector2(0.70f, -0.18f), new Vector2(-0.68f, -0.10f),
                new Vector2(0.10f, 0.72f), new Vector2(-0.18f, -0.74f), new Vector2(0.50f, 0.52f),
                new Vector2(-0.52f, 0.55f), new Vector2(0.48f, -0.48f), new Vector2(-0.22f, 0.65f)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    // Radial smear streaks + uneven organic boundary
                    float streak = Mathf.PerlinNoise(Mathf.Cos(ang) * 2.4f + 4.1f, Mathf.Sin(ang) * 2.4f + 7.3f);
                    float warp = Fbm((dx + 1f) * 2.5f, (dy + 1f) * 2.5f, 3.2f) - 0.5f;
                    float boundary = 0.44f + streak * 0.26f + warp * 0.22f;

                    // Gravity drip streak along -Y
                    if (dy < 0f && Mathf.Abs(dx) < 0.24f)
                    {
                        float drip = Mathf.Exp(-dx * dx * 38f) * 0.24f;
                        boundary += drip;
                    }

                    float mainMask = Mathf.Clamp01((boundary - r) * 8.5f);

                    // Discrete outlying splatter droplets
                    float dropMask = 0f;
                    for (int i = 0; i < splatDrops.Length; i++)
                    {
                        Vector2 d = new Vector2(dx, dy) - splatDrops[i];
                        float rad = 0.045f + (i % 3) * 0.022f;
                        // Slightly elongate droplets radially outward from center
                        Vector2 dir = splatDrops[i].normalized;
                        float along = Vector2.Dot(d, dir) * 0.55f;
                        float across = Vector2.Dot(d, new Vector2(-dir.y, dir.x));
                        float dd = Mathf.Sqrt(along * along + across * across);
                        dropMask = Mathf.Max(dropMask, Mathf.Clamp01((rad - dd) * 32f));
                    }

                    float alpha = Mathf.Clamp01(Mathf.Max(mainMask, dropMask * 0.92f));
                    // Realistic smeared thickness: darker thick brown core + slightly translucent smeared edges + internal streaks
                    float grain = Fbm((dx + 1f) * 6f, (dy + 1f) * 6f, 9.7f);
                    float thickness = Mathf.Clamp01((1f - r / Mathf.Max(0.2f, boundary)) * 0.9f + grain * 0.45f);
                    alpha *= Mathf.Lerp(0.48f, 0.98f, thickness);

                    float shade = Mathf.Lerp(0.95f, 0.48f, thickness);
                    Color c = new Color(shade, shade * 0.92f, shade * 0.82f, alpha);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return tex;
        }

        private static float CylindricalFbm(float u, float v, float freqU, float freqV, float seed)
        {
            // True horizontal-periodic FBM around the cylindrical hand unwrap (ZERO diagonal shear, 100% seamless at u=0/1!)
            float su = Mathf.Sin(u * Mathf.PI);
            float w = su * su;
            float u2 = u + 0.5f;
            if (u2 >= 1f) u2 -= 1f;
            float a = Fbm(u * freqU + 1.7f, v * freqV + 2.3f, seed);
            float b = Fbm(u2 * freqU + 11.3f, v * freqV + 7.9f, seed + 17.3f);
            return a * w + b * (1f - w);
        }

        /// <summary>
        /// All-around 256x256 Gorilla hand shit cutout texture (visually verified across 100%/60%/30%/15% on BOTH palm & back):
        /// - U (Repeat): seamless organic streaks/clumps around the entire hand (zero stretching on palm, back, or sides!)
        /// - V (Clamp): 0 = clean wrist cuff -> 0.5 = palm/back of hand -> 1 = heavily dipped knuckles & fingertips!
        /// - Alpha encodes smeared thickness so raising _Cutoff cleanly clears wrist & back first,
        ///   breaks up the palm into messy patches, and leaves dirty fingertips last!
        /// </summary>
        private static Texture2D CreateHandShitCutoutTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] height = new float[size, size];
            float[,] density = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;

                    float wu = (CylindricalFbm(u, v, 3.5f, 3.5f, 1.3f) - 0.5f) * 0.16f;
                    float wv = (CylindricalFbm(u, v, 3.5f, 3.5f, 2.9f) - 0.5f) * 0.16f;
                    float uw = u + wu;
                    if (uw < 0f) uw += 1f;
                    else if (uw >= 1f) uw -= 1f;
                    float vw = v + wv;

                    float macro = CylindricalFbm(uw, vw, 4.5f, 4.5f, 4.1f);
                    float streaks = CylindricalFbm(uw, vw, 9.5f, 3.8f, 6.7f);
                    float clumps = CylindricalFbm(uw, vw, 14.0f, 14.0f, 9.7f);

                    // Clean ragged wrist cuff at bottom (v < 0.16), rising into full dipped fingers/knuckles/palm!
                    float wrist = Mathf.SmoothStep(0.08f, 0.34f, v + (macro - 0.5f) * 0.30f + (streaks - 0.5f) * 0.14f);
                    float dipGrad = Mathf.Lerp(0.55f, 1.0f, Mathf.SmoothStep(0.18f, 0.78f, v));
                    float breakup = Mathf.Clamp01((macro * 0.46f + streaks * 0.30f + clumps * 0.24f - 0.16f) / 0.68f);
                    float dens = Mathf.Clamp01(wrist * dipGrad * (0.36f + 0.72f * breakup) + Mathf.SmoothStep(0.65f, 0.96f, v) * 0.16f);

                    density[x, y] = dens;
                    height[x, y] = Mathf.Clamp01(dens * 0.50f + clumps * 0.40f + streaks * 0.22f);
                }
            }

            Color cThin = new Color(0.36f, 0.22f, 0.075f, 1f);
            Color cMid = new Color(0.23f, 0.125f, 0.038f, 1f);
            Color cDark = new Color(0.11f, 0.056f, 0.016f, 1f);
            Color cSpec = new Color(0.55f, 0.40f, 0.22f, 1f);

            Vector3 lightDir = new Vector3(-0.35f, -0.60f, 0.72f).normalized;
            Vector3 halfDir = new Vector3(-0.20f, -0.35f, 0.91f).normalized;

            for (int y = 0; y < size; y++)
            {
                int ym = Mathf.Max(0, y - 1);
                int yp = Mathf.Min(size - 1, y + 1);
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float dx = (height[xp, y] - height[xm, y]) * 4.8f;
                    float dy = (height[x, yp] - height[x, ym]) * 4.8f;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;

                    float ndotl = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                    float ndoth = Mathf.Clamp01(Vector3.Dot(n, halfDir));
                    float h = height[x, y];
                    float dens = density[x, y];
                    float spec = Mathf.Pow(ndoth, 16f) * Mathf.SmoothStep(0.40f, 0.80f, h);

                    Color c = Color.Lerp(cThin, cMid, Mathf.SmoothStep(0.18f, 0.65f, dens));
                    c = Color.Lerp(c, cDark, Mathf.SmoothStep(0.50f, 0.90f, h) * 0.52f);

                    float shade = Mathf.Lerp(0.62f, 1.28f, ndotl);
                    c.r *= shade;
                    c.g *= shade;
                    c.b *= shade;

                    c = Color.Lerp(c, cSpec, spec * 0.60f);
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), dens));
                }
            }

            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Visually verified 3-tier heightfield-lit feathered brush decal texture for continuous shit smearing:
        /// - tier 0 (Wet): thick wet organic clots & finger-scraped ridges with crisp ragged side edges & soft feathered ends
        /// - tier 1 (Mid): streaky thinning finger-drag lines as shit runs low
        /// - tier 2 (Dry): broken grainy dry-brush skid marks as shit runs out!
        /// Local +Y (V) runs along the wipe direction; local X (U) runs across width.
        /// </summary>
        private static Texture2D CreateSmearBrushTexture(int size, int tier, float seed)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] hmap = new float[size, size];
            float[,] amap = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                float dv = (v - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float du = (u - 0.5f) * 2f;

                    float wu = (Fbm(u * 4.5f + 1.3f + seed, v * 3.2f + 4.1f, 1.1f) - 0.5f) * 0.28f;
                    float wv = (Fbm(u * 3.5f + 7.2f + seed, v * 3.5f + 2.4f, 2.3f) - 0.5f) * 0.28f;
                    float rEnv = Mathf.Sqrt((du * 1.12f + wu) * (du * 1.12f + wu) + (dv * 1.02f + wv) * (dv * 1.02f + wv));

                    float uWarp = u + (Fbm(u * 3.2f + seed, v * 2.5f + 5.1f, 3.1f) - 0.5f) * 0.16f;
                    float streakA = Fbm(uWarp * 11.0f + 2.1f + seed, v * 2.2f + 3.7f, 4.3f);
                    float streakB = Fbm(uWarp * 24.0f + 8.3f + seed, v * 3.4f + 1.2f, 6.1f);
                    float clump = Fbm(u * 7.0f + 4.2f + seed, v * 5.5f + 6.3f, 7.9f);
                    float grit = Fbm(u * 17.0f + 1.1f + seed, v * 14.0f + 9.2f, 9.7f);

                    float edgeN = (streakA - 0.5f) * 0.34f + (clump - 0.5f) * 0.24f;
                    float widthCut = 1f - Mathf.SmoothStep(0.52f, 0.96f, Mathf.Abs(du * 1.10f + wu) + edgeN);
                    float lenFeather = 1f - Mathf.SmoothStep(0.25f, 1.00f, Mathf.Abs(dv + wv * 0.5f));
                    float env = widthCut * lenFeather;

                    float a;
                    float h;
                    if (tier == 0)
                    {
                        float scrape = Mathf.SmoothStep(0.24f, 0.66f, streakA * 0.55f + clump * 0.45f);
                        float clot = Mathf.Pow(Mathf.SmoothStep(0.54f, 0.84f, clump * 0.62f + grit * 0.38f), 1.25f)
                                   * (1f - Mathf.SmoothStep(0.35f, 0.92f, rEnv));
                        a = Mathf.Clamp01(Mathf.Max(env * Mathf.Lerp(0.55f, 0.98f, scrape), clot * 0.98f));
                        h = Mathf.Clamp01(env * (0.35f + 0.42f * scrape) + clot * 0.68f + (grit - 0.5f) * 0.22f * env);
                    }
                    else if (tier == 1)
                    {
                        float skid = Mathf.SmoothStep(0.32f, 0.72f, streakA * 0.58f + streakB * 0.24f + clump * 0.26f);
                        a = Mathf.Clamp01(env * skid * 0.90f);
                        h = Mathf.Clamp01(a * 0.65f + clump * 0.25f * a);
                    }
                    else
                    {
                        float skid = Mathf.SmoothStep(0.45f, 0.78f, streakA * 0.54f + streakB * 0.32f + grit * 0.24f);
                        a = Mathf.Clamp01(env * skid * 0.82f);
                        h = Mathf.Clamp01(a * 0.52f + grit * 0.25f * a);
                    }

                    hmap[x, y] = h;
                    amap[x, y] = a;
                }
            }

            Color cThin = new Color(0.33f, 0.215f, 0.072f, 1f);
            Color cMid = new Color(0.20f, 0.115f, 0.036f, 1f);
            Color cDark = new Color(0.095f, 0.050f, 0.014f, 1f);
            Color cSpec = new Color(0.54f, 0.41f, 0.23f, 1f);

            Vector3 lightDir = new Vector3(-0.35f, -0.60f, 0.72f).normalized;
            Vector3 halfDir = new Vector3(-0.20f, -0.38f, 0.90f).normalized;

            for (int y = 0; y < size; y++)
            {
                int ym = Mathf.Max(0, y - 1);
                int yp = Mathf.Min(size - 1, y + 1);
                for (int x = 0; x < size; x++)
                {
                    int xm = Mathf.Max(0, x - 1);
                    int xp = Mathf.Min(size - 1, x + 1);

                    float dx = (hmap[xp, y] - hmap[xm, y]) * 4.6f;
                    float dy = (hmap[x, yp] - hmap[x, ym]) * 4.6f;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;

                    float ndotl = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                    float ndoth = Mathf.Clamp01(Vector3.Dot(n, halfDir));
                    float h = hmap[x, y];
                    float a = amap[x, y];
                    float spec = Mathf.Pow(ndoth, 20f) * Mathf.SmoothStep(0.35f, 0.80f, h) * (tier == 2 ? 0.25f : 1.0f);

                    Color c = Color.Lerp(cThin, cMid, Mathf.SmoothStep(0.14f, 0.55f, h));
                    c = Color.Lerp(c, cDark, Mathf.SmoothStep(0.48f, 0.86f, h) * 0.54f);
                    float sh = Mathf.Lerp(0.55f, 1.24f, ndotl);
                    c.r *= sh;
                    c.g *= sh;
                    c.b *= sh;
                    c = Color.Lerp(c, cSpec, spec * 0.62f);

                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), a));
                }
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSoftWispTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = Fbm((dx + 1f) * 2.2f, (dy + 1f) * 2.2f, 11.4f);
                    float a = Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) * Mathf.Lerp(0.3f, 1f, n);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.55f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSoftDropTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((0.88f - r) * 3.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        // =================== REALISTIC PROCEDURAL MESHES ===================

        private static Mesh BuildBucketShellMesh(int segments, float bottomR, float topR, float height)
        {
            Mesh mesh = new Mesh { name = "ShitBucketShell" };
            int ringVerts = segments + 1;
            int vertCount = ringVerts * 2 + ringVerts * 2 + (segments + 2) * 2;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[segments * 6 * 2 + segments * 3 * 2];

            int vi = 0;
            int ti = 0;

            int outerStart = vi;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                verts[vi] = new Vector3(c * bottomR, 0f, s * bottomR);
                uvs[vi] = new Vector2(u * 2f, 0f);
                colors[vi] = new Color(0.68f, 0.68f, 0.70f, 1f);
                vi++;
                verts[vi] = new Vector3(c * topR, height, s * topR);
                uvs[vi] = new Vector2(u * 2f, 1f);
                colors[vi] = new Color(0.95f, 0.96f, 0.98f, 1f);
                vi++;
            }
            for (int i = 0; i < segments; i++)
            {
                int a = outerStart + i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
            }

            int innerStart = vi;
            float inBot = bottomR - 0.012f;
            float inTop = topR - 0.012f;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                verts[vi] = new Vector3(c * inBot, 0.02f, s * inBot);
                uvs[vi] = new Vector2(u * 2f, 0f);
                colors[vi] = new Color(0.28f, 0.25f, 0.22f, 1f);
                vi++;
                verts[vi] = new Vector3(c * inTop, height, s * inTop);
                uvs[vi] = new Vector2(u * 2f, 1f);
                colors[vi] = new Color(0.55f, 0.54f, 0.53f, 1f);
                vi++;
            }
            for (int i = 0; i < segments; i++)
            {
                int a = innerStart + i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
            }

            int centerIdx = vi;
            verts[vi] = Vector3.zero;
            uvs[vi] = new Vector2(0.5f, 0.5f);
            colors[vi] = new Color(0.45f, 0.45f, 0.45f, 1f);
            vi++;
            int botRingStart = vi;
            for (int i = 0; i <= segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                verts[vi] = new Vector3(Mathf.Cos(ang) * bottomR, 0f, Mathf.Sin(ang) * bottomR);
                uvs[vi] = new Vector2(0.5f + 0.5f * Mathf.Cos(ang), 0.5f + 0.5f * Mathf.Sin(ang));
                colors[vi] = new Color(0.55f, 0.55f, 0.55f, 1f);
                vi++;
            }
            for (int i = 0; i < segments; i++)
            {
                tris[ti++] = centerIdx;
                tris[ti++] = botRingStart + i;
                tris[ti++] = botRingStart + i + 1;
            }

            // Upward-facing (+Y) inner metal bottom floor at y=0.02 so empty buckets have a solid watertight bottom!
            int innerCenterIdx = vi;
            verts[vi] = new Vector3(0f, 0.02f, 0f);
            uvs[vi] = new Vector2(0.5f, 0.5f);
            colors[vi] = new Color(0.24f, 0.22f, 0.20f, 1f);
            vi++;
            int innerBotRingStart = vi;
            float innerFloorR = inBot + 0.002f;
            for (int i = 0; i <= segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                verts[vi] = new Vector3(Mathf.Cos(ang) * innerFloorR, 0.02f, Mathf.Sin(ang) * innerFloorR);
                uvs[vi] = new Vector2(0.5f + 0.5f * Mathf.Cos(ang), 0.5f + 0.5f * Mathf.Sin(ang));
                colors[vi] = new Color(0.30f, 0.28f, 0.25f, 1f);
                vi++;
            }
            for (int i = 0; i < segments; i++)
            {
                tris[ti++] = innerCenterIdx;
                tris[ti++] = innerBotRingStart + i + 1;
                tris[ti++] = innerBotRingStart + i;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildTorusMesh(int majorSeg, int minorSeg, float majorR, float minorR)
        {
            Mesh mesh = new Mesh { name = "ShitBucketRim" };
            int vertCount = (majorSeg + 1) * (minorSeg + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[majorSeg * minorSeg * 6];

            int vi = 0;
            for (int i = 0; i <= majorSeg; i++)
            {
                float u = (float)i / majorSeg;
                float theta = u * Mathf.PI * 2f;
                float ct = Mathf.Cos(theta), st = Mathf.Sin(theta);
                for (int j = 0; j <= minorSeg; j++)
                {
                    float v = (float)j / minorSeg;
                    float phi = v * Mathf.PI * 2f;
                    float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                    float r = majorR + minorR * cp;
                    verts[vi] = new Vector3(r * ct, minorR * sp, r * st);
                    uvs[vi] = new Vector2(u * 3f, v);
                    float shade = Mathf.Lerp(0.62f, 1f, sp * 0.5f + 0.5f);
                    colors[vi] = new Color(shade, shade, shade, 1f);
                    vi++;
                }
            }

            int ti = 0;
            int stride = minorSeg + 1;
            for (int i = 0; i < majorSeg; i++)
            {
                for (int j = 0; j < minorSeg; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + j + 1;
                    int d = i * stride + j + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildHandleArcMesh(int arcSeg, int tubeSeg, float arcR, float tubeR)
        {
            Mesh mesh = new Mesh { name = "ShitBucketHandle" };
            int vertCount = (arcSeg + 1) * (tubeSeg + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[arcSeg * tubeSeg * 6];

            int vi = 0;
            for (int i = 0; i <= arcSeg; i++)
            {
                float u = (float)i / arcSeg;
                float theta = u * Mathf.PI;
                Vector3 center = new Vector3(Mathf.Cos(theta) * arcR, Mathf.Sin(theta) * arcR * 0.82f, 0f);
                Vector3 radial = new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0f).normalized;
                Vector3 side = Vector3.forward;
                for (int j = 0; j <= tubeSeg; j++)
                {
                    float v = (float)j / tubeSeg;
                    float phi = v * Mathf.PI * 2f;
                    verts[vi] = center + (radial * Mathf.Cos(phi) + side * Mathf.Sin(phi)) * tubeR;
                    uvs[vi] = new Vector2(u * 2f, v);
                    colors[vi] = new Color(0.75f, 0.77f, 0.80f, 1f);
                    vi++;
                }
            }

            int ti = 0;
            int stride = tubeSeg + 1;
            for (int i = 0; i < arcSeg; i++)
            {
                for (int j = 0; j < tubeSeg; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + j + 1;
                    int d = i * stride + j + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSlurrySurfaceMesh(int lonSeg, int latSeg, float radius, float height)
        {
            Mesh mesh = new Mesh { name = "BucketShitSlurry" };
            // Row 0 = 6.5cm tapered fill skirt tucked strictly between inner wall (0.231) and outer wall (0.244)
            // Row 1 = watertight rim seal at r=0.2485 (+4.5mm past inner wall 0.244, 7.9mm inside outer wall 0.2564!)
            int totalRings = latSeg + 1;
            int vertCount = (totalRings + 1) * (lonSeg + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[totalRings * lonSeg * 6];

            int vi = 0;
            for (int ring = 0; ring <= totalRings; ring++)
            {
                bool isSkirt = ring == 0;
                float v = isSkirt ? 0f : (float)(ring - 1) / latSeg;
                float phi = v * Mathf.PI * 0.5f;
                float r = isSkirt ? (radius - 0.0125f) : (Mathf.Cos(phi) * radius);
                float h = isSkirt ? -0.065f : (Mathf.Sin(phi) * height);
                for (int x = 0; x <= lonSeg; x++)
                {
                    float u = (float)x / lonSeg;
                    float theta = u * Mathf.PI * 2f;
                    float n = Fbm(Mathf.Cos(theta) * (1f - v) * 2.5f + 3f, Mathf.Sin(theta) * (1f - v) * 2.5f + 3f, 1.9f);
                    float edgeTaper = isSkirt ? 0f : Mathf.Sin(v * Mathf.PI);
                    // Only mound upward (>= 0) so the slurry never dips below the rim seal!
                    float yOff = n * 0.048f * edgeTaper;
                    verts[vi] = new Vector3(Mathf.Cos(theta) * r, h + yOff, Mathf.Sin(theta) * r);
                    uvs[vi] = new Vector2(0.5f + Mathf.Cos(theta) * (1f - v) * 0.5f, 0.5f + Mathf.Sin(theta) * (1f - v) * 0.5f);
                    float ao = isSkirt ? 0.42f : Mathf.Lerp(0.55f, 1.05f, v * 0.65f + n * 0.45f);
                    colors[vi] = new Color(ao, ao * 0.96f, ao * 0.92f, 1f);
                    vi++;
                }
            }

            int ti = 0;
            int stride = lonSeg + 1;
            for (int y = 0; y < totalRings; y++)
            {
                for (int x = 0; x < lonSeg; x++)
                {
                    int a = y * stride + x;
                    int b = a + 1;
                    int c = (y + 1) * stride + x + 1;
                    int d = (y + 1) * stride + x;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Realistic curved, organically pinched, tapered turd log centered around Z=0 so holding in palm feels natural
        private static Mesh BuildRealisticTurdMesh(int radialSeg, int lengthSeg, float baseRadius, float length)
        {
            Mesh mesh = new Mesh { name = "RealisticTurd" };
            int vertCount = (lengthSeg + 1) * (radialSeg + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[lengthSeg * radialSeg * 6];

            int vi = 0;
            for (int iz = 0; iz <= lengthSeg; iz++)
            {
                float v = (float)iz / lengthSeg; // 0 .. 1
                float z = (v - 0.5f) * length;

                // Rounded tapered tips (smooth organic pinch at both ends)
                float endEnvelope = Mathf.Sin(v * Mathf.PI);
                float tipProfile = Mathf.Pow(Mathf.Max(0.0005f, endEnvelope), 0.48f);

                // Irregular peristaltic lobes/pinches (not uniform sine rings!)
                float pinch1 = 0.17f * Mathf.Sin(v * Mathf.PI * 3.8f + 0.3f);
                float pinch2 = 0.11f * Mathf.Sin(v * Mathf.PI * 7.2f - 0.9f);
                float segFactor = 1f + (pinch1 + pinch2) * endEnvelope;

                // Natural curved crescent bend
                float bendX = Mathf.Sin(v * Mathf.PI) * 0.022f + Mathf.Sin(v * Mathf.PI * 2.1f) * 0.007f;
                float bendY = -Mathf.Pow((v - 0.5f) * 2f, 2f) * 0.014f;

                float rBase = baseRadius * tipProfile * segFactor;

                for (int ir = 0; ir <= radialSeg; ir++)
                {
                    float u = (float)ir / radialSeg;
                    float ang = u * Mathf.PI * 2f;

                    float lump = 1f
                        + 0.14f * Mathf.Sin(ang * 2f + v * 8.5f)
                        + 0.11f * Mathf.Cos(ang * 3f - v * 11.2f)
                        + 0.07f * Mathf.Sin(ang * 5f + v * 6.0f);

                    float r = rBase * lump;
                    float px = bendX + Mathf.Cos(ang) * r * 1.06f;
                    float py = bendY + Mathf.Sin(ang) * r * 0.92f;
                    verts[vi] = new Vector3(px, py, z);
                    uvs[vi] = new Vector2(u * 1.5f, v * 2.5f);

                    // Bake realistic crevice AO into vertex colors (pinches & underside darker, lumpy ridges brighter)
                    float creviceAO = Mathf.Clamp01(0.76f + (pinch1 + pinch2) * 0.75f + (lump - 1f) * 0.65f);
                    float topShade = Mathf.Lerp(0.76f, 1.08f, Mathf.Sin(ang) * 0.5f + 0.5f);
                    float cVal = Mathf.Clamp(creviceAO * topShade, 0.42f, 1.12f);
                    colors[vi] = new Color(cVal, cVal * 0.97f, cVal * 0.93f, 1f);
                    vi++;
                }
            }

            int ti = 0;
            int stride = radialSeg + 1;
            for (int iz = 0; iz < lengthSeg; iz++)
            {
                for (int ir = 0; ir < radialSeg; ir++)
                {
                    int a = iz * stride + ir;
                    int b = a + 1;
                    int c = (iz + 1) * stride + ir + 1;
                    int d = (iz + 1) * stride + ir;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Small organic wet splatter droplet/chunk mesh for 3D particle bursts and drips
        private static Mesh BuildOrganicChunkMesh(int lonSeg, int latSeg, float radius)
        {
            Mesh mesh = new Mesh { name = "ShitSplatterChunk" };
            int vertCount = (latSeg + 1) * (lonSeg + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[latSeg * lonSeg * 6];

            int vi = 0;
            for (int y = 0; y <= latSeg; y++)
            {
                float v = (float)y / latSeg;
                float phi = (v - 0.5f) * Mathf.PI;
                for (int x = 0; x <= lonSeg; x++)
                {
                    float u = (float)x / lonSeg;
                    float theta = u * Mathf.PI * 2f;
                    float nx = Mathf.Cos(phi) * Mathf.Cos(theta);
                    float ny = Mathf.Sin(phi);
                    float nz = Mathf.Cos(phi) * Mathf.Sin(theta);
                    float lump = 1f + 0.25f * Mathf.Sin(nx * 4f + ny * 3f) + 0.18f * Mathf.Cos(nz * 5f);
                    verts[vi] = new Vector3(nx * 1.15f, ny * 0.85f, nz) * (radius * lump);
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }

            int ti = 0;
            int stride = lonSeg + 1;
            for (int y = 0; y < latSeg; y++)
            {
                for (int x = 0; x < lonSeg; x++)
                {
                    int a = y * stride + x;
                    int b = a + 1;
                    int c = (y + 1) * stride + x + 1;
                    int d = (y + 1) * stride + x;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Single ultra-optimized 3D splat mesh combining organic jagged splatter lobes + lumpy raised 3D center dome
        /// into ONE mesh (~110 triangles, 1 draw call, zero child models).
        /// Slight concave back profile makes it hug curved Gorilla heads, chests, hands, and flat walls cleanly!
        /// Local +Z points outward along the hit surface normal.
        /// </summary>
        private static Mesh BuildCombined3DSplatMesh(int segments, float outerRadius, float peakHeight, float concaveBack)
        {
            Mesh mesh = new Mesh { name = $"Combined3DSplat_{outerRadius:F3}" };
            // 1 center peak + 3 concentric rings (mound shoulder, splat skirt, jagged outer lip)
            int vertCount = 1 + segments * 3;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[segments * 15];

            verts[0] = new Vector3(0f, 0f, peakHeight);
            uvs[0] = new Vector2(0.5f, 0.5f);
            colors[0] = new Color(1.06f, 1.03f, 0.99f, 1f);

            for (int i = 0; i < segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);

                float lobe = 0.74f
                    + 0.28f * Mathf.Sin(ang * 5f + 0.4f)
                    + 0.18f * Mathf.Cos(ang * 7f - 1.1f)
                    + 0.11f * Mathf.Sin(ang * 11f);
                float rOuter = outerRadius * Mathf.Clamp(lobe, 0.48f, 1.28f);
                float rMid = rOuter * 0.60f;
                float rInner = outerRadius * (0.30f + 0.05f * Mathf.Sin(ang * 3f + 0.8f));

                float lumpZ = 1f + 0.18f * Mathf.Sin(ang * 3f - 0.5f) + 0.12f * Mathf.Cos(ang * 4f);

                int idxInner = 1 + i;
                int idxMid = 1 + segments + i;
                int idxOuter = 1 + segments * 2 + i;

                // Inner raised bumpy dome shoulder
                verts[idxInner] = new Vector3(c * rInner, s * rInner, peakHeight * 0.76f * lumpZ);
                uvs[idxInner] = new Vector2(0.5f + c * 0.18f, 0.5f + s * 0.18f);
                colors[idxInner] = new Color(0.95f, 0.93f, 0.90f, 1f);

                // Mid flattened splat body
                verts[idxMid] = new Vector3(c * rMid, s * rMid, peakHeight * 0.30f * lumpZ - concaveBack * 0.35f);
                uvs[idxMid] = new Vector2(0.5f + c * 0.34f, 0.5f + s * 0.34f);
                colors[idxMid] = new Color(0.76f, 0.74f, 0.70f, 1f);

                // Outer jagged wet edge curving slightly backward to wrap around heads/hands cleanly
                verts[idxOuter] = new Vector3(c * rOuter, s * rOuter, 0.002f - concaveBack);
                uvs[idxOuter] = new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f);
                colors[idxOuter] = new Color(0.54f, 0.52f, 0.48f, 1f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a0 = 1 + i, a1 = 1 + next;
                int b0 = 1 + segments + i, b1 = 1 + segments + next;
                int c0 = 1 + segments * 2 + i, c1 = 1 + segments * 2 + next;

                // Clockwise from +Z (verified outward normal +Z):
                tris[ti++] = 0; tris[ti++] = a0; tris[ti++] = a1;

                tris[ti++] = a0; tris[ti++] = b1; tris[ti++] = a1;
                tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = b1;

                tris[ti++] = b0; tris[ti++] = c1; tris[ti++] = b1;
                tris[ti++] = b0; tris[ti++] = c0; tris[ti++] = c1;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Heavy, slumped, organically lumpy poop pile dome resting flush at Z=0 and rising along +Z (surface normal).
        /// Designed to scale along a natural volume-conserving curve (r ~ N^0.34, h ~ N^0.42) so growing piles
        /// look like realistic settled shit mountains instead of stretched floating discs!
        /// </summary>
        private static Mesh BuildPileMoundMesh(int lonSeg, int latSeg, float baseRadius, float baseHeight)
        {
            Mesh mesh = new Mesh { name = "OrganicPileMound" };
            int vertCount = (latSeg + 1) * (lonSeg + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[latSeg * lonSeg * 6];

            int vi = 0;
            for (int iy = 0; iy <= latSeg; iy++)
            {
                float v = (float)iy / latSeg; // 0 = outer floor skirt, 1 = crown peak
                float rFrac = Mathf.Cos(v * Mathf.PI * 0.5f);
                // Heavy settled dome curve: broad grounded skirt, organic soft peak
                float hFrac = Mathf.Pow(Mathf.Sin(v * Mathf.PI * 0.5f), 0.88f);

                for (int ix = 0; ix <= lonSeg; ix++)
                {
                    float u = (float)ix / lonSeg;
                    float ang = u * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);

                    // Irregular heavy drooping lobes around the base + coiled lumpy folds rising up the mound
                    float skirtLobe = 0.86f
                        + 0.14f * Mathf.Sin(ang * 3f + 0.5f)
                        + 0.10f * Mathf.Cos(ang * 5f - 1.2f)
                        + 0.06f * Mathf.Sin(ang * 7f + 0.3f);
                    float coilFold = 1f + 0.14f * Mathf.Sin(v * Mathf.PI * 5.2f + ang * 1.0f) * Mathf.Sin(v * Mathf.PI);
                    float lump = 0.90f + 0.22f * Fbm(ca * rFrac * 2.2f + 4.1f, sa * rFrac * 2.2f + 2.8f, 3.3f);

                    float r = baseRadius * rFrac * skirtLobe * (0.94f + 0.06f * coilFold);
                    float z = baseHeight * hFrac * coilFold * lump;
                    if (iy == 0) z = -0.002f; // Sink outer lip 2mm flush into surface -> ZERO floating gap!

                    verts[vi] = new Vector3(ca * r, sa * r, z);
                    uvs[vi] = new Vector2(0.5f + ca * rFrac * 0.65f, 0.5f + sa * rFrac * 0.65f);
                    float ao = Mathf.Lerp(0.58f, 1.06f, hFrac * 0.65f + (lump - 0.85f) * 1.1f);
                    colors[vi] = new Color(ao, ao * 0.97f, ao * 0.93f, 1f);
                    vi++;
                }
            }

            // Winding check along +Z: at ang=0, a=(r,0,z), b=ix+1 (+Y), c=iy+1,ix+1 (-X,+Y,+Z), d=iy+1 (-X,0,+Z).
            // (b-a)=(0,+dy,0), (c-a)=(-dx,+dy,+dz) -> Cross(b-a, c-a) = (+dy*dz, 0, +dy*dx) -> OUTWARD (+X, +Z)!
            int ti = 0;
            int stride = lonSeg + 1;
            for (int iy = 0; iy < latSeg; iy++)
            {
                for (int ix = 0; ix < lonSeg; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = (iy + 1) * stride + ix + 1;
                    int d = (iy + 1) * stride + ix;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildRectQuadMesh(float width, float height)
        {
            Mesh mesh = new Mesh { name = $"SmearRectQuad_{width:F2}x{height:F2}" };
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            mesh.vertices = new[]
            {
                new Vector3(-hw, -hh, 0f),
                new Vector3(-hw,  hh, 0f),
                new Vector3( hw,  hh, 0f),
                new Vector3( hw, -hh, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Gently concave 3x3 decal quad (center at Z=0, outer edges curving slightly back along -Z)
        /// so player face/snout/chest smear brush decals wrap cleanly onto curved Gorilla faces with ZERO sticking-out corners!
        /// </summary>
        private static Mesh BuildCurvedFaceSmearQuadMesh(int segX, int segY, float width, float height, float bendDepth)
        {
            Mesh mesh = new Mesh { name = "SmearCurvedFaceQuad" };
            int vertCount = (segY + 1) * (segX + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segY * segX * 6];

            int vi = 0;
            for (int iy = 0; iy <= segY; iy++)
            {
                float v = (float)iy / segY;
                float dy = (v - 0.5f) * 2f;
                for (int ix = 0; ix <= segX; ix++)
                {
                    float u = (float)ix / segX;
                    float dx = (u - 0.5f) * 2f;
                    float r2 = dx * dx + dy * dy;
                    float z = -bendDepth * r2;
                    verts[vi] = new Vector3((u - 0.5f) * width, (v - 0.5f) * height, z);
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }

            int ti = 0;
            int stride = segX + 1;
            for (int iy = 0; iy < segY; iy++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = (iy + 1) * stride + ix + 1;
                    int d = (iy + 1) * stride + ix;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Soft wet 3D smear blob: XY is a unit footprint (-0.5..0.5, scaled per stamp to width/length),
        /// Z is baked in real meters (peakZ thick). Smooth (1-t^2)^1.5 dome, gentle organic outline (no spikes),
        /// finger-drag grooves running along +Y (wipe direction), slightly thicker pressed start, and the outer
        /// ring sunk 1.5mm into the surface so it melts in with zero hard edge. bendDepth curves edges back for faces.
        /// </summary>
        private static Mesh BuildSoftSmearBlobMesh(int variant, int segments, int rings, float peakZ, float bendDepth)
        {
            Mesh mesh = new Mesh { name = $"SoftSmearBlob_{variant}_{(bendDepth > 0f ? "curved" : "flat")}" };
            int vertCount = 1 + rings * segments;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[segments * 3 + (rings - 1) * segments * 6];

            float p = variant * 2.17f + 0.6f;
            float grooveFreq = 2.2f + variant * 0.35f;

            verts[0] = new Vector3(0f, -0.04f, peakZ);
            uvs[0] = new Vector2(0.5f, 0.5f) * 0.65f;
            colors[0] = new Color(1.04f, 1.02f, 0.98f, 1f);

            for (int k = 1; k <= rings; k++)
            {
                float t = (float)k / rings;
                for (int i = 0; i < segments; i++)
                {
                    float a = (float)i / segments * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float edgeR = 1f + 0.075f * Mathf.Sin(a * 3f + p) + 0.05f * Mathf.Cos(a * 5f - p * 1.3f) + 0.03f * Mathf.Sin(a * 7f + p * 0.7f);
                    float x = ca * t * edgeR * 0.5f;
                    float y = sa * t * edgeR * 0.5f;

                    float dome = Mathf.Pow(Mathf.Max(0f, 1f - t * t), 1.5f);
                    float startBias = Mathf.Lerp(1.12f, 0.80f, Mathf.Clamp01(y + 0.5f));
                    float groove = 0.5f + 0.5f * Mathf.Cos((x + 0.5f) * Mathf.PI * 2f * grooveFreq + p);
                    float grooveDepth = 0.26f * groove * Mathf.SmoothStep(0.05f, 0.45f, t);
                    float lump = 1f + 0.10f * Mathf.Sin(x * 13f + y * 7f + p) + 0.07f * Mathf.Cos(y * 17f - x * 5f + p * 1.7f);

                    float z = peakZ * dome * startBias * (1f - grooveDepth) * lump;
                    if (k == rings) z = -0.0015f;
                    z -= bendDepth * t * t;

                    int idx = 1 + (k - 1) * segments + i;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(x + 0.5f, (y + 0.5f) * 1.4f) * 0.65f;
                    float ao = Mathf.Lerp(0.60f, 1.05f, dome) * (1f - grooveDepth * 0.55f);
                    colors[idx] = new Color(ao, ao * 0.97f, ao * 0.93f, 1f);
                }
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                tris[ti++] = 0; tris[ti++] = 1 + i; tris[ti++] = 1 + next;
            }
            for (int k = 1; k < rings; k++)
            {
                int inBase = 1 + (k - 1) * segments;
                int outBase = 1 + k * segments;
                for (int i = 0; i < segments; i++)
                {
                    int next = (i + 1) % segments;
                    int a0 = inBase + i, a1 = inBase + next;
                    int b0 = outBase + i, b1 = outBase + next;
                    tris[ti++] = a0; tris[ti++] = b1; tris[ti++] = a1;
                    tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = b1;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Crisp hollow ground target ring + 4 cardinal alignment ticks lying flat in XZ facing +Y
        /// so bucket placement shows the exact footprint clearly on floors, grass, and branches.
        /// </summary>
        private static Mesh BuildPlacementReticleMesh(int segments, float innerR, float outerR)
        {
            Mesh mesh = new Mesh { name = "PlacementTargetRing" };
            int ringVerts = (segments + 1) * 2;
            int tickVerts = 4 * 4;
            Vector3[] verts = new Vector3[ringVerts + tickVerts];
            Vector2[] uvs = new Vector2[ringVerts + tickVerts];
            int[] tris = new int[segments * 6 + 4 * 6];

            int vi = 0;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                verts[vi] = new Vector3(c * innerR, 0f, s * innerR);
                uvs[vi] = new Vector2(u, 0f);
                vi++;
                verts[vi] = new Vector3(c * outerR, 0f, s * outerR);
                uvs[vi] = new Vector2(u, 1f);
                vi++;
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
            }

            // 4 crisp cardinal tick markers pointing slightly outward from the ring
            float tickHalfW = 0.014f;
            float tickIn = outerR - 0.005f;
            float tickOut = outerR + 0.068f;
            for (int k = 0; k < 4; k++)
            {
                float ang = k * Mathf.PI * 0.5f;
                Vector3 rad = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 tan = new Vector3(-rad.z, 0f, rad.x);
                int bIdx = vi;
                verts[vi++] = rad * tickIn - tan * tickHalfW;
                verts[vi++] = rad * tickOut - tan * (tickHalfW * 0.55f);
                verts[vi++] = rad * tickOut + tan * (tickHalfW * 0.55f);
                verts[vi++] = rad * tickIn + tan * tickHalfW;
                uvs[bIdx] = new Vector2(0f, 0f);
                uvs[bIdx + 1] = new Vector2(0f, 1f);
                uvs[bIdx + 2] = new Vector2(1f, 1f);
                uvs[bIdx + 3] = new Vector2(1f, 0f);
                tris[ti++] = bIdx; tris[ti++] = bIdx + 2; tris[ti++] = bIdx + 1;
                tris[ti++] = bIdx; tris[ti++] = bIdx + 3; tris[ti++] = bIdx + 2;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildFlatQuadMesh(float size)
        {
            Mesh mesh = new Mesh { name = "WorldStainQuad" };
            float h = size * 0.5f;
            mesh.vertices = new[]
            {
                new Vector3(-h, -h, 0f),
                new Vector3(-h,  h, 0f),
                new Vector3( h,  h, 0f),
                new Vector3( h, -h, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static void PlayRandomSoundAt(AudioClip[] clips, Vector3 position, float pitchMin = 0.90f, float pitchMax = 1.12f, float volumeMul = 1f)
        {
            if (clips == null || clips.Length == 0) return;
            AudioClip chosen = clips[UnityEngine.Random.Range(0, clips.Length)];
            PlaySoundAt(chosen, position, pitchMin, pitchMax, volumeMul);
        }

        public static void PlaySoundAt(AudioClip clip, Vector3 position, float pitchMin = 0.92f, float pitchMax = 1.10f, float volumeMul = 1f)
        {
            FxPool.PlaySoundAt(clip, position, pitchMin, pitchMax, volumeMul);
        }
    }
}
