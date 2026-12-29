using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShitBucketMod
{
    public class BucketGui : MonoBehaviour
    {
        public static BucketGui Instance { get; private set; }

        private bool _showWindow = true;
        private int _lastToggleFrame = -1;
        private int _activeTab;
        private Rect _windowRect = new Rect(20f, 20f, 300f, 386f);
        private Vector2 _bucketScroll;
        private Vector2 _settingsScroll;

        private GUIStyle _windowStyle;
        private GUIStyle _listBoxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _btnSelectedStyle;
        private GUIStyle _btnDangerStyle;
        private GUIStyle _tabStyle;
        private GUIStyle _tabActiveStyle;
        private GUIStyle _checkBoxOffStyle;
        private GUIStyle _checkBoxOnStyle;
        private GUIStyle _smallBtnStyle;
        private GUIStyle _smallDangerBtnStyle;
        private GUIStyle _sliderTrackStyle;
        private GUIStyle _sliderThumbStyle;

        private Texture2D _windowBgTex;
        private Texture2D _headerBgTex;
        private Texture2D _dividerTex;
        private Texture2D _crosshairTex;
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private bool _stylesReady;

        private void Awake()
        {
            Instance = this;
            _showWindow = ModConfig.ShowGuiOnStartup == null || ModConfig.ShowGuiOnStartup.Value;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f8Key.wasPressedThisFrame || kb.insertKey.wasPressedThisFrame)
            {
                ToggleGui();
            }

            if (kb.f9Key.wasPressedThisFrame && Plugin.IsModActiveNow && BucketManager.Instance != null)
            {
                if (PlacementController.Instance == null || !PlacementController.Instance.PlacementModeActive)
                {
                    BucketManager.Instance.PlaceWhereLooking();
                }
            }
        }

        private void EnsureStyles()
        {
            if (_stylesReady && _windowBgTex != null && _headerBgTex != null && _dividerTex != null && _crosshairTex != null)
                return;

            _stylesReady = true;
            _ownedTextures.Clear();

            Color bgPanel = new Color(0.105f, 0.108f, 0.118f, 0.96f);
            Color bgHeader = new Color(0.082f, 0.085f, 0.094f, 0.98f);
            Color bgList = new Color(0.085f, 0.088f, 0.098f, 0.95f);
            Color borderSubtle = new Color(0.20f, 0.21f, 0.24f, 1f);
            Color borderBtn = new Color(0.25f, 0.26f, 0.30f, 1f);

            Color btnNorm = new Color(0.165f, 0.170f, 0.188f, 1f);
            Color btnHov = new Color(0.215f, 0.222f, 0.245f, 1f);
            Color btnAct = new Color(0.260f, 0.268f, 0.295f, 1f);

            Color selNorm = new Color(0.21f, 0.34f, 0.49f, 1f);
            Color selHov = new Color(0.25f, 0.40f, 0.56f, 1f);
            Color selAct = new Color(0.18f, 0.29f, 0.42f, 1f);
            Color selBorder = new Color(0.34f, 0.50f, 0.68f, 1f);

            Color dangerHov = new Color(0.32f, 0.16f, 0.16f, 1f);
            Color dangerAct = new Color(0.39f, 0.18f, 0.18f, 1f);

            _windowBgTex = MakeBorderedTex(bgPanel, borderSubtle);
            _headerBgTex = MakeSolidTex(bgHeader);
            _dividerTex = MakeSolidTex(borderSubtle);
            _crosshairTex = MakeSolidTex(new Color(0.75f, 0.95f, 0.78f, 0.85f));

            Texture2D listTex = MakeBorderedTex(bgList, borderSubtle);
            Texture2D btnNormTex = MakeBorderedTex(btnNorm, borderBtn);
            Texture2D btnHovTex = MakeBorderedTex(btnHov, new Color(0.32f, 0.34f, 0.38f, 1f));
            Texture2D btnActTex = MakeBorderedTex(btnAct, new Color(0.38f, 0.40f, 0.45f, 1f));

            Texture2D selNormTex = MakeBorderedTex(selNorm, selBorder);
            Texture2D selHovTex = MakeBorderedTex(selHov, selBorder);
            Texture2D selActTex = MakeBorderedTex(selAct, selBorder);

            Texture2D dangerHovTex = MakeBorderedTex(dangerHov, new Color(0.50f, 0.24f, 0.24f, 1f));
            Texture2D dangerActTex = MakeBorderedTex(dangerAct, new Color(0.58f, 0.26f, 0.26f, 1f));

            Texture2D tabIdleTex = MakeSolidTex(bgHeader);
            Texture2D tabActiveTex = MakeBorderedTex(btnNorm, borderSubtle);

            Texture2D trackTex = MakeBorderedTex(new Color(0.07f, 0.072f, 0.08f, 1f), borderSubtle);
            Texture2D thumbTex = MakeBorderedTex(new Color(0.46f, 0.48f, 0.54f, 1f), new Color(0.62f, 0.64f, 0.70f, 1f));

            _windowStyle = new GUIStyle(GUI.skin.window);
            ApplyUniformBackground(_windowStyle, _windowBgTex);
            _windowStyle.border = new RectOffset(1, 1, 1, 1);
            _windowStyle.padding = new RectOffset(10, 10, 30, 8);

            _listBoxStyle = new GUIStyle(GUI.skin.box);
            ApplyUniformBackground(_listBoxStyle, listTex);
            _listBoxStyle.border = new RectOffset(1, 1, 1, 1);
            _listBoxStyle.padding = new RectOffset(6, 6, 5, 5);
            _listBoxStyle.margin = new RectOffset(0, 0, 2, 4);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize = 12;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.normal.textColor = new Color(0.90f, 0.91f, 0.93f);
            _titleStyle.padding = new RectOffset(0, 0, 0, 0);

            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.fontSize = 12;
            _labelStyle.wordWrap = true;
            _labelStyle.normal.textColor = new Color(0.84f, 0.85f, 0.88f);
            _labelStyle.margin = new RectOffset(0, 0, 2, 2);

            _mutedStyle = new GUIStyle(GUI.skin.label);
            _mutedStyle.fontSize = 11;
            _mutedStyle.wordWrap = true;
            _mutedStyle.normal.textColor = new Color(0.56f, 0.58f, 0.63f);
            _mutedStyle.margin = new RectOffset(0, 0, 1, 1);

            _valueStyle = new GUIStyle(_labelStyle);
            _valueStyle.alignment = TextAnchor.MiddleRight;
            _valueStyle.normal.textColor = new Color(0.74f, 0.77f, 0.83f);

            _btnStyle = new GUIStyle(GUI.skin.button);
            ApplyButtonBackgrounds(_btnStyle, btnNormTex, btnHovTex, btnActTex);
            _btnStyle.border = new RectOffset(1, 1, 1, 1);
            _btnStyle.normal.textColor = new Color(0.88f, 0.89f, 0.92f);
            _btnStyle.hover.textColor = Color.white;
            _btnStyle.active.textColor = Color.white;
            _btnStyle.focused.textColor = new Color(0.88f, 0.89f, 0.92f);
            _btnStyle.fontSize = 12;
            _btnStyle.fontStyle = FontStyle.Normal;
            _btnStyle.alignment = TextAnchor.MiddleCenter;
            _btnStyle.padding = new RectOffset(6, 6, 3, 3);

            _btnSelectedStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_btnSelectedStyle, selNormTex, selHovTex, selActTex);
            _btnSelectedStyle.normal.textColor = Color.white;
            _btnSelectedStyle.focused.textColor = Color.white;

            _btnDangerStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_btnDangerStyle, btnNormTex, dangerHovTex, dangerActTex);
            _btnDangerStyle.normal.textColor = new Color(0.86f, 0.52f, 0.52f);
            _btnDangerStyle.hover.textColor = new Color(1f, 0.82f, 0.82f);
            _btnDangerStyle.active.textColor = Color.white;
            _btnDangerStyle.focused.textColor = new Color(0.86f, 0.52f, 0.52f);

            _smallBtnStyle = new GUIStyle(_btnStyle);
            _smallBtnStyle.fontSize = 11;
            _smallBtnStyle.padding = new RectOffset(4, 4, 1, 1);

            _smallDangerBtnStyle = new GUIStyle(_btnDangerStyle);
            _smallDangerBtnStyle.fontSize = 11;
            _smallDangerBtnStyle.padding = new RectOffset(4, 4, 1, 1);

            _tabStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_tabStyle, tabIdleTex, btnNormTex, btnNormTex);
            _tabStyle.normal.textColor = new Color(0.62f, 0.64f, 0.69f);
            _tabStyle.focused.textColor = new Color(0.62f, 0.64f, 0.69f);
            _tabStyle.fixedHeight = 23f;

            _tabActiveStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_tabActiveStyle, tabActiveTex, tabActiveTex, tabActiveTex);
            _tabActiveStyle.normal.textColor = Color.white;
            _tabActiveStyle.focused.textColor = Color.white;
            _tabActiveStyle.fontStyle = FontStyle.Bold;
            _tabActiveStyle.fixedHeight = 23f;

            _checkBoxOffStyle = new GUIStyle(_btnStyle);
            _checkBoxOffStyle.fixedWidth = 18f;
            _checkBoxOffStyle.fixedHeight = 18f;
            _checkBoxOffStyle.fontSize = 11;
            _checkBoxOffStyle.padding = new RectOffset(0, 0, 0, 0);

            _checkBoxOnStyle = new GUIStyle(_btnSelectedStyle);
            _checkBoxOnStyle.fixedWidth = 18f;
            _checkBoxOnStyle.fixedHeight = 18f;
            _checkBoxOnStyle.fontSize = 11;
            _checkBoxOnStyle.padding = new RectOffset(0, 0, 0, 0);

            _sliderTrackStyle = new GUIStyle(GUI.skin.horizontalSlider);
            ApplyUniformBackground(_sliderTrackStyle, trackTex);
            _sliderTrackStyle.border = new RectOffset(1, 1, 1, 1);
            _sliderTrackStyle.fixedHeight = 6f;
            _sliderTrackStyle.margin = new RectOffset(0, 0, 6, 6);

            _sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb);
            ApplyUniformBackground(_sliderThumbStyle, thumbTex);
            _sliderThumbStyle.border = new RectOffset(1, 1, 1, 1);
            _sliderThumbStyle.fixedWidth = 10f;
            _sliderThumbStyle.fixedHeight = 14f;
        }

        private static void ApplyUniformBackground(GUIStyle style, Texture2D tex)
        {
            style.normal.background = tex;
            style.onNormal.background = tex;
            style.hover.background = tex;
            style.onHover.background = tex;
            style.active.background = tex;
            style.onActive.background = tex;
            style.focused.background = tex;
            style.onFocused.background = tex;
        }

        private static void ApplyButtonBackgrounds(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active)
        {
            style.normal.background = normal;
            style.onNormal.background = normal;
            style.focused.background = normal;
            style.onFocused.background = normal;
            style.hover.background = hover;
            style.onHover.background = hover;
            style.active.background = active;
            style.onActive.background = active;
        }

        private Texture2D MakeSolidTex(Color c)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.SetPixel(0, 0, c);
            t.Apply();
            _ownedTextures.Add(t);
            return t;
        }

        private Texture2D MakeBorderedTex(Color fill, Color border)
        {
            Texture2D tex = new Texture2D(3, 3, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    bool edge = x == 0 || x == 2 || y == 0 || y == 2;
                    tex.SetPixel(x, y, edge ? border : fill);
                }
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            _ownedTextures.Add(tex);
            return tex;
        }

        private void ToggleGui()
        {
            if (_lastToggleFrame == Time.frameCount) return;
            _lastToggleFrame = Time.frameCount;
            _showWindow = !_showWindow;
        }

        private void OnGUI()
        {
            Event ev = Event.current;
            if (ev != null && ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.F8 || ev.keyCode == KeyCode.Insert))
            {
                ToggleGui();
                ev.Use();
            }

            EnsureStyles();

            Color prevCol = GUI.color;
            Color prevBg = GUI.backgroundColor;
            Color prevContent = GUI.contentColor;
            GUI.color = Color.white;
            GUI.backgroundColor = Color.white;
            GUI.contentColor = Color.white;

            if (PlacementController.Instance != null && PlacementController.Instance.PlacementModeActive)
            {
                float cx = Screen.width * 0.5f;
                float cy = Screen.height * 0.5f;
                GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), _crosshairTex);
            }

            if (!_showWindow)
            {
                if (ModConfig.ShowMiniButtonWhenHidden != null && ModConfig.ShowMiniButtonWhenHidden.Value)
                {
                    if (GUI.Button(new Rect(12f, 12f, 136f, 24f), "GTag Shit Mod [F8]", _btnStyle))
                    {
                        _showWindow = true;
                    }
                }
                GUI.color = prevCol;
                GUI.backgroundColor = prevBg;
                GUI.contentColor = prevContent;
                return;
            }

            _windowRect = GUI.Window(73914, _windowRect, DrawWindow, "", _windowStyle);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - _windowRect.width));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - _windowRect.height));

            GUI.color = prevCol;
            GUI.backgroundColor = prevBg;
            GUI.contentColor = prevContent;
        }

        private void DrawWindow(int id)
        {
            GUI.color = Color.white;
            GUI.backgroundColor = Color.white;
            GUI.contentColor = Color.white;

            // Flat title bar
            GUI.DrawTexture(new Rect(1f, 1f, _windowRect.width - 2f, 24f), _headerBgTex);
            GUI.DrawTexture(new Rect(1f, 25f, _windowRect.width - 2f, 1f), _dividerTex);
            GUI.Label(new Rect(9f, 5f, 180f, 18f), $"GTag Shit Mod {Plugin.PluginVersion}", _titleStyle);
            if (GUI.Button(new Rect(_windowRect.width - 25f, 3f, 20f, 20f), "x", _smallBtnStyle))
            {
                _showWindow = false;
            }

            // Status & enable row
            GUILayout.BeginHorizontal();
            GUILayout.Label(BuildStatusLine(), _mutedStyle);
            GUILayout.FlexibleSpace();
            bool modOn = ModConfig.ModEnabled != null && ModConfig.ModEnabled.Value;
            if (GUILayout.Button(modOn ? "Enabled" : "Disabled", modOn ? _btnSelectedStyle : _smallBtnStyle, GUILayout.Width(64f), GUILayout.Height(20f)))
            {
                if (ModConfig.ModEnabled != null) ModConfig.ModEnabled.Value = !modOn;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5f);

            // Tabs
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Buckets", _activeTab == 0 ? _tabActiveStyle : _tabStyle)) _activeTab = 0;
            GUILayout.Space(2f);
            if (GUILayout.Button("Settings", _activeTab == 1 ? _tabActiveStyle : _tabStyle)) _activeTab = 1;
            GUILayout.EndHorizontal();

            DrawDivider();

            if (_activeTab == 0) DrawBucketsTab();
            else DrawSettingsTab();

            GUILayout.FlexibleSpace();
            DrawDivider();
            GUILayout.Label("F8 hide | P / B+Y laser | F9 place", _mutedStyle);

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width - 28f, 26f));
        }

        private void DrawDivider()
        {
            GUILayout.Space(4f);
            Rect r = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(r, _dividerTex);
            GUILayout.Space(4f);
        }

        private static string BuildStatusLine()
        {
            int bCount = BucketManager.Instance != null ? BucketManager.Instance.Buckets.Count : 0;
            string s = $"{bCount} bucket{(bCount == 1 ? "" : "s")}";
            if (NetworkSync.Instance != null && Plugin.IsSafeModdedLobby)
            {
                int p = NetworkSync.Instance.ConnectedModPeerCount;
                s += p > 0 ? $" | {p} peer{(p == 1 ? "" : "s")}" : " | modded";
            }
            return s;
        }

        private void DrawBucketsTab()
        {
            BucketManager mgr = BucketManager.Instance;
            PlacementController placer = PlacementController.Instance;
            if (mgr == null) return;

            bool pMode = placer != null && placer.PlacementModeActive;
            if (GUILayout.Button(pMode ? "Laser Placement: ON" : "Laser Placement: OFF", pMode ? _btnSelectedStyle : _btnStyle))
            {
                if (placer != null) placer.PlacementModeActive = !placer.PlacementModeActive;
            }
            if (pMode)
            {
                GUILayout.Label("VR: R-Trig+A place, L-Trig+X delete | PC: F9, Q/E, [ ]", _mutedStyle);
            }

            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Place Here", _btnStyle)) mgr.PlaceWhereLooking();
            GUILayout.Space(3f);
            if (GUILayout.Button("Undo", _btnStyle, GUILayout.Width(54f))) mgr.UndoLastBucket();
            GUILayout.Space(3f);
            if (GUILayout.Button("Clear", _btnDangerStyle, GUILayout.Width(54f))) mgr.ClearAllBuckets();
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            ModConfig.DefaultBucketScale.Value = DrawSlider("Scale", ModConfig.DefaultBucketScale.Value, 0.45f, 2.25f, "x");

            DrawDivider();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Placed Buckets", _labelStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Save", _smallBtnStyle, GUILayout.Width(46f), GUILayout.Height(20f))) mgr.SaveBuckets();
            GUILayout.Space(3f);
            if (GUILayout.Button("Load", _smallBtnStyle, GUILayout.Width(46f), GUILayout.Height(20f))) mgr.LoadBuckets(clearExisting: true);
            GUILayout.EndHorizontal();

            GUILayout.BeginVertical(_listBoxStyle);
            _bucketScroll = GUILayout.BeginScrollView(_bucketScroll, GUILayout.Height(112f));
            if (mgr.Buckets.Count == 0)
            {
                GUILayout.Label("None placed.", _mutedStyle);
            }
            else
            {
                for (int i = 0; i < mgr.Buckets.Count; i++)
                {
                    ShitBucket b = mgr.Buckets[i];
                    if (b == null) continue;

                    GUILayout.BeginHorizontal();
                    string fillTag = !b.HasShit ? " (empty)" : (b.IsFull ? "" : $" ({Mathf.RoundToInt(b.FillLevel * 100f)}%)");
                    GUILayout.Label(b.Label + fillTag, _labelStyle);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Move", _smallBtnStyle, GUILayout.Width(44f), GUILayout.Height(20f)))
                    {
                        mgr.MoveBucketToFront(b);
                    }
                    GUILayout.Space(2f);
                    if (GUILayout.Button("x", _smallDangerBtnStyle, GUILayout.Width(22f), GUILayout.Height(20f)))
                    {
                        mgr.RemoveBucket(b);
                        GUILayout.EndHorizontal();
                        break;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Clean Hands", _btnStyle))
            {
                if (HandStainController.Instance != null) HandStainController.Instance.CleanLocalHandsInstant();
            }
            GUILayout.Space(3f);
            if (GUILayout.Button("Clear Mess", _btnDangerStyle))
            {
                SplatEffect.ClearAll();
                SmearStroke.ClearAll();
            }
            GUILayout.EndHorizontal();
        }

        private void DrawSettingsTab()
        {
            _settingsScroll = GUILayout.BeginScrollView(_settingsScroll, GUILayout.Height(262f));

            GUILayout.BeginHorizontal();
            GUILayout.Label("Grab Input", _labelStyle);
            GUILayout.FlexibleSpace();
            GrabInputMode mode = ModConfig.GrabButton.Value;
            if (GUILayout.Button("Grip", mode == GrabInputMode.Grip ? _btnSelectedStyle : _btnStyle, GUILayout.Width(46f), GUILayout.Height(21f)))
                ModConfig.GrabButton.Value = GrabInputMode.Grip;
            GUILayout.Space(2f);
            if (GUILayout.Button("Trig", mode == GrabInputMode.Trigger ? _btnSelectedStyle : _btnStyle, GUILayout.Width(44f), GUILayout.Height(21f)))
                ModConfig.GrabButton.Value = GrabInputMode.Trigger;
            GUILayout.Space(2f);
            if (GUILayout.Button("Both", mode == GrabInputMode.Either ? _btnSelectedStyle : _btnStyle, GUILayout.Width(46f), GUILayout.Height(21f)))
                ModConfig.GrabButton.Value = GrabInputMode.Either;
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            ModConfig.ThrowForceMultiplier.Value = DrawSlider("Throw Power", ModConfig.ThrowForceMultiplier.Value, 0.5f, 2.5f, "x");
            ModConfig.Floppiness.Value = DrawSlider("Floppiness", ModConfig.Floppiness.Value, 0.25f, 2.0f, "x");
            ModConfig.SoundVolume.Value = DrawSlider("Volume", ModConfig.SoundVolume.Value, 0f, 1f, "%", isPercent: true);
            ModConfig.MaxSplats.Value = Mathf.RoundToInt(DrawSlider("Max Mess", ModConfig.MaxSplats.Value, 100f, 2500f, "", isInt: true));

            DrawDivider();

            ModConfig.PaintbrawlShitMode.Value = DrawCheckRow("Paintbrawl shit mode", ModConfig.PaintbrawlShitMode.Value);
            ModConfig.SyncOverPhoton.Value = DrawCheckRow("Multiplayer sync", ModConfig.SyncOverPhoton.Value);
            ModConfig.AutoSaveBuckets.Value = DrawCheckRow("Auto-save buckets", ModConfig.AutoSaveBuckets.Value);
            ModConfig.StainsStayUntilLicked.Value = DrawCheckRow("Permanent stains", ModConfig.StainsStayUntilLicked.Value);
            ModConfig.ShowGuiOnStartup.Value = DrawCheckRow("Show menu on launch", ModConfig.ShowGuiOnStartup.Value);

            if (Plugin.IsSafeModdedLobby && NetworkSync.Instance != null)
            {
                GUILayout.Space(4f);
                if (GUILayout.Button("Resync Buckets", _btnStyle))
                {
                    NetworkSync.Instance.BroadcastAllMyBuckets();
                }
            }

            GUILayout.EndScrollView();
        }

        private bool DrawCheckRow(string label, bool value)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(value ? "x" : "", value ? _checkBoxOnStyle : _checkBoxOffStyle))
            {
                value = !value;
            }
            GUILayout.Space(6f);
            GUILayout.Label(label, _labelStyle);
            GUILayout.EndHorizontal();
            GUILayout.Space(2f);
            return value;
        }

        private float DrawSlider(string label, float value, float min, float max, string unit, bool isPercent = false, bool isInt = false)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle);
            string text = isPercent
                ? $"{Mathf.RoundToInt(value * 100f)}%"
                : (isInt ? $"{Mathf.RoundToInt(value)}" : $"{value:F2}{unit}");
            GUILayout.Label(text, _valueStyle, GUILayout.Width(52f));
            GUILayout.EndHorizontal();

            return GUILayout.HorizontalSlider(value, min, max, _sliderTrackStyle, _sliderThumbStyle);
        }
    }
}
