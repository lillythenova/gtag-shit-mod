using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using UnityEngine;
using UnityEngine.Networking;

namespace ShitBucketMod
{
    public enum SoundCategory
    {
        Scoop,
        Throw,
        Splat,
        Flop,
        Lick,
        Clean,
        Bucket
    }

    /// <summary>
    /// Loads REAL sound effects with zero external files required:
    /// 1. Optional custom override files in BepInEx/plugins/GTagShitMod_Sounds/ (if present)
    /// 2. 20 real CC0 sound effects embedded directly inside GTagShitMod.dll (instant synchronous WAV decode!)
    /// 3. Fallback to Gorilla Tag built-in clips if needed.
    /// </summary>
    public class SoundBank : MonoBehaviour
    {
        public static SoundBank Instance { get; private set; }
        public static string SoundsFolder => Path.Combine(Paths.PluginPath, "GTagShitMod_Sounds");
        private static string LegacySoundsFolder => Path.Combine(Paths.PluginPath, "ShitBucketMod_Sounds");
        private static bool HasCustomSoundsFolder => Directory.Exists(SoundsFolder) || Directory.Exists(LegacySoundsFolder);
        private static string ActiveSoundsFolder => Directory.Exists(SoundsFolder) ? SoundsFolder : LegacySoundsFolder;

        private const string ResourcePrefix = "ShitBucketMod.Sounds.";

        public int LoadedEmbeddedCount { get; private set; }
        public int LoadedCustomCount { get; private set; }

        private readonly Dictionary<SoundCategory, List<AudioClip>> _embeddedClips = new Dictionary<SoundCategory, List<AudioClip>>();
        private readonly Dictionary<SoundCategory, List<AudioClip>> _customClips = new Dictionary<SoundCategory, List<AudioClip>>();

        private void Awake()
        {
            Instance = this;
            foreach (SoundCategory cat in Enum.GetValues(typeof(SoundCategory)))
            {
                _embeddedClips[cat] = new List<AudioClip>();
                _customClips[cat] = new List<AudioClip>();
            }

            LoadEmbeddedWavResources();
            ApplyResolvedClipsToModAssets();
        }

        private void Start()
        {
            if (HasCustomSoundsFolder)
            {
                StartCoroutine(LoadCustomSoundsCoroutine());
            }
        }

        public void RefreshAllSounds()
        {
            if (LoadedEmbeddedCount == 0) LoadEmbeddedWavResources();
            if (HasCustomSoundsFolder)
            {
                StopCoroutine(nameof(LoadCustomSoundsCoroutine));
                StartCoroutine(LoadCustomSoundsCoroutine());
            }
            else
            {
                ClearCustomClips();
                ApplyResolvedClipsToModAssets();
            }
        }

        public string GetStatusSummary()
        {
            if (LoadedCustomCount > 0)
            {
                return $"{LoadedCustomCount} custom override(s) + {LoadedEmbeddedCount} embedded SFX";
            }
            return $"{LoadedEmbeddedCount} embedded real SFX (built into DLL)";
        }

        private void LoadEmbeddedWavResources()
        {
            foreach (var list in _embeddedClips.Values) list.Clear();
            LoadedEmbeddedCount = 0;

            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                string[] resNames = asm.GetManifestResourceNames();
                for (int i = 0; i < resNames.Length; i++)
                {
                    string resName = resNames[i];
                    if (!resName.StartsWith(ResourcePrefix, StringComparison.OrdinalIgnoreCase)
                        || !resName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string fileName = resName.Substring(ResourcePrefix.Length);
                    string shortName = Path.GetFileNameWithoutExtension(fileName);
                    if (!TryInferCategory(shortName, out SoundCategory cat)) continue;

                    using (Stream stream = asm.GetManifestResourceStream(resName))
                    {
                        if (stream == null) continue;
                        byte[] bytes = ReadAllBytes(stream);
                        AudioClip clip = DecodeWavToAudioClip(shortName, bytes);
                        if (clip != null)
                        {
                            _embeddedClips[cat].Add(clip);
                            LoadedEmbeddedCount++;
                        }
                    }
                }

                if (Plugin.Log != null)
                {
                    Plugin.Log.LogInfo($"[SoundBank] Loaded {LoadedEmbeddedCount} embedded real SFX from DLL " +
                        $"(Scoop:{_embeddedClips[SoundCategory.Scoop].Count}, Throw:{_embeddedClips[SoundCategory.Throw].Count}, " +
                        $"Splat:{_embeddedClips[SoundCategory.Splat].Count}, Flop:{_embeddedClips[SoundCategory.Flop].Count}, " +
                        $"Lick:{_embeddedClips[SoundCategory.Lick].Count}, Clean:{_embeddedClips[SoundCategory.Clean].Count}, " +
                        $"Bucket:{_embeddedClips[SoundCategory.Bucket].Count}).");
                }
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError($"[SoundBank] Failed loading embedded SFX: {ex}");
            }
        }

        private void ClearCustomClips()
        {
            foreach (var list in _customClips.Values)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null) Destroy(list[i]);
                }
                list.Clear();
            }
            LoadedCustomCount = 0;
        }

        private IEnumerator LoadCustomSoundsCoroutine()
        {
            ClearCustomClips();

            if (HasCustomSoundsFolder)
            {
                string[] files = Directory.GetFiles(ActiveSoundsFolder);
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    AudioType audioType;
                    if (ext == ".wav") audioType = AudioType.WAV;
                    else if (ext == ".ogg") audioType = AudioType.OGGVORBIS;
                    else if (ext == ".mp3") audioType = AudioType.MPEG;
                    else continue;

                    if (!TryInferCategory(Path.GetFileNameWithoutExtension(file), out SoundCategory cat)) continue;

                    string uri = new Uri(file).AbsoluteUri;
                    using (UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(uri, audioType))
                    {
                        yield return req.SendWebRequest();
                        if (req.result == UnityWebRequest.Result.Success)
                        {
                            AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
                            if (clip != null)
                            {
                                clip.name = Path.GetFileNameWithoutExtension(file);
                                _customClips[cat].Add(clip);
                                LoadedCustomCount++;
                            }
                        }
                    }
                }
            }

            ApplyResolvedClipsToModAssets();
        }

        private static bool TryInferCategory(string fileNameNoExt, out SoundCategory category)
        {
            string lower = fileNameNoExt.ToLowerInvariant();
            if (lower.StartsWith("scoop") || lower.Contains("squish") || lower.Contains("grab")) { category = SoundCategory.Scoop; return true; }
            if (lower.StartsWith("throw") || lower.Contains("whoosh") || lower.Contains("toss")) { category = SoundCategory.Throw; return true; }
            if (lower.StartsWith("splat") || lower.Contains("splash") || lower.Contains("hit")) { category = SoundCategory.Splat; return true; }
            if (lower.StartsWith("flop") || lower.Contains("slap") || lower.Contains("plop")) { category = SoundCategory.Flop; return true; }
            if (lower.StartsWith("lick") || lower.Contains("slurp") || lower.Contains("tongue")) { category = SoundCategory.Lick; return true; }
            if (lower.StartsWith("clean") || lower.Contains("pop") || lower.Contains("wipe")) { category = SoundCategory.Clean; return true; }
            if (lower.StartsWith("bucket") || lower.Contains("place") || lower.Contains("clank")) { category = SoundCategory.Bucket; return true; }
            category = SoundCategory.Splat;
            return false;
        }

        public AudioClip[] ResolveCategory(SoundCategory cat, AudioClip[] fallback)
        {
            if (_customClips.TryGetValue(cat, out List<AudioClip> custom) && custom.Count > 0)
            {
                return custom.ToArray();
            }
            if (_embeddedClips.TryGetValue(cat, out List<AudioClip> embedded) && embedded.Count > 0)
            {
                return embedded.ToArray();
            }
            return fallback;
        }

        public void ApplyResolvedClipsToModAssets()
        {
            // Do NOT force ModAssets.EnsureInitialized() during early Awake before GorillaTag shaders load!
            ModAssets.OverrideRealAudioClips(
                ResolveCategory(SoundCategory.Scoop, ModAssets.ScoopClips),
                ResolveCategory(SoundCategory.Throw, ModAssets.ThrowClips),
                ResolveCategory(SoundCategory.Splat, ModAssets.SplatClips),
                ResolveCategory(SoundCategory.Flop, ModAssets.WetFlopClips),
                ResolveCategory(SoundCategory.Lick, ModAssets.LickClips),
                ResolveCategory(SoundCategory.Clean, ModAssets.CleanWipeClips),
                ResolveCategory(SoundCategory.Bucket, ModAssets.PlaceBucketClips));
        }

        public void PlayPreview(SoundCategory cat)
        {
            Vector3 pos = Vector3.zero;
            if (BucketManager.TryGetPlayerHead(out Vector3 headPos, out _)) pos = headPos;
            switch (cat)
            {
                case SoundCategory.Scoop: ModAssets.PlayRandomSoundAt(ModAssets.ScoopClips, pos, 0.94f, 1.08f, 1f); break;
                case SoundCategory.Throw: ModAssets.PlayRandomSoundAt(ModAssets.ThrowClips, pos, 0.94f, 1.08f, 1f); break;
                case SoundCategory.Splat: ModAssets.PlayRandomSoundAt(ModAssets.SplatClips, pos, 0.94f, 1.08f, 1f); break;
                case SoundCategory.Flop: ModAssets.PlayRandomSoundAt(ModAssets.WetFlopClips, pos, 0.94f, 1.08f, 1f); break;
                case SoundCategory.Lick: ModAssets.PlayRandomSoundAt(ModAssets.LickClips, pos, 0.94f, 1.08f, 1f); break;
                case SoundCategory.Clean: ModAssets.PlayRandomSoundAt(ModAssets.CleanWipeClips, pos, 0.95f, 1.08f, 1f); break;
                case SoundCategory.Bucket: ModAssets.PlayRandomSoundAt(ModAssets.PlaceBucketClips, pos, 0.95f, 1.08f, 1f); break;
            }
        }

        private static byte[] ReadAllBytes(Stream stream)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                return ms.ToArray();
            }
        }

        /// <summary>
        /// Fast, standard RIFF/WAV PCM decoder supporting arbitrary metadata chunks (LIST/JUNK/INFO) before 'data'.
        /// </summary>
        private static AudioClip DecodeWavToAudioClip(string clipName, byte[] wav)
        {
            if (wav == null || wav.Length < 44) return null;
            if (wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F') return null;
            if (wav[8] != 'W' || wav[9] != 'A' || wav[10] != 'V' || wav[11] != 'E') return null;

            int audioFormat = 1;
            int channels = 1;
            int sampleRate = 44100;
            int bitsPerSample = 16;
            int dataOffset = -1;
            int dataSize = 0;

            int pos = 12;
            while (pos + 8 <= wav.Length)
            {
                string chunkId = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
                int chunkSize = BitConverter.ToInt32(wav, pos + 4);
                int chunkDataStart = pos + 8;

                if (chunkId == "fmt " && chunkDataStart + 16 <= wav.Length)
                {
                    audioFormat = BitConverter.ToInt16(wav, chunkDataStart);
                    channels = BitConverter.ToInt16(wav, chunkDataStart + 2);
                    sampleRate = BitConverter.ToInt32(wav, chunkDataStart + 4);
                    bitsPerSample = BitConverter.ToInt16(wav, chunkDataStart + 14);
                }
                else if (chunkId == "data")
                {
                    dataOffset = chunkDataStart;
                    dataSize = Math.Min(chunkSize, wav.Length - chunkDataStart);
                    break;
                }

                int advance = chunkSize + (chunkSize & 1);
                if (advance <= 0) break;
                pos = chunkDataStart + advance;
            }

            if (dataOffset < 0 || dataSize <= 0 || channels <= 0 || sampleRate <= 0) return null;

            int bytesPerSample = bitsPerSample / 8;
            if (bytesPerSample <= 0) return null;

            int totalSamples = dataSize / bytesPerSample;
            int samplesPerChannel = totalSamples / channels;
            if (samplesPerChannel <= 0) return null;

            float[] samples = new float[totalSamples];
            if (audioFormat == 1 && bitsPerSample == 16)
            {
                const float inv = 1f / 32768f;
                for (int i = 0; i < totalSamples; i++)
                {
                    samples[i] = BitConverter.ToInt16(wav, dataOffset + i * 2) * inv;
                }
            }
            else if (audioFormat == 3 && bitsPerSample == 32)
            {
                for (int i = 0; i < totalSamples; i++)
                {
                    samples[i] = BitConverter.ToSingle(wav, dataOffset + i * 4);
                }
            }
            else if (audioFormat == 1 && bitsPerSample == 8)
            {
                for (int i = 0; i < totalSamples; i++)
                {
                    samples[i] = (wav[dataOffset + i] - 128) / 128f;
                }
            }
            else
            {
                return null;
            }

            AudioClip clip = AudioClip.Create(clipName, samplesPerChannel, channels, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
