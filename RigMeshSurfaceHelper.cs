using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Exact millimeter-accurate surface projection onto any Gorilla Tag VRRig's ACTUAL animated polygons!
    /// Uses SkinnedMeshRenderer.BakeMesh (cached once per rig per frame, zero-GC reusable Mesh) to find the
    /// exact closest triangle point & exact surface normal on a player's real face, snout, eyes, forehead,
    /// ears, chest, back, shoulders, and arms — eliminating ALL floating or buried face splats & smears!
    /// </summary>
    public static class RigMeshSurfaceHelper
    {
        private class BakedRigCache
        {
            public Mesh BakedMesh;
            public Vector3[] Verts;
            public int[] AllTris;
            public int[] VertPrimaryBone;
            public SkinnedMeshRenderer SourceSkin;
            public int LastBakedFrame = -1;
        }

        private static readonly Dictionary<int, BakedRigCache> Cache = new Dictionary<int, BakedRigCache>();

        public static bool TryFindClosestSurfaceOnRig(
            VRRig rig,
            Vector3 worldQueryPos,
            float maxSurfaceDist,
            bool skipHands,
            out Vector3 hitWorldPos,
            out Vector3 hitWorldNormal,
            out Transform attachBone,
            out PlayerStainZone zone)
        {
            hitWorldPos = Vector3.zero;
            hitWorldNormal = Vector3.forward;
            attachBone = null;
            zone = PlayerStainZone.Body;

            if (rig == null || !rig.gameObject.activeInHierarchy) return false;

            // Quick broad-phase reject before baking
            float rigScale = Mathf.Max(0.25f, rig.scaleFactor);
            if ((worldQueryPos - rig.transform.position).sqrMagnitude > (0.95f * rigScale + maxSurfaceDist) * (0.95f * rigScale + maxSurfaceDist))
            {
                return false;
            }

            SkinnedMeshRenderer skin = FindMainSkin(rig);
            if (skin == null || skin.sharedMesh == null || !skin.sharedMesh.isReadable || skin.bones == null || skin.bones.Length == 0)
            {
                return false;
            }

            int rigId = rig.GetInstanceID();
            if (!Cache.TryGetValue(rigId, out BakedRigCache entry) || entry.SourceSkin != skin || entry.BakedMesh == null)
            {
                entry = BuildCacheEntry(skin);
                if (entry == null) return false;
                Cache[rigId] = entry;
            }

            // Re-bake only once per frame per rig (and only when a hand or turd is right next to them!)
            if (entry.LastBakedFrame != Time.frameCount)
            {
                skin.BakeMesh(entry.BakedMesh);
                entry.Verts = entry.BakedMesh.vertices;
                entry.LastBakedFrame = Time.frameCount;
            }

            Vector3[] verts = entry.Verts;
            int[] tris = entry.AllTris;
            int[] vertBone = entry.VertPrimaryBone;
            Transform[] bones = skin.bones;
            if (verts == null || tris == null || verts.Length == 0) return false;

            Transform skinTf = skin.transform;
            Vector3 localQuery = skinTf.InverseTransformPoint(worldQueryPos);
            float skinScale = Mathf.Max(0.005f, Mathf.Abs(skinTf.lossyScale.x));
            float maxLocalDist = maxSurfaceDist / skinScale;
            float bestLocalSq = maxLocalDist * maxLocalDist;
            // Broad triangle AABB/center reject padding (~18cm in world space)
            float triCenterRejectSq = (maxLocalDist + 0.18f / skinScale) * (maxLocalDist + 0.18f / skinScale);

            int bestTriStart = -1;
            Vector3 bestClosestLocal = Vector3.zero;
            Vector3 bestNormalLocal = Vector3.forward;

            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                if (i0 >= verts.Length || i1 >= verts.Length || i2 >= verts.Length) continue;

                if (skipHands)
                {
                    int b0 = vertBone[i0];
                    if (b0 >= 0 && b0 < bones.Length && bones[b0] != null && IsHandBoneName(bones[b0].name))
                        continue;
                }

                Vector3 a = verts[i0];
                Vector3 b = verts[i1];
                Vector3 c = verts[i2];

                // Fast centroid reject before exact triangle projection
                Vector3 center = (a + b + c) * 0.3333333f;
                if ((center - localQuery).sqrMagnitude > triCenterRejectSq) continue;

                Vector3 closest = ClosestPointOnTriangle(localQuery, a, b, c);
                float dSq = (closest - localQuery).sqrMagnitude;
                if (dSq < bestLocalSq)
                {
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    if (n.sqrMagnitude < 1e-12f) continue;

                    bestLocalSq = dSq;
                    bestTriStart = i;
                    bestClosestLocal = closest;
                    bestNormalLocal = n.normalized;
                }
            }

            if (bestTriStart < 0) return false;

            hitWorldPos = skinTf.TransformPoint(bestClosestLocal);
            hitWorldNormal = skinTf.TransformDirection(bestNormalLocal).normalized;

            // Ensure normal faces outward toward the hand/projectile if a double-sided/thin ear tri flipped
            Vector3 toQuery = worldQueryPos - hitWorldPos;
            if (toQuery.sqrMagnitude > 1e-6f && Vector3.Dot(hitWorldNormal, toQuery) < 0f)
            {
                // Only flip if truly back-facing (> 105 deg away)
                if (Vector3.Dot(hitWorldNormal, toQuery.normalized) < -0.25f)
                {
                    hitWorldNormal = -hitWorldNormal;
                }
            }

            // Determine exact bone & PlayerStainZone from triangle's primary skin bone
            int bIdx = vertBone[tris[bestTriStart]];
            Transform exactBone = (bIdx >= 0 && bIdx < bones.Length) ? bones[bIdx] : null;
            string bName = exactBone != null ? exactBone.name : "";

            RigHelper.MappedRigBones mapped = RigHelper.GetMappedBones(rig);
            if (bName.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                zone = PlayerStainZone.Head;
                attachBone = (mapped != null && mapped.Head != null) ? mapped.Head : exactBone;
            }
            else if (IsHandBoneName(bName))
            {
                bool isLeft = bName.IndexOf(".L", StringComparison.OrdinalIgnoreCase) >= 0;
                zone = isLeft ? PlayerStainZone.LeftHand : PlayerStainZone.RightHand;
                attachBone = (mapped != null ? (isLeft ? mapped.HandL : mapped.HandR) : null) ?? exactBone;
            }
            else
            {
                zone = PlayerStainZone.Body;
                // Attach to exact arm/shoulder bone if hit on arm, otherwise body_pivot!
                bool isArm = bName.IndexOf("arm", StringComparison.OrdinalIgnoreCase) >= 0
                          || bName.IndexOf("shoulder", StringComparison.OrdinalIgnoreCase) >= 0;
                attachBone = (isArm && exactBone != null)
                    ? exactBone
                    : ((mapped != null && mapped.BodyPivot != null) ? mapped.BodyPivot : exactBone);
            }

            return attachBone != null;
        }

        private static BakedRigCache BuildCacheEntry(SkinnedMeshRenderer skin)
        {
            Mesh src = skin.sharedMesh;
            if (src == null || !src.isReadable) return null;

            BoneWeight[] weights = src.boneWeights;
            int vc = src.vertexCount;
            if (weights == null || weights.Length != vc) return null;

            int[] primaryBones = new int[vc];
            for (int i = 0; i < vc; i++)
            {
                BoneWeight bw = weights[i];
                int best = bw.boneIndex0;
                float w = bw.weight0;
                if (bw.weight1 > w) { w = bw.weight1; best = bw.boneIndex1; }
                if (bw.weight2 > w) { w = bw.weight2; best = bw.boneIndex2; }
                if (bw.weight3 > w) { best = bw.boneIndex3; }
                primaryBones[i] = best;
            }

            List<int> allTris = new List<int>(4500);
            for (int s = 0; s < src.subMeshCount; s++)
            {
                int[] subTris = src.GetTriangles(s);
                for (int k = 0; k < subTris.Length; k++) allTris.Add(subTris[k]);
            }

            Mesh baked = new Mesh { name = "TempRigBake" };
            baked.MarkDynamic();

            return new BakedRigCache
            {
                BakedMesh = baked,
                AllTris = allTris.ToArray(),
                VertPrimaryBone = primaryBones,
                SourceSkin = skin
            };
        }

        private static SkinnedMeshRenderer FindMainSkin(VRRig rig)
        {
            if (rig.mainSkin != null && rig.mainSkin.sharedMesh != null) return rig.mainSkin;
            SkinnedMeshRenderer[] skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skins.Length; i++)
            {
                if (skins[i] != null && skins[i].sharedMesh != null && skins[i].bones != null && skins[i].bones.Length >= 16)
                    return skins[i];
            }
            return null;
        }

        private static bool IsHandBoneName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("hand", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("palm", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("index", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("middle", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("thumb", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Standard exact Ericson closest-point-on-triangle projection (zero allocations).
        /// </summary>
        private static Vector3 ClosestPointOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a;
            Vector3 ac = c - a;
            Vector3 ap = p - a;
            float d1 = Vector3.Dot(ab, ap);
            float d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;

            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp);
            float d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f)
            {
                float v = d1 / (d1 - d3);
                return a + v * ab;
            }

            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp);
            float d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f)
            {
                float w = d2 / (d2 - d6);
                return a + w * ac;
            }

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f)
            {
                float w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return b + w * (c - b);
            }

            float denom = 1f / (va + vb + vc);
            float vf = vb * denom;
            float wf = vc * denom;
            return a + ab * vf + ac * wf;
        }
    }
}
