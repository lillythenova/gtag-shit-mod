using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Realistic flat/curved feathered TEXTURE shit smear stroke (ZERO 3D cookies sticking off walls, ZERO twisted ribbons!):
    /// - Uses 3-tier visually verified heightfield-lit organic brush decals:
    ///     Tier 0 (Wet): thick dark wet clots & finger-scraped ridges
    ///     Tier 1 (Mid): streaky thinning finger-drag lines
    ///     Tier 2 (Dry): broken grainy dry-brush skid marks as shit runs out!
    /// - Overlapping soft-feathered stamps merge seamlessly into ONE natural continuous smear along your exact wipe direction!
    /// - On people's faces/chests, uses a gently curved decal quad snapped via BakeMesh to their exact face polygon!
    /// - NEVER auto-dies on a timer — each stamp smoothly fades away (alpha via MaterialPropertyBlock) where people rub, wipe, or lick!
    /// </summary>
    public class SmearStroke : MonoBehaviour
    {
        public static readonly List<SmearStroke> ActiveStrokes = new List<SmearStroke>();

        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly MaterialPropertyBlock SharedPropBlock = new MaterialPropertyBlock();

        private const int MinStrokeLimit = 450;
        private const int MaxPiecesPerStroke = 160;
        // Gorilla Tag's UnityLayer.MirrorOnly (22): hidden from first-person VR eyes, still visible in mirrors!
        private const int LocalHeadMirrorOnlyLayer = 22;
        private static int _globalLiftCounter;

        private struct SmearPiece
        {
            public MeshRenderer Renderer;     // Feathered stain fringe decal (alpha-fades on rub)
            public Transform BlobTf;          // Soft lit 3D smear blob (flattens & shrinks on rub)
            public Vector3 BlobBaseScale;
            public Vector3 LocalPos;
            public Vector3 LocalNormal;
            public float BaseAlpha;
            public float Wear;        // 0 = fresh smear, 1 = smoothly rubbed/wiped clean
            public float CreatedTime;
        }

        public string StrokeId { get; private set; }
        public PlayerStainZone Zone { get; private set; }
        public int TargetActorNumber { get; private set; } = -1;
        public Transform AttachedBone { get; private set; }
        public bool IsPlayerSmear => Zone != PlayerStainZone.World;
        public int NodeCount => _pieces.Count;
        public bool IsFull => _pieces.Count >= MaxPiecesPerStroke;

        private readonly List<SmearPiece> _pieces = new List<SmearPiece>(16);
        private Vector3 _localBoundsMin;
        private Vector3 _localBoundsMax;
        private bool _hasBounds;

        public Vector3 LastNodeWorldPos => _pieces.Count > 0
            ? (AttachedBone != null ? AttachedBone.TransformPoint(_pieces[_pieces.Count - 1].LocalPos) : _pieces[_pieces.Count - 1].LocalPos)
            : transform.position;

        public Vector3 LastNodeWorldNormal => _pieces.Count > 0
            ? (AttachedBone != null ? AttachedBone.TransformDirection(_pieces[_pieces.Count - 1].LocalNormal).normalized : _pieces[_pieces.Count - 1].LocalNormal)
            : Vector3.up;

        public static SmearStroke FindById(string strokeId)
        {
            if (string.IsNullOrEmpty(strokeId)) return null;
            for (int i = 0; i < ActiveStrokes.Count; i++)
            {
                if (ActiveStrokes[i] != null && ActiveStrokes[i].StrokeId == strokeId) return ActiveStrokes[i];
            }
            return null;
        }

        public static SmearStroke CreateOnWorld(Vector3 startPos, Vector3 normal, Vector3 wipeDir, float width, float supply, float alpha, string customId = null)
        {
            return CreateInternal(null, PlayerStainZone.World, -1, startPos, normal, wipeDir, width, supply, alpha, customId);
        }

        public static SmearStroke CreateOnPlayer(
            Transform bone,
            PlayerStainZone zone,
            int targetActor,
            Vector3 worldPos,
            Vector3 worldNormal,
            Vector3 worldWipeDir,
            float width,
            float supply,
            float alpha,
            string customId = null)
        {
            return CreateInternal(bone, zone, targetActor, worldPos, worldNormal, worldWipeDir, width, supply, alpha, customId);
        }

        public static SmearStroke AppendNetworkWorldNode(string strokeId, Vector3 pos, Vector3 normal, Vector3 wipeDir, float width, float supply, float alpha)
        {
            SmearStroke existing = FindById(strokeId);
            if (existing != null && !existing.IsFull)
            {
                existing.AppendWorldPoint(pos, normal, wipeDir, width, supply, alpha);
                return existing;
            }
            return CreateOnWorld(pos, normal, wipeDir, width, supply, alpha, customId: strokeId);
        }

        public static SmearStroke AppendNetworkPlayerNode(
            string strokeId,
            Transform bone,
            PlayerStainZone zone,
            int targetActor,
            Vector3 worldPos,
            Vector3 worldNormal,
            Vector3 worldWipeDir,
            float width,
            float supply,
            float alpha)
        {
            SmearStroke existing = FindById(strokeId);
            if (existing != null && existing.AttachedBone == bone && !existing.IsFull)
            {
                existing.AppendWorldPoint(worldPos, worldNormal, worldWipeDir, width, supply, alpha);
                return existing;
            }
            return CreateOnPlayer(bone, zone, targetActor, worldPos, worldNormal, worldWipeDir, width, supply, alpha, customId: strokeId);
        }

        private static SmearStroke CreateInternal(
            Transform parentBone,
            PlayerStainZone zone,
            int targetActor,
            Vector3 worldPos,
            Vector3 worldNormal,
            Vector3 worldWipeDir,
            float width,
            float supply,
            float alpha,
            string customId)
        {
            ModAssets.EnsureInitialized();

            int strokeLimit = ModConfig.MaxSplats != null ? Mathf.Max(MinStrokeLimit, ModConfig.MaxSplats.Value) : MinStrokeLimit;
            while (ActiveStrokes.Count >= strokeLimit)
            {
                SmearStroke oldest = ActiveStrokes[0];
                ActiveStrokes.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            string id = string.IsNullOrEmpty(customId) ? Guid.NewGuid().ToString("N").Substring(0, 8) : customId;
            GameObject go = new GameObject(zone == PlayerStainZone.World ? $"SmearStroke_{id}" : $"PlayerSmear_{zone}_{id}");

            if (parentBone != null)
            {
                go.transform.SetParent(parentBone, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
            }
            else
            {
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
            }

            SmearStroke stroke = go.AddComponent<SmearStroke>();
            stroke.StrokeId = id;
            stroke.Zone = zone;
            stroke.TargetActorNumber = targetActor;
            stroke.AttachedBone = parentBone;

            ActiveStrokes.Add(stroke);
            stroke.AppendWorldPoint(worldPos, worldNormal, worldWipeDir, width, supply, alpha);
            return stroke;
        }

        public bool AppendWorldPoint(Vector3 worldPos, Vector3 worldNormal, Vector3 worldWipeDir, float width, float supply, float alpha)
        {
            if (_pieces.Count >= MaxPiecesPerStroke) return false;

            ModAssets.EnsureInitialized();
            Vector3 n = worldNormal.sqrMagnitude > 1e-4f ? worldNormal.normalized : Vector3.up;
            Vector3 tangent = Vector3.ProjectOnPlane(worldWipeDir, n);
            if (tangent.sqrMagnitude < 1e-4f)
            {
                tangent = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right);
            }
            tangent.Normalize();

            Vector3 localPos = AttachedBone != null ? AttachedBone.InverseTransformPoint(worldPos) : worldPos;
            Vector3 localNorm = AttachedBone != null ? AttachedBone.InverseTransformDirection(n).normalized : n;
            Vector3 localTan = AttachedBone != null ? AttachedBone.InverseTransformDirection(tangent).normalized : tangent;

            float boneInvScale = 1f;
            if (AttachedBone != null)
            {
                float ls = Mathf.Abs(AttachedBone.lossyScale.x);
                if (ls > 0.05f) boneInvScale = 1f / ls;
            }

            // Fringe stain tier picked by remaining supply (Wet -> Streaky Mid -> Dry Skid!)
            int idx = _pieces.Count;
            Material[] pool = supply > 0.52f
                ? ModAssets.SmearWetMats
                : (supply > 0.24f ? ModAssets.SmearMidMats : ModAssets.SmearDryMats);
            Material chosenMat = pool[(idx + UnityEngine.Random.Range(0, pool.Length)) % pool.Length];

            float wMeters = Mathf.Clamp(width, 0.032f, 0.19f) * UnityEngine.Random.Range(0.90f, 1.10f);
            float lMeters = Mathf.Clamp(wMeters * 1.40f, 0.070f, 0.22f) * UnityEngine.Random.Range(0.92f, 1.12f);
            if (IsPlayerSmear)
            {
                wMeters *= 0.72f;
                lMeters *= 0.68f;
            }

            // Staggered micro-lift for the flat fringe decal (avoids z-fighting with walls & neighbours)
            float liftM = 0.0022f + ((_globalLiftCounter++ % 10) * 0.00022f);

            bool isLocalHead = Zone == PlayerStainZone.Head
                && AttachedBone != null
                && GorillaTagger.Instance != null
                && GorillaTagger.Instance.offlineVRRig != null
                && AttachedBone.IsChildOf(GorillaTagger.Instance.offlineVRRig.transform);

            GameObject pieceGo = new GameObject($"SmearPiece_{idx}");
            pieceGo.transform.SetParent(transform, false);
            if (isLocalHead) pieceGo.layer = LocalHeadMirrorOnlyLayer;
            pieceGo.transform.localPosition = localPos;
            // Random 0/180 flip via rotation (NOT negative scale, which would cull the lit 3D blob!)
            float flipRot = ((idx & 1) == 1) ? 180f : 0f;
            pieceGo.transform.localRotation = Quaternion.LookRotation(localNorm, localTan)
                * Quaternion.Euler(0f, 0f, flipRot + UnityEngine.Random.Range(-6f, 6f));
            pieceGo.transform.localScale = Vector3.one * boneInvScale;

            // 1. Soft feathered stain fringe (slightly larger than the blob) so edges blend into the surface
            GameObject fringe = new GameObject("Fringe");
            fringe.transform.SetParent(pieceGo.transform, false);
            if (isLocalHead) fringe.layer = LocalHeadMirrorOnlyLayer;
            fringe.transform.localPosition = new Vector3(0f, 0f, liftM);
            fringe.transform.localScale = new Vector3(wMeters * 1.32f, lMeters * 1.26f, IsPlayerSmear ? wMeters * 1.32f : 1f);
            fringe.AddComponent<MeshFilter>().sharedMesh = IsPlayerSmear ? ModAssets.SmearCurvedFaceQuadMesh : ModAssets.SmearUnitQuadMesh;
            MeshRenderer mr = fringe.AddComponent<MeshRenderer>();
            mr.sharedMaterial = chosenMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // 2. Soft wet lit 3D blob on top — thickness follows how much shit is left (dry = fringe only)
            Transform blobTf = null;
            Vector3 blobScale = Vector3.zero;
            if (supply > 0.24f)
            {
                float thick = Mathf.Lerp(0.40f, 1.0f, Mathf.InverseLerp(0.24f, 0.95f, supply)) * UnityEngine.Random.Range(0.85f, 1.12f);
                float footprint = Mathf.Lerp(0.70f, 0.92f, Mathf.InverseLerp(0.24f, 0.95f, supply));
                Mesh[] blobs = IsPlayerSmear ? ModAssets.SoftSmearBlobCurvedMeshes : ModAssets.SoftSmearBlobMeshes;

                GameObject blob = new GameObject("Blob");
                blob.transform.SetParent(pieceGo.transform, false);
                if (isLocalHead) blob.layer = LocalHeadMirrorOnlyLayer;
                blob.transform.localPosition = new Vector3(0f, 0f, 0.0006f);
                blobScale = new Vector3(wMeters * footprint, lMeters * footprint, thick);
                blob.transform.localScale = blobScale;
                blob.AddComponent<MeshFilter>().sharedMesh = blobs[UnityEngine.Random.Range(0, blobs.Length)];
                MeshRenderer bmr = blob.AddComponent<MeshRenderer>();
                bmr.sharedMaterial = (idx % 3 == 1) ? ModAssets.ShitDarkMat : ModAssets.ShitMainMat;
                bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bmr.receiveShadows = false;
                blobTf = blob.transform;
            }

            float baseAlpha = Mathf.Clamp(alpha, 0.16f, 0.96f);
            ApplyPieceAlpha(mr, baseAlpha);

            _pieces.Add(new SmearPiece
            {
                Renderer = mr,
                BlobTf = blobTf,
                BlobBaseScale = blobScale,
                LocalPos = localPos,
                LocalNormal = localNorm,
                BaseAlpha = baseAlpha,
                Wear = 0f,
                CreatedTime = Time.time
            });

            ExpandBounds(localPos, Mathf.Max(wMeters, lMeters) * 0.65f * boneInvScale);
            return true;
        }

        private static void ApplyBlobWear(SmearPiece p, float remaining)
        {
            if (p.BlobTf == null) return;
            if (remaining < 0.30f)
            {
                if (p.BlobTf.gameObject.activeSelf) p.BlobTf.gameObject.SetActive(false);
                return;
            }
            // Rubbing squashes the blob flat & thins it out before it disappears, leaving just the stain
            float xy = Mathf.Lerp(0.70f, 1.0f, remaining);
            float z = Mathf.Pow(remaining, 1.4f);
            p.BlobTf.localScale = new Vector3(p.BlobBaseScale.x * xy, p.BlobBaseScale.y * xy, p.BlobBaseScale.z * z);
        }

        private static void ApplyPieceAlpha(MeshRenderer mr, float alpha)
        {
            if (mr == null) return;
            Color c = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            SharedPropBlock.Clear();
            SharedPropBlock.SetColor(ColorPropId, c);
            SharedPropBlock.SetColor(BaseColorPropId, c);
            mr.SetPropertyBlock(SharedPropBlock);
        }

        private void ExpandBounds(Vector3 pt, float pad)
        {
            Vector3 p = new Vector3(pad, pad, pad);
            if (!_hasBounds)
            {
                _localBoundsMin = pt - p;
                _localBoundsMax = pt + p;
                _hasBounds = true;
            }
            else
            {
                _localBoundsMin = Vector3.Min(_localBoundsMin, pt - p);
                _localBoundsMax = Vector3.Max(_localBoundsMax, pt + p);
            }
        }

        /// <summary>
        /// Smoothly fades away the exact smear decals rubbed, wiped, or licked at `worldPos`!
        /// </summary>
        public bool ApplyRubAtWorldPoint(
            Vector3 worldPos,
            float worldRadius,
            float wearAmount,
            bool bypassCreationGrace,
            bool emitCleanSplash,
            out float freshShitRemoved,
            out Vector3 closestNodeWorldPos)
        {
            freshShitRemoved = 0f;
            closestNodeWorldPos = transform.position;
            if (_pieces.Count == 0 || !_hasBounds) return false;

            Vector3 localPt = AttachedBone != null ? AttachedBone.InverseTransformPoint(worldPos) : worldPos;
            float localRadius = worldRadius;
            if (AttachedBone != null)
            {
                float ls = Mathf.Abs(AttachedBone.lossyScale.x);
                if (ls > 0.05f) localRadius /= ls;
            }

            if (localPt.x < _localBoundsMin.x - localRadius || localPt.x > _localBoundsMax.x + localRadius
                || localPt.y < _localBoundsMin.y - localRadius || localPt.y > _localBoundsMax.y + localRadius
                || localPt.z < _localBoundsMin.z - localRadius || localPt.z > _localBoundsMax.z + localRadius)
            {
                return false;
            }

            float rSq = localRadius * localRadius;
            float now = Time.time;
            bool touchedAny = false;
            int remainingVisible = 0;
            float bestDistSq = float.MaxValue;
            Vector3 bestLocalPos = Vector3.zero;
            Vector3 bestLocalNorm = Vector3.up;

            for (int i = 0; i < _pieces.Count; i++)
            {
                SmearPiece p = _pieces[i];
                if (p.Wear >= 0.96f || p.Renderer == null) continue;

                float dSq = (p.LocalPos - localPt).sqrMagnitude;
                if (dSq <= rSq)
                {
                    if (!bypassCreationGrace && now - p.CreatedTime < 0.70f)
                    {
                        remainingVisible++;
                        continue;
                    }

                    float dist = Mathf.Sqrt(dSq);
                    float falloff = 1f - dist / Mathf.Max(0.001f, localRadius);
                    float prev = p.Wear;
                    p.Wear = Mathf.Clamp01(p.Wear + wearAmount * (0.45f + 0.55f * falloff));
                    _pieces[i] = p;

                    float removed = p.Wear - prev;
                    if (removed > 0f)
                    {
                        freshShitRemoved += removed * p.BaseAlpha;
                        touchedAny = true;

                        float rem = Mathf.Clamp01(1f - p.Wear);
                        ApplyBlobWear(p, rem);
                        if (rem <= 0.04f)
                        {
                            p.Renderer.transform.parent.gameObject.SetActive(false);
                        }
                        else
                        {
                            ApplyPieceAlpha(p.Renderer, p.BaseAlpha * rem);
                        }

                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            bestLocalPos = p.LocalPos;
                            bestLocalNorm = p.LocalNormal;
                        }
                    }
                }

                if (p.Wear < 0.95f) remainingVisible++;
            }

            if (!touchedAny) return false;

            closestNodeWorldPos = AttachedBone != null ? AttachedBone.TransformPoint(bestLocalPos) : bestLocalPos;

            if (emitCleanSplash)
            {
                Vector3 wNorm = AttachedBone != null ? AttachedBone.TransformDirection(bestLocalNorm).normalized : bestLocalNorm;
                FxPool.EmitLickSplash(closestNodeWorldPos, wNorm);
            }

            if (remainingVisible == 0)
            {
                if (emitCleanSplash)
                {
                    ModAssets.PlayRandomSoundAt(ModAssets.CleanWipeClips, closestNodeWorldPos, 0.95f, 1.12f, 0.75f);
                }
                LickController.TotalStainsLicked++;
                if (NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastLickStain(StrokeId, 1f);
                }
                Destroy(gameObject);
            }

            return true;
        }

        public bool TryFindClosestVisibleNode(Vector3 worldOrigin, float maxRadius, out Vector3 nodePos, out Vector3 nodeNormal, out float distSq)
        {
            nodePos = Vector3.zero;
            nodeNormal = Vector3.up;
            distSq = float.MaxValue;
            if (_pieces.Count == 0 || !_hasBounds) return false;

            Vector3 localPt = AttachedBone != null ? AttachedBone.InverseTransformPoint(worldOrigin) : worldOrigin;
            float localR = maxRadius;
            if (AttachedBone != null)
            {
                float ls = Mathf.Abs(AttachedBone.lossyScale.x);
                if (ls > 0.05f) localR /= ls;
            }

            if (localPt.x < _localBoundsMin.x - localR || localPt.x > _localBoundsMax.x + localR
                || localPt.y < _localBoundsMin.y - localR || localPt.y > _localBoundsMax.y + localR
                || localPt.z < _localBoundsMin.z - localR || localPt.z > _localBoundsMax.z + localR)
            {
                return false;
            }

            float bestLocalSq = localR * localR;
            int bestIdx = -1;
            for (int i = 0; i < _pieces.Count; i++)
            {
                if (_pieces[i].Wear >= 0.95f) continue;
                float dSq = (_pieces[i].LocalPos - localPt).sqrMagnitude;
                if (dSq < bestLocalSq)
                {
                    bestLocalSq = dSq;
                    bestIdx = i;
                }
            }

            if (bestIdx < 0) return false;
            SmearPiece p = _pieces[bestIdx];
            nodePos = AttachedBone != null ? AttachedBone.TransformPoint(p.LocalPos) : p.LocalPos;
            nodeNormal = AttachedBone != null ? AttachedBone.TransformDirection(p.LocalNormal).normalized : p.LocalNormal;
            distSq = (nodePos - worldOrigin).sqrMagnitude;
            return true;
        }

        public void WipeCleanFromNetwork()
        {
            Destroy(gameObject);
        }

        public static void ClearAll()
        {
            for (int i = ActiveStrokes.Count - 1; i >= 0; i--)
            {
                if (ActiveStrokes[i] != null) Destroy(ActiveStrokes[i].gameObject);
            }
            ActiveStrokes.Clear();
        }

        private void OnDestroy()
        {
            ActiveStrokes.Remove(this);
        }
    }
}
