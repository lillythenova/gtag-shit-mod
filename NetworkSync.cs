using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Ban-safe Photon multiplayer networking for GTag Shit Mod:
    /// 1. STRICTLY Modded Lobbies ONLY — sends ZERO packets in public/vanilla rooms or offline!
    /// 2. NEVER touches Gorilla Tag RPCs, VRRig networked state, or Player CustomProperties.
    /// 3. Uses an unused private event code (169) with magic header 0x53424D32 ("SBM2") + EventCaching.DoNotCache.
    /// 4. Peer-targeted delivery (TargetActors = known GTag Shit Mod users only) — sends ZERO gameplay packets
    ///    if nobody else in the modded room has the mod!
    /// 5. Strict token-bucket rate limiter (max 8 events/sec) so Photon rate limits can never be exceeded.
    /// </summary>
    public class NetworkSync : MonoBehaviour
    {
        public static NetworkSync Instance { get; private set; }

        // Safe private custom event code (outside Gorilla Tag's 0..20, 176..199 and PUN's 200..255)
        private const byte EventCode = 169;
        private const int MagicHeader = 0x53424D32; // "SBM2"

        private const byte OpHello = 1;
        private const byte OpHelloAck = 2;
        private const byte OpPlaceBucket = 10;
        private const byte OpRemoveBucket = 11;
        private const byte OpClearBuckets = 12;
        private const byte OpBucketFill = 13;
        private const byte OpHoldState = 20;
        private const byte OpHandStain = 21;
        private const byte OpThrowShit = 22;
        private const byte OpSpawnWorldStain = 23;
        private const byte OpSpawnPlayerStain = 24;
        private const byte OpLickStain = 25;
        private const byte OpSpawnWorldSmear = 26;
        private const byte OpSpawnPlayerSmear = 27;

        private readonly HashSet<int> _modPeers = new HashSet<int>();
        private readonly HashSet<int> _knownRoomActors = new HashSet<int>();
        private int[] _peerActorsCache = Array.Empty<int>();
        private bool _peerCacheDirty;

        private bool _photonSubscribed;
        private bool _wasInModdedRoom;
        private float _nextHelloAllowedTime;
        private float _nextAutoDiscoveryTime;
        private int _autoDiscoveryAttempts;
        private float _nextRoomActorScanTime;

        // Strict G2-compliant token-bucket rate limiter: max 8 packets/sec, burst 10 (reserves 3 tokens for critical hold/throw/impact ops)
        private float _sendTokens = 8f;
        private const float TokensPerSecond = 8f;
        private const float MaxTokens = 10f;
        private const float StreamReserveTokens = 3f;

        // Delayed full-state sync queue when joining/welcoming a new mod peer or pacing critical events
        private readonly Queue<Action> _syncQueue = new Queue<Action>();
        private float _nextQueuedSendTime;

        // Coalesced latest hold state so release (isHolding=false) can NEVER be dropped by rate limiting!
        private bool _hasPendingHoldL;
        private bool _pendingHoldLState;
        private float _pendingHoldLScale;
        private bool _hasPendingHoldR;
        private bool _pendingHoldRState;
        private float _pendingHoldRScale;

        // Coalesced hand-clean packets so cleaned hands never stay stuck dirty on remote screens
        private bool _hasPendingHandCleanL;
        private bool _hasPendingHandCleanR;

        public int ConnectedModPeerCount => _modPeers.Count;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            // Refill token bucket
            _sendTokens = Mathf.Min(MaxTokens, _sendTokens + TokensPerSecond * Time.deltaTime);

            if (!_photonSubscribed && PhotonNetwork.NetworkingClient != null)
            {
                PhotonNetwork.NetworkingClient.EventReceived += OnPhotonEvent;
                _photonSubscribed = true;
            }

            bool inModdedNow = IsSafeModdedRoomReady();
            if (inModdedNow && !_wasInModdedRoom)
            {
                OnEnteredModdedRoom();
            }
            else if (!inModdedNow && _wasInModdedRoom)
            {
                OnLeftModdedRoom();
            }
            _wasInModdedRoom = inModdedNow;

            // Watch for new players joining or leaving this modded room so late-joining peers ALWAYS discover our buckets!
            if (inModdedNow && PhotonNetwork.CurrentRoom != null)
            {
                if (_modPeers.Count > 0) PruneLeftPeers();
                if (Time.time >= _nextRoomActorScanTime)
                {
                    _nextRoomActorScanTime = Time.time + 1.0f;
                    ScanForNewRoomPlayers();
                }
                if (_modPeers.Count == 0 && _autoDiscoveryAttempts < 3 && Time.time >= _nextAutoDiscoveryTime)
                {
                    _autoDiscoveryAttempts++;
                    _nextAutoDiscoveryTime = Time.time + 3.0f;
                    SendHello(isAck: false, targetActor: -1, force: true);
                }
            }

            // Flush coalesced hold-state & hand-clean packets first so friends never see stuck poop in your hand!
            if (inModdedNow && _modPeers.Count > 0)
            {
                if (_hasPendingHoldL && _sendTokens >= 1f)
                {
                    _hasPendingHoldL = false;
                    SendToPeers(new object[] { MagicHeader, OpHoldState, true, _pendingHoldLState, _pendingHoldLScale }, reliable: true);
                }
                if (_hasPendingHoldR && _sendTokens >= 1f)
                {
                    _hasPendingHoldR = false;
                    SendToPeers(new object[] { MagicHeader, OpHoldState, false, _pendingHoldRState, _pendingHoldRScale }, reliable: true);
                }
                if (_hasPendingHandCleanL && _sendTokens >= 1f)
                {
                    _hasPendingHandCleanL = false;
                    SendToPeers(new object[] { MagicHeader, OpHandStain, true, 0f }, reliable: true);
                }
                if (_hasPendingHandCleanR && _sendTokens >= 1f)
                {
                    _hasPendingHandCleanR = false;
                    SendToPeers(new object[] { MagicHeader, OpHandStain, false, 0f }, reliable: true);
                }
            }

            // Pace queued state sync bursts smoothly (~6/sec)
            if (inModdedNow && _syncQueue.Count > 0 && Time.time >= _nextQueuedSendTime && _sendTokens >= 1f)
            {
                _nextQueuedSendTime = Time.time + 0.16f;
                Action sendAction = _syncQueue.Dequeue();
                try { sendAction?.Invoke(); } catch (Exception) { }
            }
        }

        private void OnEnteredModdedRoom()
        {
            _modPeers.Clear();
            _knownRoomActors.Clear();
            _peerCacheDirty = true;
            _syncQueue.Clear();
            _hasPendingHoldL = false;
            _hasPendingHoldR = false;
            _hasPendingHandCleanL = false;
            _hasPendingHandCleanR = false;
            _autoDiscoveryAttempts = 0;
            _nextAutoDiscoveryTime = Time.time + 1.5f;
            _nextRoomActorScanTime = Time.time + 1.2f;

            // Record initial room actors and send 1 tiny hello ping so GTag Shit Mod users in this modded lobby discover us
            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.Players != null)
            {
                int myActor = PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : -1;
                foreach (var kv in PhotonNetwork.CurrentRoom.Players)
                {
                    if (kv.Key != myActor) _knownRoomActors.Add(kv.Key);
                }
            }
            SendHello(isAck: false, targetActor: -1, force: true);
        }

        private void OnLeftModdedRoom()
        {
            _modPeers.Clear();
            _knownRoomActors.Clear();
            _peerCacheDirty = true;
            _syncQueue.Clear();
            _hasPendingHoldL = false;
            _hasPendingHoldR = false;
            _hasPendingHandCleanL = false;
            _hasPendingHandCleanR = false;
            _autoDiscoveryAttempts = 0;
            if (HandGrabController.Instance != null) HandGrabController.Instance.ClearAllRemoteHeld();
            if (HandStainController.Instance != null) HandStainController.Instance.ClearAllRemoteHands();
        }

        private void ScanForNewRoomPlayers()
        {
            if (PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.Players == null) return;
            int myActor = PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : -1;
            foreach (var kv in PhotonNetwork.CurrentRoom.Players)
            {
                int actor = kv.Key;
                if (actor <= 0 || actor == myActor) continue;
                if (_knownRoomActors.Add(actor) && !_modPeers.Contains(actor))
                {
                    // Politely ping just this newly joined player so they receive all buckets immediately!
                    int target = actor;
                    _syncQueue.Enqueue(() => SendHello(isAck: false, targetActor: target, force: true));
                }
            }
        }

        private void PruneLeftPeers()
        {
            List<int> stale = null;
            foreach (int actor in _modPeers)
            {
                if (PhotonNetwork.CurrentRoom.GetPlayer(actor) == null)
                {
                    if (stale == null) stale = new List<int>();
                    stale.Add(actor);
                }
            }
            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    int actor = stale[i];
                    _modPeers.Remove(actor);
                    if (HandGrabController.Instance != null)
                    {
                        HandGrabController.Instance.SetRemoteHeldState(actor, true, false, 1f);
                        HandGrabController.Instance.SetRemoteHeldState(actor, false, false, 1f);
                    }
                    if (HandStainController.Instance != null)
                    {
                        HandStainController.Instance.RemoveRemotePlayer(actor);
                    }
                }
                _peerCacheDirty = true;
            }
        }

        private static bool IsSafeModdedRoomReady()
        {
            return Plugin.IsModActiveNow
                && Plugin.IsSafeModdedLobby
                && ModConfig.SyncOverPhoton != null
                && ModConfig.SyncOverPhoton.Value
                && PhotonNetwork.InRoom
                && PhotonNetwork.NetworkingClient != null;
        }

        private bool CanSendToPeers(bool isStreaming = false)
        {
            if (!IsSafeModdedRoomReady()) return false;
            if (_modPeers.Count == 0) return false;
            if (_sendTokens < (isStreaming ? StreamReserveTokens : 1f)) return false;
            return true;
        }

        private void EnqueueCapped(Action action)
        {
            if (_syncQueue.Count >= 96) return;
            _syncQueue.Enqueue(action);
        }

        private int[] GetPeerActors()
        {
            if (_peerCacheDirty)
            {
                _peerActorsCache = new int[_modPeers.Count];
                int idx = 0;
                foreach (int actor in _modPeers) _peerActorsCache[idx++] = actor;
                _peerCacheDirty = false;
            }
            return _peerActorsCache;
        }

        private void SendHello(bool isAck, int targetActor, bool force = false)
        {
            if (!IsSafeModdedRoomReady()) return;
            if (!isAck && !force && Time.time < _nextHelloAllowedTime) return;
            if (!isAck) _nextHelloAllowedTime = Time.time + 4.0f;

            try
            {
                object[] payload = { MagicHeader, isAck ? OpHelloAck : OpHello };
                RaiseEventOptions opts = new RaiseEventOptions { CachingOption = EventCaching.DoNotCache };
                if (targetActor >= 0)
                {
                    opts.TargetActors = new[] { targetActor };
                }
                else
                {
                    opts.Receivers = ReceiverGroup.Others;
                }
                _sendTokens = Mathf.Max(0f, _sendTokens - 1f);
                PhotonNetwork.RaiseEvent(EventCode, payload, opts, SendOptions.SendReliable);
            }
            catch (Exception) { }
        }

        private void SendToPeers(object[] payload, bool reliable, int specificActor = -1)
        {
            if (!IsSafeModdedRoomReady()) return;
            if (specificActor < 0 && _modPeers.Count == 0) return;
            if (_sendTokens < 1f) return;

            try
            {
                _sendTokens -= 1f;
                RaiseEventOptions opts = new RaiseEventOptions
                {
                    CachingOption = EventCaching.DoNotCache,
                    TargetActors = specificActor >= 0 ? new[] { specificActor } : GetPeerActors()
                };
                SendOptions sendOpts = reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable;
                PhotonNetwork.RaiseEvent(EventCode, payload, opts, sendOpts);
            }
            catch (Exception) { }
        }

        public void BroadcastPlaceBucket(ShitBucket bucket, int specificActor = -1)
        {
            if (bucket == null || !IsSafeModdedRoomReady()) return;
            if (specificActor < 0 && _modPeers.Count == 0) return;
            if (_sendTokens < 1f)
            {
                // Never drop a bucket placement/move due to rate limiting — queue it reliably!
                ShitBucket captured = bucket;
                int target = specificActor;
                _syncQueue.Enqueue(() => BroadcastPlaceBucket(captured, target));
                return;
            }
            Vector3 p = bucket.transform.position;
            Vector3 e = bucket.transform.eulerAngles;
            object[] payload =
            {
                MagicHeader, OpPlaceBucket,
                bucket.BucketId,
                p.x, p.y, p.z,
                e.x, e.y, e.z,
                bucket.BucketScale,
                bucket.Label ?? "Synced Bucket"
            };
            SendToPeers(payload, reliable: true, specificActor: specificActor);
        }

        public void BroadcastRemoveBucket(string id)
        {
            if (string.IsNullOrEmpty(id) || !IsSafeModdedRoomReady() || _modPeers.Count == 0) return;
            if (_sendTokens < 1f)
            {
                string captured = id;
                _syncQueue.Enqueue(() => BroadcastRemoveBucket(captured));
                return;
            }
            SendToPeers(new object[] { MagicHeader, OpRemoveBucket, id }, reliable: true);
        }

        public void BroadcastClearBuckets()
        {
            if (!IsSafeModdedRoomReady() || _modPeers.Count == 0) return;
            if (_sendTokens < 1f)
            {
                _syncQueue.Enqueue(BroadcastClearBuckets);
                return;
            }
            SendToPeers(new object[] { MagicHeader, OpClearBuckets }, reliable: true);
        }

        public void BroadcastBucketFill(ShitBucket bucket, bool forceReliable, int specificActor = -1)
        {
            if (bucket == null || string.IsNullOrEmpty(bucket.BucketId) || !IsSafeModdedRoomReady()) return;
            if (specificActor < 0 && _modPeers.Count == 0) return;

            if (!forceReliable && specificActor < 0 && _sendTokens < StreamReserveTokens) return;
            if (forceReliable && _sendTokens < 1f)
            {
                ShitBucket captured = bucket;
                int target = specificActor;
                EnqueueCapped(() => BroadcastBucketFill(captured, forceReliable: true, specificActor: target));
                return;
            }

            SendToPeers(new object[] { MagicHeader, OpBucketFill, bucket.BucketId, bucket.FillLevel }, reliable: forceReliable, specificActor: specificActor);
        }

        public void BroadcastHoldState(bool isLeft, bool isHolding, float scale, int specificActor = -1)
        {
            if (!IsSafeModdedRoomReady()) return;
            if (specificActor < 0 && _modPeers.Count == 0) return;

            if (_sendTokens < 1f)
            {
                if (specificActor < 0)
                {
                    if (isLeft) { _hasPendingHoldL = true; _pendingHoldLState = isHolding; _pendingHoldLScale = scale; }
                    else { _hasPendingHoldR = true; _pendingHoldRState = isHolding; _pendingHoldRScale = scale; }
                }
                else
                {
                    int target = specificActor;
                    EnqueueCapped(() => BroadcastHoldState(isLeft, isHolding, scale, target));
                }
                return;
            }

            if (specificActor < 0)
            {
                if (isLeft) _hasPendingHoldL = false;
                else _hasPendingHoldR = false;
            }
            SendToPeers(new object[] { MagicHeader, OpHoldState, isLeft, isHolding, scale }, reliable: true, specificActor: specificActor);
        }

        public void BroadcastHandStain(bool isLeft, float level, int specificActor = -1)
        {
            if (!IsSafeModdedRoomReady()) return;
            if (specificActor < 0 && _modPeers.Count == 0) return;

            bool isClean = level <= 0.01f;
            if (!isClean && specificActor < 0 && _sendTokens < StreamReserveTokens) return;
            if (isClean && _sendTokens < 1f)
            {
                if (specificActor < 0)
                {
                    if (isLeft) _hasPendingHandCleanL = true;
                    else _hasPendingHandCleanR = true;
                }
                return;
            }

            if (specificActor < 0)
            {
                if (isLeft) _hasPendingHandCleanL = false;
                else _hasPendingHandCleanR = false;
            }
            SendToPeers(new object[] { MagicHeader, OpHandStain, isLeft, level }, reliable: isClean, specificActor: specificActor);
        }

        public void BroadcastThrowShit(Vector3 pos, Vector3 vel, float scale, bool isLeftHand = false)
        {
            if (!CanSendToPeers(isStreaming: false)) return;
            object[] payload =
            {
                MagicHeader, OpThrowShit,
                pos.x, pos.y, pos.z,
                vel.x, vel.y, vel.z,
                scale,
                isLeftHand
            };
            SendToPeers(payload, reliable: false);
        }

        public void BroadcastSpawnWorldStain(string stainId, Vector3 pos, Vector3 normal, float scale, bool includePlop)
        {
            if (string.IsNullOrEmpty(stainId) || !IsSafeModdedRoomReady() || _modPeers.Count == 0) return;
            if (_sendTokens < 1f)
            {
                EnqueueCapped(() => BroadcastSpawnWorldStain(stainId, pos, normal, scale, includePlop));
                return;
            }
            object[] payload =
            {
                MagicHeader, OpSpawnWorldStain,
                stainId,
                pos.x, pos.y, pos.z,
                normal.x, normal.y, normal.z,
                scale,
                includePlop
            };
            SendToPeers(payload, reliable: true);
        }

        public void BroadcastSpawnPlayerStain(string stainId, int targetActor, PlayerStainZone zone, Vector3 localPos, Vector3 localNorm, float scale)
        {
            if (string.IsNullOrEmpty(stainId) || targetActor < 0 || !IsSafeModdedRoomReady() || _modPeers.Count == 0) return;
            if (_sendTokens < 1f)
            {
                EnqueueCapped(() => BroadcastSpawnPlayerStain(stainId, targetActor, zone, localPos, localNorm, scale));
                return;
            }
            object[] payload =
            {
                MagicHeader, OpSpawnPlayerStain,
                stainId,
                targetActor,
                (byte)zone,
                localPos.x, localPos.y, localPos.z,
                localNorm.x, localNorm.y, localNorm.z,
                scale
            };
            SendToPeers(payload, reliable: true);
        }

        public void BroadcastLickStain(string stainId, float cleanliness)
        {
            if (string.IsNullOrEmpty(stainId) || !IsSafeModdedRoomReady() || _modPeers.Count == 0) return;
            bool finished = cleanliness >= 0.99f;
            if (!finished && _sendTokens < StreamReserveTokens) return;
            if (finished && _sendTokens < 1f)
            {
                EnqueueCapped(() => BroadcastLickStain(stainId, 1f));
                return;
            }
            SendToPeers(new object[] { MagicHeader, OpLickStain, stainId, cleanliness }, reliable: finished);
        }

        public void BroadcastAppendWorldSmear(string strokeId, Vector3 pos, Vector3 normal, Vector3 wipeDir, float width, float thickness, float alpha)
        {
            if (string.IsNullOrEmpty(strokeId) || !CanSendToPeers(isStreaming: true)) return;
            object[] payload =
            {
                MagicHeader, OpSpawnWorldSmear,
                strokeId,
                pos.x, pos.y, pos.z,
                normal.x, normal.y, normal.z,
                wipeDir.x, wipeDir.y, wipeDir.z,
                width, thickness, alpha
            };
            SendToPeers(payload, reliable: false);
        }

        public void BroadcastAppendPlayerSmear(string strokeId, int targetActor, PlayerStainZone zone, Vector3 localPos, Vector3 localNorm, Vector3 localWipe, float width, float thickness, float alpha)
        {
            if (string.IsNullOrEmpty(strokeId) || targetActor < 0 || !CanSendToPeers(isStreaming: true)) return;
            object[] payload =
            {
                MagicHeader, OpSpawnPlayerSmear,
                strokeId,
                targetActor,
                (byte)zone,
                localPos.x, localPos.y, localPos.z,
                localNorm.x, localNorm.y, localNorm.z,
                localWipe.x, localWipe.y, localWipe.z,
                width, thickness, alpha
            };
            SendToPeers(payload, reliable: false);
        }

        public void BroadcastAllMyBuckets()
        {
            if (!IsSafeModdedRoomReady()) return;
            SendHello(isAck: false, targetActor: -1, force: true);
            if (_modPeers.Count > 0)
            {
                QueueFullStateForActor(-1);
            }
        }

        private void QueueFullStateForActor(int targetActor)
        {
            if (BucketManager.Instance != null)
            {
                var buckets = BucketManager.Instance.Buckets;
                for (int i = 0; i < buckets.Count; i++)
                {
                    ShitBucket b = buckets[i];
                    if (b == null) continue;
                    _syncQueue.Enqueue(() => BroadcastPlaceBucket(b, targetActor));
                    if (b.FillLevel < 0.99f)
                        _syncQueue.Enqueue(() => BroadcastBucketFill(b, forceReliable: true, specificActor: targetActor));
                }
            }

            if (HandStainController.Instance != null)
            {
                if (HandStainController.Instance.LeftHandStain > 0.05f)
                    _syncQueue.Enqueue(() => BroadcastHandStain(true, HandStainController.Instance.LeftHandStain, targetActor));
                if (HandStainController.Instance.RightHandStain > 0.05f)
                    _syncQueue.Enqueue(() => BroadcastHandStain(false, HandStainController.Instance.RightHandStain, targetActor));
            }

            if (HandGrabController.Instance != null)
            {
                if (HandGrabController.Instance.IsHoldingLeft)
                    _syncQueue.Enqueue(() => BroadcastHoldState(true, true, HandGrabController.Instance.LeftHeldScale, targetActor));
                if (HandGrabController.Instance.IsHoldingRight)
                    _syncQueue.Enqueue(() => BroadcastHoldState(false, true, HandGrabController.Instance.RightHeldScale, targetActor));
            }
        }

        private void OnPhotonEvent(EventData photonEvent)
        {
            if (photonEvent == null || photonEvent.Code != EventCode) return;
            if (!IsSafeModdedRoomReady()) return;

            try
            {
                object[] data = photonEvent.CustomData as object[];
                if (data == null || data.Length < 2) return;
                if (Convert.ToInt32(data[0]) != MagicHeader) return;

                int sender = photonEvent.Sender;
                if (sender <= 0) return;

                // Any valid GTag Shit Mod packet registers the sender as a confirmed mod peer
                if (_modPeers.Add(sender))
                {
                    _peerCacheDirty = true;
                    if (Plugin.Log != null)
                        Plugin.Log.LogInfo($"[NetworkSync] Discovered GTag Shit Mod peer #{sender} (total peers: {_modPeers.Count}).");
                }

                byte op = Convert.ToByte(data[1]);
                switch (op)
                {
                    case OpHello:
                        SendHello(isAck: true, targetActor: sender, force: true);
                        QueueFullStateForActor(sender);
                        break;

                    case OpHelloAck:
                        QueueFullStateForActor(sender);
                        break;

                    case OpPlaceBucket when data.Length >= 10:
                    {
                        string id = Convert.ToString(data[2]);
                        Vector3 pos = new Vector3(Convert.ToSingle(data[3]), Convert.ToSingle(data[4]), Convert.ToSingle(data[5]));
                        Vector3 euler = new Vector3(Convert.ToSingle(data[6]), Convert.ToSingle(data[7]), Convert.ToSingle(data[8]));
                        float scale = Convert.ToSingle(data[9]);
                        string label = data.Length >= 11 ? Convert.ToString(data[10]) : null;
                        if (BucketManager.Instance != null && RigHelper.IsFinite(pos) && RigHelper.IsFinite(euler) && RigHelper.IsFinite(scale))
                            BucketManager.Instance.SpawnBucketFromNetwork(id, pos, euler, scale, label);
                        break;
                    }

                    case OpRemoveBucket when data.Length >= 3:
                    {
                        if (BucketManager.Instance != null)
                            BucketManager.Instance.RemoveBucketById(Convert.ToString(data[2]), broadcast: false);
                        break;
                    }

                    case OpClearBuckets:
                    {
                        if (BucketManager.Instance != null)
                            BucketManager.Instance.ClearAllBuckets(broadcast: false);
                        break;
                    }

                    case OpBucketFill when data.Length >= 4:
                    {
                        string id = Convert.ToString(data[2]);
                        float fill = Convert.ToSingle(data[3]);
                        if (BucketManager.Instance != null && RigHelper.IsFinite(fill))
                        {
                            ShitBucket b = BucketManager.Instance.FindById(id);
                            if (b != null) b.SetFillFromNetwork(fill);
                        }
                        break;
                    }

                    case OpHoldState when data.Length >= 5:
                    {
                        bool isLeft = Convert.ToBoolean(data[2]);
                        bool holding = Convert.ToBoolean(data[3]);
                        float scale = Convert.ToSingle(data[4]);
                        if (HandGrabController.Instance != null && RigHelper.IsFinite(scale))
                            HandGrabController.Instance.SetRemoteHeldState(sender, isLeft, holding, scale);
                        break;
                    }

                    case OpHandStain when data.Length >= 4:
                    {
                        bool isLeft = Convert.ToBoolean(data[2]);
                        float level = Convert.ToSingle(data[3]);
                        if (HandStainController.Instance != null && RigHelper.IsFinite(level))
                            HandStainController.Instance.SetRemoteHandStain(sender, isLeft, level);
                        break;
                    }

                    case OpThrowShit when data.Length >= 9:
                    {
                        Vector3 pos = new Vector3(Convert.ToSingle(data[2]), Convert.ToSingle(data[3]), Convert.ToSingle(data[4]));
                        Vector3 vel = new Vector3(Convert.ToSingle(data[5]), Convert.ToSingle(data[6]), Convert.ToSingle(data[7]));
                        float scale = Convert.ToSingle(data[8]);
                        bool hasHandFlag = data.Length >= 10;
                        bool wasLeft = hasHandFlag && Convert.ToBoolean(data[9]);

                        if (HandGrabController.Instance != null)
                            HandGrabController.Instance.ClearRemoteHeldForThrow(sender, pos, hasHandFlag, wasLeft);

                        if (RigHelper.IsFinite(pos) && RigHelper.IsFinite(vel) && RigHelper.IsFinite(scale))
                            ShitProjectile.Launch(pos, vel, scale, isLocalThrow: false, wasLeftHand: wasLeft, throwerActorNumber: sender);
                        break;
                    }

                    case OpSpawnWorldStain when data.Length >= 11:
                    {
                        string stainId = Convert.ToString(data[2]);
                        Vector3 pos = new Vector3(Convert.ToSingle(data[3]), Convert.ToSingle(data[4]), Convert.ToSingle(data[5]));
                        Vector3 norm = new Vector3(Convert.ToSingle(data[6]), Convert.ToSingle(data[7]), Convert.ToSingle(data[8]));
                        float scale = Convert.ToSingle(data[9]);
                        bool plop = Convert.ToBoolean(data[10]);
                        if (RigHelper.IsFinite(pos) && RigHelper.IsFinite(norm) && RigHelper.IsFinite(scale))
                        {
                            SplatEffect.SpawnOnWorld(pos, norm, scale, include3DChunk: plop, customId: stainId, playSound: true);
                            FxPool.EmitSplatterBurst(pos, norm, plop ? 10 : 6, 0.85f);
                        }
                        break;
                    }

                    case OpSpawnPlayerStain when data.Length >= 12:
                    {
                        string stainId = Convert.ToString(data[2]);
                        int targetActor = Convert.ToInt32(data[3]);
                        PlayerStainZone zone = (PlayerStainZone)Convert.ToByte(data[4]);
                        Vector3 localPos = new Vector3(Convert.ToSingle(data[5]), Convert.ToSingle(data[6]), Convert.ToSingle(data[7]));
                        Vector3 localNorm = new Vector3(Convert.ToSingle(data[8]), Convert.ToSingle(data[9]), Convert.ToSingle(data[10]));
                        float scale = Convert.ToSingle(data[11]);

                        if (RigHelper.IsFinite(localPos) && RigHelper.IsFinite(localNorm) && RigHelper.IsFinite(scale))
                        {
                            VRRig targetRig = RigHelper.FindRigByActorNumber(targetActor);
                            if (targetRig != null)
                            {
                                Transform bone = RigHelper.GetRigBoneForZone(targetRig, zone);
                                if (bone != null)
                                {
                                    Vector3 worldPos = bone.TransformPoint(localPos);
                                    Vector3 worldNorm = bone.TransformDirection(localNorm).normalized;
                                    SplatEffect.SpawnOnPlayer(bone, worldPos, worldNorm, zone, targetActor, scale, customId: stainId, playSound: true);
                                    FxPool.EmitSplatterBurst(worldPos, worldNorm, 10, 0.9f);
                                }
                            }
                        }
                        break;
                    }

                    case OpLickStain when data.Length >= 4:
                    {
                        string stainId = Convert.ToString(data[2]);
                        float cleanliness = Convert.ToSingle(data[3]);
                        if (!RigHelper.IsFinite(cleanliness)) break;
                        SplatEffect stain = SplatEffect.FindById(stainId);
                        if (stain != null)
                        {
                            stain.SetCleanlinessFromNetwork(cleanliness);
                        }
                        else if (cleanliness >= 0.98f)
                        {
                            SmearStroke stroke = SmearStroke.FindById(stainId);
                            if (stroke != null) stroke.WipeCleanFromNetwork();
                        }
                        break;
                    }

                    case OpSpawnWorldSmear when data.Length >= 15:
                    {
                        string strokeId = Convert.ToString(data[2]);
                        Vector3 pos = new Vector3(Convert.ToSingle(data[3]), Convert.ToSingle(data[4]), Convert.ToSingle(data[5]));
                        Vector3 norm = new Vector3(Convert.ToSingle(data[6]), Convert.ToSingle(data[7]), Convert.ToSingle(data[8]));
                        Vector3 wipe = new Vector3(Convert.ToSingle(data[9]), Convert.ToSingle(data[10]), Convert.ToSingle(data[11]));
                        float width = Convert.ToSingle(data[12]);
                        float thickness = Convert.ToSingle(data[13]);
                        float alpha = Convert.ToSingle(data[14]);
                        if (RigHelper.IsFinite(pos) && RigHelper.IsFinite(norm) && RigHelper.IsFinite(wipe)
                            && RigHelper.IsFinite(width) && RigHelper.IsFinite(thickness) && RigHelper.IsFinite(alpha))
                        {
                            SmearStroke.AppendNetworkWorldNode(strokeId, pos, norm, wipe, width, thickness, alpha);
                        }
                        break;
                    }

                    case OpSpawnPlayerSmear when data.Length >= 17:
                    {
                        string strokeId = Convert.ToString(data[2]);
                        int targetActor = Convert.ToInt32(data[3]);
                        PlayerStainZone zone = (PlayerStainZone)Convert.ToByte(data[4]);
                        Vector3 localPos = new Vector3(Convert.ToSingle(data[5]), Convert.ToSingle(data[6]), Convert.ToSingle(data[7]));
                        Vector3 localNorm = new Vector3(Convert.ToSingle(data[8]), Convert.ToSingle(data[9]), Convert.ToSingle(data[10]));
                        Vector3 localWipe = new Vector3(Convert.ToSingle(data[11]), Convert.ToSingle(data[12]), Convert.ToSingle(data[13]));
                        float width = Convert.ToSingle(data[14]);
                        float thickness = Convert.ToSingle(data[15]);
                        float alpha = Convert.ToSingle(data[16]);

                        if (RigHelper.IsFinite(localPos) && RigHelper.IsFinite(localNorm) && RigHelper.IsFinite(localWipe)
                            && RigHelper.IsFinite(width) && RigHelper.IsFinite(thickness) && RigHelper.IsFinite(alpha))
                        {
                            VRRig targetRig = RigHelper.FindRigByActorNumber(targetActor);
                            if (targetRig != null)
                            {
                                Transform bone = RigHelper.GetRigBoneForZone(targetRig, zone);
                                if (bone != null)
                                {
                                    SmearStroke.AppendNetworkPlayerNode(
                                        strokeId, bone, zone, targetActor,
                                        bone.TransformPoint(localPos),
                                        bone.TransformDirection(localNorm).normalized,
                                        bone.TransformDirection(localWipe).normalized,
                                        width, thickness, alpha);
                                }
                            }
                        }
                        break;
                    }
                }
            }
            catch (Exception) { }
        }

        private void OnDestroy()
        {
            if (_photonSubscribed && PhotonNetwork.NetworkingClient != null)
            {
                PhotonNetwork.NetworkingClient.EventReceived -= OnPhotonEvent;
                _photonSubscribed = false;
            }
        }
    }
}
