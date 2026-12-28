using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using GorillaLocomotion;
using UnityEngine;

namespace ShitBucketMod
{
    public class BucketManager : MonoBehaviour
    {
        public static BucketManager Instance { get; private set; }

        public readonly List<ShitBucket> Buckets = new List<ShitBucket>();
        public string LastStatusMessage { get; private set; } = "Ready";

        private readonly Stack<string> _undoStack = new Stack<string>();
        private Transform _bucketsRoot;
        private int _nextBucketNumber = 1;

        public static string SaveFilePath => Path.Combine(Paths.ConfigPath, "GTagShitMod_Buckets.txt");
        private static string LegacySaveFilePath => Path.Combine(Paths.ConfigPath, "ShitBucketMod_Buckets.txt");

        private void Awake()
        {
            Instance = this;
            GameObject container = new GameObject("ShitBuckets_PersistentRoot");
            DontDestroyOnLoad(container);
            _bucketsRoot = container.transform;
        }

        private void Update()
        {
            bool active = Plugin.IsModActiveNow;
            for (int i = 0; i < Buckets.Count; i++)
            {
                if (Buckets[i] != null && Buckets[i].gameObject.activeSelf != active)
                {
                    Buckets[i].gameObject.SetActive(active);
                }
            }
        }

        public ShitBucket PlaceAtPose(Vector3 pos, Quaternion rot, float scale, string customLabel = null)
        {
            ShitBucket b = SpawnBucketInternal(
                Guid.NewGuid().ToString("N").Substring(0, 8),
                customLabel,
                pos,
                rot,
                scale,
                broadcast: true,
                recordUndo: true,
                playSpawnAnim: true);
            AutoSaveIfEnabled();
            return b;
        }

        public ShitBucket PlaceInFrontOfPlayer(string customLabel = null)
        {
            if (!TryGetPlayerHead(out Vector3 headPos, out Vector3 headFwd))
            {
                LastStatusMessage = "Player not ready yet!";
                return null;
            }

            Vector3 flatFwd = new Vector3(headFwd.x, 0f, headFwd.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();

            Vector3 candidate = headPos + flatFwd * 1.25f;
            Vector3 grounded = SnapToGround(candidate, headPos.y + 0.5f, 6f, out Vector3 normal);
            Quaternion rot = BuildSurfaceAlignedRotation(normal, Mathf.Atan2(-flatFwd.x, -flatFwd.z) * Mathf.Rad2Deg);
            float scale = ModConfig.DefaultBucketScale != null ? ModConfig.DefaultBucketScale.Value : 1f;

            return PlaceAtPose(grounded, rot, scale, customLabel);
        }

        public ShitBucket PlaceAtPlayerFeet(string customLabel = null)
        {
            if (!TryGetPlayerHead(out Vector3 headPos, out Vector3 headFwd))
            {
                LastStatusMessage = "Player not ready yet!";
                return null;
            }

            Vector3 grounded = SnapToGround(headPos, headPos.y + 0.25f, 6f, out Vector3 normal);
            Quaternion rot = BuildSurfaceAlignedRotation(normal, Mathf.Atan2(headFwd.x, headFwd.z) * Mathf.Rad2Deg);
            float scale = ModConfig.DefaultBucketScale != null ? ModConfig.DefaultBucketScale.Value : 1f;

            return PlaceAtPose(grounded, rot, scale, customLabel);
        }

        public ShitBucket PlaceWhereLooking(string customLabel = null)
        {
            if (PlacementController.Instance != null && PlacementController.Instance.TryGetLookOrLaserPlacement(out Vector3 pos, out Quaternion rot, out float scale))
            {
                return PlaceAtPose(pos, rot, scale, customLabel);
            }
            return PlaceInFrontOfPlayer(customLabel);
        }

        public ShitBucket SpawnBucketFromNetwork(string id, Vector3 pos, Vector3 euler, float scale, string customLabel = null)
        {
            ShitBucket existing = FindById(id);
            if (existing != null)
            {
                bool moved = (existing.transform.position - pos).sqrMagnitude > 0.0025f;
                existing.transform.position = pos;
                existing.transform.rotation = Quaternion.Euler(euler);
                existing.SetScale(scale);
                if (!string.IsNullOrWhiteSpace(customLabel)) existing.Label = customLabel;
                if (moved) existing.TriggerSpawnAnimation();
                return existing;
            }
            string lbl = !string.IsNullOrWhiteSpace(customLabel) ? customLabel : "Synced Bucket";
            return SpawnBucketInternal(id, lbl, pos, Quaternion.Euler(euler), scale, broadcast: false, recordUndo: false, playSpawnAnim: true);
        }

        private ShitBucket SpawnBucketInternal(string id, string customLabel, Vector3 pos, Quaternion rot, float scale, bool broadcast, bool recordUndo, bool playSpawnAnim = true)
        {
            string label = !string.IsNullOrWhiteSpace(customLabel)
                ? customLabel.Trim().Replace("|", "-").Replace("\n", " ").Replace("\r", "")
                : $"Bucket #{_nextBucketNumber++}";

            ShitBucket bucket = ShitBucket.Create(id, label, pos, rot, scale, playSpawnAnim: playSpawnAnim);
            if (_bucketsRoot != null) bucket.transform.SetParent(_bucketsRoot, true);
            bucket.gameObject.SetActive(Plugin.IsModActiveNow);
            Buckets.Add(bucket);

            if (recordUndo) _undoStack.Push(id);

            if (!playSpawnAnim)
            {
                ModAssets.PlayRandomSoundAt(ModAssets.PlaceBucketClips, pos, 0.92f, 1.08f, 0.45f);
            }
            LastStatusMessage = $"Placed {label} at ({pos.x:F1}, {pos.y:F1}, {pos.z:F1})";
            if (Plugin.Log != null) Plugin.Log.LogInfo($"[BucketManager] {LastStatusMessage} (scale {scale:F2}x, total {Buckets.Count})");

            if (broadcast && NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastPlaceBucket(bucket);
            }
            return bucket;
        }

        public bool UndoLastBucket()
        {
            while (_undoStack.Count > 0)
            {
                string id = _undoStack.Pop();
                ShitBucket b = FindById(id);
                if (b != null)
                {
                    RemoveBucket(b, broadcast: true);
                    LastStatusMessage = $"Undid {b.Label}";
                    return true;
                }
            }
            if (Buckets.Count > 0)
            {
                ShitBucket last = Buckets[Buckets.Count - 1];
                if (last != null)
                {
                    RemoveBucket(last, broadcast: true);
                    LastStatusMessage = $"Removed {last.Label}";
                    return true;
                }
            }
            LastStatusMessage = "Nothing to undo";
            return false;
        }

        public void MoveBucketToFront(ShitBucket bucket)
        {
            if (bucket == null) return;
            if (!TryGetPlayerHead(out Vector3 headPos, out Vector3 headFwd)) return;

            Vector3 flatFwd = new Vector3(headFwd.x, 0f, headFwd.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();

            Vector3 grounded = SnapToGround(headPos + flatFwd * 1.25f, headPos.y + 0.5f, 6f, out Vector3 normal);
            Quaternion rot = BuildSurfaceAlignedRotation(normal, Mathf.Atan2(-flatFwd.x, -flatFwd.z) * Mathf.Rad2Deg);
            bucket.transform.position = grounded;
            bucket.transform.rotation = rot;
            bucket.TriggerSpawnAnimation();

            if (NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastPlaceBucket(bucket);
            }
            LastStatusMessage = $"Moved {bucket.Label}";
            AutoSaveIfEnabled();
        }

        public void RemoveBucket(ShitBucket bucket, bool broadcast = true)
        {
            if (bucket == null) return;
            string id = bucket.BucketId;
            string label = bucket.Label;
            Buckets.Remove(bucket);
            Destroy(bucket.gameObject);
            if (broadcast && NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastRemoveBucket(id);
            }
            LastStatusMessage = $"Removed {label}";
            if (broadcast) AutoSaveIfEnabled();
        }

        public void RemoveBucketById(string id, bool broadcast = false)
        {
            ShitBucket b = FindById(id);
            if (b != null) RemoveBucket(b, broadcast);
        }

        public void ClearAllBuckets(bool broadcast = true)
        {
            for (int i = Buckets.Count - 1; i >= 0; i--)
            {
                if (Buckets[i] != null) Destroy(Buckets[i].gameObject);
            }
            Buckets.Clear();
            _undoStack.Clear();
            if (broadcast && NetworkSync.Instance != null)
            {
                NetworkSync.Instance.BroadcastClearBuckets();
            }
            LastStatusMessage = "Cleared all buckets";
            if (broadcast) AutoSaveIfEnabled();
        }

        public ShitBucket FindById(string id)
        {
            for (int i = 0; i < Buckets.Count; i++)
            {
                if (Buckets[i] != null && Buckets[i].BucketId == id) return Buckets[i];
            }
            return null;
        }

        public ShitBucket FindNearestBucketInRange(Vector3 handPos, float extraGrabRadius)
        {
            ShitBucket nearest = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Buckets.Count; i++)
            {
                ShitBucket b = Buckets[i];
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                if (!b.IsHandInGrabRange(handPos, extraGrabRadius)) continue;
                float dSq = (handPos - b.GrabCenter).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    nearest = b;
                }
            }
            return nearest;
        }

        public ShitBucket FindBucketHitByRay(Vector3 rayOrigin, Vector3 rayDir, float maxDist)
        {
            ShitBucket best = null;
            float bestT = maxDist;
            Vector3 dir = rayDir.normalized;

            for (int i = 0; i < Buckets.Count; i++)
            {
                ShitBucket b = Buckets[i];
                if (b == null || !b.gameObject.activeInHierarchy) continue;

                Vector3 center = b.transform.position + b.transform.up * (0.24f * b.BucketScale);
                float radius = 0.30f * b.BucketScale;
                Vector3 toCenter = center - rayOrigin;
                float proj = Vector3.Dot(toCenter, dir);
                if (proj < 0.1f || proj > bestT) continue;

                Vector3 closest = rayOrigin + dir * proj;
                if ((center - closest).sqrMagnitude <= radius * radius)
                {
                    bestT = proj;
                    best = b;
                }
            }
            return best;
        }

        private void AutoSaveIfEnabled()
        {
            if (ModConfig.AutoSaveBuckets != null && ModConfig.AutoSaveBuckets.Value)
            {
                SaveBuckets(silent: true);
            }
        }

        /// <summary>
        /// Bulletproof plain-text InvariantCulture serializer (never breaks like Unity's JsonUtility on List<T> in BepInEx!).
        /// Format per line: id|label|x|y|z|rotX|rotY|rotZ|scale
        /// </summary>
        public void SaveBuckets(bool silent = false)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# GTag Shit Mod v2 saved buckets: id|label|x|y|z|rotX|rotY|rotZ|scale");
                int saved = 0;
                for (int i = 0; i < Buckets.Count; i++)
                {
                    ShitBucket b = Buckets[i];
                    if (b == null) continue;
                    Vector3 p = b.transform.position;
                    Vector3 e = b.transform.eulerAngles;
                    string safeLabel = (b.Label ?? "Bucket").Replace("|", "-").Replace("\n", " ").Replace("\r", "");
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "{0}|{1}|{2:F4}|{3:F4}|{4:F4}|{5:F3}|{6:F3}|{7:F3}|{8:F3}\n",
                        b.BucketId, safeLabel, p.x, p.y, p.z, e.x, e.y, e.z, b.BucketScale);
                    saved++;
                }

                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(SaveFilePath, sb.ToString(), Encoding.UTF8);

                if (!silent)
                {
                    LastStatusMessage = $"Saved {saved} bucket(s) to disk!";
                }
                if (Plugin.Log != null) Plugin.Log.LogInfo($"[BucketManager] Saved {saved} bucket(s) -> {SaveFilePath}");
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError($"Failed to save buckets: {ex}");
                LastStatusMessage = "Save failed (check BepInEx log)";
            }
        }

        public void LoadBuckets(bool clearExisting = true)
        {
            try
            {
                string loadPath = File.Exists(SaveFilePath) ? SaveFilePath : LegacySaveFilePath;
                if (!File.Exists(loadPath))
                {
                    LastStatusMessage = "No saved buckets file yet";
                    return;
                }

                string[] lines = File.ReadAllLines(loadPath, Encoding.UTF8);
                if (clearExisting) ClearAllBuckets(broadcast: false);

                int count = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                    string[] parts = line.Split('|');
                    if (parts.Length < 9) continue;

                    string id = string.IsNullOrEmpty(parts[0]) ? Guid.NewGuid().ToString("N").Substring(0, 8) : parts[0];
                    if (FindById(id) != null) continue;

                    string label = parts[1];
                    if (!TryParseF(parts[2], out float x)
                        || !TryParseF(parts[3], out float y)
                        || !TryParseF(parts[4], out float z)
                        || !TryParseF(parts[5], out float rx)
                        || !TryParseF(parts[6], out float ry)
                        || !TryParseF(parts[7], out float rz)
                        || !TryParseF(parts[8], out float sc))
                    {
                        continue;
                    }

                    float scale = sc <= 0.1f ? 1f : sc;
                    SpawnBucketInternal(id, label, new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), scale, broadcast: false, recordUndo: false, playSpawnAnim: false);
                    count++;
                }

                LastStatusMessage = $"Loaded {count} saved bucket(s)";
                if (Plugin.Log != null) Plugin.Log.LogInfo($"[BucketManager] Loaded {count} bucket(s) from {SaveFilePath}");

                // Sync loaded buckets to any connected GTag Shit Mod peers in this modded room!
                if (count > 0 && NetworkSync.Instance != null)
                {
                    NetworkSync.Instance.BroadcastAllMyBuckets();
                }
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError($"Failed to load buckets: {ex}");
                LastStatusMessage = "Load failed (check BepInEx log)";
            }
        }

        private static bool TryParseF(string s, out float value)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public static Quaternion BuildSurfaceAlignedRotation(Vector3 surfaceNormal, float yawDeg)
        {
            Vector3 up = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : Vector3.up;
            float angle = Vector3.Angle(Vector3.up, up);
            if (angle > 24f)
            {
                up = Vector3.Slerp(Vector3.up, up, 24f / angle).normalized;
            }
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, up);
            return tilt * Quaternion.Euler(0f, yawDeg, 0f);
        }

        public static bool TryGetPlayerHead(out Vector3 headPos, out Vector3 headFwd)
        {
            if (GorillaTagger.Instance != null && GorillaTagger.Instance.headCollider != null)
            {
                Transform t = GorillaTagger.Instance.headCollider.transform;
                headPos = t.position;
                headFwd = t.forward;
                return true;
            }
            if (Camera.main != null)
            {
                headPos = Camera.main.transform.position;
                headFwd = Camera.main.transform.forward;
                return true;
            }
            headPos = Vector3.zero;
            headFwd = Vector3.forward;
            return false;
        }

        public static Vector3 SnapToGround(Vector3 xzPos, float startY, float maxDrop, out Vector3 hitNormal)
        {
            int mask = GetGroundLayerMask();
            Vector3 origin = new Vector3(xzPos.x, startY, xzPos.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxDrop, mask, QueryTriggerInteraction.Ignore))
            {
                hitNormal = hit.normal;
                return hit.point;
            }
            hitNormal = Vector3.up;
            return new Vector3(xzPos.x, startY - 0.9f, xzPos.z);
        }

        public static int GetGroundLayerMask()
        {
            if (GTPlayer.Instance != null && GTPlayer.Instance.locomotionEnabledLayers.value != 0)
            {
                return GTPlayer.Instance.locomotionEnabledLayers.value;
            }
            return ~(1 << 2);
        }
    }
}
