using System;
using System.Collections;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using Utilla;
using Utilla.Attributes;

namespace ShitBucketMod
{
    [ModdedGamemode]
    [BepInDependency("org.legoandmars.gorillatag.utilla", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.lilly.gorillatag.shitbucket";
        public const string PluginName = "Shit Bucket Mod";
        public const string PluginVersion = "2.7.0";

        internal static ManualLogSource Log;
        internal static bool InModdedRoom;

        public static bool IsSafeModdedLobby
        {
            get
            {
                if (InModdedRoom) return true;
                try
                {
                    var room = Photon.Pun.PhotonNetwork.CurrentRoom;
                    if (room != null && room.CustomProperties != null
                        && room.CustomProperties.TryGetValue("gameMode", out object gm)
                        && gm != null
                        && gm.ToString().IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
                catch (Exception) { }
                return false;
            }
        }

        private GameObject _runtimeRoot;
        private bool _loadedInitialBuckets;

        public static bool IsModActiveNow
        {
            get
            {
                if (ModConfig.ModEnabled != null && !ModConfig.ModEnabled.Value) return false;
                if (ModConfig.AllowInAnyLobby != null && ModConfig.AllowInAnyLobby.Value) return true;
                if (InModdedRoom) return true;

                bool inRoom = false;
                try
                {
                    if (NetworkSystem.Instance != null) inRoom = NetworkSystem.Instance.InRoom;
                }
                catch (Exception) { }
                return !inRoom;
            }
        }

        public static string GetRoomStatusLabel()
        {
            try
            {
                if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom)
                {
                    return "Offline";
                }
                string room = NetworkSystem.Instance.RoomName ?? "Room";
                return IsSafeModdedLobby ? $"Modded ({room})" : $"Room ({room})";
            }
            catch (Exception)
            {
                return "Offline";
            }
        }

        private void Awake()
        {
            Log = Logger;
            ModConfig.Bind(Config);
            SnowballBlockPatch.Apply();

            _runtimeRoot = new GameObject("ShitBucketMod_Runtime");
            DontDestroyOnLoad(_runtimeRoot);
            _runtimeRoot.AddComponent<FxPool>();
            _runtimeRoot.AddComponent<SoundBank>();
            _runtimeRoot.AddComponent<BucketManager>();
            _runtimeRoot.AddComponent<PlacementController>();
            _runtimeRoot.AddComponent<HandStainController>();
            _runtimeRoot.AddComponent<HandGrabController>();
            _runtimeRoot.AddComponent<SmearController>();
            _runtimeRoot.AddComponent<LickController>();
            _runtimeRoot.AddComponent<NetworkSync>();
            _runtimeRoot.AddComponent<BucketGui>();

            try
            {
                Events.GameInitialized += OnGameInitialized;
                Events.RoomJoined += OnRoomJoined;
                Events.RoomLeft += OnRoomLeft;
            }
            catch (Exception ex)
            {
                Log.LogWarning($"Utilla hooks unavailable (continuing without Utilla): {ex.Message}");
            }

            Log.LogInfo($"{PluginName} v{PluginVersion} loaded! Press F8 for GUI, P (or B+Y in VR) for Placement Laser.");
        }

        private void Start()
        {
            StartCoroutine(DelayedAutoLoadFallback());
        }

        private IEnumerator DelayedAutoLoadFallback()
        {
            // Wait until Gorilla Tag's player rig & UberShader are loaded before spawning saved buckets!
            float waited = 0f;
            while (waited < 15f && (GorillaTagger.Instance == null || Shader.Find("GorillaTag/UberShader") == null))
            {
                yield return new WaitForSeconds(0.5f);
                waited += 0.5f;
            }
            yield return new WaitForSeconds(0.5f);
            TryAutoLoadBuckets();
        }

        private void OnGameInitialized(object sender, EventArgs e)
        {
            ModAssets.EnsureInitialized();
            if (SoundBank.Instance != null) SoundBank.Instance.RefreshAllSounds();
            TryAutoLoadBuckets();
        }

        private void OnRoomJoined(object sender, Events.RoomJoinedArgs e)
        {
            InModdedRoom = e != null
                && !string.IsNullOrEmpty(e.Gamemode)
                && e.Gamemode.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OnRoomLeft(object sender, Events.RoomJoinedArgs e)
        {
            InModdedRoom = false;
        }

        private void TryAutoLoadBuckets()
        {
            if (_loadedInitialBuckets) return;
            if (BucketManager.Instance == null) return;
            _loadedInitialBuckets = true;

            if (ModConfig.AutoLoadBuckets != null && ModConfig.AutoLoadBuckets.Value)
            {
                BucketManager.Instance.LoadBuckets(clearExisting: false);
            }
        }

        [ModdedGamemodeJoin]
        private void OnJoinModded(string gamemode)
        {
            InModdedRoom = true;
            Log.LogInfo($"Joined modded room ({gamemode}) - Shit Bucket Mod networking ready.");
        }

        [ModdedGamemodeLeave]
        private void OnLeaveModded(string gamemode)
        {
            InModdedRoom = false;
        }
    }
}
