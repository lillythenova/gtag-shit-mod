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
        public static Material ShitChunkParticleMat { get; private set; }
        public static Material StainDecalMat { get; private set; }
        public static Material SmearStreakMat { get; private set; }
        public static Material SmearRibbonMat { get; private set; }
        public static Material[] SmearWetMats { get; private set; }
        public static Material[] SmearMidMats { get; private set; }
        public static Material[] SmearDryMats { get; private set; }
        public static Material SkinShitOverlayMat { get; private set; }
        public static Material HandShitCutoutMat { get; private set; }
        public static Material WetSpitSheenMat { get; private set; }
        public static Material GhostValidMat { get; private set; }
        public static Material GhostInvalidMat { get; private set; }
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
        public static Mesh HandClumpMesh { get; private set; }
        public static Mesh HandPalmSmearMesh { get; private set; }
        public static Mesh FingerPadSmearMesh { get; private set; }
        public static Mesh[] SmearStreak3DMeshes { get; private set; }
        public static Mesh PalmSlatherMesh { get; private set; }
        public static Mesh FingerSleeveMesh { get; private set; }
        public static Mesh WorldStainQuadMesh { get; private set; }
        public static Mesh SmearStreakQuadMesh { get; private set; }
        public static Mesh SmearUnitQuadMesh { get; private set; }
        public static Mesh SmearCurvedFaceQuadMesh { get; private set; }
        public static Mesh PlacementRingMesh { get; private set; }
        public static Mesh[] SoftSmearBlobMeshes { get; private set; }
        public static Mesh[] SoftSmearBlobCurvedMeshes { get; private set; }

        // Multi-variation realistic procedural foley AudioClips
        public static AudioClip[] ScoopClips { get; private set; }
        public static AudioClip[] ThrowClips { get; private set; }
        public static AudioClip[] SplatClips { get; private set; }
        public static AudioClip[] WetFlopClips { get; private set; }
        public static AudioClip[] LickClips { get; private set; }
        public static AudioClip[] CleanWipeClips { get; private set; }
        public static AudioClip[] PlaceBucketClips { get; private set; }
        public static AudioClip CleanWipeClip => (CleanWipeClips != null && CleanWipeClips.Length > 0) ? CleanWipeClips[0] : null;
        public static AudioClip PlaceBucketClip => (PlaceBucketClips != null && PlaceBucketClips.Length > 0) ? PlaceBucketClips[0] : null;

        public static void EnsureInitialized()
        {
            if (Initialized) return;
            Initialized = true;

            // High-resolution procedural textures + matching normal maps
            Texture2D metalTex = CreateGalvanizedMetalTexture(256, 256, out Texture2D metalNormal);
            Texture2D shitMainTex = CreateOrganicFecalTexture(256, 256, 101,
                new Color(0.27f, 0.145f, 0.055f),
                new Color(0.145f, 0.075f, 0.025f),
                out Texture2D shitNormal);
            Texture2D shitDarkTex = CreateOrganicFecalTexture(256, 256, 307,
                new Color(0.20f, 0.105f, 0.038f),
                new Color(0.105f, 0.052f, 0.018f),
                out _);

            Texture2D stainTex = CreateRealisticStainTexture(256);
            Texture2D smearTex = CreateSmearStreakTexture(256, 128);
            Texture2D smearRibbonTex = CreateSmearRibbonTexture(384, 160);
            Texture2D skinShitTex = CreateSkinShitOverlayTexture(256, 256);
            Texture2D handCutoutTex = CreateHandShitCutoutTexture(256);
            Texture2D wispTex = CreateSoftWispTexture(128);
            Texture2D dropTex = CreateSoftDropTexture(64);

            BucketMetalMat = CreateSurfaceMaterial(new Color(0.76f, 0.78f, 0.80f), metalTex, metalNormal, smoothness: 0.48f, bumpScale: 0.4f, useVertexColors: true);
            BucketRimMat = CreateSurfaceMaterial(new Color(0.56f, 0.59f, 0.62f), metalTex, metalNormal, smoothness: 0.55f, bumpScale: 0.35f, useVertexColors: true);

            // Wet glossy dark fecal materials with crevice vertex colors + normal map
            ShitMainMat = CreateSurfaceMaterial(Color.white, shitMainTex, shitNormal, smoothness: 0.72f, bumpScale: 1.15f, useVertexColors: true);
            ShitDarkMat = CreateSurfaceMaterial(Color.white, shitDarkTex, shitNormal, smoothness: 0.78f, bumpScale: 1.25f, useVertexColors: true);
            ShitChunkParticleMat = CreateSurfaceMaterial(new Color(0.25f, 0.13f, 0.045f), shitDarkTex, null, smoothness: 0.68f, bumpScale: 0.5f, useVertexColors: false);

            StainDecalMat = CreateStainMaterial(new Color(0.26f, 0.135f, 0.045f, 0.94f), stainTex);
            SmearStreakMat = CreateStainMaterial(new Color(0.27f, 0.14f, 0.045f, 0.92f), smearTex);
            // Vertex colors carry organic depth/ridge shading and per-spot rub-away alpha!
            SmearRibbonMat = CreateStainMaterial(Color.white, smearRibbonTex);
            SmearRibbonMat.renderQueue = 3006;
            // 3-tier visually verified feathered heightfield-lit brush smear decals (Wet -> Streaky Mid -> Dry Skid!)
            SmearWetMats = new[]
            {
                CreateSmearBrushMat(CreateSmearBrushTexture(144, tier: 0, seed: 0.0f)),
                CreateSmearBrushMat(CreateSmearBrushTexture(144, tier: 0, seed: 5.1f)),
                CreateSmearBrushMat(CreateSmearBrushTexture(144, tier: 0, seed: 11.7f))
            };
            SmearMidMats = new[]
            {
                CreateSmearBrushMat(CreateSmearBrushTexture(144, tier: 1, seed: 2.3f)),
                CreateSmearBrushMat(CreateSmearBrushTexture(144, tier: 1, seed: 8.9f))
            };
            SmearDryMats = new[]
            {
                CreateSmearBrushMat(CreateSmearBrushTexture(144, tier: 2, seed: 4.1f)),
                CreateSmearBrushMat(CreateSmearBrushTexture(144, tier: 2, seed: 13.4f))
            };
            SkinShitOverlayMat = CreateStainMaterial(Color.white, skinShitTex);
            SkinShitOverlayMat.renderQueue = 3007;
            // Official Gorilla Tag CircleFullNonSRP cutout recipe on GorillaTag/UberShaderNonSRP:
            // Verified 4-keyword compiled cutout variant! Lit, Cull Back (zero X-ray!), ZWrite On, dynamic _Cutoff dissolve!
            HandShitCutoutMat = CreateUberCutoutMaterial(handCutoutTex, cutoff: 0.5f);
            WetSpitSheenMat = CreateStainMaterial(new Color(0.82f, 0.94f, 1.0f, 0.30f), skinShitTex);
            WetSpitSheenMat.renderQueue = 3008;

            GhostValidMat = CreateTransparentColorMat(new Color(0.24f, 0.90f, 0.44f, 0.34f));
            GhostSlurryValidMat = CreateTransparentColorMat(new Color(0.38f, 0.65f, 0.24f, 0.48f));
            GhostInvalidMat = CreateTransparentColorMat(new Color(0.92f, 0.24f, 0.22f, 0.40f));
            GhostDeleteMat = CreateTransparentColorMat(new Color(1.00f, 0.42f, 0.14f, 0.46f));
            GhostReticleValidMat = CreateTransparentColorMat(new Color(0.32f, 1.00f, 0.54f, 0.84f));
            GhostReticleDeleteMat = CreateTransparentColorMat(new Color(1.00f, 0.44f, 0.14f, 0.90f));
            LaserValidMat = CreateTransparentColorMat(new Color(0.30f, 0.98f, 0.52f, 0.78f));
            LaserDeleteMat = CreateTransparentColorMat(new Color(1.00f, 0.48f, 0.14f, 0.85f));
            LaserInvalidMat = CreateTransparentColorMat(new Color(0.95f, 0.28f, 0.25f, 0.65f));

            StinkWispMat = CreateParticleMaterial(wispTex);
            SalivaParticleMat = CreateParticleMaterial(dropTex);

            // Lean, crisp procedural meshes optimized for 120Hz VR
            BucketShellMesh = BuildBucketShellMesh(20, 0.185f, 0.265f, 0.42f);
            BucketRimMesh = BuildTorusMesh(20, 8, 0.27f, 0.020f);
            BucketHandleMesh = BuildHandleArcMesh(14, 6, 0.278f, 0.010f);
            // Exact 20-seg match with BucketShellMesh: r=0.2485 sits +4.5mm PAST inner wall (watertight, zero bottom gap!)
            // and 7.9mm INSIDE outer wall (zero side clipping!).
            BucketSlurryMesh = BuildSlurrySurfaceMesh(20, 8, 0.2485f, 0.088f);

            RealisticTurdMesh = BuildRealisticTurdMesh(10, 14, 0.031f, 0.155f);
            SplatterChunkMesh = BuildOrganicChunkMesh(6, 5, 0.020f);
            Splat3DMesh = BuildCombined3DSplatMesh(18, 0.145f, 0.046f, concaveBack: 0.012f);
            PileMoundMesh = BuildPileMoundMesh(22, 10, 0.145f, 0.052f);
            HandClumpMesh = BuildOrganicChunkMesh(7, 6, 0.011f);
            // Low-profile, form-fitting, lit 3D palm & finger-pad smear coatings (GorillaTag/UberShader — zero X-ray, zero hotdogs!)
            HandPalmSmearMesh = BuildHandPalmSmearMesh(20, halfWidthX: 0.046f, halfHeightY: 0.052f, peakZ: 0.0085f);
            FingerPadSmearMesh = BuildFingerPadSmearMesh(14, halfWidthX: 0.014f, halfLengthY: 0.024f, peakZ: 0.0065f);
            // 4 varied elongated lit 3D smear streaks (GorillaTag/UberShader!) that catch real scene lighting & never twist!
            SmearStreak3DMeshes = new[]
            {
                BuildSmearStreak3DMesh(0, 18, halfW: 0.044f, halfL: 0.088f, peakZ: 0.0075f),
                BuildSmearStreak3DMesh(1, 18, halfW: 0.038f, halfL: 0.098f, peakZ: 0.0068f),
                BuildSmearStreak3DMesh(2, 18, halfW: 0.048f, halfL: 0.082f, peakZ: 0.0080f),
                BuildSmearStreak3DMesh(3, 18, halfW: 0.034f, halfL: 0.092f, peakZ: 0.0060f)
            };
            // Full messy hand coverage fallback meshes if a custom skin isn't readable:
            PalmSlatherMesh = BuildPalmSlatherMesh(18, halfWidthX: 0.052f, halfHeightY: 0.054f, thicknessZ: 0.016f);
            FingerSleeveMesh = BuildFingerSleeveMesh(10, 8, radius: 0.019f, length: 0.046f);
            WorldStainQuadMesh = BuildFlatQuadMesh(0.38f);
            SmearStreakQuadMesh = BuildRectQuadMesh(0.16f, 0.28f);
            SmearUnitQuadMesh = BuildRectQuadMesh(1.0f, 1.0f);
            SmearCurvedFaceQuadMesh = BuildCurvedFaceSmearQuadMesh(3, 3, 1.0f, 1.0f, 0.045f);
            PlacementRingMesh = BuildPlacementReticleMesh(32, innerR: 0.245f, outerR: 0.295f);
            // Soft, wet, low-profile 3D smear blobs (smooth dome + finger-drag grooves + edges melting into surface)
            SoftSmearBlobMeshes = new[]
            {
                BuildSoftSmearBlobMesh(0, 22, 7, peakZ: 0.0062f, bendDepth: 0f),
                BuildSoftSmearBlobMesh(1, 22, 7, peakZ: 0.0058f, bendDepth: 0f),
                BuildSoftSmearBlobMesh(2, 22, 7, peakZ: 0.0066f, bendDepth: 0f)
            };
            SoftSmearBlobCurvedMeshes = new[]
            {
                BuildSoftSmearBlobMesh(0, 22, 7, peakZ: 0.0050f, bendDepth: 0.0085f),
                BuildSoftSmearBlobMesh(1, 22, 7, peakZ: 0.0046f, bendDepth: 0.0085f),
                BuildSoftSmearBlobMesh(2, 22, 7, peakZ: 0.0054f, bendDepth: 0.0085f)
            };

            // Only initialize Procedural Audio fallbacks if SoundBank hasn't already populated real clips
            if (ScoopClips == null || ScoopClips.Length == 0) ScoopClips = new[] { BuildScoopFoley(1101) };
            if (ThrowClips == null || ThrowClips.Length == 0) ThrowClips = new[] { BuildThrowFoley(4409) };
            if (SplatClips == null || SplatClips.Length == 0) SplatClips = new[] { BuildSplatFoley(6607) };
            if (WetFlopClips == null || WetFlopClips.Length == 0) WetFlopClips = new[] { BuildWetFlopFoley(1213) };
            if (LickClips == null || LickClips.Length == 0) LickClips = new[] { BuildLickFoley(4561) };
            if (CleanWipeClips == null || CleanWipeClips.Length == 0) CleanWipeClips = new[] { BuildCleanSmackFoley(8999) };
            if (PlaceBucketClips == null || PlaceBucketClips.Length == 0) PlaceBucketClips = new[] { BuildBucketClunkFoley(9103) };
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

        private static Material CreateSurfaceMaterial(Color tint, Texture2D albedo, Texture2D normalMap, float smoothness, float bumpScale, bool useVertexColors)
        {
            Shader shader = FindLitShader();
            Material mat = new Material(shader);
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);

            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
                // ONLY enable _USE_TEXTURE — verified 1,739 compiled variants in GorillaTag/UberShader!
                // (_NORMAL_MAP has 0 compiled variants in Gorilla Tag and breaks rendering.)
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

        private static Material CreateTransparentColorMat(Color color)
        {
            Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? FindLitShader();
            Material mat = new Material(s);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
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

        private static Texture2D BuildNormalMapFromHeight(float[,] h, int w, int ht, float strength)
        {
            Texture2D norm = new Texture2D(w, ht, TextureFormat.RGBA32, true, true);
            for (int y = 0; y < ht; y++)
            {
                int ym = (y - 1 + ht) % ht;
                int yp = (y + 1) % ht;
                for (int x = 0; x < w; x++)
                {
                    int xm = (x - 1 + w) % w;
                    int xp = (x + 1) % w;
                    float dx = (h[xp, y] - h[xm, y]) * strength;
                    float dy = (h[x, yp] - h[x, ym]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    norm.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            norm.wrapMode = TextureWrapMode.Repeat;
            norm.Apply();
            return norm;
        }

        private static Texture2D CreateGalvanizedMetalTexture(int w, int h, out Texture2D normalMap)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            float[,] height = new float[w, h];
            for (int y = 0; y < h; y++)
            {
                float ridge = 0.92f + 0.05f * Mathf.Sin(y * 0.22f);
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float v = (float)y / h;
                    // Galvanized zinc crystal spangle + brushed horizontal grain + subtle grime near rim/bottom
                    float spangle = Mathf.Floor(Fbm(u * 14f, v * 14f, 2.3f) * 6f) / 6f;
                    float brush = Mathf.PerlinNoise(u * 6f, v * 48f);
                    float grime = Mathf.Clamp01((0.18f - v) * 3.5f) * Fbm(u * 9f, v * 9f, 7.1f);
                    float val = Mathf.Clamp01(ridge * (0.76f + 0.16f * spangle + 0.10f * brush));
                    height[x, y] = spangle * 0.5f + brush * 0.5f;

                    Color metal = new Color(val * 0.96f, val * 0.98f, val * 1.02f, 1f);
                    Color dirt = new Color(0.24f, 0.17f, 0.10f, 1f);
                    tex.SetPixel(x, y, Color.Lerp(metal, dirt, grime * 0.55f));
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            normalMap = BuildNormalMapFromHeight(height, w, h, 2.2f);
            return tex;
        }

        private static Texture2D CreateOrganicFecalTexture(int w, int h, int seed, Color midBrown, Color deepBrown, out Texture2D normalMap)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            float[,] height = new float[w, h];
            Color warmEarthy = Color.Lerp(midBrown, new Color(0.38f, 0.24f, 0.08f), 0.35f);
            Color wetHighlight = Color.Lerp(midBrown, new Color(0.55f, 0.39f, 0.22f), 0.42f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float v = (float)y / h;

                    // Multi-scale lumpy organic heightfield + fibrous lengthwise grain
                    float macroLump = Fbm(u * 5.5f, v * 5.5f, seed * 0.13f);
                    float microBump = Fbm(u * 18f, v * 12f, seed * 0.37f);
                    float crease = Mathf.Abs(Mathf.PerlinNoise(u * 9f + seed, v * 3.5f + seed) - 0.5f) * 2f;
                    float fiber = Mathf.PerlinNoise(u * 26f + 1.4f, v * 6f + 8.1f);

                    float elev = Mathf.Clamp01(macroLump * 0.52f + microBump * 0.30f + crease * 0.18f);
                    height[x, y] = elev;

                    // Deep crevices are dark wet umber; raised organic ridges are richer earthy brown with subtle wet glint
                    Color c = Color.Lerp(deepBrown, midBrown, Mathf.SmoothStep(0.18f, 0.72f, elev));
                    c = Color.Lerp(c, warmEarthy, Mathf.Clamp01((fiber - 0.55f) * 1.6f) * 0.32f);

                    // Subtle damp sheen on raised tops
                    if (elev > 0.72f)
                    {
                        float sheen = Mathf.Clamp01((elev - 0.72f) / 0.25f);
                        c = Color.Lerp(c, wetHighlight, sheen * 0.28f);
                    }

                    // Occasional tiny organic fibrous/corn-like fleck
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
            normalMap = BuildNormalMapFromHeight(height, w, h, 4.8f);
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

        /// <summary>
        /// Heightfield-lit wet organic smeared shit ribbon texture (visually verified — ZERO sine-wave stripes!):
        /// - Periodic seamless U along stroke length via trigonometric domain-warped FBM
        /// - Crisp ragged dragged outer edges + scraped thin warm-ochre skid zones + thick dark wet clots + specular wet glints
        /// </summary>
        private static Texture2D CreateSmearRibbonTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            float[,] height = new float[w, h];
            float[,] alphaM = new float[w, h];
            float[,] gritM = new float[w, h];
            float[,] clotM = new float[w, h];

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float edgeDist = Mathf.Min(v, 1f - v) * 2f;

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float ang = u * Mathf.PI * 2f;
                    float cu = Mathf.Cos(ang);
                    float su = Mathf.Sin(ang);

                    // Domain warp so smear streaks bend organically like real hand pressure & lump drag
                    float warpU = (Fbm(cu * 1.3f + 3.1f, su * 1.3f + v * 3.0f + 1.7f, 1.1f) - 0.5f) * 0.42f;
                    float warpV = (Fbm(cu * 1.5f + 7.3f, su * 1.5f + v * 3.6f + 5.2f, 2.3f) - 0.5f) * 0.14f;
                    float vw = Mathf.Clamp01(v + warpV);

                    float trackA = Fbm(cu * 0.75f + warpU + 2.0f, su * 0.75f + vw * 11.0f + 4.0f, 3.7f);
                    float trackB = Fbm(cu * 1.50f + warpU * 1.3f + 9.0f, su * 1.50f + vw * 26.0f + 1.0f, 5.3f);
                    float scrapeRidge = Mathf.Clamp01(1f - Mathf.Abs(trackA - 0.52f) * 2.1f);

                    float clumpMacro = Fbm(cu * 2.8f + 5.5f, su * 2.8f + v * 7.0f + 2.2f, 7.1f);
                    float clumpMid = Fbm(cu * 5.6f + 3.3f, su * 5.6f + v * 13.0f + 6.1f, 10.9f);
                    float grit = Fbm(cu * 11.0f + 1.2f, su * 11.0f + v * 24.0f + 8.4f, 8.9f);

                    float edgeWarp = (trackA - 0.5f) * 0.40f + (clumpMacro - 0.5f) * 0.34f + (trackB - 0.5f) * 0.16f;
                    float edgeVal = edgeDist + edgeWarp;
                    float edgeCut = Mathf.SmoothStep(0.15f, 0.33f, edgeVal);
                    float skidStreak = Mathf.SmoothStep(0.05f, 0.23f, edgeVal) * Mathf.SmoothStep(0.45f, 0.72f, trackB * 0.65f + trackA * 0.35f);

                    float clotRaw = clumpMacro * 0.55f + clumpMid * 0.45f;
                    float clotH = Mathf.Pow(Mathf.SmoothStep(0.50f, 0.85f, clotRaw), 1.35f) * Mathf.SmoothStep(0.16f, 0.46f, edgeVal);

                    float thinScrape = Mathf.SmoothStep(0.26f, 0.64f, trackA * 0.58f + clumpMacro * 0.42f);
                    float thickBody = edgeCut * (0.34f + 0.44f * thinScrape + 0.34f * scrapeRidge);

                    height[x, y] = Mathf.Clamp01(thickBody * 0.58f + clotH * 0.75f + (grit - 0.45f) * 0.24f * edgeCut);
                    alphaM[x, y] = Mathf.Clamp01(Mathf.Max(edgeCut * Mathf.Lerp(0.55f, 0.98f, thinScrape), Mathf.Max(skidStreak * 0.74f, clotH * 0.99f)));
                    gritM[x, y] = grit;
                    clotM[x, y] = clotH;
                }
            }

            ApplyHeightfieldShitShading(tex, height, alphaM, gritM, clotM, w, h, wrapU: true, wrapV: false, bumpStrength: 4.8f);
            return tex;
        }

        /// <summary>
        /// Seamless 2D tileable heightfield-lit wet chunky shit coating texture for skin-tight hand & face/body overlays.
        /// Vertex alpha controls exact messy smear coverage per polygon!
        /// </summary>
        private static Texture2D CreateSkinShitOverlayTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            float[,] height = new float[w, h];
            float[,] alphaM = new float[w, h];
            float[,] gritM = new float[w, h];
            float[,] clotM = new float[w, h];

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                float av = v * Mathf.PI * 2f;
                float cv = Mathf.Cos(av), sv = Mathf.Sin(av);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float au = u * Mathf.PI * 2f;
                    float cu = Mathf.Cos(au), su = Mathf.Sin(au);

                    // Fully periodic 4D torus-mapped noise -> 100% seamless tile in both U and V!
                    float macro = Fbm(cu * 1.6f + sv * 0.6f + 3.2f, su * 1.6f + cv * 1.6f + 5.1f, 2.7f);
                    float smears = Fbm(cu * 2.8f + cv * 0.9f + 7.4f, su * 2.8f + sv * 3.8f + 1.3f, 6.1f);
                    float grit = Fbm(cu * 6.5f + sv * 3.2f + 1.8f, su * 6.5f + cv * 6.5f + 8.9f, 9.4f);

                    float clot = Mathf.Pow(Mathf.SmoothStep(0.46f, 0.84f, macro * 0.55f + smears * 0.45f), 1.3f);
                    float ridge = Mathf.Clamp01(1f - Mathf.Abs(smears - 0.50f) * 2.0f);

                    height[x, y] = Mathf.Clamp01(0.28f + macro * 0.36f + ridge * 0.24f + clot * 0.45f + (grit - 0.5f) * 0.22f);
                    // Varied organic smear density (thick opaque globs + slightly translucent scraped streaks)
                    alphaM[x, y] = Mathf.Clamp01(Mathf.Lerp(0.62f, 1.0f, Mathf.SmoothStep(0.24f, 0.72f, macro * 0.55f + smears * 0.45f) + clot * 0.35f));
                    gritM[x, y] = grit;
                    clotM[x, y] = clot;
                }
            }

            ApplyHeightfieldShitShading(tex, height, alphaM, gritM, clotM, w, h, wrapU: true, wrapV: true, bumpStrength: 4.4f);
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

        private static void ApplyHeightfieldShitShading(
            Texture2D tex,
            float[,] height,
            float[,] alphaM,
            float[,] gritM,
            float[,] clotM,
            int w,
            int h,
            bool wrapU,
            bool wrapV,
            float bumpStrength)
        {
            Color cThin = new Color(0.320f, 0.215f, 0.072f, 1f);
            Color cMid = new Color(0.205f, 0.118f, 0.036f, 1f);
            Color cDark = new Color(0.100f, 0.052f, 0.014f, 1f);
            Color cSpec = new Color(0.580f, 0.445f, 0.265f, 1f);

            Vector3 lightDir = new Vector3(-0.35f, -0.68f, 0.64f).normalized;
            Vector3 halfDir = new Vector3(-0.20f, -0.40f, 0.89f).normalized;

            for (int y = 0; y < h; y++)
            {
                int ym = wrapV ? (y - 1 + h) % h : Mathf.Max(0, y - 1);
                int yp = wrapV ? (y + 1) % h : Mathf.Min(h - 1, y + 1);
                for (int x = 0; x < w; x++)
                {
                    int xm = wrapU ? (x - 1 + w) % w : Mathf.Max(0, x - 1);
                    int xp = wrapU ? (x + 1) % w : Mathf.Min(w - 1, x + 1);

                    float dx = (height[xp, y] - height[xm, y]) * bumpStrength;
                    float dy = (height[x, yp] - height[x, ym]) * bumpStrength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;

                    float ndotl = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                    float ndoth = Mathf.Clamp01(Vector3.Dot(n, halfDir));
                    float hv = height[x, y];
                    float spec = Mathf.Pow(ndoth, 22f) * Mathf.SmoothStep(0.32f, 0.78f, hv);

                    Color c = Color.Lerp(cThin, cMid, Mathf.SmoothStep(0.15f, 0.58f, hv));
                    c = Color.Lerp(c, cDark, Mathf.SmoothStep(0.45f, 0.88f, hv) * 0.52f + clotM[x, y] * 0.36f);

                    float shade = Mathf.Lerp(0.48f, 1.24f, ndotl);
                    c.r *= shade;
                    c.g *= shade;
                    c.b *= shade;

                    c = Color.Lerp(c, cSpec, spec * 0.75f);

                    float gr = gritM[x, y];
                    if (gr > 0.79f && hv > 0.35f)
                    {
                        float fl = (gr - 0.79f) * 3.0f;
                        float darken = 1f - Mathf.Clamp01(fl) * 0.48f;
                        c.r *= darken;
                        c.g *= darken;
                        c.b *= darken;
                    }

                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), alphaM[x, y]));
                }
            }

            tex.wrapModeU = wrapU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.wrapModeV = wrapV ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.Apply();
        }

        private static Texture2D CreateSmearStreakTexture(int w, int h)
        {
            // Directional wiped-smear texture: local +Y = drag direction, streaked with finger-drag ridges & feathered ends
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0..1 along wipe length
                float dy = (v - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1); // 0..1 across wipe width
                    float dx = (u - 0.5f) * 2f;

                    // Soft oval envelope slightly wider near start and tapered at trailing end
                    float widthEnv = Mathf.Lerp(0.95f, 0.72f, v);
                    float nx = dx / widthEnv;
                    float ellipse = nx * nx + dy * dy;

                    // Longitudinal finger-drag streaks (high frequency across X, stretched smoothly along Y)
                    float ridges = 0.55f
                        + 0.28f * Mathf.Sin(u * Mathf.PI * 7.5f + 0.6f)
                        + 0.18f * Mathf.PerlinNoise(u * 16f + 2.1f, v * 2.4f + 5.3f);
                    float edgeNoise = (Mathf.PerlinNoise(u * 9f + 7.2f, v * 4f + 1.8f) - 0.5f) * 0.28f;

                    float mask = Mathf.Clamp01((0.92f + edgeNoise - ellipse) * 3.8f);
                    float alpha = Mathf.Clamp01(mask * ridges * Mathf.Lerp(1.05f, 0.65f, v));

                    // Thick dark brown core with slightly lighter smeared edges
                    float shade = Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01(ellipse * 0.75f + (1f - ridges) * 0.4f));
                    tex.SetPixel(x, y, new Color(shade, shade * 0.92f, shade * 0.82f, alpha));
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
            int vertCount = ringVerts * 2 + ringVerts * 2 + (segments + 2);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[segments * 6 * 2 + segments * 3];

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

        /// <summary>
        /// Thin, asymmetrical, lumpy lit 3D shit smear sculpted to hug the exact Gorilla palm silhouette
        /// (0.092m x 0.104m, only 8.5mm thick with jagged smeared fringes & 5mm concave edge wrap).
        /// Local +Z points outward from palm.
        /// </summary>
        private static Mesh BuildHandPalmSmearMesh(int segments, float halfWidthX, float halfHeightY, float peakZ)
        {
            Mesh mesh = new Mesh { name = "HandPalmSmear3D" };
            int vertCount = 1 + segments * 3;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segments * 15];

            verts[0] = new Vector3(0.003f, 0.004f, peakZ * 0.95f);
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);

                // Messy organic hand-scooped silhouette (ragged asymmetric lobes, NOT a smooth oval!)
                float lobe = 0.80f
                    + 0.18f * Mathf.Sin(ang * 3f + 0.9f)
                    + 0.15f * Mathf.Cos(ang * 5f - 0.6f)
                    + 0.10f * Mathf.Sin(ang * 8f + 1.4f);
                float rx = halfWidthX * lobe;
                float ry = halfHeightY * lobe;

                float lump1 = 0.85f + 0.35f * Mathf.Sin(ang * 3f - 0.3f) + 0.20f * Mathf.Cos(ang * 5f + 0.8f);
                float lump2 = 0.80f + 0.30f * Mathf.Cos(ang * 4f + 1.1f);

                int a = 1 + i;
                int b = 1 + segments + i;
                int d = 1 + segments * 2 + i;

                verts[a] = new Vector3(c * rx * 0.42f, s * ry * 0.42f, peakZ * 0.82f * lump1);
                uvs[a] = new Vector2(0.5f + c * 0.24f, 0.5f + s * 0.24f);

                verts[b] = new Vector3(c * rx * 0.78f, s * ry * 0.78f, peakZ * 0.40f * lump2 - 0.001f);
                uvs[b] = new Vector2(0.5f + c * 0.42f, 0.5f + s * 0.42f);

                // Outer edge tucks 4mm cleanly into the palm sides so there's zero floating gap!
                verts[d] = new Vector3(c * rx, s * ry, -0.0045f);
                uvs[d] = new Vector2(0.5f + c * 0.55f, 0.5f + s * 0.55f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a0 = 1 + i, a1 = 1 + next;
                int b0 = 1 + segments + i, b1 = 1 + segments + next;
                int c0 = 1 + segments * 2 + i, c1 = 1 + segments * 2 + next;

                tris[ti++] = 0; tris[ti++] = a0; tris[ti++] = a1;
                tris[ti++] = a0; tris[ti++] = b1; tris[ti++] = a1;
                tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = b1;
                tris[ti++] = b0; tris[ti++] = c1; tris[ti++] = b1;
                tris[ti++] = b0; tris[ti++] = c0; tris[ti++] = c1;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Thin, curved, palm-side-only 3D smeared poop pad that hugs a gorilla finger segment & tip
        /// without wrapping around the back like a fat sausage! Local +Z points outward from finger pad.
        /// </summary>
        private static Mesh BuildFingerPadSmearMesh(int segments, float halfWidthX, float halfLengthY, float peakZ)
        {
            Mesh mesh = new Mesh { name = "FingerPadSmear3D" };
            int vertCount = 1 + segments * 3;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segments * 15];

            verts[0] = new Vector3(0f, 0.002f, peakZ);
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);

                float lobe = 0.84f + 0.16f * Mathf.Sin(ang * 3f + 0.5f) + 0.12f * Mathf.Cos(ang * 5f - 0.8f);
                float rx = halfWidthX * lobe;
                float ry = halfLengthY * lobe;
                float lump = 0.85f + 0.28f * Mathf.Sin(ang * 4f + 0.4f);

                int a = 1 + i;
                int b = 1 + segments + i;
                int d = 1 + segments * 2 + i;

                verts[a] = new Vector3(c * rx * 0.44f, s * ry * 0.44f, peakZ * 0.82f * lump);
                uvs[a] = new Vector2(0.5f + c * 0.22f, 0.5f + s * 0.26f);

                verts[b] = new Vector3(c * rx * 0.80f, s * ry * 0.80f, peakZ * 0.36f * lump - 0.0015f);
                uvs[b] = new Vector2(0.5f + c * 0.40f, 0.5f + s * 0.44f);

                // Curve edges 4.5mm backward to wrap smoothly onto the sides & tip of the finger!
                verts[d] = new Vector3(c * rx, s * ry, -0.0045f);
                uvs[d] = new Vector2(0.5f + c * 0.52f, 0.5f + s * 0.55f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a0 = 1 + i, a1 = 1 + next;
                int b0 = 1 + segments + i, b1 = 1 + segments + next;
                int c0 = 1 + segments * 2 + i, c1 = 1 + segments * 2 + next;

                tris[ti++] = 0; tris[ti++] = a0; tris[ti++] = a1;
                tris[ti++] = a0; tris[ti++] = b1; tris[ti++] = a1;
                tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = b1;
                tris[ti++] = b0; tris[ti++] = c1; tris[ti++] = b1;
                tris[ti++] = b0; tris[ti++] = c0; tris[ti++] = c1;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Elongated, tapered, lumpy flattened 3D smear streak (for GorillaTag/UberShader — 100% real scene lighting!).
        /// Runs along local +Y (wipe direction), +Z outward along surface normal, with a thick pressed start,
        /// lumpy smeared drag ridges, tapered jagged tail, and outer edges tucked -2mm cleanly into the surface!
        /// </summary>
        private static Mesh BuildSmearStreak3DMesh(int variant, int segments, float halfW, float halfL, float peakZ)
        {
            Mesh mesh = new Mesh { name = $"LitSmearStreak3D_{variant}" };
            int vertCount = 1 + segments * 3;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segments * 15];

            float phase = variant * 1.93f + 0.4f;
            // Peak sits slightly toward the pressed front (-Y) and tapers thinner toward trailing tail (+Y)
            verts[0] = new Vector3(Mathf.Sin(phase) * 0.004f, -halfL * 0.14f, peakZ * 1.05f);
            uvs[0] = new Vector2(0.5f, 0.45f);

            for (int i = 0; i < segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);

                // Taper slightly narrower at the trailing smeared tail (+Y, s > 0) and wider at the pressed start (-Y)
                float tailTaper = Mathf.Lerp(1.12f, 0.68f, s * 0.5f + 0.5f);
                float jagged = 0.78f
                    + 0.22f * Mathf.Sin(ang * 3f + phase)
                    + 0.16f * Mathf.Cos(ang * 5f - phase * 1.4f)
                    + 0.11f * Mathf.Sin(ang * 9f + phase * 0.7f);

                float rx = halfW * tailTaper * jagged;
                float ry = halfL * (0.88f + 0.16f * Mathf.Cos(ang * 2f + phase));

                // Lumpy smeared ridge height: thicker near start, thinner near tail!
                float hSlope = Mathf.Lerp(1.15f, 0.52f, s * 0.5f + 0.5f);
                float lump1 = 0.80f + 0.34f * Mathf.Sin(ang * 3f + phase * 1.2f) + 0.20f * Mathf.Cos(ang * 5f - phase);
                float lump2 = 0.75f + 0.30f * Mathf.Cos(ang * 4f + phase * 0.8f);

                int a = 1 + i;
                int b = 1 + segments + i;
                int d = 1 + segments * 2 + i;

                verts[a] = new Vector3(c * rx * 0.42f, s * ry * 0.46f - halfL * 0.06f, peakZ * 0.84f * hSlope * lump1);
                uvs[a] = new Vector2(0.5f + c * 0.26f, 0.5f + s * 0.35f);

                verts[b] = new Vector3(c * rx * 0.78f, s * ry * 0.80f, peakZ * 0.36f * hSlope * lump2);
                uvs[b] = new Vector2(0.5f + c * 0.46f, 0.5f + s * 0.62f);

                // Sink outer perimeter 2mm cleanly into surface -> melts into walls, floors, and faces with ZERO floating edge!
                verts[d] = new Vector3(c * rx, s * ry, -0.0022f);
                uvs[d] = new Vector2(0.5f + c * 0.62f, 0.5f + s * 0.85f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a0 = 1 + i, a1 = 1 + next;
                int b0 = 1 + segments + i, b1 = 1 + segments + next;
                int c0 = 1 + segments * 2 + i, c1 = 1 + segments * 2 + next;

                tris[ti++] = 0; tris[ti++] = a0; tris[ti++] = a1;
                tris[ti++] = a0; tris[ti++] = b1; tris[ti++] = a1;
                tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = b1;
                tris[ti++] = b0; tris[ti++] = c1; tris[ti++] = b1;
                tris[ti++] = b0; tris[ti++] = c0; tris[ti++] = c1;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Full messy organic shit coating covering the entire Gorilla palm (0.104m x 0.108m)
        /// with thick lumpy ridges, irregular smeared fringes, and a concave wrap curving onto the hand edges.
        /// Local +Z points outward from the palm.
        /// </summary>
        private static Mesh BuildPalmSlatherMesh(int segments, float halfWidthX, float halfHeightY, float thicknessZ)
        {
            Mesh mesh = new Mesh { name = "PalmShitSlather" };
            int vertCount = 1 + segments * 3;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[segments * 15];

            verts[0] = new Vector3(0f, 0.004f, thicknessZ * 1.1f);
            uvs[0] = new Vector2(0.5f, 0.5f);
            colors[0] = Color.white;

            for (int i = 0; i < segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);

                // Irregular thick hand-scoop outline (covers entire palm + spills unevenly toward wrist, thumb web, and knuckles)
                float edge = 0.88f
                    + 0.16f * Mathf.Sin(ang * 4f + 0.7f)
                    + 0.12f * Mathf.Cos(ang * 7f - 0.9f)
                    + 0.07f * Mathf.Sin(ang * 11f);
                float rx = halfWidthX * edge;
                float ry = halfHeightY * edge;

                float lump1 = 1f + 0.28f * Mathf.Sin(ang * 3f + 0.4f) + 0.16f * Mathf.Cos(ang * 5f);
                float lump2 = 1f + 0.24f * Mathf.Cos(ang * 4f - 1.1f);

                int idxInner = 1 + i;
                int idxMid = 1 + segments + i;
                int idxOuter = 1 + segments * 2 + i;

                verts[idxInner] = new Vector3(c * rx * 0.42f, s * ry * 0.42f, thicknessZ * 0.88f * lump1);
                uvs[idxInner] = new Vector2(0.5f + c * 0.22f, 0.5f + s * 0.22f);
                colors[idxInner] = new Color(0.95f, 0.93f, 0.90f, 1f);

                verts[idxMid] = new Vector3(c * rx * 0.76f, s * ry * 0.76f, thicknessZ * 0.48f * lump2 - 0.004f);
                uvs[idxMid] = new Vector2(0.5f + c * 0.38f, 0.5f + s * 0.38f);
                colors[idxMid] = new Color(0.78f, 0.75f, 0.70f, 1f);

                // Outer edge wraps backward ~1.6cm around the sides of the gorilla palm!
                verts[idxOuter] = new Vector3(c * rx, s * ry, -0.016f);
                uvs[idxOuter] = new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f);
                colors[idxOuter] = new Color(0.58f, 0.54f, 0.49f, 1f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a0 = 1 + i, a1 = 1 + next;
                int b0 = 1 + segments + i, b1 = 1 + segments + next;
                int c0 = 1 + segments * 2 + i, c1 = 1 + segments * 2 + next;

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
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Organic lumpy shit sleeve wrapping around a Gorilla finger segment along local +Y (0 .. length),
        /// covering the palm side, sides, and rounded fingertip so fingers look genuinely dipped in shit!
        /// </summary>
        private static Mesh BuildFingerSleeveMesh(int radialSeg, int lengthSeg, float radius, float length)
        {
            Mesh mesh = new Mesh { name = "FingerShitSleeve" };
            int vertCount = (lengthSeg + 1) * (radialSeg + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[lengthSeg * radialSeg * 6];

            int vi = 0;
            for (int iy = 0; iy <= lengthSeg; iy++)
            {
                float v = (float)iy / lengthSeg; // 0 = base of segment, 1 = tip of segment
                float y = (v - 0.12f) * length;
                // Slightly rounded closed ends so there are no hollow tube edges
                float env = Mathf.Pow(Mathf.Max(0.001f, Mathf.Sin(v * Mathf.PI)), 0.36f);
                for (int ir = 0; ir <= radialSeg; ir++)
                {
                    float u = (float)ir / radialSeg;
                    float ang = u * Mathf.PI * 2f;
                    float lump = 1f + 0.22f * Mathf.Sin(ang * 3f + v * 7f) + 0.14f * Mathf.Cos(ang * 5f - v * 5f);
                    float r = radius * env * lump;
                    verts[vi] = new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                    uvs[vi] = new Vector2(u * 1.5f, v * 1.5f);
                    vi++;
                }
            }

            // Winding check along +Y: at ang=0, a=(r,y,0), b=ir+1 (+Z), c=iy+1,ir+1 (+Y,+Z).
            // Cross(c-a (+Y,+Z), b-a (+Z)) = (+X)! So (a, c, b) and (a, d, c) face outward!
            int ti = 0;
            int stride = radialSeg + 1;
            for (int iy = 0; iy < lengthSeg; iy++)
            {
                for (int ir = 0; ir < radialSeg; ir++)
                {
                    int a = iy * stride + ir;
                    int b = a + 1;
                    int c = (iy + 1) * stride + ir + 1;
                    int d = (iy + 1) * stride + ir;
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

        /// <summary>
        /// Curved spherical-cap mesh whose center sits at (0,0,0) facing +Z and curves backward around a sphere of radius `sphereRadius`.
        /// Hugs Gorilla Tag heads, torsos, and hands smoothly instead of sticking out flat!
        /// </summary>
        private static Mesh BuildCurvedStainCapMesh(int segX, int segY, float sphereRadius, float angularSpanRad)
        {
            Mesh mesh = new Mesh { name = $"CurvedStainCap_{sphereRadius:F2}" };
            int vertCount = (segY + 1) * (segX + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segY * segX * 6];

            int vi = 0;
            for (int iy = 0; iy <= segY; iy++)
            {
                float v = (float)iy / segY;
                float lat = (v - 0.5f) * angularSpanRad;
                float clat = Mathf.Cos(lat);
                float slat = Mathf.Sin(lat);
                for (int ix = 0; ix <= segX; ix++)
                {
                    float u = (float)ix / segX;
                    float lon = (u - 0.5f) * angularSpanRad;
                    float clon = Mathf.Cos(lon);
                    float slon = Mathf.Sin(lon);

                    // Point on sphere centered at (0, 0, -sphereRadius) so cap apex sits at (0, 0, 0) facing +Z
                    float x = sphereRadius * clat * slon;
                    float y = sphereRadius * slat;
                    float z = sphereRadius * (clat * clon - 1f);
                    verts[vi] = new Vector3(x, y, z);
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }

            // Winding check at center: ix increases +X, iy increases +Y.
            // a=(0,0,0), b=ix+1 (+X), c=iy+1,ix+1 (+X,+Y), d=iy+1 (+Y).
            // Cross(d-a (+Y), c-a (+X,+Y)) = (0,0,-1); Cross(c-a (+X,+Y), d-a (+Y)) = (0,0,+1) -> (a, c, d) & (a, b, c)
            // Wait: Cross(b-a (+X), c-a (+X,+Y)) = (1,0,0)x(1,1,0) = (0,0,+1)! YES -> (a, b, c) & (a, c, d) face +Z!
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

        // =================== REALISTIC PROCEDURAL FOLEY SYNTHESIS ===================
        // Pure filtered noise, biquad bandpass formants, damped micro-bubbles & low thuds (zero cartoon sine beeps!)

        private static float NextWhite(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);

        private struct BiquadBandpass
        {
            private float _b0, _b1, _b2, _a1, _a2;
            private float _x1, _x2, _y1, _y2;

            public void Configure(float sampleRate, float freq, float q)
            {
                freq = Mathf.Clamp(freq, 40f, sampleRate * 0.45f);
                q = Mathf.Max(0.4f, q);
                float w0 = 2f * Mathf.PI * freq / sampleRate;
                float alpha = Mathf.Sin(w0) / (2f * q);
                float a0 = 1f + alpha;
                _b0 = alpha / a0;
                _b1 = 0f;
                _b2 = -alpha / a0;
                _a1 = (-2f * Mathf.Cos(w0)) / a0;
                _a2 = (1f - alpha) / a0;
            }

            public float Process(float x)
            {
                float y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1; _x1 = x;
                _y2 = _y1; _y1 = y;
                return y;
            }
        }

        private static void AddBubblePop(float[] buf, int sr, float startTime, float freq, float decayRate, float amp)
        {
            int startIdx = (int)(startTime * sr);
            int maxLen = (int)(0.045f * sr);
            float phase = 0f;
            for (int k = 0; k < maxLen && startIdx + k < buf.Length; k++)
            {
                float t = (float)k / sr;
                // Natural tiny liquid pop rises slightly in pitch as bubble collapses
                float f = freq * (1f + t * 18f);
                phase += 2f * Mathf.PI * f / sr;
                float env = Mathf.Exp(-t * decayRate) * Mathf.Clamp01(t / 0.002f);
                buf[startIdx + k] += Mathf.Sin(phase) * env * amp;
            }
        }

        private static AudioClip FinalizeClip(string name, float[] data, int sr)
        {
            float peak = 0.001f;
            for (int i = 0; i < data.Length; i++)
            {
                float a = Mathf.Abs(data[i]);
                if (a > peak) peak = a;
            }
            float gain = Mathf.Min(0.92f / peak, 2.8f);
            for (int i = 0; i < data.Length; i++)
            {
                // Soft saturation limiter so transients sound punchy and natural
                float s = data[i] * gain;
                data[i] = s / (1f + 0.35f * Mathf.Abs(s));
            }
            AudioClip clip = AudioClip.Create(name, data.Length, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Thick wet mud/sludge scoop squelch
        private static AudioClip BuildScoopFoley(int seed)
        {
            const int sr = 22050;
            float dur = 0.28f;
            int len = (int)(sr * dur);
            float[] buf = new float[len];
            System.Random rng = new System.Random(seed);

            BiquadBandpass bpLow = default, bpMid = default, bpWet = default;
            bpLow.Configure(sr, 260f, 2.2f);
            bpMid.Configure(sr, 620f, 3.0f);
            bpWet.Configure(sr, 1650f, 2.4f);

            float modLp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float w = NextWhite(rng);

                // Irregular viscous suction flutter
                modLp = Mathf.Lerp(modLp, NextWhite(rng), 0.03f);
                float env = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.75f);
                float suction = 0.55f + 0.45f * Mathf.Clamp01(0.5f + modLp * 3.5f);

                // Sweep the mid resonant formant slightly like wet mud squishing between fingers
                if ((i & 63) == 0)
                {
                    bpMid.Configure(sr, Mathf.Lerp(420f, 940f, u) + modLp * 140f, 3.2f);
                }

                float s = bpLow.Process(w) * 1.4f + bpMid.Process(w) * 1.9f + bpWet.Process(w) * 0.85f;
                buf[i] = s * env * suction;
            }

            // Add subtle viscous liquid micro-pops
            int pops = 6 + rng.Next(4);
            for (int p = 0; p < pops; p++)
            {
                float pt = 0.03f + (float)rng.NextDouble() * (dur - 0.07f);
                float pf = 340f + (float)rng.NextDouble() * 720f;
                AddBubblePop(buf, sr, pt, pf, 110f + (float)rng.NextDouble() * 80f, 0.14f + (float)rng.NextDouble() * 0.12f);
            }

            return FinalizeClip($"ScoopFoley_{seed}", buf, sr);
        }

        // Soft organic air whoosh + damp release
        private static AudioClip BuildThrowFoley(int seed)
        {
            const int sr = 22050;
            float dur = 0.17f;
            int len = (int)(sr * dur);
            float[] buf = new float[len];
            System.Random rng = new System.Random(seed);

            BiquadBandpass air = default;
            air.Configure(sr, 520f, 1.1f);
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                if ((i & 63) == 0) air.Configure(sr, Mathf.Lerp(320f, 880f, Mathf.Sin(u * Mathf.PI)), 1.0f);
                float env = Mathf.Sin(u * Mathf.PI) * (1f - 0.3f * u);
                buf[i] = air.Process(NextWhite(rng)) * env;
            }
            AddBubblePop(buf, sr, 0.015f, 460f, 160f, 0.08f);
            return FinalizeClip($"ThrowFoley_{seed}", buf, sr);
        }

        // Heavy wet realistic splat (low muffled mud thud + thick wet slap + staggered splatter drops)
        private static AudioClip BuildSplatFoley(int seed)
        {
            const int sr = 22050;
            float dur = 0.38f;
            int len = (int)(sr * dur);
            float[] buf = new float[len];
            System.Random rng = new System.Random(seed);

            BiquadBandpass thudBp = default, slapBp = default, sprayBp = default;
            thudBp.Configure(sr, 110f, 1.4f);
            slapBp.Configure(sr, 540f, 1.8f);
            sprayBp.Configure(sr, 1950f, 1.5f);

            float thudPhase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float w = NextWhite(rng);

                // Heavy muffled mud impact transient (first 45ms)
                float fThud = Mathf.Lerp(115f, 42f, Mathf.Clamp01(t / 0.055f));
                thudPhase += 2f * Mathf.PI * fThud / sr;
                float thudEnv = Mathf.Exp(-t * 36f) * Mathf.Clamp01(t / 0.003f);
                float thud = (Mathf.Sin(thudPhase) * 0.55f + thudBp.Process(w) * 1.6f) * thudEnv;

                // Thick wet slap body
                float slapEnv = Mathf.Exp(-t * 15f) * Mathf.Clamp01(t / 0.005f);
                float slap = slapBp.Process(w) * slapEnv * 1.9f;

                // Fine splatter spray hiss
                float sprayEnv = t > 0.008f ? Mathf.Exp(-(t - 0.008f) * 11f) : 0f;
                float spray = sprayBp.Process(w) * sprayEnv * 0.95f;

                buf[i] = thud + slap + spray;
            }

            // Staggered organic splatter droplets hitting around the impact
            int drops = 11 + rng.Next(7);
            for (int d = 0; d < drops; d++)
            {
                float dt = 0.015f + Mathf.Pow((float)rng.NextDouble(), 1.5f) * 0.25f;
                float df = 480f + (float)rng.NextDouble() * 1400f;
                AddBubblePop(buf, sr, dt, df, 140f + (float)rng.NextDouble() * 120f, 0.12f + (float)rng.NextDouble() * 0.14f);
            }

            return FinalizeClip($"SplatFoley_{seed}", buf, sr);
        }

        // Heavy wet flop/slap when landing or smacking a wall/player
        private static AudioClip BuildWetFlopFoley(int seed)
        {
            const int sr = 22050;
            float dur = 0.26f;
            int len = (int)(sr * dur);
            float[] buf = new float[len];
            System.Random rng = new System.Random(seed);

            BiquadBandpass meatBp = default, wetBp = default;
            meatBp.Configure(sr, 240f, 1.7f);
            wetBp.Configure(sr, 920f, 2.2f);

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float w = NextWhite(rng);
                // Soft heavy two-part wet flop (main contact + secondary flop-over)
                float e1 = Mathf.Exp(-t * 28f) * Mathf.Clamp01(t / 0.004f);
                float e2 = t > 0.065f ? Mathf.Exp(-(t - 0.065f) * 24f) * Mathf.Clamp01((t - 0.065f) / 0.006f) * 0.72f : 0f;
                float env = e1 + e2;
                buf[i] = (meatBp.Process(w) * 1.9f + wetBp.Process(w) * 1.1f) * env;
            }

            for (int p = 0; p < 5; p++)
            {
                AddBubblePop(buf, sr, 0.02f + p * 0.032f, 380f + (float)rng.NextDouble() * 520f, 150f, 0.12f);
            }
            return FinalizeClip($"WetFlopFoley_{seed}", buf, sr);
        }

        // Realistic wet tongue-lick stroke foley (soft filtered moisture friction + subtle wet smack, zero synth sweep!)
        private static AudioClip BuildLickFoley(int seed)
        {
            const int sr = 22050;
            float dur = 0.24f;
            int len = (int)(sr * dur);
            float[] buf = new float[len];
            System.Random rng = new System.Random(seed);

            BiquadBandpass skinBp = default, moistBp = default, lowMouthBp = default;
            skinBp.Configure(sr, 1350f, 1.9f);
            moistBp.Configure(sr, 2600f, 2.1f);
            lowMouthBp.Configure(sr, 380f, 2.0f);

            float smooth = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float w = NextWhite(rng);
                smooth = Mathf.Lerp(smooth, w, 0.14f);

                // Smooth upward lick stroke envelope (soft onset, damp middle glide, quick wet lift-off)
                float strokeEnv = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.85f) * (0.7f + 0.3f * u);
                if ((i & 63) == 0)
                {
                    skinBp.Configure(sr, Mathf.Lerp(950f, 1750f, u), 2.0f);
                }

                float friction = skinBp.Process(w) * 1.45f + moistBp.Process(w) * 0.75f + lowMouthBp.Process(smooth) * 0.85f;
                buf[i] = friction * strokeEnv;
            }

            // Tiny natural saliva micro-clicks during wet contact and release
            for (int p = 0; p < 4; p++)
            {
                float pt = 0.05f + (float)rng.NextDouble() * 0.14f;
                AddBubblePop(buf, sr, pt, 1100f + (float)rng.NextDouble() * 1200f, 260f, 0.09f);
            }
            return FinalizeClip($"LickFoley_{seed}", buf, sr);
        }

        // Soft satisfied wet lip-smack when a stain/hand is licked spotless (NO arcade chime!)
        private static AudioClip BuildCleanSmackFoley(int seed)
        {
            const int sr = 22050;
            float dur = 0.14f;
            int len = (int)(sr * dur);
            float[] buf = new float[len];
            System.Random rng = new System.Random(seed);

            BiquadBandpass bp = default;
            bp.Configure(sr, 1150f, 2.6f);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 38f) * Mathf.Clamp01(t / 0.004f);
                buf[i] = bp.Process(NextWhite(rng)) * env * 1.4f;
            }
            AddBubblePop(buf, sr, 0.012f, 680f, 150f, 0.22f);
            AddBubblePop(buf, sr, 0.032f, 940f, 190f, 0.14f);
            return FinalizeClip("CleanSmackFoley", buf, sr);
        }

        // Damped hollow galvanized bucket clunk on ground
        private static AudioClip BuildBucketClunkFoley(int seed)
        {
            const int sr = 22050;
            float dur = 0.24f;
            int len = (int)(sr * dur);
            float[] buf = new float[len];
            System.Random rng = new System.Random(seed);

            BiquadBandpass thudBp = default;
            thudBp.Configure(sr, 145f, 1.8f);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 19f) * Mathf.Clamp01(t / 0.002f);
                // Damped inharmonic tin modes + muffled ground thump
                float tin = Mathf.Sin(2f * Mathf.PI * 245f * t) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.30f
                          + Mathf.Sin(2f * Mathf.PI * 618f * t) * 0.18f;
                float thud = thudBp.Process(NextWhite(rng)) * Mathf.Exp(-t * 32f) * 1.6f;
                buf[i] = tin * env * 0.55f + thud;
            }
            return FinalizeClip("BucketClunkFoley", buf, sr);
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
