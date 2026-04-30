using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class DuoLearnApp : MonoBehaviour
{
    [SerializeField] string _lessonsRemoteUrl = "";

    LessonsJsonRoot _data;
    Font _font;

    CanvasGroup _homeCg;
    CanvasGroup _lessonCg;
    Text _homeStreakNum;
    Text _homeXpNum;
    Transform _lessonListParent;

    Text _lessonTitleText;
    Text _qCounterText;
    Text _promptLabel;
    Text _phraseText;
    RectTransform _progressFill;
    float _progressTrackWidth;
    Transform _choicesParent;
    GameObject _footerGo;
    CanvasGroup _footerCg;
    RectTransform _footerRt;
    Image _footerBg;
    Text _feedbackMsg;
    Button _btnNext;
    Text _btnNextText;

    DuoFeedbackSounds _sounds;
    Coroutine _footerSlideCoroutine;
    Coroutine _questionBuildCoroutine;
    Coroutine _fadeCoroutine;
    Coroutine _homeLayoutCoroutine;
    Coroutine _openLessonFlowCoroutine;
    Coroutine _openLessonQueueCoroutine;
    Coroutine _celebrationCoroutine;

    LessonEntry _lesson;
    int _qIndex;
    bool _answered;
    int _correctShuffled;
    readonly List<ChoiceUi> _choices = new List<ChoiceUi>();

    struct ChoiceUi
    {
        public Button Button;
        public Image Face;
        public Image BottomBar;
        public int ShuffledIndex;
    }

    void Start()
    {
        StartCoroutine(Bootstrap());
    }

    IEnumerator Bootstrap()
    {
        EnsureUiFont();
        string json = null;
        var remote = (_lessonsRemoteUrl ?? "").Trim();
        if (remote.Length > 0)
        {
            using (var req = UnityWebRequest.Get(remote))
            {
                req.timeout = 15;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success &&
                    !string.IsNullOrWhiteSpace(req.downloadHandler?.text))
                    json = req.downloadHandler.text;
                else
                    Debug.LogWarning("[DuoLearn] Não foi possível obter lições pela URL configurada — a usar ficheiro local. " +
                                     (req.error != null ? req.error : req.result.ToString()));
            }
        }

        if (json == null)
        {
            var path = Path.Combine(Application.streamingAssetsPath, "lessons.json");
            if (path.Contains("://") || path.StartsWith("jar:"))
            {
                using (var req = UnityWebRequest.Get(path))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                        json = req.downloadHandler.text;
                }
            }
            else
                json = LessonsRepository.ReadLessonsFileSync(path);
        }

        _data = LessonsRepository.Parse(json ?? "{}");
        if (_data.lessons == null)
            _data.lessons = System.Array.Empty<LessonEntry>();

        var soundGo = new GameObject("FeedbackAudio");
        soundGo.transform.SetParent(transform, false);
        soundGo.AddComponent<AudioSource>();
        _sounds = soundGo.AddComponent<DuoFeedbackSounds>();

        yield return StartCoroutine(BuildUiCo());
        ShowHome();
    }

    IEnumerator BuildUiCo()
    {
        ClearAllLessonUiFieldRefs();
        var destroyedAny = false;
        for (var i = transform.childCount - 1; i >= 0; i--)
        {
            var ch = transform.GetChild(i);
            if (ch != null && ch.name == "Canvas")
            {
                Destroy(ch.gameObject);
                destroyedAny = true;
            }
        }

        if (destroyedAny)
            yield return null;

        CreateUiHierarchy();
    }

    void CreateUiHierarchy()
    {
        var canvasGo = new GameObject("Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        _homeCg = CreatePanel("Home", canvas.transform, true, Color.clear).AddComponent<CanvasGroup>();
        BuildHome(_homeCg.transform);

        _lessonCg = CreatePanel("Lesson", canvas.transform, true, DuoTheme.BgSoft).AddComponent<CanvasGroup>();
        BuildLesson(_lessonCg.transform);
        _lessonCg.alpha = 0f;
        _lessonCg.interactable = false;
        _lessonCg.blocksRaycasts = false;
    }

    static GameObject CreatePanel(string name, Transform parent, bool stretch, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = UIRect(go);
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = color.a > 0.01f;
        return go;
    }

    void BuildHome(Transform root)
    {
        var grad = CreatePanel("Gradient", root, true, Color.white);
        var gradImg = grad.GetComponent<Image>();
        gradImg.sprite = DuoSpriteUtil.VerticalGradient(
            DuoTheme.Blue,
            DuoTheme.Bg,
            new Color(0.118f, 0.29f, 0.478f));
        gradImg.type = Image.Type.Simple;
        gradImg.raycastTarget = false;

        var topHeader = new GameObject("TopHeader");
        topHeader.transform.SetParent(root, false);
        var headerRt = UIRect(topHeader);
        headerRt.anchorMin = new Vector2(0, 1);
        headerRt.anchorMax = new Vector2(1, 1);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.sizeDelta = new Vector2(0, 88);
        headerRt.anchoredPosition = Vector2.zero;

        var top = new GameObject("TopBar");
        top.transform.SetParent(topHeader.transform, false);
        var topRt = UIRect(top);
        topRt.anchorMin = new Vector2(0, 0);
        topRt.anchorMax = new Vector2(1, 1);
        topRt.offsetMin = new Vector2(0, 5);
        topRt.offsetMax = Vector2.zero;
        var topBg = top.AddComponent<Image>();
        topBg.sprite = DuoSpriteUtil.WhiteRounded(64, 64, 18);
        topBg.type = Image.Type.Sliced;
        topBg.color = new Color(0.995f, 0.997f, 1f, 1f);
        topBg.raycastTarget = true;
        var topSh = top.AddComponent<Shadow>();
        topSh.effectColor = new Color(0.08f, 0.16f, 0.28f, 0.14f);
        topSh.effectDistance = new Vector2(0f, -4f);

        var topDivider = new GameObject("TopDivider");
        topDivider.transform.SetParent(topHeader.transform, false);
        var divRt = UIRect(topDivider);
        divRt.anchorMin = new Vector2(0, 0);
        divRt.anchorMax = new Vector2(1, 0);
        divRt.pivot = new Vector2(0.5f, 0f);
        divRt.sizeDelta = new Vector2(0, 4);
        divRt.anchoredPosition = Vector2.zero;
        var divImg = topDivider.AddComponent<Image>();
        divImg.color = DuoTheme.Blue;
        divImg.raycastTarget = false;

        var brandSlot = new GameObject("BrandSlot");
        brandSlot.transform.SetParent(top.transform, false);
        var brandRt = UIRect(brandSlot);
        brandRt.anchorMin = brandRt.anchorMax = new Vector2(0f, 0.5f);
        brandRt.pivot = new Vector2(0f, 0.5f);
        brandRt.anchoredPosition = new Vector2(22f, 0f);
        brandRt.sizeDelta = new Vector2(300f, 68f);

        var brandTxt = AddText(brandSlot.transform, "DuoLearn", 36, FontStyle.Bold, DuoTheme.Green, TextAnchor.MiddleLeft);
        StretchFull(brandTxt.rectTransform);
        if (brandTxt.gameObject.TryGetComponent(out LayoutElement brandLe))
        {
            brandLe.minHeight = 0;
            brandLe.flexibleWidth = 0f;
        }

        var brandGlow = brandTxt.gameObject.AddComponent<Shadow>();
        brandGlow.effectColor = new Color(DuoTheme.Green.r, DuoTheme.Green.g, DuoTheme.Green.b, 0.35f);
        brandGlow.effectDistance = new Vector2(0f, -2f);

        var streakSlot = new GameObject("StreakSlot");
        streakSlot.transform.SetParent(top.transform, false);
        var streakRt = UIRect(streakSlot);
        streakRt.anchorMin = streakRt.anchorMax = new Vector2(0.5f, 0.5f);
        streakRt.pivot = new Vector2(0.5f, 0.5f);
        streakRt.anchoredPosition = Vector2.zero;
        streakRt.sizeDelta = new Vector2(152f, 52f);

        var streakBgGo = new GameObject("StreakBg");
        streakBgGo.transform.SetParent(streakSlot.transform, false);
        StretchFull(UIRect(streakBgGo));
        var streakBg = streakBgGo.AddComponent<Image>();
        streakBg.sprite = DuoSpriteUtil.WhiteRounded(48, 48, 22);
        streakBg.type = Image.Type.Sliced;
        streakBg.color = new Color(1f, 0.97f, 0.91f, 1f);
        streakBg.raycastTarget = false;
        var streakBgSh = streakBgGo.AddComponent<Shadow>();
        streakBgSh.effectColor = new Color(DuoTheme.Orange.r, DuoTheme.Orange.g, DuoTheme.Orange.b, 0.22f);
        streakBgSh.effectDistance = new Vector2(0f, -2f);

        var streakRow = new GameObject("StreakRow");
        streakRow.transform.SetParent(streakSlot.transform, false);
        var streakRowRt = UIRect(streakRow);
        StretchFull(streakRowRt);
        streakRowRt.offsetMin = new Vector2(12f, 5f);
        streakRowRt.offsetMax = new Vector2(-12f, -5f);
        var streakH = streakRow.AddComponent<HorizontalLayoutGroup>();
        streakH.spacing = 4;
        streakH.childAlignment = TextAnchor.MiddleCenter;
        streakH.childForceExpandHeight = true;
        streakH.childForceExpandWidth = false;

        var streakIcon = AddText(streakRow.transform, "🔥", 28, FontStyle.Normal, DuoTheme.Orange, TextAnchor.MiddleCenter);
        if (streakIcon.gameObject.TryGetComponent(out LayoutElement streakIconLe))
            streakIconLe.flexibleWidth = 0f;

        _homeStreakNum = AddText(streakRow.transform, "0", 30, FontStyle.Bold, DuoTheme.Orange, TextAnchor.MiddleCenter);
        if (_homeStreakNum.gameObject.TryGetComponent(out LayoutElement streakNumLe))
            streakNumLe.flexibleWidth = 0f;

        var rightSlot = new GameObject("RightStatsSlot");
        rightSlot.transform.SetParent(top.transform, false);
        var rightRt = UIRect(rightSlot);
        rightRt.anchorMin = rightRt.anchorMax = new Vector2(1f, 0.5f);
        rightRt.pivot = new Vector2(1f, 0.5f);
        rightRt.anchoredPosition = new Vector2(-22f, 0f);
        rightRt.sizeDelta = new Vector2(268f, 52f);

        var xpBgGo = new GameObject("XpChipBg");
        xpBgGo.transform.SetParent(rightSlot.transform, false);
        StretchFull(UIRect(xpBgGo));
        var xpBg = xpBgGo.AddComponent<Image>();
        xpBg.sprite = DuoSpriteUtil.WhiteRounded(48, 48, 22);
        xpBg.type = Image.Type.Sliced;
        xpBg.color = new Color(0.92f, 0.97f, 1f, 1f);
        xpBg.raycastTarget = false;
        var xpBgSh = xpBgGo.AddComponent<Shadow>();
        xpBgSh.effectColor = new Color(DuoTheme.Blue.r, DuoTheme.Blue.g, DuoTheme.Blue.b, 0.2f);
        xpBgSh.effectDistance = new Vector2(0f, -2f);

        var xpRow = new GameObject("XpRow");
        xpRow.transform.SetParent(rightSlot.transform, false);
        var xpRowRt = UIRect(xpRow);
        StretchFull(xpRowRt);
        xpRowRt.offsetMin = new Vector2(12f, 5f);
        xpRowRt.offsetMax = new Vector2(-12f, -5f);
        var xpH = xpRow.AddComponent<HorizontalLayoutGroup>();
        xpH.childAlignment = TextAnchor.MiddleRight;
        xpH.spacing = 8;
        xpH.childForceExpandHeight = true;
        xpH.childForceExpandWidth = false;

        var xpBolt = AddText(xpRow.transform, "⚡", 24, FontStyle.Normal, DuoTheme.Blue, TextAnchor.MiddleCenter);
        if (xpBolt.gameObject.TryGetComponent(out LayoutElement xpBoltLe))
            xpBoltLe.flexibleWidth = 0f;

        var xpLab = AddText(xpRow.transform, "XP", 20, FontStyle.Bold, new Color(0.32f, 0.38f, 0.44f),
            TextAnchor.MiddleCenter);
        if (xpLab.gameObject.TryGetComponent(out LayoutElement xpLabLe))
            xpLabLe.flexibleWidth = 0f;

        _homeXpNum = AddText(xpRow.transform, "0", 28, FontStyle.Bold, DuoTheme.Blue, TextAnchor.MiddleCenter);
        if (_homeXpNum.gameObject.TryGetComponent(out LayoutElement xpNumLe))
            xpNumLe.flexibleWidth = 0f;

        var main = new GameObject("Main");
        main.transform.SetParent(root, false);
        var mainRt = UIRect(main);
        mainRt.anchorMin = new Vector2(0, 0);
        mainRt.anchorMax = new Vector2(1, 1);
        mainRt.offsetMin = new Vector2(24, 32);
        mainRt.offsetMax = new Vector2(-24, -104);
        var mainV = main.AddComponent<VerticalLayoutGroup>();
        mainV.spacing = 12;
        mainV.padding = new RectOffset(4, 4, 4, 24);
        mainV.childAlignment = TextAnchor.UpperCenter;
        mainV.childControlHeight = true;
        mainV.childControlWidth = true;
        mainV.childForceExpandWidth = true;
        mainV.childForceExpandHeight = false;

        var hero = new GameObject("Hero");
        hero.transform.SetParent(main.transform, false);
        var heroLe = hero.AddComponent<LayoutElement>();
        heroLe.minHeight = 212;
        heroLe.flexibleWidth = 1f;

        var heroPanel = new GameObject("HeroPanel");
        heroPanel.transform.SetParent(hero.transform, false);
        StretchFull(UIRect(heroPanel));
        var heroPanelImg = heroPanel.AddComponent<Image>();
        heroPanelImg.sprite = DuoSpriteUtil.WhiteRounded(64, 64, 28);
        heroPanelImg.type = Image.Type.Sliced;
        heroPanelImg.color = new Color(1f, 1f, 1f, 0.17f);
        heroPanelImg.raycastTarget = false;
        var heroPanelSh = heroPanel.AddComponent<Shadow>();
        heroPanelSh.effectColor = new Color(0f, 0f, 0f, 0.3f);
        heroPanelSh.effectDistance = new Vector2(0f, -6f);

        var heroInner = new GameObject("HeroInner");
        heroInner.transform.SetParent(heroPanel.transform, false);
        var heroInnerRt = UIRect(heroInner);
        StretchFull(heroInnerRt);
        heroInnerRt.offsetMin = new Vector2(26f, 24f);
        heroInnerRt.offsetMax = new Vector2(-26f, -24f);
        var heroV = heroInner.AddComponent<VerticalLayoutGroup>();
        heroV.spacing = 14;
        heroV.childAlignment = TextAnchor.MiddleCenter;
        heroV.childControlWidth = true;
        heroV.childForceExpandWidth = true;

        var heroTitle = AddText(heroInner.transform, "Aprenda no seu ritmo", 48, FontStyle.Bold, Color.white,
            TextAnchor.MiddleCenter);
        var heroTitleSh = heroTitle.gameObject.AddComponent<Shadow>();
        heroTitleSh.effectColor = new Color(0f, 0f, 0f, 0.38f);
        heroTitleSh.effectDistance = new Vector2(0f, -3f);

        var heroSub = AddText(heroInner.transform,
            "Lições curtas, feedback na hora — inspirado no que você já conhece.", 27, FontStyle.Normal,
            new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter);
        var heroSubSh = heroSub.gameObject.AddComponent<Shadow>();
        heroSubSh.effectColor = new Color(0f, 0f, 0f, 0.22f);
        heroSubSh.effectDistance = new Vector2(0f, -2f);

        _lessonListParent = main.transform;
        RefreshLessonList();
    }

    void RefreshLessonList()
    {
        for (int i = _lessonListParent.childCount - 1; i >= 0; i--)
        {
            var ch = _lessonListParent.GetChild(i);
            if (ch.name.StartsWith("LessonBtn_"))
                Destroy(ch.gameObject);
        }

        if (_data.lessons == null) return;

        foreach (var le in _data.lessons)
        {
            var slug = le.slug ?? "";
            var btnGo = new GameObject("LessonBtn_" + slug);
            btnGo.transform.SetParent(_lessonListParent, false);
            var lem = btnGo.AddComponent<LayoutElement>();
            lem.minHeight = 88;
            lem.preferredHeight = 96;

            var img = btnGo.AddComponent<Image>();
            img.color = new Color(0.998f, 0.998f, 1f, 1f);
            img.sprite = DuoSpriteUtil.WhiteRounded(48, 48, 16);
            img.type = Image.Type.Sliced;

            var sh = btnGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.1f, 0.2f, 0.22f);
            sh.effectDistance = new Vector2(0f, -5f);

            var edge = btnGo.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 1f, 1f, 0.45f);
            edge.effectDistance = new Vector2(1f, -1f);

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.99f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.93f, 0.96f, 0.98f, 1f);
            btn.colors = colors;

            var row = new GameObject("Row");
            row.transform.SetParent(btnGo.transform, false);
            var rowRt = UIRect(row);
            StretchFull(rowRt);
            rowRt.offsetMin = new Vector2(22f, 14f);
            rowRt.offsetMax = new Vector2(-20f, -14f);
            const float sideSlot = 56f;

            var h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16;
            h.padding = new RectOffset(0, 0, 0, 0);
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;

            var iconWrap = new GameObject("IconWrap");
            iconWrap.transform.SetParent(row.transform, false);
            var iwRt = UIRect(iconWrap);
            iwRt.sizeDelta = new Vector2(sideSlot, sideSlot);
            var iwLe = iconWrap.AddComponent<LayoutElement>();
            iwLe.minWidth = iwLe.preferredWidth = sideSlot;
            iwLe.minHeight = iwLe.preferredHeight = sideSlot;
            iwLe.flexibleWidth = 0f;
            iwLe.flexibleHeight = 0f;
            var iwImg = iconWrap.AddComponent<Image>();
            iwImg.sprite = DuoSpriteUtil.WhiteRounded(32, 32, 14);
            iwImg.type = Image.Type.Sliced;
            iwImg.color = new Color(DuoTheme.Blue.r, DuoTheme.Blue.g, DuoTheme.Blue.b, 0.12f);
            iwImg.raycastTarget = false;
            var iconStr = string.IsNullOrEmpty(le.icon) ? "📘" : le.icon;
            var iconTxt = AddText(iconWrap.transform, iconStr, 34, FontStyle.Normal, DuoTheme.Text,
                TextAnchor.MiddleCenter);
            StretchFull(iconTxt.rectTransform);
            if (iconTxt.gameObject.TryGetComponent(out LayoutElement iconTxtLe))
            {
                iconTxtLe.minWidth = iconTxtLe.preferredWidth = 0;
                iconTxtLe.flexibleWidth = 1f;
                iconTxtLe.minHeight = iconTxtLe.preferredHeight = 0;
                iconTxtLe.flexibleHeight = 1f;
            }
            iconTxt.resizeTextForBestFit = false;
            iconTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            iconTxt.verticalOverflow = VerticalWrapMode.Overflow;

            var texts = new GameObject("Texts");
            texts.transform.SetParent(row.transform, false);
            var te = texts.AddComponent<LayoutElement>();
            te.flexibleWidth = 1f;
            te.flexibleHeight = 0f;
            te.minWidth = 0f;
            var tv = texts.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 4;
            tv.childAlignment = TextAnchor.MiddleLeft;
            tv.childControlWidth = true;
            tv.childControlHeight = true;
            tv.childForceExpandWidth = true;
            tv.childForceExpandHeight = false;
            AddText(texts.transform, le.title ?? "", 31, FontStyle.Bold, DuoTheme.Text, TextAnchor.MiddleLeft);
            AddText(texts.transform, le.subtitle ?? "", 23, FontStyle.Normal, new Color(0.38f, 0.42f, 0.48f),
                TextAnchor.MiddleLeft);

            var chevronWrap = new GameObject("ChevronWrap");
            chevronWrap.transform.SetParent(row.transform, false);
            var cwRt = UIRect(chevronWrap);
            cwRt.sizeDelta = new Vector2(sideSlot, sideSlot);
            var cwLe = chevronWrap.AddComponent<LayoutElement>();
            cwLe.minWidth = cwLe.preferredWidth = sideSlot;
            cwLe.minHeight = cwLe.preferredHeight = sideSlot;
            cwLe.flexibleWidth = 0f;
            cwLe.flexibleHeight = 0f;
            var cwImg = chevronWrap.AddComponent<Image>();
            cwImg.sprite = DuoSpriteUtil.WhiteRounded(32, 32, 20);
            cwImg.type = Image.Type.Sliced;
            cwImg.color = new Color(DuoTheme.Blue.r, DuoTheme.Blue.g, DuoTheme.Blue.b, 0.14f);
            cwImg.raycastTarget = false;
            var chevTxt = AddText(chevronWrap.transform, "›", 32, FontStyle.Bold, DuoTheme.Blue, TextAnchor.MiddleCenter);
            StretchFull(chevTxt.rectTransform);
            if (chevTxt.gameObject.TryGetComponent(out LayoutElement chevTxtLe))
            {
                chevTxtLe.minWidth = chevTxtLe.preferredWidth = 0;
                chevTxtLe.flexibleWidth = 1f;
                chevTxtLe.minHeight = chevTxtLe.preferredHeight = 0;
                chevTxtLe.flexibleHeight = 1f;
            }
            chevTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            chevTxt.verticalOverflow = VerticalWrapMode.Overflow;

            btn.onClick.AddListener(() => OpenLessonBySlug(slug));
        }
    }

    void BuildLesson(Transform root)
    {
        var header = new GameObject("LessonHeader");
        header.transform.SetParent(root, false);
        var hRt = UIRect(header);
        hRt.anchorMin = new Vector2(0, 1);
        hRt.anchorMax = new Vector2(1, 1);
        hRt.pivot = new Vector2(0.5f, 1);
        hRt.sizeDelta = new Vector2(0, 172);
        hRt.anchoredPosition = Vector2.zero;
        var hBg = header.AddComponent<Image>();
        hBg.color = new Color(0.99f, 0.995f, 1f, 1f);
        hBg.raycastTarget = true;
        var hHeadSh = header.AddComponent<Shadow>();
        hHeadSh.effectColor = new Color(0.05f, 0.1f, 0.18f, 0.12f);
        hHeadSh.effectDistance = new Vector2(0f, -4f);

        var hPad = new GameObject("Pad");
        hPad.transform.SetParent(header.transform, false);
        var padRt = UIRect(hPad);
        StretchFull(padRt);
        padRt.offsetMin = new Vector2(18f, 8f);
        padRt.offsetMax = new Vector2(-18f, -11f);
        var v = hPad.AddComponent<VerticalLayoutGroup>();
        v.spacing = 14;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var row1 = new GameObject("Row1");
        row1.transform.SetParent(hPad.transform, false);
        var r1le = row1.AddComponent<LayoutElement>();
        r1le.minHeight = 52f;
        r1le.flexibleHeight = 0f;
        var r1 = row1.AddComponent<HorizontalLayoutGroup>();
        r1.childAlignment = TextAnchor.MiddleCenter;
        r1.spacing = 12;
        r1.childControlWidth = true;
        r1.childControlHeight = true;
        r1.childForceExpandWidth = false;
        r1.childForceExpandHeight = true;

        const float backSlot = 52f;
        var backGo = new GameObject("Back");
        backGo.transform.SetParent(row1.transform, false);
        var backRt = UIRect(backGo);
        backRt.sizeDelta = new Vector2(backSlot, backSlot);
        var backLe = backGo.AddComponent<LayoutElement>();
        backLe.minWidth = backLe.preferredWidth = backSlot;
        backLe.minHeight = backLe.preferredHeight = backSlot;
        backLe.flexibleWidth = 0f;
        backLe.flexibleHeight = 0f;
        var backImg = backGo.AddComponent<Image>();
        backImg.sprite = DuoSpriteUtil.WhiteRounded(32, 32, 16);
        backImg.type = Image.Type.Sliced;
        backImg.color = new Color(0.91f, 0.94f, 0.98f, 1f);
        var backOut = backGo.AddComponent<Outline>();
        backOut.effectColor = new Color(1f, 1f, 1f, 0.5f);
        backOut.effectDistance = new Vector2(1f, -1f);
        var backBtn = backGo.AddComponent<Button>();
        backBtn.targetGraphic = backImg;
        var backCols = backBtn.colors;
        backCols.highlightedColor = new Color(0.95f, 0.97f, 1f, 1f);
        backCols.pressedColor = new Color(0.86f, 0.9f, 0.96f, 1f);
        backBtn.colors = backCols;
        backBtn.onClick.AddListener(ShowHome);
        var backGlyph = AddText(backGo.transform, "✕", 26, FontStyle.Bold, new Color(0.28f, 0.32f, 0.38f),
            TextAnchor.MiddleCenter);
        StretchFull(backGlyph.rectTransform);
        if (backGlyph.gameObject.TryGetComponent(out LayoutElement backGlLe))
        {
            backGlLe.minWidth = backGlLe.preferredWidth = 0;
            backGlLe.flexibleWidth = 1f;
            backGlLe.minHeight = backGlLe.preferredHeight = 0;
            backGlLe.flexibleHeight = 1f;
        }

        _lessonTitleText = AddText(row1.transform, "", 30, FontStyle.Bold, DuoTheme.Text, TextAnchor.MiddleLeft);
        _lessonTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
        var titleLe = _lessonTitleText.gameObject.GetComponent<LayoutElement>();
        if (titleLe == null) titleLe = _lessonTitleText.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.minWidth = 80f;
        titleLe.flexibleHeight = 0f;

        var counterPill = new GameObject("CounterPill");
        counterPill.transform.SetParent(row1.transform, false);
        var cpRt = UIRect(counterPill);
        cpRt.sizeDelta = new Vector2(88f, 44f);
        var cpLe = counterPill.AddComponent<LayoutElement>();
        cpLe.minWidth = cpLe.preferredWidth = 88f;
        cpLe.minHeight = cpLe.preferredHeight = 44f;
        cpLe.flexibleWidth = 0f;
        cpLe.flexibleHeight = 0f;
        var cpBg = counterPill.AddComponent<Image>();
        cpBg.sprite = DuoSpriteUtil.WhiteRounded(32, 32, 18);
        cpBg.type = Image.Type.Sliced;
        cpBg.color = new Color(DuoTheme.Blue.r, DuoTheme.Blue.g, DuoTheme.Blue.b, 0.14f);
        cpBg.raycastTarget = false;
        var cpSh = counterPill.AddComponent<Shadow>();
        cpSh.effectColor = new Color(DuoTheme.Blue.r, DuoTheme.Blue.g, DuoTheme.Blue.b, 0.18f);
        cpSh.effectDistance = new Vector2(0f, -2f);

        _qCounterText = AddText(counterPill.transform, "1 / 5", 21, FontStyle.Bold, DuoTheme.BlueDark,
            TextAnchor.MiddleCenter);
        var cqRt = _qCounterText.rectTransform;
        StretchFull(cqRt);
        cqRt.offsetMin = new Vector2(6f, 2f);
        cqRt.offsetMax = new Vector2(-6f, -2f);
        if (_qCounterText.gameObject.TryGetComponent(out LayoutElement cqTxtLe))
        {
            cqTxtLe.minWidth = cqTxtLe.preferredWidth = 0;
            cqTxtLe.flexibleWidth = 1f;
            cqTxtLe.minHeight = cqTxtLe.preferredHeight = 0;
            cqTxtLe.flexibleHeight = 1f;
        }
        _qCounterText.horizontalOverflow = HorizontalWrapMode.Overflow;

        var row2 = new GameObject("Row2");
        row2.transform.SetParent(hPad.transform, false);
        var r2le = row2.AddComponent<LayoutElement>();
        r2le.minHeight = 22f;
        r2le.flexibleHeight = 0f;
        var r2 = row2.AddComponent<HorizontalLayoutGroup>();
        r2.childAlignment = TextAnchor.MiddleCenter;
        r2.childControlWidth = true;
        r2.childControlHeight = true;
        r2.childForceExpandWidth = true;
        r2.childForceExpandHeight = false;

        var trackGo = new GameObject("ProgressTrack");
        trackGo.transform.SetParent(row2.transform, false);
        var trackLe = trackGo.AddComponent<LayoutElement>();
        trackLe.flexibleWidth = 1f;
        trackLe.minHeight = 18f;
        trackLe.preferredHeight = 18f;
        var trackRt = UIRect(trackGo);
        trackRt.sizeDelta = new Vector2(0, 18);
        var trackImg = trackGo.AddComponent<Image>();
        trackImg.color = new Color(0.88f, 0.91f, 0.94f, 1f);
        trackImg.sprite = DuoSpriteUtil.WhiteRounded(32, 32, 9);
        trackImg.type = Image.Type.Sliced;

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(trackGo.transform, false);
        _progressFill = UIRect(fillGo);
        _progressFill.anchorMin = new Vector2(0, 0);
        _progressFill.anchorMax = new Vector2(0, 1);
        _progressFill.pivot = new Vector2(0, 0.5f);
        _progressFill.sizeDelta = new Vector2(0, 0);
        _progressFill.anchoredPosition = Vector2.zero;
        var fillImg = fillGo.AddComponent<Image>();
        fillImg.color = new Color(0.78f, 0.8f, 0.82f, 1f);
        fillImg.sprite = DuoSpriteUtil.WhiteRounded(32, 32, 9);
        fillImg.type = Image.Type.Sliced;

        var hDivider = new GameObject("HeaderDivider");
        hDivider.transform.SetParent(header.transform, false);
        var hdRt = UIRect(hDivider);
        hdRt.anchorMin = new Vector2(0, 0);
        hdRt.anchorMax = new Vector2(1, 0);
        hdRt.pivot = new Vector2(0.5f, 0f);
        hdRt.sizeDelta = new Vector2(0, 3);
        hdRt.anchoredPosition = Vector2.zero;
        var hdImg = hDivider.AddComponent<Image>();
        hdImg.color = DuoTheme.Blue;
        hdImg.raycastTarget = false;

        var body = new GameObject("Body");
        body.transform.SetParent(root, false);
        var bRt = UIRect(body);
        bRt.anchorMin = new Vector2(0, 0);
        bRt.anchorMax = new Vector2(1, 1);
        bRt.offsetMin = new Vector2(20, 130);
        bRt.offsetMax = new Vector2(-20, -208);

        var card = CreatePanel("Card", body.transform, true, DuoTheme.Card);
        var cardImg = card.GetComponent<Image>();
        cardImg.sprite = DuoSpriteUtil.WhiteRounded(64, 64, 14);
        cardImg.type = Image.Type.Sliced;
        var outline = card.AddComponent<Outline>();
        outline.effectColor = DuoTheme.Border;
        outline.effectDistance = new Vector2(2, 2);

        var cardPad = new GameObject("Pad");
        cardPad.transform.SetParent(card.transform, false);
        var cRt = UIRect(cardPad);
        StretchFull(cRt);
        cRt.offsetMin = new Vector2(28, 28);
        cRt.offsetMax = new Vector2(-28, -28);
        var cv = cardPad.AddComponent<VerticalLayoutGroup>();
        cv.spacing = 16;
        cv.childAlignment = TextAnchor.UpperLeft;

        _promptLabel = AddText(cardPad.transform, "", 20, FontStyle.Bold, new Color(0.5f, 0.5f, 0.5f),
            TextAnchor.UpperLeft);
        _promptLabel.gameObject.AddComponent<LayoutElement>().minHeight = 32;

        _phraseText = AddText(cardPad.transform, "", 44, FontStyle.Bold, DuoTheme.Text, TextAnchor.UpperLeft);
        var phraseLe = _phraseText.gameObject.AddComponent<LayoutElement>();
        phraseLe.minHeight = 64;
        phraseLe.flexibleWidth = 1f;

        var choicesGo = new GameObject("Choices");
        choicesGo.transform.SetParent(cardPad.transform, false);
        var chRt = UIRect(choicesGo);
        chRt.sizeDelta = new Vector2(0, 0);
        var chV = choicesGo.AddComponent<VerticalLayoutGroup>();
        chV.spacing = 10;
        chV.padding = new RectOffset(0, 0, 4, 0);
        chV.childControlHeight = true;
        chV.childControlWidth = true;
        chV.childForceExpandWidth = true;
        chV.childForceExpandHeight = false;
        var chLe = choicesGo.AddComponent<LayoutElement>();
        chLe.flexibleWidth = 1f;
        chLe.minHeight = 1;
        _choicesParent = choicesGo.transform;

        BuildLessonFooter(root);
    }

    void BuildLessonFooter(Transform lessonPanelRoot)
    {
        _footerGo = new GameObject("FeedbackFooter");
        _footerGo.transform.SetParent(lessonPanelRoot, false);
        _footerGo.transform.SetAsLastSibling();
        _footerRt = UIRect(_footerGo);
        _footerRt.anchorMin = new Vector2(0, 0);
        _footerRt.anchorMax = new Vector2(1, 0);
        _footerRt.pivot = new Vector2(0.5f, 0);
        _footerRt.sizeDelta = new Vector2(0, 120);
        _footerRt.anchoredPosition = new Vector2(0, -140);
        _footerBg = _footerGo.AddComponent<Image>();
        _footerBg.color = Color.white;
        _footerBg.raycastTarget = true;
        var fSh = _footerGo.AddComponent<Shadow>();
        fSh.effectColor = new Color(0, 0, 0, 0.06f);
        fSh.effectDistance = new Vector2(0, 6);

        _footerCg = _footerGo.AddComponent<CanvasGroup>();
        _footerCg.alpha = 1f;
        _footerCg.interactable = true;
        _footerCg.blocksRaycasts = false;

        var fRow = new GameObject("Row");
        fRow.transform.SetParent(_footerGo.transform, false);
        var fRowRt = UIRect(fRow);
        StretchFull(fRowRt);
        fRowRt.offsetMin = new Vector2(24, 20);
        fRowRt.offsetMax = new Vector2(-24, -20);
        var fh = fRow.AddComponent<HorizontalLayoutGroup>();
        fh.childAlignment = TextAnchor.MiddleCenter;
        fh.spacing = 16;
        fh.childControlWidth = true;
        fh.childControlHeight = true;
        fh.childForceExpandWidth = false;
        fh.childForceExpandHeight = true;

        _feedbackMsg = AddText(fRow.transform, "", 30, FontStyle.Bold, DuoTheme.GreenDark, TextAnchor.MiddleLeft);
        if (_feedbackMsg.gameObject.TryGetComponent(out LayoutElement fmLe))
            fmLe.flexibleWidth = 1f;

        var nextGo = new GameObject("Next");
        nextGo.transform.SetParent(fRow.transform, false);
        var nextImg = nextGo.AddComponent<Image>();
        nextImg.color = DuoTheme.Green;
        nextImg.sprite = DuoSpriteUtil.WhiteRounded(48, 48, 16);
        nextImg.type = Image.Type.Sliced;
        var nextSh = nextGo.AddComponent<Shadow>();
        nextSh.effectColor = DuoTheme.GreenDark;
        nextSh.effectDistance = new Vector2(0, -4);
        _btnNext = nextGo.AddComponent<Button>();
        _btnNext.targetGraphic = nextImg;
        var nextLe = nextGo.AddComponent<LayoutElement>();
        nextLe.minWidth = 268;
        nextLe.preferredWidth = 288;
        nextLe.minHeight = 52;
        nextLe.preferredHeight = 56;
        nextLe.flexibleWidth = 0f;
        nextLe.flexibleHeight = 0f;
        _btnNextText = AddText(nextGo.transform, "Continuar", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        StretchFull(_btnNextText.rectTransform);
        _btnNextText.rectTransform.offsetMin = new Vector2(14f, 6f);
        _btnNextText.rectTransform.offsetMax = new Vector2(-14f, -6f);
        _btnNextText.horizontalOverflow = HorizontalWrapMode.Overflow;
        _btnNextText.verticalOverflow = VerticalWrapMode.Truncate;
        if (_btnNextText.gameObject.TryGetComponent(out LayoutElement nextTxtLe))
        {
            nextTxtLe.minWidth = 0;
            nextTxtLe.preferredWidth = -1;
            nextTxtLe.flexibleWidth = 1f;
            nextTxtLe.minHeight = 0;
            nextTxtLe.flexibleHeight = 1f;
        }
        _btnNext.onClick.AddListener(OnContinue);
    }

    static RectTransform UIRect(GameObject go)
    {
        if (go.transform is RectTransform existing)
            return existing;
        return go.AddComponent<RectTransform>();
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void EnsureUiFont()
    {
        if (_font != null)
            return;
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null)
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (_font == null)
        {
            try
            {
                _font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Arial", "Segoe UI", "Liberation Sans", "Helvetica", "DejaVu Sans" }, 32);
            }
            catch
            {
            }
        }

        if (_font == null)
        {
            try
            {
                _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            }
            catch
            {
            }
        }
    }

    Text AddText(Transform parent, string msg, int size, FontStyle style, Color color, TextAnchor align)
    {
        EnsureUiFont();
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = _font;
        t.text = msg;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = align switch
        {
            TextAnchor.MiddleCenter => TextAnchor.MiddleCenter,
            TextAnchor.MiddleRight => TextAnchor.MiddleRight,
            TextAnchor.MiddleLeft => TextAnchor.MiddleLeft,
            TextAnchor.UpperLeft => TextAnchor.UpperLeft,
            _ => TextAnchor.MiddleLeft
        };
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        var le = go.AddComponent<LayoutElement>();
        le.minHeight = size + 8;
        le.preferredWidth = -1;
        return t;
    }

    void StopTrackedUiCoroutines(bool stopOpenLessonQueue = true)
    {
        if (stopOpenLessonQueue && _openLessonQueueCoroutine != null)
        {
            StopCoroutine(_openLessonQueueCoroutine);
            _openLessonQueueCoroutine = null;
        }

        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        if (_homeLayoutCoroutine != null)
        {
            StopCoroutine(_homeLayoutCoroutine);
            _homeLayoutCoroutine = null;
        }

        if (_openLessonFlowCoroutine != null)
        {
            StopCoroutine(_openLessonFlowCoroutine);
            _openLessonFlowCoroutine = null;
        }

        if (_celebrationCoroutine != null)
        {
            StopCoroutine(_celebrationCoroutine);
            _celebrationCoroutine = null;
        }

        StopFooterSlide();
        if (_questionBuildCoroutine != null)
        {
            StopCoroutine(_questionBuildCoroutine);
            _questionBuildCoroutine = null;
        }
    }

    void ShowHome()
    {
        StopTrackedUiCoroutines();
        if (_btnNext != null)
        {
            _btnNext.onClick.RemoveAllListeners();
            _btnNext.onClick.AddListener(OnContinue);
        }

        if (_homeStreakNum != null)
            _homeStreakNum.text = ProgressPrefs.Streak.ToString();
        if (_homeXpNum != null)
            _homeXpNum.text = ProgressPrefs.Xp.ToString();
        _fadeCoroutine = StartCoroutine(FadePanelsRunner(true));
        if (_footerGo != null)
            _footerGo.SetActive(false);
        _homeLayoutCoroutine = StartCoroutine(DeferredHomeListLayoutRunner());
    }

    IEnumerator FadePanelsRunner(bool home)
    {
        yield return FadePanels(home);
        _fadeCoroutine = null;
    }

    IEnumerator DeferredHomeListLayoutRunner()
    {
        yield return new WaitForEndOfFrame();
        if (_lessonListParent is RectTransform listRt && listRt != null && listRt.gameObject != null &&
            listRt.IsChildOf(transform))
            SafeRebuildLayout(listRt);
        _homeLayoutCoroutine = null;
    }

    static void SafeRebuildLayout(RectTransform rt)
    {
        if (rt == null || rt.gameObject == null)
            return;
        try
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }
        catch (MissingReferenceException)
        {
        }
    }

    bool LessonUiReady()
    {
        return _btnNext != null && _footerGo != null && _lessonTitleText != null && _qCounterText != null &&
               _homeCg != null && _lessonCg != null && _promptLabel != null &&
               _phraseText != null && _choicesParent != null && _footerRt != null && _footerCg != null;
    }

    string LessonUiMissingParts()
    {
        var parts = new List<string>(16);
        if (_btnNext == null) parts.Add("_btnNext");
        if (_footerGo == null) parts.Add("_footerGo");
        if (_lessonTitleText == null) parts.Add("_lessonTitleText");
        if (_qCounterText == null) parts.Add("_qCounterText");
        if (_homeCg == null) parts.Add("_homeCg");
        if (_lessonCg == null) parts.Add("_lessonCg");
        if (_promptLabel == null) parts.Add("_promptLabel");
        if (_phraseText == null) parts.Add("_phraseText");
        if (_choicesParent == null) parts.Add("_choicesParent");
        if (_footerRt == null) parts.Add("_footerRt");
        if (_footerCg == null) parts.Add("_footerCg");
        return parts.Count == 0 ? "(nenhum — estado estranho)" : string.Join(", ", parts);
    }

    void ClearAllLessonUiFieldRefs()
    {
        _homeCg = null;
        _lessonCg = null;
        _btnNext = null;
        _footerGo = null;
        _lessonTitleText = null;
        _homeStreakNum = null;
        _homeXpNum = null;
        _lessonListParent = null;
        _progressFill = null;
        _choicesParent = null;
        _feedbackMsg = null;
        _btnNextText = null;
        _footerCg = null;
        _footerRt = null;
        _footerBg = null;
        _promptLabel = null;
        _phraseText = null;
        _qCounterText = null;
    }

    void SetLessonQuestionCounter(int current, int total)
    {
        if (_qCounterText != null)
            _qCounterText.text = current.ToString() + " / " + total.ToString();
    }

    void StopCanvasTouchingCoroutinesExceptOpenFlow()
    {
        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        if (_homeLayoutCoroutine != null)
        {
            StopCoroutine(_homeLayoutCoroutine);
            _homeLayoutCoroutine = null;
        }

        if (_celebrationCoroutine != null)
        {
            StopCoroutine(_celebrationCoroutine);
            _celebrationCoroutine = null;
        }

        StopFooterSlide();
        if (_questionBuildCoroutine != null)
        {
            StopCoroutine(_questionBuildCoroutine);
            _questionBuildCoroutine = null;
        }
    }

    IEnumerator RecoverLessonUiCanvasCo()
    {
        StopCanvasTouchingCoroutinesExceptOpenFlow();
        yield return null;

        yield return StartCoroutine(BuildUiCo());
        EnsureUiFont();
        if (_homeStreakNum != null)
            _homeStreakNum.text = ProgressPrefs.Streak.ToString();
        if (_homeXpNum != null)
            _homeXpNum.text = ProgressPrefs.Xp.ToString();
        if (_lessonCg != null)
        {
            _lessonCg.alpha = 0f;
            _lessonCg.interactable = false;
            _lessonCg.blocksRaycasts = false;
        }

        if (_homeCg != null)
        {
            _homeCg.alpha = 1f;
            _homeCg.interactable = true;
            _homeCg.blocksRaycasts = true;
        }

        if (_footerGo != null)
            _footerGo.SetActive(false);
    }

    void OpenLessonBySlug(string slug)
    {
        var le = ResolveLessonBySlug(slug);
        if (le == null)
        {
            Debug.LogWarning("[DuoLearn] Lição não encontrada: " + slug);
            return;
        }

        if (_openLessonQueueCoroutine != null)
        {
            StopCoroutine(_openLessonQueueCoroutine);
            _openLessonQueueCoroutine = null;
        }

        _openLessonQueueCoroutine = StartCoroutine(OpenLessonQueuedCo(le));
    }

    IEnumerator OpenLessonQueuedCo(LessonEntry le)
    {
        StopTrackedUiCoroutines(false);
        _openLessonFlowCoroutine = StartCoroutine(OpenLessonFlowRunner(le));
        _openLessonQueueCoroutine = null;
        yield break;
    }

    IEnumerator OpenLessonFlowRunner(LessonEntry lesson)
    {
        yield return OpenLessonFlow(lesson);
        _openLessonFlowCoroutine = null;
    }

    LessonEntry ResolveLessonBySlug(string slug)
    {
        if (string.IsNullOrEmpty(slug) || _data?.lessons == null)
            return null;
        foreach (var l in _data.lessons)
        {
            if (l != null && l.slug == slug)
                return l;
        }

        return null;
    }

    IEnumerator OpenLessonFlow(LessonEntry lesson)
    {
        if (lesson == null || string.IsNullOrEmpty(lesson.slug))
        {
            Debug.LogWarning("[DuoLearn] Lição inválida.");
            yield break;
        }

        if (!LessonUiReady())
        {
            Debug.LogWarning("[DuoLearn] UI não pronta (" + LessonUiMissingParts() + ") — a repor o Canvas.");
            yield return StartCoroutine(RecoverLessonUiCanvasCo());
            if (!LessonUiReady())
            {
                Debug.LogError("[DuoLearn] UI continua incompleta após recuperação: " + LessonUiMissingParts() +
                               " Pare o Play e abra Assets/Scenes/Main.unity com o objeto DuoLearnApp.");
                yield break;
            }
        }

        yield return null;

        var resolved = LessonsRepository.EnsureLessonPlayable(ResolveLessonBySlug(lesson.slug) ?? lesson);
        if (resolved.questions == null || resolved.questions.Length == 0)
        {
            Debug.LogWarning("[DuoLearn] Lição sem perguntas (slug: " + lesson.slug + ").");
            yield break;
        }

        if (_lessonTitleText == null || _qCounterText == null || _btnNext == null || _footerGo == null)
            yield break;

        _lesson = resolved;
        _qIndex = 0;
        _lessonTitleText.text = resolved.title ?? "";
        SetLessonQuestionCounter(1, resolved.questions.Length);
        _btnNext.onClick.RemoveAllListeners();
        _btnNext.onClick.AddListener(OnContinue);
        _footerGo.SetActive(true);
        if (_footerRt != null)
            _footerRt.anchoredPosition = new Vector2(0, -140);
        if (_footerCg != null)
            _footerCg.blocksRaycasts = false;
        yield return StartCoroutine(FadePanels(false));
        yield return StartCoroutine(OpenLessonLayoutThenQuestion());
    }

    IEnumerator OpenLessonLayoutThenQuestion()
    {
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        try
        {
            if (_progressFill != null && _progressFill.parent is RectTransform track)
                _progressTrackWidth = Mathf.Max(1f, track.rect.width);
        }
        catch (MissingReferenceException)
        {
            _progressTrackWidth = 400f;
        }

        RenderQuestion();
        if (_questionBuildCoroutine != null)
            yield return _questionBuildCoroutine;
    }

    IEnumerator FadePanels(bool home)
    {
        if (_homeCg == null || _lessonCg == null)
            yield break;

        if (home)
        {
            _homeCg.interactable = true;
            _homeCg.blocksRaycasts = true;
            _lessonCg.interactable = false;
            _lessonCg.blocksRaycasts = false;
        }
        else
        {
            _homeCg.interactable = false;
            _homeCg.blocksRaycasts = false;
            _lessonCg.interactable = true;
            _lessonCg.blocksRaycasts = true;
        }

        float t = 0f;
        const float d = 0.22f;
        float a0h = _homeCg.alpha;
        float a0l = _lessonCg.alpha;
        while (t < d)
        {
            if (_homeCg == null || _lessonCg == null)
                yield break;
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0, 1, t / d);
            _homeCg.alpha = Mathf.Lerp(a0h, home ? 1f : 0f, u);
            _lessonCg.alpha = Mathf.Lerp(a0l, home ? 0f : 1f, u);
            yield return null;
        }

        if (_homeCg == null || _lessonCg == null)
            yield break;

        _homeCg.alpha = home ? 1f : 0f;
        _lessonCg.alpha = home ? 0f : 1f;
        _homeCg.interactable = home;
        _homeCg.blocksRaycasts = home;
        _lessonCg.interactable = !home;
        _lessonCg.blocksRaycasts = !home;

        if (!home)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            try
            {
                if (_progressFill != null && _progressFill.parent is RectTransform track)
                    _progressTrackWidth = Mathf.Max(1f, track.rect.width);
            }
            catch (MissingReferenceException)
            {
                _progressTrackWidth = 400f;
            }
        }
    }

    void RenderQuestion()
    {
        StopFooterSlide();
        if (_questionBuildCoroutine != null)
        {
            StopCoroutine(_questionBuildCoroutine);
            _questionBuildCoroutine = null;
        }

        _questionBuildCoroutine = StartCoroutine(RenderQuestionCo());
    }

    IEnumerator RenderQuestionCo()
    {
        EnsureUiFont();
        if (_lesson == null || _lesson.questions == null || _lesson.questions.Length == 0)
        {
            _questionBuildCoroutine = null;
            yield break;
        }

        if (_promptLabel == null || _phraseText == null || _choicesParent == null)
        {
            _questionBuildCoroutine = null;
            yield break;
        }

        if (_promptLabel.font == null)
            _promptLabel.font = _font;
        if (_phraseText.font == null)
            _phraseText.font = _font;

        ClearChoices();

        _answered = false;
        if (_btnNext != null)
            _btnNext.gameObject.SetActive(false);
        if (_footerCg != null)
            _footerCg.blocksRaycasts = false;
        if (_footerRt != null)
            _footerRt.anchoredPosition = new Vector2(0, -140);
        if (_footerBg != null)
            _footerBg.color = Color.white;
        if (_footerGo != null)
        {
            var prevOut = _footerGo.GetComponent<Outline>();
            if (prevOut != null)
                Destroy(prevOut);
        }

        if (_feedbackMsg != null)
            _feedbackMsg.color = DuoTheme.Text;

        var total = _lesson.questions?.Length ?? 0;
        if (total <= 0)
        {
            _questionBuildCoroutine = null;
            ShowComplete();
            yield break;
        }

        if (_qIndex >= total)
        {
            _questionBuildCoroutine = null;
            ShowComplete();
            yield break;
        }

        var q = _lesson.questions[_qIndex];
        if (q == null)
        {
            _promptLabel.text = "PERGUNTA INVÁLIDA";
            _phraseText.text = "Avance ou volte ao início.";
            _phraseText.fontSize = 22;
            _questionBuildCoroutine = null;
            yield break;
        }

        _promptLabel.text = string.IsNullOrEmpty(q.prompt)
            ? "ESCOLHA A OPÇÃO CORRETA"
            : q.prompt.ToUpperInvariant();
        var phrase = q.phrase ?? "";
        _phraseText.text = phrase;
        _phraseText.fontSize = string.IsNullOrEmpty(phrase) ? 22 : 48;
        _phraseText.resizeTextForBestFit = false;

        float ratio = total > 0 ? _qIndex / (float)total : 0f;
        SetProgressVisual(ratio);
        if (_progressFill != null && _progressFill.TryGetComponent(out Image fillProgress))
            fillProgress.color = ratio > 0.001f ? DuoTheme.Green : new Color(0.78f, 0.8f, 0.82f, 1f);

        SetLessonQuestionCounter(Mathf.Min(_qIndex + 1, total), total);

        var labels = new List<string>();
        if (q.choices?.items != null)
            labels.AddRange(q.choices.items);
        int nCh = labels.Count;
        if (nCh < 2)
        {
            _promptLabel.text = "DADOS INCOMPLETOS";
            _phraseText.text = "Esta pergunta não tem opções válidas.";
            _phraseText.fontSize = 22;
            Debug.LogWarning("[DuoLearn] Pergunta sem opções (slug " + (_lesson?.slug ?? "?") + ", índice " + _qIndex +
                             ").");
            _questionBuildCoroutine = null;
            yield break;
        }

        var order = ShuffleIndices(nCh);
        _correctShuffled = -1;
        for (int i = 0; i < order.Length; i++)
        {
            if (order[i] == q.correct)
            {
                _correctShuffled = i;
                break;
            }
        }

        for (int btnPos = 0; btnPos < order.Length; btnPos++)
        {
            int orig = order[btnPos];
            var text = labels[orig];
            var go = new GameObject("Choice_" + btnPos);
            go.transform.SetParent(_choicesParent, false);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 60;
            le.preferredHeight = 72;

            var img = go.AddComponent<Image>();
            img.color = Color.white;
            img.sprite = DuoSpriteUtil.WhiteRounded(48, 48, 16);
            img.type = Image.Type.Sliced;

            var sh = go.AddComponent<Shadow>();
            sh.effectColor = DuoTheme.Border;
            sh.effectDistance = new Vector2(0, -3);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f);
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
            btn.colors = colors;

            var bottom = new GameObject("Bottom");
            bottom.transform.SetParent(go.transform, false);
            var bRt = UIRect(bottom);
            bRt.anchorMin = new Vector2(0, 0);
            bRt.anchorMax = new Vector2(1, 0);
            bRt.pivot = new Vector2(0.5f, 0);
            bRt.sizeDelta = new Vector2(0, 4);
            bRt.anchoredPosition = Vector2.zero;
            var bImg = bottom.AddComponent<Image>();
            bImg.color = DuoTheme.Border;
            bImg.raycastTarget = false;

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txtRt = UIRect(txtGo);
            StretchFull(txtRt);
            txtRt.offsetMin = new Vector2(18, 10);
            txtRt.offsetMax = new Vector2(-18, -14);
            var txt = txtGo.AddComponent<Text>();
            EnsureUiFont();
            txt.font = _font;
            txt.text = text;
            txt.fontSize = 28;
            txt.fontStyle = FontStyle.Bold;
            txt.color = DuoTheme.Text;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;

            int picked = btnPos;
            btn.onClick.AddListener(() => OnPick(picked));

            _choices.Add(new ChoiceUi
            {
                Button = btn,
                Face = img,
                BottomBar = bImg,
                ShuffledIndex = btnPos
            });
        }

        if (_choicesParent != null && _choicesParent is RectTransform choicesRt)
            SafeRebuildLayout(choicesRt);

        try
        {
            Canvas.ForceUpdateCanvases();
        }
        catch (MissingReferenceException)
        {
        }

        _questionBuildCoroutine = null;
        yield break;
    }

    void StopFooterSlide()
    {
        if (_footerSlideCoroutine == null)
            return;
        StopCoroutine(_footerSlideCoroutine);
        _footerSlideCoroutine = null;
    }

    static int[] ShuffleIndices(int n)
    {
        var a = new int[n];
        for (int i = 0; i < n; i++) a[i] = i;
        for (int j = n - 1; j > 0; j--)
        {
            int k = Random.Range(0, j + 1);
            (a[j], a[k]) = (a[k], a[j]);
        }

        return a;
    }

    void ClearChoices()
    {
        if (_choicesParent != null)
        {
            for (int i = _choicesParent.childCount - 1; i >= 0; i--)
            {
                var ch = _choicesParent.GetChild(i);
                if (ch != null)
                    DestroyImmediate(ch.gameObject);
            }
        }

        _choices.Clear();
    }

    void SetProgressVisual(float t)
    {
        if (_progressFill == null)
            return;
        try
        {
            t = Mathf.Clamp01(t);
            if (_progressTrackWidth <= 1f && _progressFill.parent is RectTransform tr)
                _progressTrackWidth = Mathf.Max(1f, tr.rect.width);
            _progressFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _progressTrackWidth * t);
        }
        catch (MissingReferenceException)
        {
            _progressTrackWidth = 400f;
        }
    }

    void OnPick(int picked)
    {
        if (_answered) return;
        _answered = true;
        bool ok = picked == _correctShuffled;

        foreach (var c in _choices)
        {
            c.Button.interactable = false;
            if (c.ShuffledIndex == _correctShuffled)
            {
                c.Face.color = HexToColor("#d7ffb8");
                var o = c.Face.gameObject.GetComponent<Outline>();
                if (o == null) o = c.Face.gameObject.AddComponent<Outline>();
                o.effectColor = DuoTheme.GreenDark;
                o.effectDistance = new Vector2(2, 2);
                c.BottomBar.color = DuoTheme.GreenDark;
            }
        }

        if (!ok)
        {
            var wrong = _choices.Find(c => c.ShuffledIndex == picked);
            if (wrong.Face != null)
            {
                wrong.Face.color = HexToColor("#ffdfe0");
                var o = wrong.Face.gameObject.GetComponent<Outline>();
                if (o == null) o = wrong.Face.gameObject.AddComponent<Outline>();
                o.effectColor = DuoTheme.RedDark;
                o.effectDistance = new Vector2(2, 2);
                wrong.BottomBar.color = DuoTheme.RedDark;
            }

            _sounds.PlayWrong();
        }
        else
            _sounds.PlayCorrect();

        _footerBg.color = ok ? HexToColor("#d7ffb8") : HexToColor("#ffdfe0");
        var fOut = _footerGo.GetComponent<Outline>();
        if (fOut == null) fOut = _footerGo.AddComponent<Outline>();
        fOut.effectColor = ok ? DuoTheme.Green : DuoTheme.Red;
        fOut.effectDistance = new Vector2(0, 2);

        _feedbackMsg.text = ok ? "Excelente!" : "Resposta errada";
        _feedbackMsg.color = ok ? DuoTheme.GreenDark : DuoTheme.RedDark;
        _feedbackMsg.fontSize = ok ? 32 : 30;

        _btnNextText.text = "Continuar";
        _btnNext.gameObject.SetActive(true);
        _footerCg.blocksRaycasts = true;
        StopFooterSlide();
        _footerSlideCoroutine = StartCoroutine(AnimateFooterIn());
    }

    static Color HexToColor(string hx)
    {
        return ColorUtility.TryParseHtmlString(hx, out var c) ? c : Color.white;
    }

    IEnumerator AnimateFooterIn()
    {
        float y = -140;
        float target = 0;
        float t = 0f;
        const float d = 0.28f;
        while (t < d)
        {
            if (_footerRt == null)
                yield break;
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0, 1, t / d);
            _footerRt.anchoredPosition = new Vector2(0, Mathf.Lerp(y, target, u));
            yield return null;
        }

        if (_footerRt != null)
            _footerRt.anchoredPosition = new Vector2(0, target);
        _footerSlideCoroutine = null;
    }

    void ShowComplete()
    {
        StopFooterSlide();
        if (_celebrationCoroutine != null)
        {
            StopCoroutine(_celebrationCoroutine);
            _celebrationCoroutine = null;
        }

        _celebrationCoroutine = StartCoroutine(ShowCompleteRunner());
    }

    IEnumerator ShowCompleteRunner()
    {
        yield return ShowCompleteCo();
        _celebrationCoroutine = null;
    }

    IEnumerator ShowCompleteCo()
    {
        ClearChoices();
        yield return null;

        _promptLabel.text = "Lição concluída";
        _phraseText.text = "Bom trabalho! 🎉";
        _phraseText.fontSize = 36;
        SetProgressVisual(1f);
        if (_progressFill != null && _progressFill.TryGetComponent(out Image fillDone))
            fillDone.color = DuoTheme.Green;
        var nDone = _lesson.questions?.Length ?? 0;
        SetLessonQuestionCounter(nDone, nDone);

        _footerBg.color = HexToColor("#d7ffb8");
        var fOut = _footerGo.GetComponent<Outline>();
        if (fOut == null) fOut = _footerGo.AddComponent<Outline>();
        fOut.effectColor = DuoTheme.Green;
        _feedbackMsg.text = "Ganhou XP nesta lição!";
        _feedbackMsg.color = DuoTheme.GreenDark;
        _feedbackMsg.fontSize = 30;
        _btnNextText.text = "Voltar ao início";
        if (_btnNext != null)
        {
            _btnNext.gameObject.SetActive(true);
            _btnNext.onClick.RemoveAllListeners();
            _btnNext.onClick.AddListener(OnCompleteContinue);
        }

        if (_footerCg != null)
            _footerCg.blocksRaycasts = true;
        _answered = true;
        _sounds.PlayCorrect();
        _footerSlideCoroutine = StartCoroutine(AnimateFooterIn());
    }

    void OnContinue()
    {
        if (!_answered) return;
        var total = _lesson.questions?.Length ?? 0;
        if (_qIndex >= total)
            return;
        _qIndex++;
        RenderQuestion();
    }

    void OnCompleteContinue()
    {
        ProgressPrefs.ApplyLessonComplete(_lesson.questions?.Length ?? 0);
        ShowHome();
    }
}
