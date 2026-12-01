using System;
using System.Collections;
using ChemicalSafety.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChemicalSafety.Presentable
{
    /// <summary>
    /// Client design "BACK | NEXT | PAUSE | timer | scenario": one glass control bar fixed at the TOP-CENTRE of the view (it follows the head, so it stays
    /// in the same place when the learner turns, sits or stands; a little above the eye line so no head tilt is needed). The learner can
    /// drag it with the controller ray (hold the trigger on the bar, not on a button); the new place is kept for the session.
    /// Back / Next go to <see cref="ScenarioNav"/>, Pause / Resume to <see cref="SessionClock"/>. Also hosts the milestone flash and the
    /// "time is up" toast (screen centre, with voice-over). The clock itself is <see cref="SessionClock"/>; this only draws and ticks it.
    /// </summary>
    public sealed class SessionHud : MonoBehaviour
    {
        // false = old bar without the read-only scenario chip (BarW and button centres as before).
        private const bool ShowScenarioChip = true;
        // false = DefaultBarOffset.y stays 0.42 (2026-11-20 place). LayoutBarY stays 0.46 either way so cards / MCQs do not move.
        private const bool LowerBarSlightly = true;

        // metres in the view: right, up, forward of the head. Default = top centre, ~24 degrees above (it was 29 and fell outside a normal game view) the eye line (2026-11-17: it used to sit at ~10 degrees
        // and ran through every instruction card / MCQ box / popup, whose top edges reach 17-31 degrees). Quest vertical field of view is about +-48 degrees.
        // 2026-11-20 (client): the bar sits a little lower (0.46 -> 0.42). Every card / box keeps the layout it had with the bar at 0.46 (LayoutBarY),
        // and never follows a bar the learner has dragged.
        private const float LayoutBarY = 0.46f;
        // LowerBarSlightly: 0.39 look-check (revert target 0.42 via false; first lower pass was 0.38).
        private static readonly Vector3 DefaultBarOffset = new Vector3(0f, LowerBarSlightly ? 0.39f : 0.42f, 0.9f);
        // Client 2026-11-30: the bar is a vertical glass bar on the LEFT at eye level (expanded by default, collapses to a slim icon rail).
        // false = exactly the old horizontal top bar. LayoutBarY / BarH / BarScale / DefaultBarOffset.z above stay as they are either way,
        // so BarBottomRatio / SafeBarRatio (card, MCQ and popup clearance) do not change and nothing in a scenario moves.
        private static readonly bool VerticalBar = true; // (static readonly, not const: no "unreachable code" warning for the old branch)
        private const float VBarW = 264f; // expanded width (px at BarScale)
        private const float VRailW = 96f; // collapsed icon rail width
        private const float VPad = 20f, VGap = 8f, VBottom = 18f;
        private const float VHeader = 64f; // height of the header (scenario chip + edge tab)
        private const float VRowH = 60f, VRailRow = 56f, VTabSize = 52f;
        // metres per px of the vertical bar (BarScale stays for the card clearance maths). Client 2026-12-01: buttons and text a little smaller, the bar
        // slimmer (about 10 %: label about 1.57 deg at 0.9 m, bar 0.232 m wide). Old size: 0.00098f.
        private const float VScale = 0.00088f;
        private const float VCollapseSeconds = 0.25f;
        // left edge of the bar, head-relative: right, up (eye level), forward.
        // Client 2026-12-01 (headset): the bar was too far left on the Quest (left edge 39 deg, centre 34 deg, outside the comfortable gaze zone).
        // Now the left edge is 28.6 deg and the right edge about 14 deg left of centre (centre about 21 deg).
        // Height (client 2026-12-01, second headset test): y = 0 is the headset's forward axis, but the relaxed gaze rests about 10 deg below it, so the
        // learner had to lift the eyes; y = -0.10 puts the bar centre about 6 deg below (the bar spans about +4 to -16 deg): a middle height, not all the
        // way down (client: "not right at the bottom, around the middle"). Same place left to right. (-0.16 was too low; -0.19 sits under the question box.)
        // Old places: (-0.74, 0, 0.9) and (-0.49, 0, 0.9).
        private static readonly Vector3 VDefaultOffset = new Vector3(-0.49f, -0.10f, 0.9f);
        // How far the (upright) vertical bar is turned toward the eye: 0 = flat to the view as before (a skewed rectangle at the left edge),
        // 1 = faces the eye fully (as the first, horizontal bar did). 0.7 reads straight without looking pasted on.
        private const float VYawToUser = 0.7f;
        private static bool _expanded = true; // survives a re-created bar (scenario jump) like _barOffset

        private static Vector3 _barOffset = VerticalBar ? VDefaultOffset : DefaultBarOffset; // survives a re-created bar (jump), reset by ResetBarPosition
        private static readonly Vector3 ToastOffset = new Vector3(0f, 0.02f, 1.5f);

        public static SessionHud Instance { get; private set; }

        public event Action TimeUp;

        private const float BaseBarW = 960f;
        // client 2026-11-24: ONE gap between all the bar's elements (the Back -> Next gap), clear space between the glass edge and the first / last
        // element, a narrower scenario chip. false = the old layout (hand-typed centres, chip 300, gap 60).
        private const bool EvenBarGaps = true;
        private const float BarGap = 14f;
        private const float BarPad = 48f;
        private const float ScenarioChipW = EvenBarGaps ? 240f : 300f;
        // Same as the gap between Pause (right 223) and Timer (left 283) in the old layout.
        private const float ChipGap = EvenBarGaps ? BarGap : 60f;
        private const float BarH = 120f;
        private const float BarScale = 0.00085f; // 0.82 m wide at 0.9 m, ~50 degrees (BaseBarW)

        // the even layout: pad + Back 196 + Next 200 + Pause 232 + Timer 172 (+ chip) + the gaps + pad
        private const float EvenCoreW = 196f + 200f + 232f + 172f;
        private static float BarW => EvenBarGaps
            ? BarPad * 2f + EvenCoreW + BarGap * 3f + (ShowScenarioChip ? BarGap + ScenarioChipW : 0f)
            : ShowScenarioChip ? BaseBarW + ScenarioChipW + ChipGap : BaseBarW;
        // Keep the control cluster centred in the wider glass when the chip is on.
        private static float LayoutShiftX => EvenBarGaps ? 0f : ShowScenarioChip ? -(ScenarioChipW + ChipGap) * 0.5f : 0f;

        // x centre of an element: the old hand-typed centre, or (even layout) a running position from the left edge, one BarGap apart
        private static float BarX(float oldCentre, float leftOffset, float w) => EvenBarGaps ? -BarW * 0.5f + BarPad + leftOffset + w * 0.5f : oldCentre;

        private Transform _cam;
        private Transform _timerRoot;
        private Transform _toastRoot;
        private TextMeshProUGUI _time;
        private TextMeshProUGUI _scenario;
        private TextMeshProUGUI _pauseText;
        private Image _pauseIcon;
        private Image _pauseFrame;
        private Image _timerFrame;
        private Sprite _pauseSprite;
        private Sprite _playSprite;
        private TextMeshProUGUI _flash;
        private CanvasGroup _flashGroup;
        private RectTransform _backRt;
        private CanvasGroup _backGroup;
        private CanvasGroup _nextGroup;
        private float _born;
        private int _lastWholeSecond = -1;
        private int _lastScenario = int.MinValue;
        private bool _five, _one;
        private CanvasGroup _timerGroup;
        private CanvasGroup _toastGroup;
        private AudioSource _audio;
        private bool _fired;
        private bool _snapped;
        private bool _visible = true;
        private bool _busy;
        private bool _lastPaused;

        // vertical bar state (all allocated once in BuildVertical, nothing is created while animating)
        private sealed class VItem
        {
            public RectTransform rt;
            public float expW, expH, expX, railW, railH, railX; // size and centre x (from the bar's left edge), expanded and in the rail
            public bool isBack;
            public bool isHeader;
            public RectTransform icon; // slides to the centre in the rail
            public float iconX;
            public CanvasGroup labelGroup; // label fades out in the rail
            public Image fill; // the white hover tile
            public Image iconImg;
            public TextMeshProUGUI label;
        }

        private VItem[] _items;
        private RectTransform _vCanvas;
        private RectTransform _timeRt;
        private RectTransform _tabRt, _chevRt;
        private TextMeshProUGUI _scenarioNum; // collapsed: just the number
        private CanvasGroup _scLabelGroup, _scNumGroup;
        private float _collapse; // 0 = expanded, 1 = icon rail
        private bool _vShowBack = true;
        private bool _vertical;
        private System.Collections.Generic.Dictionary<Material, Material> _onTop; // shared always-on-top materials (destroyed in OnDestroy)

        public static SessionHud Create(Transform cam)
        {
            if (Instance != null)
                Destroy(Instance.gameObject);
            var go = new GameObject("SessionHud");
            var hud = go.AddComponent<SessionHud>();
            hud._cam = cam;
            Instance = hud;
            hud.Build();
            return hud;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                SessionClock.SetPaused(false); // never leave the simulation frozen behind (scene reload, jump, back to home)
            }

            if (_onTop != null)
            {
                foreach (var m in _onTop.Values)
                    if (m != null)
                        Destroy(m);
                _onTop.Clear();
            }
        }

        /// <summary>Puts the bar back to the default top-centre place.</summary>
        public static void ResetBarPosition()
        {
            _barOffset = VerticalBar ? VDefaultOffset : DefaultBarOffset;
            _expanded = true;
        }

        /// <summary>Height of the bar's lower edge above the eye line per metre of distance (a box at distance d must keep its top below d * this).</summary>
        public static float BarBottomRatio => (LayoutBarY - BarH * BarScale * 0.5f) / DefaultBarOffset.z;

        /// <summary>Same, but the bar is head-locked: it sinks when the learner looks down. 8 degrees of looking down are allowed for, so a box placed below this stays under the bar for a normal glance at the drums / table.</summary>
        public static float SafeBarRatio => Mathf.Tan(Mathf.Atan(BarBottomRatio) - 8f * Mathf.Deg2Rad);

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_timerGroup != null)
            {
                _timerGroup.alpha = visible ? 1f : 0f;
                _timerGroup.blocksRaycasts = visible;
            }
        }

        /// <summary>True while a scenario jump is running: Back / Next ignore presses (no double jump).</summary>
        public void SetBusy(bool busy) => _busy = busy;

        private static Sprite _playCache;

        internal static Sprite PlaySprite()
        {
            if (_playCache != null)
                return _playCache; // one texture for the whole run (it used to be created again for every bar / scenario jump)
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var fx = (x + 0.5f) / n;
                var fy = (y + 0.5f) / n;
                var inside = fx <= 1f - Mathf.Abs(fy - 0.5f) * 2f;
                tex.SetPixel(x, y, inside ? Color.white : new Color(1f, 1f, 1f, 0f));
            }

            tex.Apply();
            _playCache = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _playCache;
        }

        // one button of the bar: the client's frame, the icon on one side and the label in the rest, all inset from the frame edge
        private RectTransform MakeButton(RectTransform host, string name, float x, float w, Sprite icon, bool iconLeft, string label,
            UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI text, out Image iconImg, out Image frame)
        {
            const float h = 74f;
            var rt = PresentableUi.Centered(name, host, new Vector2(x, 0f), new Vector2(w, h));
            frame = PresentableUi.Img(rt, HudArt.Get(name == "Pause" ? "Ui/Hud/04_pause_button_frame" : name == "Back" ? "Ui/Hud/02_back_button_frame"
                : "Ui/Hud/03_next_button_frame"), new Color(1f, 1f, 1f, 0.92f), raycast: true);
            const float pad = 26f; // inside the frame's own border
            const float iconSize = 34f;
            var iconX = iconLeft ? -w * 0.5f + pad + iconSize * 0.5f : w * 0.5f - pad - iconSize * 0.5f;
            var iconRt = PresentableUi.Centered("Icon", rt, new Vector2(iconX, 0f), new Vector2(iconSize, iconSize));
            iconImg = PresentableUi.Img(iconRt, icon, new Color(0.9f, 0.98f, 1f, 1f), preserveAspect: true);
            // label fills the space beside the icon with a margin on both sides
            var labelW = w - pad * 2f - iconSize - 14f;
            var labelX = iconLeft ? (iconSize + 14f) * 0.5f : -(iconSize + 14f) * 0.5f;
            var labelRt = PresentableUi.Centered("Label", rt, new Vector2(labelX, 1f), new Vector2(labelW, 46f));
            text = PresentableUi.Text(labelRt, label, 34f, Color.white, TextAlignmentOptions.Center, true);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMax = 34f;
            text.fontSizeMin = 18f;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.None;
            var lift = rt.gameObject.AddComponent<HoverLift>();
            lift.Init(rt);
            button.onClick.AddListener(lift.Press);
            button.onClick.AddListener(onClick);
            return rt;
        }

        private void Build()
        {
            var sx = LayoutShiftX;
            var tr = new GameObject("Bar");
            tr.transform.SetParent(transform, false);
            _timerRoot = tr.transform;
            Canvas canvas;
            RectTransform host;
            if (VerticalBar)
            {
                canvas = BuildVertical(out host);
            }
            else
            {
            canvas = PresentableUi.WorldCanvas("BarCanvas", _timerRoot, new Vector2(BarW, BarH), BarScale, true, 30);
            _timerGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            FingerPokeSystem.RefreshGroup(canvas);
            host = (RectTransform)canvas.transform;

            // glass base: the client's panel, see-through so the room stays visible behind it
            PresentableUi.Img(PresentableUi.Rect("Glass", host, Vector2.zero, Vector2.one), HudArt.Get("Ui/Hud/01_blank_popup_panel"),
                new Color(1f, 1f, 1f, 0.55f), raycast: true);

            // buttons, left to right as in the design (centres measured from the bar centre)
            _backRt = MakeButton(host, "Back", BarX(-362f + sx, 0f, 196f), 196f, HudArt.Get("Ui/Hud/06_back_chevrons_icon"), true, Loc.T("GENERAL", "BarBack"),
                () => { if (!_busy && _visible) ScenarioNav.RequestPrevious(); }, out _, out _, out _);
            _backGroup = _backRt.gameObject.AddComponent<CanvasGroup>();
            var nextRt = MakeButton(host, "Next", BarX(-150f + sx, 196f + BarGap, 200f), 200f, HudArt.Get("Ui/Hud/07_next_chevrons_icon"), false, Loc.T("GENERAL", "BarNext"),
                () => { if (!_busy && _visible) ScenarioNav.RequestNext(); }, out _, out _, out _);
            _nextGroup = nextRt.gameObject.AddComponent<CanvasGroup>();
            _pauseSprite = HudArt.Get("Ui/Hud/08_pause_icon");
            _playSprite = PlaySprite();
            MakeButton(host, "Pause", BarX(107f + sx, 196f + 200f + BarGap * 2f, 232f), 232f, _pauseSprite, false, Loc.T("GENERAL", "BarPause"), TogglePause, out _pauseText, out _pauseIcon, out _pauseFrame);

            // timer
            var timerX = BarX(369f + sx, 196f + 200f + 232f + BarGap * 3f, 172f);
            var timerRt = PresentableUi.Centered("Timer", host, new Vector2(timerX, 0f), new Vector2(172f, 74f));
            _timerFrame = PresentableUi.Img(timerRt, HudArt.Get("Ui/Hud/05_timer_display_frame"), new Color(1f, 1f, 1f, 0.95f));
            var clockRt = PresentableUi.Centered("Time", timerRt, new Vector2(0f, 1f), new Vector2(124f, 50f));
            _time = PresentableUi.Text(clockRt, SessionClock.Format(SessionClock.LimitSeconds), 52f, Color.white, TextAlignmentOptions.Center, true);
            _time.textWrappingMode = TextWrappingModes.NoWrap;
            _time.enableAutoSizing = true;
            _time.fontSizeMax = 52f;
            _time.fontSizeMin = 28f;

            // read-only scenario chip: same gap after the timer as Pause→Timer (ChipGap), same frame / bold look as the clock
            if (ShowScenarioChip)
            {
                var scenarioX = timerX + 172f * 0.5f + ChipGap + ScenarioChipW * 0.5f;
                var scenarioRt = PresentableUi.Centered("Scenario", host, new Vector2(scenarioX, 0f), new Vector2(ScenarioChipW, 74f));
                PresentableUi.Img(scenarioRt, HudArt.Get("Ui/Hud/05_timer_display_frame"), new Color(1f, 1f, 1f, 0.95f));
                var labelRt = PresentableUi.Centered("Label", scenarioRt, new Vector2(0f, 1f), new Vector2(ScenarioChipW - 36f, 50f));
                _scenario = PresentableUi.Text(labelRt, FormatScenario(ScenarioNav.Current), 40f, Color.white, TextAlignmentOptions.Center, true);
                _scenario.textWrappingMode = TextWrappingModes.NoWrap;
                _scenario.enableAutoSizing = true;
                _scenario.fontSizeMax = 40f;
                _scenario.fontSizeMin = 22f;
                _lastScenario = ScenarioNav.Current;
            }
            } // old horizontal bar

            // milestone flash below the bar ("5 MINUTES LEFT")
            var fl = PresentableUi.Centered("Flash", host, new Vector2(0f, -96f), new Vector2(700f, 60f));
            if (_vertical)
            {
                // vertical bar: the flash sits to the right of the bar's top edge, left aligned
                fl.anchorMin = fl.anchorMax = new Vector2(1f, 1f);
                fl.pivot = new Vector2(0f, 0.5f);
                fl.anchoredPosition = new Vector2(30f, -40f);
            }

            _flashGroup = fl.gameObject.AddComponent<CanvasGroup>();
            _flashGroup.alpha = 0f;
            _flash = PresentableUi.Text(fl, " ", 40f, new Color(1f, 0.85f, 0.3f, 1f), _vertical ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, true);
            _flash.textWrappingMode = TextWrappingModes.NoWrap;
            // client 2026-11-19: the bar text was hidden behind the fume hood's top edge when the learner stood at the hood (TextMeshPro text is depth tested):
            // the same Times New Roman with the overlay shader is drawn on top of everything; only the bar uses it
            var hudFont = Resources.Load<TMP_FontAsset>("Fonts/TimesNewRoman HudOverlay SDF");
            if (hudFont != null)
                foreach (var tmp in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
                    tmp.font = hudFont;
            if (_vertical)
                AlwaysOnTopShared(canvas);
            else
                PresentableUi.AlwaysOnTop(canvas);

            // drag the whole bar with the ray (a press on a button still clicks it)
            var drag = DraggablePanel.Attach(this);
            drag.OnHeadOffset = o =>
            {
                _barOffset = _vertical
                    ? new Vector3(Mathf.Clamp(o.x, -0.9f, 0.4f), Mathf.Clamp(o.y, -0.45f, 0.45f), Mathf.Clamp(o.z, 0.6f, 1.4f))
                    : new Vector3(Mathf.Clamp(o.x, -0.7f, 0.7f), Mathf.Clamp(o.y, -0.45f, 0.9f), Mathf.Clamp(o.z, 0.6f, 1.4f));
            };
            _born = Time.unscaledTime;

            // ---- toast: 1000 x 280 px
            var to = new GameObject("Toast");
            to.transform.SetParent(transform, false);
            _toastRoot = to.transform;
            var tc = PresentableUi.WorldCanvas("ToastCanvas", _toastRoot, new Vector2(1000f, 280f), 0.0015f, false, 40);
            _toastGroup = tc.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            var th = (RectTransform)tc.transform;
            PresentableUi.Img(PresentableUi.Rect("Plate", th, Vector2.zero, Vector2.one), null, new Color(0.03f, 0.05f, 0.1f, 0.88f));
            PresentableUi.Img(PresentableUi.Rect("Line", th, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 8f)), null,
                new Color(1f, 0.55f, 0.15f, 1f));
            PresentableUi.Text("Title", th, new Vector2(0.03f, 0.45f), new Vector2(0.97f, 0.97f), Loc.T("GENERAL", "TimeUpTitle"), 110f,
                new Color(1f, 0.6f, 0.15f, 1f), TextAlignmentOptions.Center, true);
            PresentableUi.Text("Sub", th, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.45f), Loc.T("GENERAL", "TimeUpSub"), 46f,
                Color.white, TextAlignmentOptions.Center, false);
            if (_vertical)
                AlwaysOnTopShared(tc);
            else
                PresentableUi.AlwaysOnTop(tc);
            _toastRoot.gameObject.SetActive(false);

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 0f;
        }

        // ------------------------------------------------------------------ vertical bar (client 2026-11-30)
        // Look: a slim frosted-glass capsule on the left (translucent tint, soft white edge, no heavy effects), flat rows, a white tile under the row the
        // ray points at, and a round tab on the bar's right edge that expands / collapses it. All shapes use the shared 9-sliced capsule sprite.

        // the glass colour the client picked (light cyan-blue, see-through): cyan edge + dark navy veil over the room
        private static readonly Color GlassEdge = new Color(0.35f, 0.8f, 1f, 0.45f);
        private static readonly Color GlassFill = new Color(0.03f, 0.08f, 0.13f, 0.42f);
        private static readonly Color RowInfo = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color RowHot = new Color(1f, 1f, 1f, 0.30f); // see-through even when hovered, the text stays white
        private static readonly Color RowRest = new Color(1f, 1f, 1f, 0f); // buttons at rest: soft glass fill + outline (info tiles are fill only)
        private static readonly Color RowEdge = new Color(0.8f, 0.94f, 1f, 0.2f); // the whole pill is this thin veil, so the room shows through
        private static readonly Color InkLight = new Color(1f, 1f, 1f, 1f);
        private static readonly Color InkDark = new Color(0.06f, 0.12f, 0.22f, 1f);
        private static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

        private static void PinTopLeft(RectTransform rt, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
        }

        private Canvas BuildVertical(out RectTransform host)
        {
            _vertical = true;
            _collapse = _expanded ? 0f : 1f;
            var canvas = PresentableUi.WorldCanvas("BarCanvas", _timerRoot, new Vector2(VBarW, 360f), VScale, true, 30);
            _timerGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            FingerPokeSystem.RefreshGroup(canvas);
            host = (RectTransform)canvas.transform;
            _vCanvas = host;
            host.pivot = new Vector2(0f, 0.5f); // the left edge is the anchor: it stays put while the bar widens / narrows
            host.anchoredPosition = Vector2.zero;

            var capsule = HudArt.Pill();
            PresentableUi.Img(PresentableUi.Rect("GlassEdge", host, Vector2.zero, Vector2.one), capsule, GlassEdge, sliced: true);
            PresentableUi.Img(PresentableUi.Rect("Glass", host, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f)), capsule, GlassFill,
                sliced: true, raycast: true);

            const float rowW = VBarW - VPad * 2f; // 224
            const float cxExp = VBarW * 0.5f;
            const float cxRail = VRailW * 0.5f;
            _items = new VItem[6];

            // 0: header = the scenario ("Scenario: 3" expanded, just "3" in the rail); the edge tab sits to its right
            const float chipW = VBarW - VPad - 36f; // leaves room for the tab (it covers the last 26 px inside the bar)
            var chipRt = PresentableUi.Centered("Scenario", host, Vector2.zero, new Vector2(chipW, 52f));
            PinTopLeft(chipRt, new Vector2(chipW, 52f));
            PresentableUi.Img(chipRt, capsule, RowInfo, sliced: true);
            var scLabel = PresentableUi.Centered("Label", chipRt, Vector2.zero, new Vector2(chipW - 24f, 44f));
            _scenario = PresentableUi.Text(scLabel, FormatScenario(ScenarioNav.Current), 38f, Color.white, TextAlignmentOptions.Center, true);
            _scenario.textWrappingMode = TextWrappingModes.NoWrap;
            _scenario.enableAutoSizing = true;
            _scenario.fontSizeMax = 38f;
            _scenario.fontSizeMin = 20f;
            _scLabelGroup = scLabel.gameObject.AddComponent<CanvasGroup>();
            var scNum = PresentableUi.Centered("Number", chipRt, Vector2.zero, new Vector2(44f, 44f));
            _scenarioNum = PresentableUi.Text(scNum, ScenarioNav.Current.ToString(), 34f, Color.white, TextAlignmentOptions.Center, true);
            _scenarioNum.textWrappingMode = TextWrappingModes.NoWrap;
            _scenarioNum.enableAutoSizing = true;
            _scenarioNum.fontSizeMax = 34f;
            _scenarioNum.fontSizeMin = 18f;
            _scNumGroup = scNum.gameObject.AddComponent<CanvasGroup>();
            _scNumGroup.alpha = 0f;
            _lastScenario = ScenarioNav.Current;
            _items[0] = new VItem { rt = chipRt, expW = chipW, expH = 52f, expX = VPad + chipW * 0.5f, railW = 44f, railH = 44f, railX = cxRail, isHeader = true };

            // 1: timer (a flat tile; Update tints it amber / red when time runs short)
            var tRt = PresentableUi.Centered("Timer", host, Vector2.zero, new Vector2(rowW, 56f));
            PinTopLeft(tRt, new Vector2(rowW, 56f));
            _timerFrame = PresentableUi.Img(tRt, capsule, RowInfo, sliced: true);
            _timeRt = PresentableUi.Centered("Time", tRt, Vector2.zero, new Vector2(130f, 44f));
            _time = PresentableUi.Text(_timeRt, SessionClock.Format(SessionClock.LimitSeconds), 46f, Color.white, TextAlignmentOptions.Center, true);
            _time.textWrappingMode = TextWrappingModes.NoWrap;
            _time.enableAutoSizing = true;
            _time.fontSizeMax = 46f;
            _time.fontSizeMin = 12f;
            _items[1] = new VItem { rt = tRt, expW = rowW, expH = 56f, expX = cxExp, railW = VRailRow, railH = 40f, railX = cxRail };

            // 2: thin divider between the information and the actions
            var dRt = PresentableUi.Centered("Divider", host, Vector2.zero, new Vector2(rowW, 2f));
            PinTopLeft(dRt, new Vector2(rowW, 2f));
            PresentableUi.Img(dRt, null, new Color(1f, 1f, 1f, 0.22f));
            _items[2] = new VItem { rt = dRt, expW = rowW, expH = 2f, expX = cxExp, railW = 36f, railH = 2f, railX = cxRail };

            // 3..5: Back / Next / Pause: icon + label, a white tile under the hovered row; icon only in the rail
            _backRt = AddRow(host, "Back", HudArt.Get("Ui/Hud/06_back_chevrons_icon"), Loc.T("GENERAL", "BarBack"),
                () => { if (!_busy && _visible) ScenarioNav.RequestPrevious(); }, 3, true, out _, out _);
            _backGroup = _backRt.gameObject.AddComponent<CanvasGroup>();
            var nextRt = AddRow(host, "Next", HudArt.Get("Ui/Hud/07_next_chevrons_icon"), Loc.T("GENERAL", "BarNext"),
                () => { if (!_busy && _visible) ScenarioNav.RequestNext(); }, 4, false, out _, out _);
            _nextGroup = nextRt.gameObject.AddComponent<CanvasGroup>();
            _pauseSprite = HudArt.Get("Ui/Hud/08_pause_icon");
            _playSprite = PlaySprite();
            AddRow(host, "Pause", _pauseSprite, Loc.T("GENERAL", "BarPause"), TogglePause, 5, false, out _pauseText, out _pauseIcon);

            // edge tab: a round white button on the bar's right edge (like a sidebar's "<" / ">" handle), flips with the state
            var tabRt = PresentableUi.Rect("EdgeTab", host, new Vector2(0f, 1f), new Vector2(0f, 1f));
            tabRt.pivot = new Vector2(0.5f, 0.5f);
            tabRt.sizeDelta = new Vector2(VTabSize, VTabSize);
            _tabRt = tabRt;
            // transparent glass like the rows (not white): outline + soft fill
            var tabImg = PresentableUi.Img(tabRt, capsule, RowEdge, sliced: true, raycast: true);
            PresentableUi.Img(PresentableUi.Rect("Fill", tabRt, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f)), capsule, RowRest, sliced: true);
            _chevRt = PresentableUi.Centered("Chevron", tabRt, Vector2.zero, new Vector2(24f, 24f));
            for (var s = -1; s <= 1; s += 2)
            {
                var arm = PresentableUi.Centered(s < 0 ? "ArmUp" : "ArmDown", _chevRt, new Vector2(1.5f, -s * 4.5f), new Vector2(15f, 4f));
                arm.localRotation = Quaternion.Euler(0f, 0f, s * 40f);
                PresentableUi.Img(arm, capsule, InkLight);
            }

            var tabBtn = tabRt.gameObject.AddComponent<Button>();
            tabBtn.targetGraphic = tabImg;
            tabBtn.transition = Selectable.Transition.None;
            var tabLift = tabRt.gameObject.AddComponent<HoverLift>();
            tabLift.Init(tabRt);
            tabBtn.onClick.AddListener(tabLift.Press);
            tabBtn.onClick.AddListener(ToggleExpanded);

            _vShowBack = ScenarioNav.CanPrevious;
            _backRt.gameObject.SetActive(_vShowBack);
            Relayout();
            return canvas;
        }

        private RectTransform AddRow(RectTransform host, string name, Sprite icon, string label, UnityEngine.Events.UnityAction onClick, int slot, bool isBack,
            out TextMeshProUGUI text, out Image iconImg)
        {
            const float rowW = VBarW - VPad * 2f;
            const float iconSize = 30f;
            const float iconPad = 20f;
            var rt = PresentableUi.Centered(name, host, Vector2.zero, new Vector2(rowW, VRowH));
            PinTopLeft(rt, new Vector2(rowW, VRowH));
            // a real button look so it reads as clickable: a thin glass outline + a soft fill at rest, the fill turns white under the ray / finger
            var edge = PresentableUi.Img(rt, HudArt.Pill(), RowEdge, sliced: true, raycast: true);
            var fill = PresentableUi.Img(PresentableUi.Rect("Fill", rt, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f)), HudArt.Pill(),
                RowRest, sliced: true);
            var iconX = -rowW * 0.5f + iconPad + iconSize * 0.5f;
            var iconRt = PresentableUi.Centered("Icon", rt, new Vector2(iconX, 0f), new Vector2(iconSize, iconSize));
            iconImg = PresentableUi.Img(iconRt, icon, InkLight, preserveAspect: true);
            var labelLeft = iconPad + iconSize + 12f;
            var labelW = rowW - labelLeft - 14f;
            var labelRt = PresentableUi.Centered("Label", rt, new Vector2(-rowW * 0.5f + labelLeft + labelW * 0.5f, 1f), new Vector2(labelW, 44f));
            // ONE size for every row label: PREVIOUS (the longest word) just fits at 28, so Next / Pause / Resume use the same 28 and nothing differs
            text = PresentableUi.Text(labelRt, label, 28f, Color.white, TextAlignmentOptions.MidlineLeft, true);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMax = 28f;
            text.fontSizeMin = 18f;

            var item = new VItem
            {
                rt = rt, expW = rowW, expH = VRowH, expX = VBarW * 0.5f, railW = VRailRow, railH = VRailRow, railX = VRailW * 0.5f, isBack = isBack,
                icon = iconRt, iconX = iconX, labelGroup = labelRt.gameObject.AddComponent<CanvasGroup>(), fill = fill, iconImg = iconImg, label = text
            };
            _items[slot] = item;

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = edge;
            button.transition = Selectable.Transition.None;
            var lift = rt.gameObject.AddComponent<HoverLift>();
            lift.Init(rt);
            button.onClick.AddListener(lift.Press);
            button.onClick.AddListener(onClick);
            lift.HoverChanged += on => SetRowHot(item, on); // lives and dies with the row (same object tree): nothing to unsubscribe
            return rt;
        }

        // the row under the ray / finger: white tile, dark text (like the highlighted item of a modern sidebar); the icons are blue neon outlines
        // that read well on both the glass and the white tile, so they keep their own colours
        private static void SetRowHot(VItem it, bool hot)
        {
            it.fill.color = hot ? RowHot : RowRest;
            it.label.color = InkLight;
        }

        private void ToggleExpanded()
        {
            _expanded = !_expanded;
            PresentableFx.Play(PresentableFx.Tick, 0.8f);
        }

        // Lays the bar out for the current collapse amount and Back visibility. Called only while the bar is animating or when Back appears /
        // disappears, never every frame. Allocation free (fixed arrays, no LINQ). Positions are measured from the bar's top-left corner.
        private void Relayout()
        {
            if (_items == null || _vCanvas == null)
                return;
            var e = _collapse * _collapse * (3f - 2f * _collapse);
            var w = Mathf.Lerp(VBarW, VRailW, e);
            var labelFade = Mathf.Clamp01(1f - e * 2.2f); // the text is gone before the bar gets narrow
            var numFade = Mathf.Clamp01((e - 0.45f) * 2.2f);

            // header (scenario chip)
            var hd = _items[0];
            hd.rt.sizeDelta = new Vector2(Mathf.Lerp(hd.expW, hd.railW, e), Mathf.Lerp(hd.expH, hd.railH, e));
            hd.rt.anchoredPosition = new Vector2(Mathf.Lerp(hd.expX, hd.railX, e), -VHeader * 0.5f);
            _scLabelGroup.alpha = labelFade;
            _scNumGroup.alpha = numFade;

            // the stack under it
            var y = VHeader + VGap;
            for (var i = 1; i < _items.Length; i++)
            {
                var it = _items[i];
                if (it.isBack && !_vShowBack)
                    continue;
                var h = Mathf.Lerp(it.expH, it.railH, e);
                it.rt.sizeDelta = new Vector2(Mathf.Lerp(it.expW, it.railW, e), h);
                it.rt.anchoredPosition = new Vector2(Mathf.Lerp(it.expX, it.railX, e), -(y + h * 0.5f));
                y += h + VGap;
                if (it.labelGroup != null)
                    it.labelGroup.alpha = labelFade;
                if (it.icon != null)
                    it.icon.anchoredPosition = new Vector2(Mathf.Lerp(it.iconX, 0f, e), it.icon.anchoredPosition.y);
            }

            _vCanvas.sizeDelta = new Vector2(w, y - VGap + VBottom);
            _timeRt.sizeDelta = new Vector2(Mathf.Lerp(130f, 50f, e), Mathf.Lerp(44f, 26f, e));
            _time.fontSizeMax = Mathf.Lerp(46f, 24f, e);

            // edge tab: on the right edge at header height; the chevron flips (collapse "<" -> expand ">")
            _tabRt.anchoredPosition = new Vector2(w, -VHeader * 0.5f);
            _chevRt.localScale = new Vector3(Mathf.Lerp(-1f, 1f, e), 1f, 1f);
        }

        // Same effect as PresentableUi.AlwaysOnTop (never hidden behind a prop) with ONE material per source material instead of a new material per
        // graphic: far fewer materials and draw calls, and everything is destroyed with the bar (OnDestroy), so nothing is left behind when it is re-created.
        private void AlwaysOnTopShared(Canvas canvas)
        {
            foreach (var g in canvas.GetComponentsInChildren<Graphic>(true))
            {
                if (g is TMP_Text tmp)
                    tmp.fontSharedMaterial = OnTopOf(tmp.fontSharedMaterial);
                else
                    g.material = OnTopOf(g.defaultMaterial);
            }
        }

        private Material OnTopOf(Material source)
        {
            if (_onTop == null)
                _onTop = new System.Collections.Generic.Dictionary<Material, Material>(4);
            if (!_onTop.TryGetValue(source, out var m))
            {
                m = new Material(source);
                m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
                _onTop[source] = m;
            }

            return m;
        }

        private static string FormatScenario(int n) => string.Format(Loc.T("GENERAL", "BarScenario"), n);

        private void RefreshScenarioLabel()
        {
            if (_scenario == null)
                return;
            var n = ScenarioNav.Current;
            if (n == _lastScenario)
                return;
            _lastScenario = n;
            _scenario.text = FormatScenario(n);
            if (_scenarioNum != null)
                _scenarioNum.text = n.ToString();
        }

        private void TogglePause()
        {
            SessionClock.SetPaused(!SessionClock.Paused);
            PresentableFx.Play(PresentableFx.Tick, 0.8f);
        }

        private void Update()
        {
            SessionClock.Tick(Time.unscaledDeltaTime);
            if (_time != null)
            {
                var remaining = SessionClock.Remaining;
                var paused = SessionClock.Paused;
                _time.text = SessionClock.Format(remaining);
                RefreshScenarioLabel();

                var calm = Color.white;
                var warn = new Color(1f, 0.82f, 0.4f, 1f);
                var danger = new Color(1f, 0.45f, 0.4f, 1f);
                var col = remaining <= 60f ? danger : remaining <= 300f ? warn : calm;
                var pulse = 0f;
                var whole = Mathf.CeilToInt(remaining);
                if (!paused && remaining <= 60f)
                    pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (remaining <= 10f ? 9f : 4f));
                if (!paused && remaining <= 10f && whole != _lastWholeSecond && whole > 0)
                    PresentableFx.Play(PresentableFx.Tick, 0.6f);
                _lastWholeSecond = whole;

                if (paused)
                    col = warn;
                var blink = !paused || Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.8f;
                _time.color = new Color(col.r, col.g, col.b, blink ? 1f : 0.35f);
                // timer frame tint: calm = the blue of the design, then amber / red when time runs short
                var tint = (remaining <= 300f || paused ? 0.55f : 0f) + 0.3f * pulse;
                if (_vertical)
                {
                    // flat glass tile: clear white veil when calm, amber / red when time runs short
                    var k = Mathf.Clamp01(tint);
                    _timerFrame.color = new Color(Mathf.Lerp(1f, col.r, k), Mathf.Lerp(1f, col.g * 0.8f, k), Mathf.Lerp(1f, col.b * 0.7f, k), Mathf.Lerp(0.13f, 0.5f, k));
                }
                else
                    _timerFrame.color = Color.Lerp(new Color(1f, 1f, 1f, 0.95f), new Color(col.r, col.g * 0.8f, col.b * 0.7f, 1f), tint);

                if (paused != _lastPaused)
                {
                    _lastPaused = paused;
                    _pauseText.text = Loc.T("GENERAL", paused ? "BarResume" : "BarPause");
                    _pauseIcon.sprite = paused ? _playSprite : _pauseSprite;
                }

                // Back: not there at the first scenario (client); Back / Next dim while a jump runs or at the limits
                var showPrev = ScenarioNav.CanPrevious;
                if (_backRt.gameObject.activeSelf != showPrev)
                    _backRt.gameObject.SetActive(showPrev);
                if (_vertical && showPrev != _vShowBack)
                {
                    _vShowBack = showPrev;
                    Relayout(); // the stack closes the gap / opens the slot for Back
                }
                _backGroup.alpha = ScenarioNav.CanPrevious && !_busy ? 1f : 0.4f;
                _nextGroup.alpha = ScenarioNav.CanNext && !_busy ? 1f : 0.4f;

                // entrance: grow in with a small overshoot, then a gentle pulse only when the time is short
                var age = Time.unscaledTime - _born;
                var sc = age < 0.7f ? PresentableFx.EaseOutBack(Mathf.Clamp01(age / 0.7f)) : 1f;
                _timerRoot.localScale = Vector3.one * sc;

                if (!_five && remaining <= 300f && remaining > 290f)
                {
                    _five = true;
                    StartCoroutine(FlashRoutine(Loc.T("GENERAL", "TimerFive")));
                }

                if (!_one && remaining <= 60f && remaining > 50f)
                {
                    _one = true;
                    StartCoroutine(FlashRoutine(Loc.T("GENERAL", "TimerOne")));
                }
            }

            if (SessionClock.Expired && !_fired)
            {
                _fired = true;
                TimeUp?.Invoke();
            }
        }

        private IEnumerator FlashRoutine(string text)
        {
            _flash.text = text;
            PresentableFx.Play(PresentableFx.Whoosh, 0.6f);
            var t = 0f;
            while (t < 3.2f)
            {
                t += Time.unscaledDeltaTime;
                _flashGroup.alpha = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((3.2f - t) / 0.5f);
                yield return null;
            }

            _flashGroup.alpha = 0f;
        }

        private void LateUpdate()
        {
            if (_vertical)
            {
                var target = _expanded ? 0f : 1f;
                if (_collapse != target)
                {
                    _collapse = Mathf.MoveTowards(_collapse, target, Time.unscaledDeltaTime / VCollapseSeconds);
                    Relayout();
                }
            }

            if (_cam == null)
                return;
            // fixed in the view: the whole offset rotates with the head, with a short smoothing so it does not jitter
            var k = _snapped ? 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime) : 1f;
            Place(_timerRoot, _barOffset, k, _vertical); // the vertical bar is turned VYawToUser toward the eye (flat to the view before), the old bar faced the head
            if (_toastRoot.gameObject.activeSelf)
                Place(_toastRoot, ToastOffset, k);
            _snapped = true;
        }

        /// <summary>
        /// World height the vertical bar's lower edge must not go below (the director sets it while a seated learner stands close to a table, Scenario 9: the
        /// head-locked bar hung behind the table top there). float.NegativeInfinity (the default) = no limit, the bar is placed as before.
        /// </summary>
        public static float MinBarBottomWorldY = float.NegativeInfinity;

        private readonly Vector3[] _corners = new Vector3[4];

        private void Place(Transform t, Vector3 offset, float k, bool squareToView = false)
        {
            var pos = _cam.position + _cam.rotation * offset;
            // squareToView (the vertical bar): the head's orientation turned VYawToUser of the way toward the eye, upright (VYawToUser 0 = the old flat look)
            var facing = Quaternion.LookRotation(pos - _cam.position, _cam.up);
            var rot = squareToView ? Quaternion.Slerp(_cam.rotation, facing, VYawToUser) : facing;
            t.SetPositionAndRotation(Vector3.Lerp(t.position, pos, k), Quaternion.Slerp(t.rotation, rot, k));
            if (squareToView && t == _timerRoot && _vCanvas != null && MinBarBottomWorldY > float.NegativeInfinity)
            {
                _vCanvas.GetWorldCorners(_corners); // 0 = bottom-left, 3 = bottom-right
                var bottom = Mathf.Min(_corners[0].y, _corners[3].y);
                if (bottom < MinBarBottomWorldY)
                    t.position += Vector3.up * (MinBarBottomWorldY - bottom);
            }
        }

        /// <summary>"Time is up" toast at the centre of the view with the voice-over; returns when it has faded out.</summary>
        public IEnumerator Toast(float holdSeconds)
        {
            _toastRoot.gameObject.SetActive(true);
            Place(_toastRoot, ToastOffset, 1f);
            var clip = Resources.Load<AudioClip>("VoSession/timeup_" + Loc.Suffix());
            var len = 0f;
            if (clip != null)
            {
                _audio.PlayOneShot(clip);
                len = clip.length;
            }
            else
                Debug.LogWarning("[SessionHud] no time-up voice-over clip");

            PresentableFx.Play(PresentableFx.Whoosh, 0.7f);
            var t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                var e = Mathf.Clamp01(t / 0.4f);
                _toastGroup.alpha = e;
                _toastRoot.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(Mathf.Max(holdSeconds, len + 0.4f));
            t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                _toastGroup.alpha = 1f - Mathf.Clamp01(t / 0.5f);
                yield return null;
            }

            _toastRoot.gameObject.SetActive(false);
        }
    }
}
