using System;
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
        private Rect _windowRect = new Rect(24f, 24f, 326f, 430f);
        private Vector2 _bucketScroll;
        private Vector2 _settingsScroll;

        private GUIStyle _windowStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _versionStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _valueRightStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _primaryBtnStyle;
        private GUIStyle _activeBtnStyle;
        private GUIStyle _dangerBtnStyle;
        private GUIStyle _tabStyle;
        private GUIStyle _tabActiveStyle;
        private GUIStyle _closeBtnStyle;
        private GUIStyle _pillOnStyle;
        private GUIStyle _pillOffStyle;
        private GUIStyle _sliderTrackStyle;
        private GUIStyle _sliderThumbStyle;
        private GUIStyle _miniBadgeStyle;
        private Texture2D _windowBgTex;
        private Texture2D _cardBgTex;
        private Texture2D _accentBarTex;
        private Texture2D _crosshairTex;
        private readonly System.Collections.Generic.List<Texture2D> _ownedTextures = new System.Collections.Generic.List<Texture2D>();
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
            if (_stylesReady && _windowBgTex != null && _cardBgTex != null && _accentBarTex != null && _crosshairTex != null) return;
            _stylesReady = true;
            _ownedTextures.Clear();

            _windowBgTex = MakeRoundedTex(24, 8,
                new Color(0.11f, 0.10f, 0.095f, 0.96f),
                new Color(0.085f, 0.078f, 0.074f, 0.97f),
                new Color(0.28f, 0.23f, 0.19f, 0.85f));
            _cardBgTex = MakeRoundedTex(20, 6,
                new Color(0.155f, 0.140f, 0.128f, 0.94f),
                new Color(0.135f, 0.122f, 0.112f, 0.94f),
                new Color(0.24f, 0.20f, 0.17f, 0.70f));

            Texture2D btnNormal = MakeRoundedTex(18, 5,
                new Color(0.23f, 0.205f, 0.185f, 1f),
                new Color(0.19f, 0.17f, 0.155f, 1f),
                new Color(0.32f, 0.28f, 0.24f, 0.85f));
            Texture2D btnHover = MakeRoundedTex(18, 5,
                new Color(0.30f, 0.26f, 0.23f, 1f),
                new Color(0.25f, 0.22f, 0.19f, 1f),
                new Color(0.42f, 0.35f, 0.29f, 0.95f));

            Texture2D primNormal = MakeRoundedTex(18, 5,
                new Color(0.56f, 0.34f, 0.14f, 1f),
                new Color(0.45f, 0.26f, 0.10f, 1f),
                new Color(0.72f, 0.48f, 0.24f, 0.90f));
            Texture2D primHover = MakeRoundedTex(18, 5,
                new Color(0.65f, 0.40f, 0.17f, 1f),
                new Color(0.53f, 0.31f, 0.12f, 1f),
                new Color(0.82f, 0.56f, 0.28f, 1f));

            Texture2D greenNormal = MakeRoundedTex(18, 5,
                new Color(0.18f, 0.52f, 0.28f, 1f),
                new Color(0.14f, 0.42f, 0.22f, 1f),
                new Color(0.32f, 0.76f, 0.45f, 0.90f));
            Texture2D greenHover = MakeRoundedTex(18, 5,
                new Color(0.22f, 0.60f, 0.33f, 1f),
                new Color(0.17f, 0.49f, 0.26f, 1f),
                new Color(0.40f, 0.85f, 0.54f, 1f));

            Texture2D redNormal = MakeRoundedTex(18, 5,
                new Color(0.52f, 0.17f, 0.16f, 1f),
                new Color(0.42f, 0.13f, 0.12f, 1f),
                new Color(0.70f, 0.28f, 0.26f, 0.85f));
            Texture2D redHover = MakeRoundedTex(18, 5,
                new Color(0.62f, 0.21f, 0.19f, 1f),
                new Color(0.50f, 0.16f, 0.15f, 1f),
                new Color(0.82f, 0.36f, 0.34f, 1f));

            Texture2D tabInactive = MakeRoundedTex(16, 5,
                new Color(0.16f, 0.145f, 0.135f, 0.9f),
                new Color(0.14f, 0.128f, 0.120f, 0.9f),
                new Color(0.24f, 0.20f, 0.17f, 0.6f));
            Texture2D pillOffTex = MakeRoundedTex(14, 6,
                new Color(0.20f, 0.18f, 0.17f, 1f),
                new Color(0.17f, 0.15f, 0.14f, 1f),
                new Color(0.30f, 0.26f, 0.23f, 0.8f));
            Texture2D trackTex = MakeRoundedTex(12, 3,
                new Color(0.08f, 0.075f, 0.07f, 1f),
                new Color(0.10f, 0.09f, 0.085f, 1f),
                new Color(0.25f, 0.21f, 0.18f, 0.7f));
            Texture2D thumbTex = MakeRoundedTex(14, 6,
                new Color(0.88f, 0.64f, 0.36f, 1f),
                new Color(0.72f, 0.48f, 0.22f, 1f),
                new Color(0.98f, 0.82f, 0.56f, 1f));

            _accentBarTex = MakeSolidTex(new Color(0.72f, 0.44f, 0.18f, 0.95f));
            _crosshairTex = MakeSolidTex(new Color(0.35f, 1f, 0.48f, 0.9f));

            _windowStyle = new GUIStyle(GUI.skin.window);
            ApplyUniformBackground(_windowStyle, _windowBgTex);
            _windowStyle.border = new RectOffset(8, 8, 8, 8);
            _windowStyle.padding = new RectOffset(12, 12, 10, 10);

            _cardStyle = new GUIStyle(GUI.skin.box);
            ApplyUniformBackground(_cardStyle, _cardBgTex);
            _cardStyle.border = new RectOffset(6, 6, 6, 6);
            _cardStyle.padding = new RectOffset(10, 10, 8, 8);
            _cardStyle.margin = new RectOffset(0, 0, 0, 7);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize = 15;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.normal.textColor = new Color(0.97f, 0.91f, 0.82f);
            _titleStyle.padding = new RectOffset(0, 0, 0, 0);

            _versionStyle = new GUIStyle(GUI.skin.label);
            _versionStyle.fontSize = 11;
            _versionStyle.normal.textColor = new Color(0.68f, 0.56f, 0.42f);
            _versionStyle.alignment = TextAnchor.LowerLeft;
            _versionStyle.padding = new RectOffset(2, 0, 3, 0);

            _sectionStyle = new GUIStyle(GUI.skin.label);
            _sectionStyle.fontSize = 11;
            _sectionStyle.fontStyle = FontStyle.Bold;
            _sectionStyle.normal.textColor = new Color(0.84f, 0.66f, 0.45f);
            _sectionStyle.margin = new RectOffset(0, 0, 0, 3);

            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.fontSize = 12;
            _labelStyle.wordWrap = true;
            _labelStyle.normal.textColor = new Color(0.92f, 0.89f, 0.85f);

            _mutedStyle = new GUIStyle(GUI.skin.label);
            _mutedStyle.fontSize = 11;
            _mutedStyle.wordWrap = true;
            _mutedStyle.normal.textColor = new Color(0.64f, 0.59f, 0.54f);

            _valueRightStyle = new GUIStyle(_labelStyle);
            _valueRightStyle.alignment = TextAnchor.MiddleRight;
            _valueRightStyle.fontStyle = FontStyle.Bold;
            _valueRightStyle.normal.textColor = new Color(0.95f, 0.78f, 0.52f);

            _btnStyle = new GUIStyle(GUI.skin.button);
            ApplyButtonBackgrounds(_btnStyle, btnNormal, btnHover, primNormal);
            _btnStyle.border = new RectOffset(5, 5, 5, 5);
            _btnStyle.normal.textColor = new Color(0.95f, 0.93f, 0.90f);
            _btnStyle.hover.textColor = Color.white;
            _btnStyle.active.textColor = Color.white;
            _btnStyle.focused.textColor = Color.white;
            _btnStyle.fontSize = 12;
            _btnStyle.fontStyle = FontStyle.Bold;
            _btnStyle.fixedHeight = 28f;

            _primaryBtnStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_primaryBtnStyle, primNormal, primHover, primNormal);
            _primaryBtnStyle.normal.textColor = Color.white;

            _activeBtnStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_activeBtnStyle, greenNormal, greenHover, greenNormal);
            _activeBtnStyle.normal.textColor = Color.white;

            _dangerBtnStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_dangerBtnStyle, redNormal, redHover, redNormal);
            _dangerBtnStyle.normal.textColor = Color.white;

            _tabStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_tabStyle, tabInactive, btnNormal, btnNormal);
            _tabStyle.normal.textColor = new Color(0.72f, 0.67f, 0.62f);
            _tabStyle.fixedHeight = 26f;

            _tabActiveStyle = new GUIStyle(_primaryBtnStyle);
            _tabActiveStyle.fixedHeight = 26f;

            _closeBtnStyle = new GUIStyle(_btnStyle);
            _closeBtnStyle.fixedHeight = 22f;
            _closeBtnStyle.fixedWidth = 24f;
            _closeBtnStyle.fontSize = 11;
            _closeBtnStyle.padding = new RectOffset(0, 0, 0, 0);

            _pillOnStyle = new GUIStyle(_activeBtnStyle);
            _pillOnStyle.fixedHeight = 22f;
            _pillOnStyle.fixedWidth = 48f;
            _pillOnStyle.fontSize = 11;

            _pillOffStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_pillOffStyle, pillOffTex, btnNormal, btnNormal);
            _pillOffStyle.normal.textColor = new Color(0.68f, 0.64f, 0.60f);
            _pillOffStyle.fixedHeight = 22f;
            _pillOffStyle.fixedWidth = 48f;
            _pillOffStyle.fontSize = 11;

            _sliderTrackStyle = new GUIStyle(GUI.skin.horizontalSlider);
            ApplyUniformBackground(_sliderTrackStyle, trackTex);
            _sliderTrackStyle.border = new RectOffset(3, 3, 3, 3);
            _sliderTrackStyle.fixedHeight = 8f;
            _sliderTrackStyle.margin = new RectOffset(2, 2, 6, 6);

            _sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb);
            ApplyUniformBackground(_sliderThumbStyle, thumbTex);
            _sliderThumbStyle.border = new RectOffset(5, 5, 5, 5);
            _sliderThumbStyle.fixedWidth = 14f;
            _sliderThumbStyle.fixedHeight = 14f;

            _miniBadgeStyle = new GUIStyle(_btnStyle);
            ApplyButtonBackgrounds(_miniBadgeStyle, _windowBgTex, primNormal, primNormal);
            _miniBadgeStyle.normal.textColor = new Color(0.95f, 0.85f, 0.68f);
            _miniBadgeStyle.fontSize = 11;
            _miniBadgeStyle.fixedHeight = 26f;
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

        private Texture2D MakeRoundedTex(int size, int radius, Color topCol, Color botCol, Color borderCol)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                float t = (float)y / (size - 1);
                Color fill = Color.Lerp(botCol, topCol, t);
                for (int x = 0; x < size; x++)
                {
                    float dx = 0f;
                    if (x < r) dx = r - x - 0.5f;
                    else if (x >= size - r) dx = x - (size - r) + 0.5f;

                    float dy = 0f;
                    if (y < r) dy = r - y - 0.5f;
                    else if (y >= size - r) dy = y - (size - r) + 0.5f;

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > r)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist > r - 1.15f || x == 0 || x == size - 1 || y == 0 || y == size - 1)
                    {
                        float aa = Mathf.Clamp01(r - dist + 0.35f);
                        tex.SetPixel(x, y, new Color(borderCol.r, borderCol.g, borderCol.b, borderCol.a * aa));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fill);
                    }
                }
            }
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
                GUI.DrawTexture(new Rect(cx - 3f, cy - 3f, 6f, 6f), _crosshairTex);
            }

            if (!_showWindow)
            {
                if (ModConfig.ShowMiniButtonWhenHidden != null && ModConfig.ShowMiniButtonWhenHidden.Value)
                {
                    if (GUI.Button(new Rect(14f, 14f, 152f, 26f), "GTag Shit Mod  [F8]", _miniBadgeStyle))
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

            // Subtle warm accent strip along top edge
            GUI.DrawTexture(new Rect(12f, 2f, _windowRect.width - 24f, 2f), _accentBarTex);

            // Clean mod-menu header
            GUILayout.BeginHorizontal();
            GUILayout.Label("GTAG SHIT MOD", _titleStyle, GUILayout.ExpandWidth(false));
            GUILayout.Label($"v{Plugin.PluginVersion}", _versionStyle, GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();

            bool modOn = ModConfig.ModEnabled != null && ModConfig.ModEnabled.Value;
            if (GUILayout.Button(modOn ? "ON" : "OFF", modOn ? _pillOnStyle : _pillOffStyle))
            {
                if (ModConfig.ModEnabled != null) ModConfig.ModEnabled.Value = !modOn;
            }
            GUILayout.Space(4f);
            if (GUILayout.Button("X", _closeBtnStyle))
            {
                _showWindow = false;
            }
            GUILayout.EndHorizontal();

            // Compact one-line lobby status
            string statusLine = BuildCompactStatus();
            GUILayout.Label(statusLine, _mutedStyle);
            GUILayout.Space(4f);

            // Clean segmented tabs
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Buckets", _activeTab == 0 ? _tabActiveStyle : _tabStyle)) _activeTab = 0;
            GUILayout.Space(4f);
            if (GUILayout.Button("Settings", _activeTab == 1 ? _tabActiveStyle : _tabStyle)) _activeTab = 1;
            GUILayout.EndHorizontal();

            GUILayout.Space(7f);

            if (_activeTab == 0) DrawBucketsTab();
            else DrawSettingsTab();

            GUILayout.FlexibleSpace();
            GUILayout.Label("F8 hide menu  ·  P / B+Y laser  ·  F9 quick place", _mutedStyle);

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width, 34f));
        }

        private static string BuildCompactStatus()
        {
            bool active = Plugin.IsModActiveNow;
            string dot = active ? "<color=#6BE67D>●</color> Active" : "<color=#E86A6A>●</color> Paused";
            int bCount = BucketManager.Instance != null ? BucketManager.Instance.Buckets.Count : 0;
            string peers = "";
            if (NetworkSync.Instance != null && Plugin.IsSafeModdedLobby)
            {
                int p = NetworkSync.Instance.ConnectedModPeerCount;
                peers = p > 0 ? $"  ·  <color=#8BE6A2>{p} synced</color>" : "  ·  Modded room";
            }
            return $"{dot}  ·  {bCount} bucket{(bCount == 1 ? "" : "s")}{peers}";
        }

        private void DrawBucketsTab()
        {
            BucketManager mgr = BucketManager.Instance;
            PlacementController placer = PlacementController.Instance;
            if (mgr == null) return;

            // Placement Card
            GUILayout.BeginVertical(_cardStyle);
            bool pMode = placer != null && placer.PlacementModeActive;
            if (GUILayout.Button(
                pMode ? "Place Mode (Laser): ON" : "Place Mode (Laser)",
                pMode ? _activeBtnStyle : _primaryBtnStyle,
                GUILayout.Height(32f)))
            {
                if (placer != null) placer.PlacementModeActive = !placer.PlacementModeActive;
            }

            if (pMode)
            {
                GUILayout.Space(2f);
                GUILayout.Label("VR: Trigger+A to place · Left Trigger+X to delete\nPC: F9 place · Q/E rotate · [ ] size", _mutedStyle);
            }

            GUILayout.Space(5f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Place Here", _btnStyle)) mgr.PlaceWhereLooking();
            GUILayout.Space(4f);
            if (GUILayout.Button("Undo", _btnStyle, GUILayout.Width(68f))) mgr.UndoLastBucket();
            GUILayout.Space(4f);
            if (GUILayout.Button("Clear", _dangerBtnStyle, GUILayout.Width(64f))) mgr.ClearAllBuckets();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            ModConfig.DefaultBucketScale.Value = DrawCleanSlider("Bucket Size", ModConfig.DefaultBucketScale.Value, 0.45f, 2.25f, "x");
            GUILayout.EndVertical();

            // Placed Buckets Card
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("YOUR BUCKETS", _sectionStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Save", _btnStyle, GUILayout.Width(54f), GUILayout.Height(21f))) mgr.SaveBuckets();
            GUILayout.Space(3f);
            if (GUILayout.Button("Load", _btnStyle, GUILayout.Width(54f), GUILayout.Height(21f))) mgr.LoadBuckets(clearExisting: true);
            GUILayout.EndHorizontal();

            GUILayout.Space(2f);
            _bucketScroll = GUILayout.BeginScrollView(_bucketScroll, GUILayout.Height(98f));
            if (mgr.Buckets.Count == 0)
            {
                GUILayout.Label("No buckets placed yet.", _mutedStyle);
            }
            else
            {
                for (int i = 0; i < mgr.Buckets.Count; i++)
                {
                    ShitBucket b = mgr.Buckets[i];
                    if (b == null) continue;

                    GUILayout.BeginHorizontal();
                    GUILayout.Label(b.Label, _labelStyle);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Move", _btnStyle, GUILayout.Width(52f), GUILayout.Height(22f)))
                    {
                        mgr.MoveBucketToFront(b);
                    }
                    GUILayout.Space(3f);
                    if (GUILayout.Button("X", _dangerBtnStyle, GUILayout.Width(24f), GUILayout.Height(22f)))
                    {
                        mgr.RemoveBucket(b);
                        GUILayout.EndHorizontal();
                        break;
                    }
                    GUILayout.EndHorizontal();
                    GUILayout.Space(2f);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            // Quick Cleanup Row
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Clean Hands", _btnStyle))
            {
                if (HandStainController.Instance != null) HandStainController.Instance.CleanLocalHandsInstant();
            }
            GUILayout.Space(5f);
            if (GUILayout.Button("Clear All Mess", _dangerBtnStyle))
            {
                SplatEffect.ClearAll();
                SmearStroke.ClearAll();
            }
            GUILayout.EndHorizontal();
        }

        private void DrawSettingsTab()
        {
            _settingsScroll = GUILayout.BeginScrollView(_settingsScroll, GUILayout.Height(298f));

            // Controls & Physics Card
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.Label("CONTROLS & PHYSICS", _sectionStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Grab Button", _labelStyle);
            GUILayout.FlexibleSpace();
            GrabInputMode mode = ModConfig.GrabButton.Value;
            if (GUILayout.Button("Grip", mode == GrabInputMode.Grip ? _primaryBtnStyle : _btnStyle, GUILayout.Width(48f), GUILayout.Height(23f)))
                ModConfig.GrabButton.Value = GrabInputMode.Grip;
            GUILayout.Space(2f);
            if (GUILayout.Button("Trig", mode == GrabInputMode.Trigger ? _primaryBtnStyle : _btnStyle, GUILayout.Width(46f), GUILayout.Height(23f)))
                ModConfig.GrabButton.Value = GrabInputMode.Trigger;
            GUILayout.Space(2f);
            if (GUILayout.Button("Both", mode == GrabInputMode.Either ? _primaryBtnStyle : _btnStyle, GUILayout.Width(48f), GUILayout.Height(23f)))
                ModConfig.GrabButton.Value = GrabInputMode.Either;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            ModConfig.ThrowForceMultiplier.Value = DrawCleanSlider("Throw Power", ModConfig.ThrowForceMultiplier.Value, 0.5f, 2.5f, "x");
            ModConfig.Floppiness.Value = DrawCleanSlider("Floppiness", ModConfig.Floppiness.Value, 0.25f, 2.0f, "x");
            ModConfig.SoundVolume.Value = DrawCleanSlider("Volume", ModConfig.SoundVolume.Value, 0f, 1f, "%", isPercent: true);
            ModConfig.MaxSplats.Value = Mathf.RoundToInt(DrawCleanSlider("Max Mess Limit", ModConfig.MaxSplats.Value, 100f, 2500f, "", isInt: true));
            GUILayout.EndVertical();

            // Options Card
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.Label("OPTIONS", _sectionStyle);
            ModConfig.SyncOverPhoton.Value = DrawToggleRow("Multiplayer Sync", ModConfig.SyncOverPhoton.Value);
            ModConfig.AutoSaveBuckets.Value = DrawToggleRow("Auto-Save Buckets", ModConfig.AutoSaveBuckets.Value);
            ModConfig.StainsStayUntilLicked.Value = DrawToggleRow("Permanent Stains", ModConfig.StainsStayUntilLicked.Value);
            ModConfig.ShowGuiOnStartup.Value = DrawToggleRow("Open Menu On Launch", ModConfig.ShowGuiOnStartup.Value);

            if (Plugin.IsSafeModdedLobby && NetworkSync.Instance != null)
            {
                GUILayout.Space(4f);
                if (GUILayout.Button("Resync Buckets With Room", _btnStyle))
                {
                    NetworkSync.Instance.BroadcastAllMyBuckets();
                }
            }
            GUILayout.EndVertical();

            GUILayout.EndScrollView();
        }

        private bool DrawToggleRow(string label, bool value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(value ? "ON" : "OFF", value ? _pillOnStyle : _pillOffStyle))
            {
                value = !value;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
            return value;
        }

        private float DrawCleanSlider(string label, float value, float min, float max, string unit, bool isPercent = false, bool isInt = false)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle);
            string formatted = isPercent
                ? $"{Mathf.RoundToInt(value * 100f)}%"
                : (isInt ? $"{Mathf.RoundToInt(value)}" : $"{value:F2}{unit}");
            GUILayout.Label(formatted, _valueRightStyle, GUILayout.Width(58f));
            GUILayout.EndHorizontal();

            float next = GUILayout.HorizontalSlider(value, min, max, _sliderTrackStyle, _sliderThumbStyle);
            GUILayout.Space(2f);
            return next;
        }
    }
}
