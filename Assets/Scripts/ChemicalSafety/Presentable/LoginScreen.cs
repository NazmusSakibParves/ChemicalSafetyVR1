using System;
using System.Collections;
using System.Collections.Generic;
using ChemicalSafety.Localization;
using ChemicalSafety.Results;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ChemicalSafety.Presentable
{
    /// <summary>
    /// First screen of the game: name, e-mail or phone, language toggle, START. Built at run time from the sprites in
    /// Resources/Login (Tools/generate_login_ui.py) and the texts in Resources/Content/LOGIN.json. Input is finger-only
    /// touch (a touch keyboard on a second panel; the desk keyboard also works in the editor). A lab backdrop, floating
    /// 3D molecules, glowing tubes with bubbles and sparks surround the panel.
    /// </summary>
    public sealed class LoginScreen : MonoBehaviour
    {
        private const string Scn = "LOGIN";
        private const float Px = 0.00078f; // metres per canvas pixel (the card is about 0.67 m wide)
        private const float KeyPx = 0.00088f; // keyboard pixel size: 76 px keys are 6.7 cm
        private const float PanelDistance = 0.72f; // inside arm's reach so the fingertip can touch it
        private const float PanelDrop = 0.06f; // centre a little below the eyes
        private const float FocusLift = 0.075f; // the card glides up this far while the keyboard is open, so the fields sit at eye level
        private const float SeatedEyeHeight = 1.3f; // eye height under this counts as seated
        private const float ArcDegrees = 112f;
        private const float ArcRadius = 2.25f;
        private const float ArcHeight = 2.3f;

        /// <summary>Client request: the touch keyboard can be dragged (up / down / left / right) by the frame around the keys. false = the old fixed keyboard.</summary>
        private const bool KeyboardDraggable = true;

        /// <summary>Client 2026-11-29: login and keyboard are driven by the controller ray (not the finger). false = the old finger login with the old layout.</summary>
        private const bool LoginUsesRay = true;

        // ray layout (all distances / heights are head-relative: the stage root sits at the head)
        private const float RayCardDistance = 1.35f; // safe distance, card centre at eye level
        private const float RayCardScale = 1.3f; // card pixel size x this, so the card keeps a comfortable size at the longer distance
        private const float RayKbDistance = 1.2f; // a little in front of the card
        private const float RayKbY = -0.52f; // keyboard centre below the eye line: its top edge sits just under the card frame, so START and the toggle stay free
        private const float RayKbPx = 0.0008f; // keyboard pixel size (finger layout: 0.00088)
        private const float RayLogoGap = 4f; // px between the card's bottom edge and the logo banner

        private bool _rayLogin;
        private Transform _logoT;
        private float _logoDrop;
        private float _logoKbDrop; // from the keyboard centre down to the logo centre (frame bottom + logo half height)
        private Transform _ctrl;
        private float _ctrlNext;
        private Vector3 _grabLocal;
        private bool _rayWasDown;

        // client: the keyboard frame (padding / border) is black; hover and grab only lift it a little
        private static readonly Color MoveBarIdle = new Color(0.01f, 0.02f, 0.03f, 0.96f);
        private static readonly Color MoveBarHover = new Color(0.07f, 0.11f, 0.14f, 0.98f);
        private static readonly Color MoveBarHeld = new Color(0.12f, 0.2f, 0.26f, 1f);

        // keyboard frame in canvas pixels (keys fill x +-416, y -187..225 of the 860 x 470 canvas): the frame is the grab zone, the key block (+12 px poke margin) is not
        private const float FrameHalfW = 470f, FrameHalfH = 252f, FrameCy = -2f;
        private const float KeysHalfW = 428f, KeysTop = 237f, KeysBottom = -199f;

        // keyboard drag state (no allocations while dragging)
        private RectTransform _moveBar;
        private Image _moveBarImg;
        private float _kbPitch;
        private int _dragHand = -1; // -1 none, 0 right, 1 left
        private Vector3 _dragLast;

        [SerializeField] private PresentableArt art;
        [SerializeField] private Material backdropMat;
        [SerializeField] private Material domeMat;
        [SerializeField] private Material atomMat;
        [SerializeField] private Material glowMat;

        private enum Field { None, TrainingId, Name, Contact }

        private static readonly Color TitleCol = new Color(0.75f, 0.85f, 1f);
        private static readonly Color SubCol = new Color(0.5f, 0.69f, 1f);
        private static readonly Color LabelCol = new Color(0.78f, 0.82f, 0.9f);
        private static readonly Color ErrCol = new Color(1f, 0.45f, 0.4f);

        private Transform _root;
        private Transform _head;
        private float _floorY;
        private bool _done;
        private bool _closing;

        private Field _focus = Field.None;
        private string _trainingId = string.Empty;
        private string _name = string.Empty;
        private TextMeshProUGUI _tidTmp;
        private LocText _tidHint;
        private GameObject _tidFocusImg;
        private GameObject _tidErrImg;
        private LocText _tidErr;
        private string _contact = string.Empty;
        private TextMeshProUGUI _nameTmp;
        private TextMeshProUGUI _contactTmp;
        private LocText _nameHint;
        private LocText _contactHint;
        private GameObject _nameFocusImg;
        private GameObject _contactFocusImg;
        private GameObject _nameErrImg;
        private GameObject _contactErrImg;
        private LocText _nameErr;
        private LocText _contactErr;
        private float _nameErrUntil;
        private bool _shift;
        private CanvasGroup _kbGroup;
        private readonly List<KeyView> _keys = new List<KeyView>();
        private RectTransform _toggleOn;
        private LocText _langBn;
        private LocText _langEn;
        private Image _startHot;
        private RectTransform _startRt;
        private readonly List<CanvasGroup> _groups = new List<CanvasGroup>();
        private readonly List<Transform> _molecules = new List<Transform>();
        private readonly List<float> _molPhase = new List<float>();
        private readonly List<Transform> _rings = new List<Transform>();
        private float _enterT;
        private float _toggleX;
        private RectTransform _hitBn;
        private RectTransform _hitEn;
        private float _touchLogAt;
        private float _toggleV;
        private float _pop;

        // focus mode: the card glides up and the keyboard rises under it while a field is being typed
        private Transform _panelT;
        private Vector3 _panelBase;
        private Transform _kbT;
        private Vector3 _kbBase;
        private CanvasGroup _logoGroup;
        private readonly List<CanvasGroup> _chrome = new List<CanvasGroup>();
        private float _focusT;
        private bool _seated;

        // while the login is open the player only looks around: no teleport, no zoom, no stick movement
        private Transform _rig;
        private Vector3 _rigPos;
        private Quaternion _rigRot;
        private readonly List<Behaviour> _lockedProviders = new List<Behaviour>();
        private RigZoomController _zoom;
        private bool _zoomWas;
        private CharacterController _cc;
        private bool _ccWas;

        private sealed class KeyView
        {
            public Button button;
            public TextMeshProUGUI label;
            public char ch;
            public bool isLetter;
            public bool isDigit;
            public Image image;
            public Image hl;     // ray layout: bright overlay shown while the ray points at the key / for a moment after it is pressed
            public bool hover;
            public float flash;
        }

        // Ray layout: what the controller ray points at on the login screen (client 2026-12-01: the dot was painted over by the key pictures and
        // the 1.04 hover scale cannot be seen, so the learner could not tell which key the ray was on).
        private static readonly Color KeyHoverColor = new Color(0.55f, 0.95f, 1f, 0.55f);
        private static readonly Color KeyPressColor = new Color(1f, 1f, 1f, 0.95f);
        private static readonly Color KeyOffTint = new Color(1f, 1f, 1f, 0.45f);
        private const float RayDotPx = 0.0007f, RayDotSize = 56f;
        private Transform _dotT;
        private CanvasGroup _panelGroup;
        private static Sprite _ringSprite;

        private static Sprite RingSprite()
        {
            if (_ringSprite != null)
                return _ringSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
            {
                for (var x = 0; x < n; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                    var ring = Mathf.Clamp01(Mathf.Min(d - 19f, 30f - d) * 0.5f + 0.5f);   // ring, radius 19..30
                    var core = Mathf.Clamp01((7f - d) * 0.5f + 0.5f);                       // centre dot, radius 7
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Max(ring, core) * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _ringSprite;
        }

        public bool IsDone => _done;

        /// <summary>Shows the login screen around the head, runs until START is accepted, then removes it.</summary>
        public IEnumerator Run(Transform head, float floorY, ScreenFader fader, Transform rigRoot = null)
        {
            _head = head;
            _floorY = floorY;
            _done = false;
            _closing = false;
            _focus = Field.None;
            _focusT = 0f;
            _trainingId = string.Empty;
            _name = string.Empty;
            _contact = string.Empty;
            Loc.SetLanguage(Lang.En);
            LockRig(rigRoot);
            _rayLogin = LoginUsesRay && PresentableInput.Mode == InputMode.ControllerRay;
            PresentableInput.LoginRay = _rayLogin; // ray line + controller model on, finger poke off, until Close()
            FingerPokeSystem.LeftPokeEnabled = true; // both index fingers can type (finger login only)
            Build();
            Subscribe(true);
            yield return fader.FadeTo(0f, 1.0f);
            while (!_done)
                yield return null;
            Subscribe(false);
            yield return fader.FadeTo(1f, 0.6f);
            Close();
        }

        /// <summary>Removes everything the screen created (called after the fade to black).</summary>
        public void Close()
        {
            UnlockRig();
            PresentableInput.LoginRay = false;
            FingerPokeSystem.LeftPokeEnabled = false;
            if (_root != null)
                Destroy(_root.gameObject);
            _root = null;
            _logoT = null;
            _ctrl = null;
            _rayWasDown = false;
            _chrome.Clear();
            _panelT = null;
            _kbT = null;
            _moveBar = null;
            _moveBarImg = null;
            _dragHand = -1;
            _logoGroup = null;
            _keys.Clear();
            _groups.Clear();
            _molecules.Clear();
            _molPhase.Clear();
            _rings.Clear();
        }

        // the ray flag must never outlive the login (scene reload, disabled object)
        private void OnDisable() => PresentableInput.LoginRay = false;

        private void OnDestroy() => PresentableInput.LoginRay = false;

        /// <summary>Test hook (smoke test): fills the fields and presses START.</summary>
        public bool SubmitForTest(string name, string contact, Lang lang, string trainingId = "1")
        {
            Loc.SetLanguage(lang);
            _trainingId = trainingId;
            _name = name;
            _contact = contact;
            Refresh();
            var ok = TrySubmit();
            if (ok)
            {
                // a smoke test never reaches the server, except when the developer asks for ONE real upload with a test Training ID
                // (EditorPref ChemSafetySmokeUpload, default off, switched off again by the smoke test when it is done)
                var realUpload = false;
#if UNITY_EDITOR
                realUpload = UnityEditor.EditorPrefs.GetBool("ChemSafetySmokeUpload", false);
#endif
                SessionResults.UploadAllowed = realUpload;
            }

            return ok;
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            var fwd = Vector3.ProjectOnPlane(_head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f)
                fwd = Vector3.forward;
            var rootRot = Quaternion.LookRotation(fwd, Vector3.up);
            _seated = _head.position.y - _floorY < SeatedEyeHeight;
            _root = new GameObject("LoginStage").transform;
            _root.SetPositionAndRotation(_head.position, rootRot);

            BuildEnvironment();
            BuildPanel();
            BuildKeyboardAndLogos();
            BuildLights();
            Refresh();
            _enterT = 0f;
        }

        private Vector3 Local(Vector3 p) => _root.TransformPoint(p);

        // horizontal direction of d (keeps a panel vertical); falls back to the stage's forward
        private Vector3 FlatDir(Vector3 d)
        {
            d.y = 0f;
            return d.sqrMagnitude > 0.0001f ? d.normalized : _root.forward;
        }

        private float CardPx => _rayLogin ? Px * RayCardScale : Px;

        private Canvas MakeCanvas(string name, Vector2 size, Vector3 localPos, float pitch, float px = Px)
        {
            var canvas = PresentableUi.WorldCanvas(name, _root, size, px, true, 5);
            var t = canvas.transform;
            t.position = Local(localPos);
            var dir = (Local(localPos) - _head.position).normalized;
            if (_rayLogin)
                dir = FlatDir(dir); // upright: turn toward the head, never lean
            t.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(pitch, 0f, 0f);
            var g = canvas.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            _groups.Add(g);
            FingerPokeSystem.RefreshGroup(canvas); // registered before the group existed: the faded keyboard must not block / steal the fingertip
            return canvas;
        }

        private static RectTransform Place(Transform parent, string name, float x0, float y0, float x1, float y1, float cw, float ch)
        {
            var rt = PresentableUi.Centered(name, parent, new Vector2((x0 + x1) * 0.5f - cw * 0.5f, ch * 0.5f - (y0 + y1) * 0.5f),
                new Vector2(x1 - x0, y1 - y0));
            return rt;
        }

        private static Sprite Spr(string n) => Resources.Load<Sprite>("Login/" + n);

        private Image Pic(RectTransform rt, string sprite, Color? c = null)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Spr(sprite);
            img.color = c ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        private LocText Label(Transform parent, string name, float x0, float y0, float x1, float y1, float cw, float ch,
            string key, float font, Color color, bool bold, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Place(parent, name, x0, y0, x1, y1, cw, ch);
            var lt = LocText.Create(rt, art != null ? art.englishFont : null, font, color, align, bold);
            lt.Bind(Scn, key);
            return lt;
        }

        private Button MakeButton(RectTransform rt, Action onClick)
        {
            var img = rt.gameObject.GetComponent<Image>();
            if (img == null)
            {
                img = rt.gameObject.AddComponent<Image>();
                img.color = new Color(1f, 1f, 1f, 0f);
            }

            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            b.onClick.AddListener(() => onClick());
            rt.gameObject.AddComponent<HoverLift>().Init(rt);
            return b;
        }

        private void BuildPanel()
        {
            const float cw = 860f, ch = 860f;
            var canvas = _rayLogin
                ? MakeCanvas("LoginPanel", new Vector2(cw, ch), new Vector3(0f, 0f, RayCardDistance), 0f, CardPx) // eye level, safe distance
                : MakeCanvas("LoginPanel", new Vector2(cw, ch), new Vector3(0f, -PanelDrop, PanelDistance), 0f);
            _panelT = canvas.transform;
            _panelBase = _panelT.position;
            var host = canvas.transform;

            Pic(PresentableUi.Rect("Frame", host, Vector2.zero, Vector2.one), "Login_Panel");
            // everything sits a little inside the neon frame, so no icon, field or button touches it
            var content = PresentableUi.Rect("Content", host, Vector2.zero, Vector2.one);
            content.localScale = Vector3.one * 0.93f;
            host = content;
            Label(host, "Title", 40, 34, 820, 96, cw, ch, "title", 56f, TitleCol, true);
            Label(host, "Subtitle", 40, 96, 820, 138, cw, ch, "subtitle", 34f, SubCol, true);
            Label(host, "Welcome", 40, 142, 820, 186, cw, ch, "welcome", 40f, new Color(0.78f, 0.8f, 0.9f), true);

            // three blocks (Training ID, Name, Email / phone), 120 px apart
            const float fh = 62f;
            var tTop = 192f;
            var idIcon = Place(host, "IconId", 124, tTop + 6, 208, tTop + 90, cw, ch);
            Pic(idIcon, "Login_Key");
            var idTxt = PresentableUi.Rect("T", idIcon, Vector2.zero, Vector2.one);
            var idTmp = idTxt.gameObject.AddComponent<TextMeshProUGUI>();
            if (art != null && art.englishFont != null)
                idTmp.font = art.englishFont;
            idTmp.text = "ID";
            idTmp.fontSize = 40f;
            idTmp.fontStyle = FontStyles.Bold;
            idTmp.color = new Color(0.4f, 0.85f, 0.9f);
            idTmp.alignment = TextAlignmentOptions.Center;
            idTmp.raycastTarget = false;
            Label(host, "TrainingIdLabel", 240, tTop, 735, tTop + 30, cw, ch, "training_id_label", 26f, LabelCol, true, TextAlignmentOptions.Left);
            BuildField(host, cw, ch, tTop + 32f, Field.TrainingId, "training_id_hint", out _tidTmp, out _tidHint, out _tidFocusImg, out _tidErrImg, fh);
            _tidErr = Label(host, "TrainingIdError", 240, tTop + 96f, 820, tTop + 118f, cw, ch, "err_tid_empty", 24f, ErrCol, false,
                TextAlignmentOptions.Left);
            _tidErr.gameObject.SetActive(false);

            var nTop = tTop + 120f;
            Pic(Place(host, "IconUser", 112, nTop, 208, nTop + 96, cw, ch), "Login_IconUser");
            Label(host, "NameLabel", 240, nTop, 735, nTop + 30, cw, ch, "name_label", 26f, LabelCol, true, TextAlignmentOptions.Left);
            BuildField(host, cw, ch, nTop + 32f, Field.Name, "name_hint", out _nameTmp, out _nameHint, out _nameFocusImg, out _nameErrImg, fh);
            _nameErr = Label(host, "NameError", 240, nTop + 96f, 820, nTop + 118f, cw, ch, "err_name_empty", 24f, ErrCol, false,
                TextAlignmentOptions.Left);
            _nameErr.gameObject.SetActive(false);

            var cTop = nTop + 120f;
            Pic(Place(host, "IconMail", 112, cTop, 208, cTop + 96, cw, ch), "Login_IconMail");
            Label(host, "ContactLabel", 240, cTop, 735, cTop + 30, cw, ch, "contact_label", 26f, LabelCol, true, TextAlignmentOptions.Left);
            BuildField(host, cw, ch, cTop + 32f, Field.Contact, "contact_hint", out _contactTmp, out _contactHint, out _contactFocusImg,
                out _contactErrImg, fh);
            _contactErr = Label(host, "ContactError", 240, cTop + 96f, 820, cTop + 118f, cw, ch, "err_contact_empty", 24f, ErrCol, false,
                TextAlignmentOptions.Left);
            _contactErr.gameObject.SetActive(false);

            // START — same band as before polish (halo centre ~620) so the footer fits above the frame
            _startRt = Place(host, "Start", 78, 550, 782, 700, cw, ch);
            _startRt.anchoredPosition = new Vector2(0f, 430f - 624f);
            _startRt.sizeDelta = new Vector2(704f, 138f); // a little lower than the error line above it
            Chrome(_startRt);
            Pic(_startRt, "Login_Start");
            var hotRt = PresentableUi.Rect("Hot", _startRt, Vector2.zero, Vector2.one);
            _startHot = Pic(hotRt, "Login_StartHot", new Color(1f, 1f, 1f, 0f));
            var startLabel = PresentableUi.Rect("Label", _startRt, new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.8f));
            var lt = LocText.Create(startLabel, art != null ? art.englishFont : null, 48f, new Color(0.4f, 0.85f, 0.9f),
                TextAlignmentOptions.Center, true);
            lt.Bind(Scn, "start");
            var hit = PresentableUi.Rect("Hit", _startRt, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.78f));
            MakeButton(hit, OnStart);

            // language toggle + credits — inside the neon frame (bottom inset ~y 760), not flush to the edge
            var bg = Place(host, "ToggleBg", 118, 692, 512, 746, cw, ch);
            Chrome(bg);
            Pic(bg, "Login_ToggleBg");
            var onRt = PresentableUi.Centered("ToggleOn", bg, new Vector2(-98f, 0f), new Vector2(230f, 84f));
            Pic(onRt, "Login_ToggleOn");
            _toggleOn = onRt;
            _toggleX = 98f; // English is the default (right segment)
            onRt.anchoredPosition = new Vector2(_toggleX, 0f);
            _langBn = Label(bg, "LangBn", 6, 6, 196, 48, 394f, 54f, "lang_bn", 28f, Color.white, true);
            _langBn.BindBanglaFixed(Scn, "lang_bn");
            _langEn = Label(bg, "LangEn", 198, 6, 388, 48, 394f, 54f, "lang_en", 28f, Color.white, true);
            _langEn.BindEnglishFixed("ENGLISH");
            // the touch zones are taller (and reach a little outside) than the drawn toggle: it is only 54 px (about 4 cm) high at the bottom of the
            // card, a fingertip on the headset easily misses it. The middle edge stays shared, START (above) is not touched.
            var hitBn = PresentableUi.Rect("HitBn", bg, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(-14f, -18f), new Vector2(0f, 14f));
            MakeButton(hitBn, () => SetLanguage(Lang.Bn));
            var hitEn = PresentableUi.Rect("HitEn", bg, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(14f, 14f));
            MakeButton(hitEn, () => SetLanguage(Lang.En));
            _hitBn = hitBn;
            _hitEn = hitEn;

            // leave a clear gap after the toggle (ends x=512) before the credit label
            Chrome(Label(host, "DevBy", 540, 702, 690, 742, cw, ch, "developed_by", 28f, new Color(0.8f, 0.85f, 0.92f), true,
                TextAlignmentOptions.Right));
            // badge stays inside the frame (bottom ≤ ~768); slightly larger than the original 96×82
            var badge = Place(host, "Bmqas", 698, 688, 808, 768, cw, ch);
            Chrome(badge);
            var bi = Pic(badge, "Login_Bmqas");
            bi.preserveAspect = true;
        }

        // the footer of the card (START, language toggle, credits) fades away while the keyboard is open and cannot be touched
        private void Chrome(Component c)
        {
            var g = c.gameObject.AddComponent<CanvasGroup>();
            _chrome.Add(g);
        }

        private void BuildField(Transform host, float cw, float ch, float top, Field which, string hintKey, out TextMeshProUGUI valueTmp,
            out LocText hint, out GameObject focusImg, out GameObject errImg, float height = 72f)
        {
            var rt = Place(host, which + "Field", 240, top, 736, top + height, cw, ch);
            Pic(rt, "Login_Field");
            var f = PresentableUi.Centered("Focus", rt, Vector2.zero, new Vector2(556f, 132f * 0.86f));
            Pic(f, "Login_FieldFocus");
            f.gameObject.SetActive(false);
            focusImg = f.gameObject;
            var e = PresentableUi.Centered("Error", rt, Vector2.zero, new Vector2(556f, 132f * 0.86f));
            Pic(e, "Login_FieldError");
            e.gameObject.SetActive(false);
            errImg = e.gameObject;

            var vRt = PresentableUi.Rect("Value", rt, Vector2.zero, Vector2.one, new Vector2(20f, 4f), new Vector2(-16f, -4f));
            valueTmp = vRt.gameObject.AddComponent<TextMeshProUGUI>();
            if (art != null && art.englishFont != null)
                valueTmp.font = art.englishFont;
            valueTmp.fontSize = 34f;
            valueTmp.color = Color.white;
            valueTmp.alignment = TextAlignmentOptions.MidlineLeft;
            valueTmp.textWrappingMode = TextWrappingModes.NoWrap;
            valueTmp.enableAutoSizing = true;
            valueTmp.fontSizeMin = 18f;
            valueTmp.fontSizeMax = 34f;
            valueTmp.raycastTarget = false;

            var hRt = PresentableUi.Rect("Hint", rt, Vector2.zero, Vector2.one, new Vector2(20f, 4f), new Vector2(-16f, -4f));
            hint = LocText.Create(hRt, art != null ? art.englishFont : null, 32f, new Color(0.8f, 0.88f, 0.94f, 0.78f),
                TextAlignmentOptions.MidlineLeft, false);
            hint.Bind(Scn, hintKey);

            var hit = PresentableUi.Rect("Hit", rt, Vector2.zero, Vector2.one);
            MakeButton(hit, () => Focus(which));
        }

        private void BuildKeyboardAndLogos()
        {
            // partner logos under the panel
            // ray layout: straight (no tilt), same size and width as the card, hanging directly under its bottom edge (Update keeps it there)
            var logoCanvas = _rayLogin
                ? MakeCanvas("LoginLogos", new Vector2(860f, 120f), new Vector3(0f, -0.5f, RayCardDistance), 0f, CardPx)
                : MakeCanvas("LoginLogos", new Vector2(860f, 120f), new Vector3(0f, -0.475f, PanelDistance - 0.04f), -8f);
            if (_rayLogin)
            {
                _logoT = logoCanvas.transform;
                _logoDrop = (430f + 60f + RayLogoGap) * CardPx;
                _logoKbDrop = (FrameHalfH - FrameCy) * RayKbPx + (60f + RayLogoGap) * CardPx;
                _logoT.SetPositionAndRotation(_panelT.position - _panelT.up * _logoDrop, _panelT.rotation);
            }

            _logoGroup = logoCanvas.GetComponent<CanvasGroup>();
            var logo = PresentableUi.Rect("Logos", logoCanvas.transform, Vector2.zero, Vector2.one);
            var li = logo.gameObject.AddComponent<Image>();
            li.sprite = Spr("Login_Logos");
            li.preserveAspect = true;
            li.raycastTarget = false;

            // touch keyboard
            const float cw = 860f, ch = 470f;
            // chest-high, close and tilted like a laptop: about 27 degrees below the eye line instead of 51 (seated: a little closer and steeper)
            // ray layout: upright, a bit smaller, at a safe distance just under the card (head-relative, so standing and seated are the same)
            var kbPos = _rayLogin ? new Vector3(0f, RayKbY, RayKbDistance) : _seated ? new Vector3(0f, -0.27f, 0.50f) : new Vector3(0f, -0.28f, 0.56f);
            _kbPitch = _rayLogin ? 0f : _seated ? 14f : 10f;
            var kb = MakeCanvas("LoginKeyboard", new Vector2(cw, ch), kbPos, _kbPitch, _rayLogin ? RayKbPx : KeyPx);
            _kbT = kb.transform;
            _kbBase = _kbT.position;
            _dragHand = -1;
            _kbGroup = kb.GetComponent<CanvasGroup>();
            _groups.Remove(_kbGroup); // the keyboard fades with focus, not with the entrance
            _kbGroup.alpha = 0f;
            _kbGroup.blocksRaycasts = false;
            var host = kb.transform;

            AddRow(host, ch, 0, new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" }, null);
            AddRow(host, ch, 1, new[] { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p" }, null);
            AddRow(host, ch, 2, new[] { "a", "s", "d", "f", "g", "h", "j", "k", "l", "'" }, null);
            AddRow(host, ch, 3, new[] { "SHIFT", "z", "x", "c", "v", "b", "n", "m", "BACK" }, new[] { 1.5f, 1, 1, 1, 1, 1, 1, 1, 1.5f });
            AddRow(host, ch, 4, new[] { "@", ".", "_", "-", "+", "SPACE", "DONE" }, new[] { 1, 1, 1, 1, 1, 3f, 2f });
            RefreshKeys();
            if (_rayLogin)
                BuildRayDot();

            if (KeyboardDraggable)
            {
                // frame (padding) around the keys: grab it and drag. Not a Button, so no key and no poke can ever fire from it.
                _moveBar = PresentableUi.Centered("KbFrame", host, new Vector2(0f, FrameCy), new Vector2(FrameHalfW * 2f, FrameHalfH * 2f));
                _moveBarImg = PresentableUi.Img(_moveBar, null, MoveBarIdle);
                _moveBarImg.raycastTarget = false;
                _moveBar.SetAsFirstSibling(); // behind the keys
            }
        }

        // Landing mark of the controller ray: its own overlay canvas ABOVE every login canvas (sorting 50, the keyboard / card are 5), so the key
        // pictures cannot paint over it; placed every frame where the ray meets the keyboard or the card.
        private void BuildRayDot()
        {
            var cv = PresentableUi.WorldCanvas("LoginRayDot", _root, new Vector2(RayDotSize, RayDotSize), RayDotPx, false, 50);
            _dotT = cv.transform;
            var back = PresentableUi.Centered("DotBack", _dotT, Vector2.zero, new Vector2(RayDotSize * 1.3f, RayDotSize * 1.3f));
            var bi = PresentableUi.Img(back, RingSprite(), new Color(0f, 0f, 0f, 0.6f));
            bi.raycastTarget = false;
            var front = PresentableUi.Centered("DotFront", _dotT, Vector2.zero, new Vector2(RayDotSize, RayDotSize));
            var fi = PresentableUi.Img(front, RingSprite(), new Color(0.6f, 0.97f, 1f, 1f));
            fi.raycastTarget = false;
            cv.gameObject.SetActive(false);
        }

        private bool RayHitPlane(Transform plane, CanvasGroup group, float halfW, float halfH, float cy, Vector3 origin, Vector3 dir, ref float bestT, ref Vector3 bestP, ref Transform bestPlane)
        {
            if (plane == null || group == null || group.alpha < 0.6f)
                return false;
            var denom = Vector3.Dot(dir, plane.forward);
            if (denom <= 0.0001f)
                return false;
            var t = Vector3.Dot(plane.position - origin, plane.forward) / denom;
            if (t <= 0.02f || t >= 8f || t >= bestT)
                return false;
            var p = origin + dir * t;
            var lp = plane.InverseTransformPoint(p); // canvas px (the canvas scale is metres per px)
            if (Mathf.Abs(lp.x) > halfW || Mathf.Abs(lp.y - cy) > halfH)
                return false;
            bestT = t;
            bestP = p;
            bestPlane = plane;
            return true;
        }

        private void UpdateRayDot()
        {
            if (_dotT == null)
                return;
            if ((_ctrl == null || !_ctrl.gameObject.activeInHierarchy) && Time.unscaledTime >= _ctrlNext)
            {
                _ctrl = ControllerRayPointer.FindController();
                _ctrlNext = Time.unscaledTime + 0.5f;
            }

            var show = false;
            if (_ctrl != null && _ctrl.gameObject.activeInHierarchy && !_closing)
            {
                if (_panelGroup == null && _panelT != null)
                    _panelGroup = _panelT.GetComponent<CanvasGroup>();
                var origin = _ctrl.position;
                var dir = _ctrl.forward;
                var bestT = float.MaxValue;
                var bestP = default(Vector3);
                Transform bestPlane = null;
                RayHitPlane(_kbT, _kbGroup, FrameHalfW, FrameHalfH, FrameCy, origin, dir, ref bestT, ref bestP, ref bestPlane);
                RayHitPlane(_panelT, _panelGroup, 430f, 430f, 0f, origin, dir, ref bestT, ref bestP, ref bestPlane);
                if (bestPlane != null)
                {
                    // a hair in front of the surface (toward the learner), same orientation
                    _dotT.SetPositionAndRotation(bestP - bestPlane.forward * 0.004f, bestPlane.rotation);
                    show = true;
                }
            }

            if (_dotT.gameObject.activeSelf != show)
                _dotT.gameObject.SetActive(show);
        }

        // Key feedback in the ray layout: bright while the ray is on the key, brighter for a moment after a press.
        private void UpdateKeyFeedback()
        {
            for (var i = 0; i < _keys.Count; i++)
            {
                var k = _keys[i];
                if (k.hl == null)
                    continue;
                if (k.flash > 0f)
                    k.flash = Mathf.Max(0f, k.flash - Time.unscaledDeltaTime);
                var on = k.flash > 0f || (k.hover && k.button.interactable);
                if (k.hl.enabled != on)
                    k.hl.enabled = on;
                if (on)
                    k.hl.color = k.flash > 0f ? KeyPressColor : KeyHoverColor;
            }
        }

        private void AddRow(Transform host, float ch, int row, string[] keys, float[] widths)
        {
            const float unit = 76f, gap = 8f;
            var total = 0f;
            for (var i = 0; i < keys.Length; i++)
            {
                var u = widths != null ? widths[i] : 1f;
                total += u * unit + (u - 1f) * gap;
            }

            total += (keys.Length - 1) * gap;
            var x = -total * 0.5f;
            var y = ch * 0.5f - 10f - row * (unit + gap) - unit * 0.5f;
            for (var i = 0; i < keys.Length; i++)
            {
                var u = widths != null ? widths[i] : 1f;
                var w = u * unit + (u - 1f) * gap;
                var rt = PresentableUi.Centered("Key_" + keys[i], host, new Vector2(x + w * 0.5f, y), new Vector2(w, unit));
                var accent = keys[i] == "DONE" || keys[i] == "SHIFT";
                var img = Pic(rt, accent ? "Login_KeyAccent" : "Login_Key");
                var lRt = PresentableUi.Rect("L", rt, Vector2.zero, Vector2.one);
                var tmp = lRt.gameObject.AddComponent<TextMeshProUGUI>();
                if (art != null && art.englishFont != null)
                    tmp.font = art.englishFont;
                tmp.fontSize = 34f;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
                tmp.fontStyle = FontStyles.Bold;
                var kv = new KeyView { label = tmp, image = img, ch = keys[i].Length == 1 ? keys[i][0] : '\0' };
                kv.isDigit = keys[i].Length == 1 && char.IsDigit(keys[i][0]);
                kv.isLetter = keys[i].Length == 1 && char.IsLetter(keys[i][0]);
                var id = keys[i];
                // the font has no arrow glyphs (they drew empty boxes): plain words on the two wide keys
                tmp.text = id == "SHIFT" ? "SHIFT" : id == "BACK" ? "DEL" : id == "SPACE" ? string.Empty : id == "DONE" ? "OK" : id;
                if (id == "SHIFT" || id == "BACK")
                    tmp.fontSize = 24f;
                kv.button = MakeButton(rt, () =>
                {
                    kv.flash = 0.18f;
                    OnKey(id);
                });
                if (_rayLogin)
                {
                    // bright overlay in the key's own shape, under the letter
                    var hlRt = PresentableUi.Rect("Hl", rt, Vector2.zero, Vector2.one);
                    hlRt.SetAsFirstSibling();
                    kv.hl = hlRt.gameObject.AddComponent<Image>();
                    kv.hl.sprite = Spr(accent ? "Login_KeyAccent" : "Login_Key");
                    kv.hl.color = KeyHoverColor;
                    kv.hl.raycastTarget = false;
                    kv.hl.enabled = false;
                    var lift = rt.GetComponent<HoverLift>();
                    if (lift != null)
                        lift.HoverChanged += on => kv.hover = on;
                }

                _keys.Add(kv);
                x += w + gap;
            }
        }

        // ------------------------------------------------------------------ environment (3D)

        private Vector3 ArcPoint(float u, float v, float r)
        {
            var ang = (u - 0.5f) * ArcDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(ang) * r, (0.5f - v) * ArcHeight * (r / ArcRadius), Mathf.Cos(ang) * r);
        }

        private void BuildEnvironment()
        {
            // dark dome and floor disc hide the training room behind the login
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Dome";
            Destroy(dome.GetComponent<Collider>());
            dome.transform.SetParent(_root, false);
            dome.transform.localScale = Vector3.one * 5.4f;
            if (domeMat != null)
                dome.GetComponent<Renderer>().sharedMaterial = domeMat;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Floor";
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(_root, false);
            floor.transform.position = new Vector3(_head.position.x, _floorY + 0.012f, _head.position.z);
            floor.transform.localScale = new Vector3(5.2f, 0.01f, 5.2f);
            if (domeMat != null)
                floor.GetComponent<Renderer>().sharedMaterial = domeMat;

            // curved lab backdrop
            var arc = new GameObject("Backdrop");
            arc.transform.SetParent(_root, false);
            arc.AddComponent<MeshFilter>().sharedMesh = BuildArcMesh(48);
            var mr = arc.AddComponent<MeshRenderer>();
            mr.sharedMaterial = backdropMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // floating ball-and-stick molecules between the panel and the backdrop
            var rng = new System.Random(11);
            var spots = new[]
            {
                new Vector3(-0.78f, 0.20f, 1.25f), new Vector3(-0.62f, -0.26f, 1.05f), new Vector3(-0.98f, -0.02f, 1.6f),
                new Vector3(0.80f, 0.30f, 1.3f), new Vector3(0.66f, -0.30f, 1.0f), new Vector3(1.0f, 0.02f, 1.55f)
            };
            for (var i = 0; i < spots.Length; i++)
                _molecules.Add(BuildMolecule(spots[i], rng, 6 + rng.Next(0, 4)));

            // glowing tubes of the backdrop: bubbles and spark particles at their image positions
            if (glowMat != null)
            {
                Bubbles(ArcPoint(862f / 1024f, 0.62f, ArcRadius - 0.05f), new Color(0.5f, 1f, 0.6f, 0.8f));
                Bubbles(ArcPoint(978f / 1024f, 0.62f, ArcRadius - 0.05f), new Color(0.5f, 0.85f, 1f, 0.8f));
                Sparks(new Vector3(0f, 0.15f, 1.5f), new Color(1f, 0.6f, 0.25f, 0.9f), 18f, new Vector3(2.4f, 1.4f, 0.8f));
                Sparks(new Vector3(0f, 0.2f, 0.9f), new Color(0.5f, 0.9f, 1f, 0.7f), 10f, new Vector3(1.4f, 0.9f, 0.4f));
            }

            // rotating HUD rings at the right console of the reference
            if (art != null && art.ring != null)
            {
                var p = ArcPoint(715f / 1024f, 0.52f, ArcRadius - 0.06f);
                for (var i = 0; i < 2; i++)
                {
                    var go = new GameObject("HudRing" + i);
                    go.transform.SetParent(_root, false);
                    go.transform.localPosition = p;
                    go.transform.localRotation = Quaternion.LookRotation(-new Vector3(p.x, 0f, p.z));
                    go.transform.localScale = Vector3.one * (i == 0 ? 0.55f : 0.4f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = i == 0 ? (art.ringDashed != null ? art.ringDashed : art.ring) : art.ring;
                    sr.color = new Color(0.4f, 0.9f, 1f, i == 0 ? 0.75f : 0.55f);
                    _rings.Add(go.transform);
                }
            }
        }

        private Mesh BuildArcMesh(int seg)
        {
            var verts = new Vector3[(seg + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[seg * 6];
            for (var i = 0; i <= seg; i++)
            {
                var u = i / (float)seg;
                verts[i * 2] = ArcPoint(u, 1f, ArcRadius);
                verts[i * 2 + 1] = ArcPoint(u, 0f, ArcRadius);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
            }

            for (var i = 0; i < seg; i++)
            {
                var a = i * 2;
                var t = i * 6;
                // seen from inside (the head is at the centre)
                tris[t] = a; tris[t + 1] = a + 1; tris[t + 2] = a + 2;
                tris[t + 3] = a + 2; tris[t + 4] = a + 1; tris[t + 5] = a + 3;
            }

            var m = new Mesh { name = "LoginArc", vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        private static readonly Color[] AtomCols =
        {
            new Color(0.62f, 0.55f, 0.48f), // C
            new Color(0.92f, 0.16f, 0.14f), // O
            new Color(0.25f, 0.38f, 0.98f), // N
            new Color(0.9f, 0.92f, 0.95f) // H
        };

        private Transform BuildMolecule(Vector3 localPos, System.Random rng, int atoms)
        {
            var root = new GameObject("Molecule");
            root.transform.SetParent(_root, false);
            root.transform.localPosition = localPos;
            var pts = new List<Vector3> { Vector3.zero };
            var kinds = new List<int> { 0 };
            for (var i = 1; i < atoms; i++)
            {
                var parent = rng.Next(0, pts.Count);
                var dir = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f)
                    .normalized;
                var p = pts[parent] + dir * 0.055f;
                pts.Add(p);
                var k = rng.Next(0, 10);
                kinds.Add(k < 4 ? 0 : k < 6 ? 1 : k < 8 ? 2 : 3);
                MakeBond(root.transform, pts[parent], p);
            }

            for (var i = 0; i < pts.Count; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(root.transform, false);
                s.transform.localPosition = pts[i];
                s.transform.localScale = Vector3.one * (kinds[i] == 3 ? 0.03f : 0.05f);
                Tint(s, AtomCols[kinds[i]]);
            }

            return root.transform;
        }

        private void MakeBond(Transform parent, Vector3 a, Vector3 b)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(c.GetComponent<Collider>());
            c.transform.SetParent(parent, false);
            c.transform.localPosition = (a + b) * 0.5f;
            c.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            c.transform.localScale = new Vector3(0.011f, (b - a).magnitude * 0.5f, 0.011f);
            Tint(c, new Color(0.8f, 0.85f, 0.9f));
        }

        private void Tint(GameObject go, Color col)
        {
            var r = go.GetComponent<Renderer>();
            if (atomMat != null)
                r.sharedMaterial = atomMat;
            var pb = new MaterialPropertyBlock();
            pb.SetColor("_BaseColor", col);
            r.SetPropertyBlock(pb);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private ParticleSystem MakeParticles(string name, Vector3 localPos, Color col, float rate, float life, float size, Vector3 box)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = col;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 160;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = box;
            var col2 = ps.colorOverLifetime;
            col2.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col2.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = glowMat;
            return ps;
        }

        private void Bubbles(Vector3 p, Color col)
        {
            var ps = MakeParticles("Bubbles", p + new Vector3(0f, -0.28f, -0.03f), col, 14f, 3.2f, 0.035f, new Vector3(0.1f, 0.02f, 0.05f));
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.y = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
            v.x = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
            v.z = new ParticleSystem.MinMaxCurve(-0.001f, 0.001f);
        }

        private void Sparks(Vector3 p, Color col, float rate, Vector3 box)
        {
            var ps = MakeParticles("Sparks", p, col, rate, 3.5f, 0.016f, box);
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            v.y = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
            v.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
        }

        private void BuildLights()
        {
            var sun = new GameObject("LoginKeyLight").AddComponent<Light>();
            sun.transform.SetParent(_root, false);
            sun.type = LightType.Directional;
            sun.transform.localRotation = Quaternion.Euler(35f, -25f, 0f);
            sun.color = new Color(1f, 0.95f, 0.9f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.None;
            var cyan = new GameObject("LoginCyanLight").AddComponent<Light>();
            cyan.transform.SetParent(_root, false);
            cyan.type = LightType.Point;
            cyan.transform.localPosition = new Vector3(0f, 0.3f, 0.5f);
            cyan.color = new Color(0.4f, 0.85f, 1f);
            cyan.intensity = 1.6f;
            cyan.range = 3.5f;
            cyan.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ interaction

        private void Subscribe(bool on)
        {
            var kb = Keyboard.current;
            if (kb == null)
                return;
            if (on)
                kb.onTextInput += OnTextInput;
            else
                kb.onTextInput -= OnTextInput;
        }

        private void OnTextInput(char c)
        {
            if (_focus == Field.None || _closing)
                return;
            if (c == '\b')
                Backspace();
            else if (c == '\n' || c == '\r')
                Done();
            else if (!char.IsControl(c))
                Type(c);
        }

        private void SetLanguage(Lang lang)
        {
            if (Loc.Current == lang)
                return;
            Loc.SetLanguage(lang);
            PresentableFx.Play(PresentableFx.Tick, 0.8f);
            PresentableFx.Haptic(true, 0.35f, 0.06f);
            _pop = 1f; // the lit segment pops a little as it slides over
        }

        private void Focus(Field f)
        {
            _focus = f;
            _shift = false;
            Refresh();
        }

        private void OnKey(string id)
        {
            if (_focus == Field.None)
                return;
            switch (id)
            {
                case "SHIFT": _shift = !_shift; RefreshKeys(); break;
                case "BACK": Backspace(); break;
                case "SPACE": Type(' '); break;
                case "DONE": Done(); break;
                default: Type(id[0]); break;
            }
        }

        private bool Upper()
        {
            if (_shift)
                return true;
            if (_focus != Field.Name)
                return false;
            return _name.Length == 0 || _name[_name.Length - 1] == ' ';
        }

        private void Type(char c)
        {
            if (_focus == Field.TrainingId)
            {
                var d = c >= '০' && c <= '৯' ? (char)('0' + (c - '০')) : c;
                if (d < '0' || d > '9' || _trainingId.Length >= LoginValidator.TrainingIdMaxDigits)
                    return;
                _trainingId += d;
                ClearTidError();
            }
            else if (_focus == Field.Name)
            {
                if (LoginValidator.IsDigit(c))
                {
                    ShowNameError("err_name_digit");
                    return;
                }

                if (!LoginValidator.IsNameCharAllowed(c) || _name.Length >= 60 || (c == ' ' && (_name.Length == 0 || _name.EndsWith(" "))))
                    return;
                _name += char.IsLetter(c) && Upper() ? char.ToUpperInvariant(c) : c;
                ClearNameError();
            }
            else if (_focus == Field.Contact)
            {
                if (_contact.Length >= 50 || c == ' ')
                    return;
                _contact += char.IsLetter(c) && _shift ? char.ToUpperInvariant(c) : c;
                ClearContactError();
            }

            _shift = false;
            Refresh();
        }

        private void Backspace()
        {
            if (_focus == Field.TrainingId && _trainingId.Length > 0)
                _trainingId = _trainingId.Substring(0, _trainingId.Length - 1);
            else if (_focus == Field.Name && _name.Length > 0)
                _name = _name.Substring(0, _name.Length - 1);
            else if (_focus == Field.Contact && _contact.Length > 0)
                _contact = _contact.Substring(0, _contact.Length - 1);
            Refresh();
        }

        private void Done()
        {
            _focus = _focus == Field.TrainingId ? Field.Name : _focus == Field.Name ? Field.Contact : Field.None;
            _shift = false;
            Refresh();
        }

        private void OnStart() => TrySubmit();

        private bool TrySubmit()
        {
            if (_closing)
                return false;
            var tidErr = LoginValidator.ValidateTrainingId(_trainingId, out var trainingId);
            var nameErr = LoginValidator.ValidateName(_name, out var cleanName);
            var contactErr = LoginValidator.ValidateContact(_contact, out var contact, out var isEmail, out _);
            ShowFieldErrors(nameErr, contactErr);
            if (tidErr != LoginError.None)
            {
                _tidErr.Bind(Scn, tidErr == LoginError.TrainingIdEmpty ? "err_tid_empty" : "err_tid_invalid");
                _tidErr.gameObject.SetActive(true);
                _tidErrImg.SetActive(true);
            }
            else
                ClearTidError();
            if (tidErr != LoginError.None || nameErr != LoginError.None || contactErr != LoginError.None)
            {
                PresentableFx.Haptic(true, 0.5f, 0.12f);
                return false;
            }

            _closing = true;
            _focus = Field.None;
            Refresh();
            SessionResults.StartSession(cleanName, isEmail ? contact.ToLowerInvariant() : string.Empty, isEmail ? string.Empty : contact,
                Loc.Suffix(), trainingId);
            StartCoroutine(Finish());
            return true;
        }

        private IEnumerator Finish()
        {
            yield return PresentableFx.Wait(0.5f);
            _done = true;
        }

        private static string NameKey(LoginError e)
        {
            switch (e)
            {
                case LoginError.NameEmpty: return "err_name_empty";
                case LoginError.NameTooShort: return "err_name_short";
                case LoginError.NameHasDigit: return "err_name_digit";
                default: return "err_name_char";
            }
        }

        private static string ContactKey(LoginError e)
        {
            switch (e)
            {
                case LoginError.ContactEmpty: return "err_contact_empty";
                case LoginError.EmailInvalid: return "err_email";
                case LoginError.PhoneTooShort: return "err_phone_short";
                case LoginError.PhoneTooLong: return "err_phone_long";
                default: return "err_phone";
            }
        }

        private void ShowFieldErrors(LoginError n, LoginError c)
        {
            if (n != LoginError.None)
                ShowNameError(NameKey(n), 0f);
            else
                ClearNameError();
            if (c != LoginError.None)
            {
                _contactErr.Bind(Scn, ContactKey(c));
                _contactErr.gameObject.SetActive(true);
                _contactErrImg.SetActive(true);
            }
            else
            {
                ClearContactError();
            }
        }

        private void ShowNameError(string key, float seconds = 2.2f)
        {
            _nameErr.Bind(Scn, key);
            _nameErr.gameObject.SetActive(true);
            _nameErrImg.SetActive(true);
            _nameErrUntil = seconds > 0f ? Time.unscaledTime + seconds : float.MaxValue;
            PresentableFx.Haptic(true, 0.35f, 0.08f);
        }

        private void ClearNameError()
        {
            if (_nameErr == null)
                return;
            _nameErr.gameObject.SetActive(false);
            _nameErrImg.SetActive(false);
            _nameErrUntil = 0f;
        }

        private void ClearTidError()
        {
            if (_tidErr == null)
                return;
            _tidErr.gameObject.SetActive(false);
            _tidErrImg.SetActive(false);
        }

        private void ClearContactError()
        {
            if (_contactErr == null)
                return;
            _contactErr.gameObject.SetActive(false);
            _contactErrImg.SetActive(false);
        }

        private void Refresh()
        {
            if (_nameTmp == null)
                return;
            var caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f ? "|" : " ";
            var nt = _name + (_focus == Field.Name ? caret : string.Empty);
            var ct = _contact + (_focus == Field.Contact ? caret : string.Empty);
            var tt = _trainingId + (_focus == Field.TrainingId ? caret : string.Empty);
            if (_tidTmp.text != tt)
                _tidTmp.text = tt;
            _tidHint.gameObject.SetActive(_trainingId.Length == 0 && _focus != Field.TrainingId);
            _tidFocusImg.SetActive(_focus == Field.TrainingId);
            if (_nameTmp.text != nt)
                _nameTmp.text = nt;
            if (_contactTmp.text != ct)
                _contactTmp.text = ct;
            _nameHint.gameObject.SetActive(_name.Length == 0 && _focus != Field.Name);
            _contactHint.gameObject.SetActive(_contact.Length == 0 && _focus != Field.Contact);
            _nameFocusImg.SetActive(_focus == Field.Name);
            _contactFocusImg.SetActive(_focus == Field.Contact);
            RefreshKeys();
        }

        private void RefreshKeys()
        {
            if (_kbGroup == null)
                return;
            var up = Upper();
            foreach (var k in _keys)
            {
                if (k.isLetter)
                {
                    var t = (up ? char.ToUpperInvariant(k.ch) : char.ToLowerInvariant(k.ch)).ToString();
                    if (k.label.text != t)
                        k.label.text = t;
                }
                if (k.ch != '\0' && !k.isDigit && !k.isLetter)
                {
                    var offSym = _focus == Field.TrainingId; // Training ID takes digits only
                    k.button.interactable = !offSym;
                    k.label.alpha = offSym ? 0.25f : 1f;
                }
                if (k.isLetter)
                {
                    var offL = _focus == Field.TrainingId;
                    k.button.interactable = !offL;
                    k.label.alpha = offL ? 0.25f : 1f;
                }
                if (k.isDigit)
                {
                    var off = _focus == Field.Name;
                    k.button.interactable = !off;
                    k.label.alpha = off ? 0.25f : 1f;
                }

                if (_rayLogin && k.image != null)
                    k.image.color = k.button.interactable ? Color.white : KeyOffTint; // a key that does nothing also looks off (ray layout)
            }
        }

        // ------------------------------------------------------------------ per-frame animation

        // ------------------------------------------------------------------ rig lock

        private void LockRig(Transform rigRoot)
        {
            _rig = rigRoot;
            if (_rig == null)
                return;
            _rigPos = _rig.position;
            _rigRot = _rig.rotation;
            _lockedProviders.Clear();
            foreach (var p in _rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>(true))
            {
                if (!p.enabled)
                    continue;
                p.enabled = false;
                _lockedProviders.Add(p);
            }

            _zoom = FindFirstObjectByType<RigZoomController>();
            _zoomWas = _zoom != null && _zoom.ZoomEnabled;
            if (_zoom != null)
                _zoom.ZoomEnabled = false;
            _cc = _rig.GetComponentInChildren<CharacterController>(true);
            _ccWas = _cc != null && _cc.enabled;
            if (_cc != null)
                _cc.enabled = false;
        }

        private void UnlockRig()
        {
            if (_rig == null)
                return;
            foreach (var p in _lockedProviders)
            {
                if (p != null)
                    p.enabled = true;
            }

            _lockedProviders.Clear();
            if (_zoom != null)
                _zoom.ZoomEnabled = _zoomWas;
            if (_cc != null)
                _cc.enabled = _ccWas;
            _rig = null;
        }

        private void LateUpdate()
        {
            if (_rig != null && _root != null)
                _rig.SetPositionAndRotation(_rigPos, _rigRot); // the head still turns freely; the body does not move
        }

        // Quest diagnostics: while a fingertip is within 15 cm of the language toggle, log (twice a second) its depth in front of the button and whether
        // it is inside the touch zone, so a "touch does not register" report can be read with adb logcat.
        private void ProbeToggleTouch()
        {
            if (_hitBn == null || _hitEn == null || Time.unscaledTime < _touchLogAt)
                return;
            for (var h = 0; h < 2; h++)
            {
                var hand = h == 0 ? GlovedHandPose.Right : GlovedHandPose.Left;
                if (hand == null || !hand.HasTip)
                    continue;
                var tip = hand.PressPoint;
                foreach (var rt in new[] { _hitBn, _hitEn })
                {
                    var local = rt.InverseTransformPoint(tip);
                    var depth = -local.z * rt.lossyScale.z;
                    var r = rt.rect;
                    var dx = Mathf.Max(r.xMin - local.x, 0f, local.x - r.xMax) * rt.lossyScale.x;
                    var dy = Mathf.Max(r.yMin - local.y, 0f, local.y - r.yMax) * rt.lossyScale.y;
                    if (depth > 0.15f || depth < -0.1f || dx > 0.15f || dy > 0.15f)
                        continue;
                    var b = rt.GetComponent<Button>();
                    Debug.Log("[LoginTouch] " + (h == 0 ? "R" : "L") + " " + rt.name + " depth=" + depth.ToString("0.000") + " m, outside zone x=" + dx.ToString("0.000") +
                        " y=" + dy.ToString("0.000") + " m, interactable=" + (b != null && b.IsInteractable()) + ", focus=" + _focus + ", rayActive=" + PresentableInput.RayActive);
                    _touchLogAt = Time.unscaledTime + 0.5f;
                }
            }
        }

        // Moves the keyboard by a world delta (in its own plane), clamped around the head, and turns it toward the head. Only changes _kbBase /
        // rotation, which Update() already reads. Also the test hook for the drag.
        private void MoveKeyboard(Vector3 delta)
        {
            var local = _root.InverseTransformPoint(_kbBase + delta);
            if (_rayLogin)
            {
                local.x = Mathf.Clamp(local.x, -1.00f, 1.00f);
                local.y = Mathf.Clamp(local.y, -0.90f, 0.30f);
                local.z = Mathf.Clamp(local.z, 0.60f, 1.60f);
            }
            else
            {
                local.x = Mathf.Clamp(local.x, -0.70f, 0.70f);
                local.y = Mathf.Clamp(local.y, -0.65f, 0.35f);
                local.z = Mathf.Clamp(local.z, 0.30f, 0.90f);
            }

            _kbBase = _root.TransformPoint(local);
            var dir = (_kbBase - _head.position).normalized;
            if (_rayLogin)
                dir = FlatDir(dir);
            if (dir.sqrMagnitude > 0.0001f)
                _kbT.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(_kbPitch, 0f, 0f);
        }

        // Ray drag: trigger-down on the frame (never on a key) grabs the point under the ray, the keyboard follows while the trigger is held.
        private void UpdateKeyboardRayDrag()
        {
            if ((_ctrl == null || !_ctrl.gameObject.activeInHierarchy) && Time.unscaledTime >= _ctrlNext)
            {
                _ctrl = ControllerRayPointer.FindController();
                _ctrlNext = Time.unscaledTime + 0.5f; // no controller (editor): do not walk the hierarchy every frame
            }

            if (_ctrl == null || !_ctrl.gameObject.activeInHierarchy)
            {
                EndKeyboardDrag();
                return;
            }

            var down = ControllerRayPointer.TriggerDown();
            var origin = _ctrl.position;
            var dir = _ctrl.forward;
            var denom = Vector3.Dot(dir, _moveBar.forward);
            var hit = false;
            var point = default(Vector3);
            if (denom > 0.0001f)
            {
                var t = Vector3.Dot(_moveBar.position - origin, _moveBar.forward) / denom;
                if (t > 0.02f && t < 8f)
                {
                    point = origin + dir * t;
                    hit = true;
                }
            }

            if (_dragHand >= 0)
            {
                if (!down || !hit)
                {
                    EndKeyboardDrag();
                }
                else
                {
                    var grabbed = _moveBar.TransformPoint(_grabLocal); // the grabbed spot of the frame, now
                    MoveKeyboard(point - grabbed);
                }
            }
            else
            {
                var over = hit && OverBar(point, 0.03f, 0f, false);
                _moveBarImg.color = over ? MoveBarHover : MoveBarIdle;
                if (over && down && !_rayWasDown)
                {
                    _dragHand = 0;
                    _grabLocal = _moveBar.InverseTransformPoint(point);
                    _moveBarImg.color = MoveBarHeld;
                    PresentableFx.Haptic(true, 0.4f, 0.05f);
                }
            }

            _rayWasDown = down;
        }

        // Finger drag of the keyboard by its frame (either index finger).
        private void UpdateKeyboardDrag(float shown)
        {
            if (_moveBar == null || _kbT == null || _root == null)
                return;
            if (shown < 0.6f || _closing)
            {
                EndKeyboardDrag();
                return;
            }

            if (_rayLogin)
            {
                UpdateKeyboardRayDrag();
                return;
            }

            if (_dragHand >= 0)
            {
                var hand = _dragHand == 0 ? GlovedHandPose.Right : GlovedHandPose.Left;
                if (hand == null || !hand.HasTip || !OverBar(hand.PressPoint, 0.06f, 0.09f, true))
                {
                    EndKeyboardDrag();
                    return;
                }

                var tip = hand.PressPoint;
                var d = tip - _dragLast;
                _dragLast = tip;
                var delta = Vector3.Dot(d, _kbT.right) * _kbT.right + Vector3.Dot(d, _kbT.up) * _kbT.up; // in the keyboard plane: depth jitter is ignored
                MoveKeyboard(delta);
                return;
            }

            for (var h = 0; h < 2; h++)
            {
                var hand = h == 0 ? GlovedHandPose.Right : GlovedHandPose.Left;
                if (hand == null || !hand.HasTip || !OverBar(hand.PressPoint, 0.03f, 0.02f, false))
                    continue;
                _dragHand = h;
                _dragLast = hand.PressPoint;
                _moveBarImg.color = MoveBarHeld;
                PresentableFx.Haptic(h == 0, 0.4f, 0.05f);
                return;
            }
        }

        private void EndKeyboardDrag()
        {
            _dragHand = -1;
            if (_moveBarImg != null)
                _moveBarImg.color = MoveBarIdle;
        }

        // fingertip over the move bar: depth in front of it between -0.06 and maxFront, inside the bar rect grown by 'margin' metres
        private bool OverBar(Vector3 tip, float maxFront, float margin, bool holding)
        {
            var local = _moveBar.InverseTransformPoint(tip);
            var s = _moveBar.lossyScale;
            var depth = -local.z * s.z;
            if (depth < -0.06f || depth > maxFront)
                return false;
            var r = _moveBar.rect;
            var mx = margin / Mathf.Max(0.0001f, s.x);
            var my = margin / Mathf.Max(0.0001f, s.y);
            if (local.x < r.xMin - mx || local.x > r.xMax + mx || local.y < r.yMin - my || local.y > r.yMax + my)
                return false;
            // the key block is never a grab zone: a fingertip there types, it does not drag (frame centre is at FrameCy, keys are in canvas coordinates)
            // (once held, the finger may lag over the keys for a moment: the drag keeps going)
            if (holding)
                return true;
            var cy = local.y + FrameCy;
            return Mathf.Abs(local.x) > KeysHalfW || cy > KeysTop || cy < KeysBottom;
        }

        private void Update()
        {
            if (_root == null)
                return;

            _enterT = Mathf.Min(1f, _enterT + Time.unscaledDeltaTime / 0.9f);
            var ease = 1f - Mathf.Pow(1f - _enterT, 3f);
            foreach (var g in _groups)
            {
                if (g != null)
                    g.alpha = ease;
            }

            var kbTarget = _focus != Field.None && !_closing ? 1f : 0f;
            _focusT = Mathf.MoveTowards(_focusT, kbTarget, Time.unscaledDeltaTime * 3.4f);
            var fe = _focusT * _focusT * (3f - 2f * _focusT);
            _kbGroup.alpha = fe;
            _kbGroup.blocksRaycasts = kbTarget > 0f && fe > 0.5f;
            if (_panelT != null)
                _panelT.position = _panelBase + Vector3.up * (FocusLift * fe);
            if (_kbT != null)
                _kbT.position = _kbBase - Vector3.up * (0.10f * (1f - fe));
            foreach (var cg in _chrome)
            {
                if (cg == null)
                    continue;
                if (_rayLogin)
                {
                    // ray layout: the keyboard opens BELOW the card, so START, the language toggle and the credits stay visible and usable
                    // (the learner may press OK on the keyboard, or may not)
                    if (cg.alpha != 1f)
                        cg.alpha = 1f;
                    if (!cg.interactable)
                        cg.interactable = true;
                    if (!cg.blocksRaycasts)
                        cg.blocksRaycasts = true;
                    continue;
                }

                cg.alpha = 1f - fe;
                cg.interactable = fe < 0.3f;
                cg.blocksRaycasts = fe < 0.3f;
            }

            if (_logoGroup != null)
                _logoGroup.alpha = _logoT != null ? ease : ease * (1f - fe); // ray layout: the banner stays visible (it moves under the keyboard)
            if (_logoT != null && _panelT != null && _kbT != null)
            {
                // glued under the card; while the keyboard is open it hangs under the keyboard instead (follows a dragged keyboard too)
                var underCard = _panelT.position - _panelT.up * _logoDrop;
                var underKb = _kbT.position - _kbT.up * _logoKbDrop;
                _logoT.SetPositionAndRotation(Vector3.Lerp(underCard, underKb, fe), Quaternion.Slerp(_panelT.rotation, _kbT.rotation, fe));
            }

            if (_rayLogin)
            {
                UpdateKeyFeedback();
                UpdateRayDot();
            }

            // caret blink
            if (_focus != Field.None)
                Refresh();

            if (_nameErrUntil > 0f && _nameErrUntil < float.MaxValue && Time.unscaledTime > _nameErrUntil)
                ClearNameError();

            // language toggle: the lit segment slides to the chosen language
            var want = Loc.IsBangla ? -98f : 98f;
            _toggleX = Mathf.SmoothDamp(_toggleX, want, ref _toggleV, 0.11f, Mathf.Infinity, Time.unscaledDeltaTime); // eased slide, no snap
            _toggleOn.anchoredPosition = new Vector2(_toggleX, 0f);
            _pop = Mathf.MoveTowards(_pop, 0f, Time.unscaledDeltaTime / 0.24f);
            _toggleOn.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(_pop * Mathf.PI));
            _langBn.SetColor(Loc.IsBangla ? Color.white : new Color(0.55f, 0.65f, 0.75f));
            _langEn.SetColor(Loc.IsBangla ? new Color(0.55f, 0.65f, 0.75f) : Color.white);

            ProbeToggleTouch();
            if (KeyboardDraggable)
                UpdateKeyboardDrag(fe);

            // START breathes
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f);
            _startHot.color = new Color(1f, 1f, 1f, pulse * 0.55f);
            _startRt.localScale = Vector3.one * (1f + pulse * 0.012f);

            // molecules drift and turn
            for (var i = 0; i < _molecules.Count; i++)
            {
                var m = _molecules[i];
                if (m == null)
                    continue;
                m.Rotate(new Vector3(8f + i * 3f, 14f + i * 4f, 5f) * Time.unscaledDeltaTime, Space.Self);
                var lp = m.localPosition;
                lp.y += Mathf.Sin(Time.unscaledTime * (0.5f + i * 0.07f) + i) * 0.0004f;
                m.localPosition = lp;
            }

            for (var i = 0; i < _rings.Count; i++)
                _rings[i].Rotate(0f, 0f, (i == 0 ? 25f : -40f) * Time.unscaledDeltaTime, Space.Self);
        }
    }
}
