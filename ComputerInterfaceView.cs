using System;
using System.Text;
using ComputerInterface.Enumerations;
using ComputerInterface.Interfaces;
using ComputerInterface.Models;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Auto-discovered by DecalFree's ComputerInterface (v2.x) to add a "GTag Shit Mod"
    /// menu entry onto the in-game Gorilla Tag Stump Computer.
    /// Safe soft dependency: never referenced by Plugin.Awake(), so players without
    /// ComputerInterface run the mod cleanly with zero errors.
    /// </summary>
    public class ShitModComputerEntry : IComputerViewEntry
    {
        public string EntryName => Plugin.PluginName;
        public Type EntryComputerView => typeof(ShitModComputerView);
    }

    public class ShitModComputerView : ComputerView
    {
        private struct MenuItem
        {
            public string Label;
            public Func<string> GetValue;
            public Action OnEnter;
            public Action<int> OnAdjust; // -1 = Left, +1 = Right
        }

        private const int ItemsPerPage = 7;

        private MenuItem[] _items;
        private int _selectedIndex;
        private string _statusMessage = "";
        private float _statusClearTime;

        private void EnsureItems()
        {
            if (_items != null) return;

            _items = new[]
            {
                new MenuItem
                {
                    Label = "Mod Enabled",
                    GetValue = () => FormatBool(ModConfig.ModEnabled != null && ModConfig.ModEnabled.Value),
                    OnEnter = () => Toggle(ModConfig.ModEnabled),
                    OnAdjust = _ => Toggle(ModConfig.ModEnabled)
                },
                new MenuItem
                {
                    Label = "Laser Placement",
                    GetValue = () => FormatBool(PlacementController.Instance != null && PlacementController.Instance.PlacementModeActive),
                    OnEnter = ToggleLaser,
                    OnAdjust = _ => ToggleLaser()
                },
                new MenuItem
                {
                    Label = "Paintbrawl Shit",
                    GetValue = () => FormatBool(ModConfig.PaintbrawlShitMode != null && ModConfig.PaintbrawlShitMode.Value),
                    OnEnter = () => Toggle(ModConfig.PaintbrawlShitMode),
                    OnAdjust = _ => Toggle(ModConfig.PaintbrawlShitMode)
                },
                new MenuItem
                {
                    Label = "Grab Input",
                    GetValue = () => ModConfig.GrabButton != null ? ModConfig.GrabButton.Value.ToString() : "Grip",
                    OnEnter = () => CycleGrabMode(1),
                    OnAdjust = dir => CycleGrabMode(dir)
                },
                new MenuItem
                {
                    Label = "Throw Power",
                    GetValue = () => ModConfig.ThrowForceMultiplier != null ? $"{ModConfig.ThrowForceMultiplier.Value:F2}x" : "1.15x",
                    OnEnter = () => { if (ModConfig.ThrowForceMultiplier != null) ModConfig.ThrowForceMultiplier.Value = 1.15f; SetStatus("Reset throw power"); },
                    OnAdjust = dir => AdjustFloat(ModConfig.ThrowForceMultiplier, dir * 0.10f, 0.50f, 2.50f)
                },
                new MenuItem
                {
                    Label = "Floppiness",
                    GetValue = () => ModConfig.Floppiness != null ? $"{ModConfig.Floppiness.Value:F2}x" : "1.10x",
                    OnEnter = () => { if (ModConfig.Floppiness != null) ModConfig.Floppiness.Value = 1.10f; SetStatus("Reset floppiness"); },
                    OnAdjust = dir => AdjustFloat(ModConfig.Floppiness, dir * 0.10f, 0.25f, 2.00f)
                },
                new MenuItem
                {
                    Label = "Bucket Scale",
                    GetValue = () => ModConfig.DefaultBucketScale != null ? $"{ModConfig.DefaultBucketScale.Value:F2}x" : "1.00x",
                    OnEnter = () => { if (ModConfig.DefaultBucketScale != null) ModConfig.DefaultBucketScale.Value = 1.00f; SetStatus("Reset bucket scale"); },
                    OnAdjust = dir => AdjustFloat(ModConfig.DefaultBucketScale, dir * 0.10f, 0.45f, 2.25f)
                },
                new MenuItem
                {
                    Label = "Sound Volume",
                    GetValue = () => ModConfig.SoundVolume != null ? $"{Mathf.RoundToInt(ModConfig.SoundVolume.Value * 100f)}%" : "85%",
                    OnEnter = () => { if (ModConfig.SoundVolume != null) ModConfig.SoundVolume.Value = ModConfig.SoundVolume.Value > 0.01f ? 0f : 0.85f; },
                    OnAdjust = dir => AdjustFloat(ModConfig.SoundVolume, dir * 0.05f, 0f, 1f)
                },
                new MenuItem
                {
                    Label = "Max Mess Limit",
                    GetValue = () => ModConfig.MaxSplats != null ? ModConfig.MaxSplats.Value.ToString() : "1000",
                    OnEnter = () => { if (ModConfig.MaxSplats != null) ModConfig.MaxSplats.Value = 1000; SetStatus("Reset max mess"); },
                    OnAdjust = dir => AdjustInt(ModConfig.MaxSplats, dir * 100, 100, 2500)
                },
                new MenuItem
                {
                    Label = "Multiplayer Sync",
                    GetValue = () => FormatBool(ModConfig.SyncOverPhoton != null && ModConfig.SyncOverPhoton.Value),
                    OnEnter = () => Toggle(ModConfig.SyncOverPhoton),
                    OnAdjust = _ => Toggle(ModConfig.SyncOverPhoton)
                },
                new MenuItem
                {
                    Label = "Auto-Save Buckets",
                    GetValue = () => FormatBool(ModConfig.AutoSaveBuckets != null && ModConfig.AutoSaveBuckets.Value),
                    OnEnter = () => Toggle(ModConfig.AutoSaveBuckets),
                    OnAdjust = _ => Toggle(ModConfig.AutoSaveBuckets)
                },
                new MenuItem
                {
                    Label = "Permanent Stains",
                    GetValue = () => FormatBool(ModConfig.StainsStayUntilLicked != null && ModConfig.StainsStayUntilLicked.Value),
                    OnEnter = () => Toggle(ModConfig.StainsStayUntilLicked),
                    OnAdjust = _ => Toggle(ModConfig.StainsStayUntilLicked)
                },
                new MenuItem
                {
                    Label = "Show PC Menu",
                    GetValue = () => FormatBool(ModConfig.ShowGuiOnStartup != null && ModConfig.ShowGuiOnStartup.Value),
                    OnEnter = () => Toggle(ModConfig.ShowGuiOnStartup),
                    OnAdjust = _ => Toggle(ModConfig.ShowGuiOnStartup)
                },
                new MenuItem
                {
                    Label = "Place Bucket Here",
                    GetValue = () => "[ENTER]",
                    OnEnter = () =>
                    {
                        if (BucketManager.Instance != null)
                        {
                            BucketManager.Instance.PlaceInFrontOfPlayer();
                            SetStatus($"Placed bucket ({BucketManager.Instance.Buckets.Count} total)");
                        }
                    }
                },
                new MenuItem
                {
                    Label = "Undo Last Bucket",
                    GetValue = () => "[ENTER]",
                    OnEnter = () =>
                    {
                        if (BucketManager.Instance != null)
                        {
                            bool ok = BucketManager.Instance.UndoLastBucket();
                            SetStatus(ok ? "Removed last bucket" : "No buckets to undo");
                        }
                    }
                },
                new MenuItem
                {
                    Label = "Save Buckets",
                    GetValue = () => "[ENTER]",
                    OnEnter = () =>
                    {
                        if (BucketManager.Instance != null)
                        {
                            BucketManager.Instance.SaveBuckets();
                            SetStatus($"Saved {BucketManager.Instance.Buckets.Count} bucket(s)");
                        }
                    }
                },
                new MenuItem
                {
                    Label = "Load Buckets",
                    GetValue = () => "[ENTER]",
                    OnEnter = () =>
                    {
                        if (BucketManager.Instance != null)
                        {
                            BucketManager.Instance.LoadBuckets(clearExisting: true);
                            SetStatus($"Loaded {BucketManager.Instance.Buckets.Count} bucket(s)");
                        }
                    }
                },
                new MenuItem
                {
                    Label = "Clean Hands",
                    GetValue = () => "[ENTER]",
                    OnEnter = () =>
                    {
                        if (HandStainController.Instance != null) HandStainController.Instance.CleanLocalHandsInstant();
                        SetStatus("Hands cleaned");
                    }
                },
                new MenuItem
                {
                    Label = "Clear All Mess",
                    GetValue = () => "[ENTER]",
                    OnEnter = () =>
                    {
                        SplatEffect.ClearAll();
                        SmearStroke.ClearAll();
                        SetStatus("Cleared all mess");
                    }
                },
                new MenuItem
                {
                    Label = "Clear All Buckets",
                    GetValue = () => "[ENTER]",
                    OnEnter = () =>
                    {
                        if (BucketManager.Instance != null) BucketManager.Instance.ClearAllBuckets();
                        SetStatus("Cleared all buckets");
                    }
                }
            };
        }

        public override void OnViewShown(object[] args)
        {
            base.OnViewShown(args);
            EnsureItems();
            _statusMessage = "";
            UpdateViewScreen();
        }

        protected override string GetViewText()
        {
            EnsureItems();

            int totalPages = (_items.Length + ItemsPerPage - 1) / ItemsPerPage;
            int currentPage = _selectedIndex / ItemsPerPage;
            int startIdx = currentPage * ItemsPerPage;
            int endIdx = Mathf.Min(_items.Length, startIdx + ItemsPerPage);

            StringBuilder sb = new StringBuilder(512);
            sb.Append("<align=\"center\"><color=#ffffff50>== </color>");
            sb.Append(Plugin.PluginName);
            sb.Append(" v");
            sb.Append(Plugin.PluginVersion);
            sb.Append("<color=#ffffff50> ==</color></align>\n");

            int bCount = BucketManager.Instance != null ? BucketManager.Instance.Buckets.Count : 0;
            string roomInfo = (NetworkSync.Instance != null && Plugin.IsSafeModdedLobby)
                ? $" | {NetworkSync.Instance.ConnectedModPeerCount} peer(s)"
                : "";
            sb.Append($"<align=\"center\"><color=#ffffff60>{bCount} bucket{(bCount == 1 ? "" : "s")}{roomInfo}</color></align>\n\n");

            for (int i = startIdx; i < endIdx; i++)
            {
                bool sel = i == _selectedIndex;
                string val = _items[i].GetValue != null ? _items[i].GetValue() : "";
                if (sel)
                {
                    sb.Append("<color=#9be68a>> ");
                    sb.Append(_items[i].Label);
                    sb.Append(": </color>");
                    sb.Append(val);
                    sb.Append('\n');
                }
                else
                {
                    sb.Append("  ");
                    sb.Append(_items[i].Label);
                    sb.Append("<color=#ffffff70>: ");
                    sb.Append(val);
                    sb.Append("</color>\n");
                }
            }

            // Pad remaining lines on the last page so footer stays aligned
            int padLines = ItemsPerPage - (endIdx - startIdx);
            for (int p = 0; p < padLines; p++) sb.Append('\n');

            sb.Append('\n');
            if (!string.IsNullOrEmpty(_statusMessage) && Time.time < _statusClearTime)
            {
                sb.Append($"<align=\"center\"><color=#9be68a>{_statusMessage}</color></align>\n");
            }
            else
            {
                sb.Append("<align=\"center\"><color=#ffffff50>UP/DN SELECT | L/R/ENTER EDIT | BACK EXIT</color></align>\n");
            }
            sb.Append($"<align=\"center\"><color=#ffffff50><  {currentPage + 1}/{totalPages}  ></color></align>");

            return sb.ToString();
        }

        public override void OnButtonPressed(EKeyboardButton button)
        {
            EnsureItems();

            switch (button)
            {
                case EKeyboardButton.Back:
                    ReturnToMainMenu();
                    return;

                case EKeyboardButton.Up:
                    _selectedIndex = (_selectedIndex - 1 + _items.Length) % _items.Length;
                    break;

                case EKeyboardButton.Down:
                    _selectedIndex = (_selectedIndex + 1) % _items.Length;
                    break;

                case EKeyboardButton.Left:
                    if (_items[_selectedIndex].OnAdjust != null)
                        _items[_selectedIndex].OnAdjust(-1);
                    else
                        JumpPage(-1);
                    break;

                case EKeyboardButton.Right:
                    if (_items[_selectedIndex].OnAdjust != null)
                        _items[_selectedIndex].OnAdjust(1);
                    else
                        JumpPage(1);
                    break;

                case EKeyboardButton.Enter:
                    _items[_selectedIndex].OnEnter?.Invoke();
                    break;

                case EKeyboardButton.Option1:
                    JumpPage(-1);
                    break;

                case EKeyboardButton.Option2:
                    JumpPage(1);
                    break;
            }

            UpdateViewScreen();
        }

        private void JumpPage(int dir)
        {
            int totalPages = (_items.Length + ItemsPerPage - 1) / ItemsPerPage;
            int nextPage = ((_selectedIndex / ItemsPerPage) + dir + totalPages) % totalPages;
            _selectedIndex = Mathf.Min(_items.Length - 1, nextPage * ItemsPerPage);
        }

        private void SetStatus(string msg)
        {
            _statusMessage = msg;
            _statusClearTime = Time.time + 2.5f;
        }

        private static string FormatBool(bool val)
        {
            return val ? "<color=#9be68a>ON</color>" : "<color=#e88a8a>OFF</color>";
        }

        private static void Toggle(BepInEx.Configuration.ConfigEntry<bool> entry)
        {
            if (entry != null) entry.Value = !entry.Value;
        }

        private void ToggleLaser()
        {
            if (PlacementController.Instance != null)
            {
                PlacementController.Instance.PlacementModeActive = !PlacementController.Instance.PlacementModeActive;
            }
        }

        private static void CycleGrabMode(int dir)
        {
            if (ModConfig.GrabButton == null) return;
            int next = ((int)ModConfig.GrabButton.Value + dir + 3) % 3;
            ModConfig.GrabButton.Value = (GrabInputMode)next;
        }

        private static void AdjustFloat(BepInEx.Configuration.ConfigEntry<float> entry, float delta, float min, float max)
        {
            if (entry == null) return;
            entry.Value = Mathf.Clamp((float)Math.Round(entry.Value + delta, 2), min, max);
        }

        private static void AdjustInt(BepInEx.Configuration.ConfigEntry<int> entry, int delta, int min, int max)
        {
            if (entry == null) return;
            entry.Value = Mathf.Clamp(entry.Value + delta, min, max);
        }
    }
}
