#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Builds every designed screen from the designer's art (docs/UI_IMPLEMENTATION.md):
    /// the Title and MainMenu scenes, the Settings popup prefab, the GameplayUI prefab (HUD, tutorial, win, game over,
    /// lose circle, eye) and the RatSystems prefab (scene transition and audio). Menu: Rat / UI / Build UI.
    ///
    /// Each popup is laid out in its mockup's pixel space (the "artboard"): positions below are the centres found by
    /// matching each asset against its Final.png, y measured downwards from the top-left. ArtboardFit then scales the
    /// artboard to the screen. Re-running replaces the generated prefabs and scenes; tune values here, not by hand.
    /// </summary>
    public static class RatUIBuilder
    {
        const string Screens = UIAssetImport.ScreensRoot;
        const string Fonts = UIAssetImport.FontRoot;
        const string PrefabDir = "Assets/_Game/Prefabs/UI/";
        public const string GameplayUIPath = PrefabDir + "GameplayUI.prefab";
        const string SettingsPath = PrefabDir + "SettingsPopup.prefab";
        const string SystemsDir = "Assets/_Game/Resources/";
        const string SystemsPath = SystemsDir + "RatSystems.prefab";
        const string ScenesDir = "Assets/_Game/Scenes/";
        const string AudioDir = "Assets/_Game/Audio/";
        public const string UiSoundsPath = AudioDir + "Cues/UI/UiSounds.asset";
        const string CirclePath = "Assets/_Game/Art/UI/Circle.png";
        const string WipeMaterialPath = "Assets/_Game/Art/Materials/CircleWipe.mat";

        // Colours sampled from the mockups.
        static readonly Color Ink = Hex("692D2C");        // dark brown text on cream panels
        static readonly Color MenuInk = Hex("622512");    // main menu and Start labels
        static readonly Color HudInk = Hex("6E3219");
        static readonly Color DimInk = Hex("975648");     // inactive ON / OFF
        static readonly Color Cream = Hex("FAD197");      // dropdown text
        static readonly Color ClockRed = Hex("EF452C");
        public static readonly Color Placeholder = Hex("844131"); // menu background until the 3D kitchen exists

        // ---- entry point ------------------------------------------------------------------------------------

        [MenuItem("Rat/UI/Build UI")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = SceneManager.GetActiveScene().path;

            EnsureFolder(PrefabDir);
            EnsureFolder(SystemsDir);
            EnsureFolder(AudioDir + "Cues/UI/");

            BuildSystems();
            BuildSettingsPopup();
            BuildGameplayUI();
            BuildTitleScene();
            BuildMenuScene();
            UpdateBuildSettings();

            // Put the new gameplay UI into RatMechanics.
            var game = EditorSceneManager.OpenScene(RatSceneBuilder.ScenePath);
            var rat = GameObject.Find("Rat");
            if (rat != null)
            {
                PlaceGameplayUI(rat.transform);
                EditorSceneManager.MarkSceneDirty(game);
                EditorSceneManager.SaveScene(game);
            }

            if (!string.IsNullOrEmpty(previous) && File.Exists(previous)) EditorSceneManager.OpenScene(previous);
            AssetDatabase.SaveAssets();
            Debug.Log("[RatUIBuilder] UI built: Title, MainMenu, SettingsPopup, GameplayUI, RatSystems.");
        }

        // ---- RatSystems ---------------------------------------------------------------------------------------

        static void BuildSystems()
        {
            var root = new GameObject("RatSystems");
            var audio = root.AddComponent<AudioManager>();
            audio.ui = UiSoundsAsset();

            var canvasObject = new GameObject("TransitionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = 5; // UI
            canvasObject.transform.SetParent(root.transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var fadeRect = Stretch(NewRect("Fade", canvasObject.transform));
            var fadeImage = fadeRect.gameObject.AddComponent<Image>();
            fadeImage.color = Hex("1E0F0B");
            var group = fadeRect.gameObject.AddComponent<CanvasGroup>();

            var transition = root.AddComponent<SceneTransition>();
            transition.fade = group;

            SavePrefab(root, SystemsPath);
        }

        static UiSounds UiSoundsAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UiSounds>(UiSoundsPath);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<UiSounds>();
            AssetDatabase.CreateAsset(asset, UiSoundsPath);
            return asset;
        }

        // ---- Settings popup -------------------------------------------------------------------------------------

        static void BuildSettingsPopup()
        {
            const string f = "Setting Screen";
            var (root, popup, panel) = Popup("SettingsPopup", new Vector2(2684, 2791), 0.6f, 0.94f);
            var settings = root.gameObject.AddComponent<SettingsPanel>();

            Img("Ears", panel, S(f, 60), 1301.5f, 199.5f);
            Img("Panel", panel, S(f, 61), 1342f, 1660.5f);
            Img("Whiskers", panel, S(f, 46), 1282f, 376f);
            Img("Header", panel, S(f, 49), 1283.5f, 493.5f);
            Img("Title", panel, S(f, 45), 1281.5f, 474f);

            // Close: the cheese wedge with the X.
            var close = ButtonImg("Button_Close", panel, S(f, 48), 2350.5f, 561f);
            ChildImg("X", close, S(f, 47), new Vector2(21f, 7.5f));
            Feel(close, UIButtonFeel.Sound.Back);
            settings.closeButton = close.GetComponent<Button>();

            var musicRow = Group("MusicRow", panel);
            Img("Row", musicRow, S(f, 54), 1342f, 1038.5f);
            Label("Label", musicRow, "Music", Bold, 125f, Ink, TextAlignmentOptions.MidlineLeft, 441f + 450f, 967f, new Vector2(900, 160));
            settings.musicToggle = Toggle(musicRow, f, 1939.5f, 958f);
            settings.musicSlider = VolumeSlider(musicRow, f, 1165f);

            var sfxRow = Group("SfxRow", panel);
            Img("Row", sfxRow, S(f, 59), 1342f, 1595.5f);
            Label("Label", sfxRow, "Sound Effects", Bold, 125f, Ink, TextAlignmentOptions.MidlineLeft, 437f + 550f, 1520f, new Vector2(1100, 160));
            settings.sfxToggle = Toggle(sfxRow, f, 1939.5f, 1518f);
            settings.sfxSlider = VolumeSlider(sfxRow, f, 1725.5f);

            var languageRow = Group("LanguageRow", panel);
            Img("Row", languageRow, S(f, 53), 1355.5f, 2052.5f);
            Label("Label", languageRow, "Language", Bold, 125f, Ink, TextAlignmentOptions.MidlineLeft, 441f + 450f, 2052.5f, new Vector2(900, 180));
            settings.language = Dropdown(languageRow, f);

            var buttons = Group("Buttons", panel);
            var back = ButtonImg("Button_Back", buttons, S(f, 52), 854.5f, 2435f);
            ButtonLabel(back, "Back", Bold, 150f, Ink, new Vector2(-4f, -13f));
            Feel(back, UIButtonFeel.Sound.Back);
            settings.backButton = back.GetComponent<Button>();
            var quit = ButtonImg("Button_Quit", buttons, S(f, 58), 1837.5f, 2435f);
            ButtonLabel(quit, "Quit", Bold, 150f, Ink, new Vector2(-18f, -10f));
            Feel(quit);
            settings.quitButton = quit.GetComponent<Button>();

            popup.stagger = new[] { musicRow, sfxRow, languageRow, buttons };
            popup.firstSelected = settings.musicToggle;
            SavePrefab(root.gameObject, SettingsPath);
        }

        static SegmentedToggle Toggle(RectTransform row, string f, float cx, float cy)
        {
            var track = Img("Toggle", row, S(f, 57), cx, cy, raycast: true);
            var toggleObject = track.gameObject;
            var bg = toggleObject.GetComponent<Image>();
            var toggle = toggleObject.AddComponent<SegmentedToggle>();
            toggle.targetGraphic = bg;
            toggle.transition = Selectable.Transition.None;

            var knob = ChildImg("Knob", track, S(f, 56), new Vector2(-161f, 1f));
            var on = ChildLabel("On", track, "ON", Bold, 97f, Color.white, new Vector2(-169f, 2f), new Vector2(300, 140));
            var off = ChildLabel("Off", track, "OFF", Bold, 97f, DimInk, new Vector2(195.5f, 2.5f), new Vector2(300, 140));
            toggle.knob = knob;
            toggle.onLabel = on;
            toggle.offLabel = off;
            toggle.onX = -161f;
            toggle.offX = 153f;
            toggle.inactiveLabel = DimInk;
            toggleObject.AddComponent<UIButtonFeel>().hoverScale = 1.03f;
            return toggle;
        }

        /// <summary>
        /// Striped fill cropped by a RectMask2D (the stripes never stretch), cheese wedge handle. The handle's centre
        /// travels 26 px inside each end of the track, as in the mockup.
        /// </summary>
        static Slider VolumeSlider(RectTransform row, string f, float cy)
        {
            const float trackX = 1369f, fillLeft = 524f, handleMin = 550f, handleMax = 2188f;
            var sliderRect = NewRect("Slider", row);
            TopLeft(sliderRect, trackX, cy, new Vector2(1709f, 150f));
            var slider = sliderRect.gameObject.AddComponent<Slider>();

            var track = ChildImg("Track", sliderRect, S(f, 55), Vector2.zero);
            track.GetComponent<Image>().raycastTarget = true;

            var fillArea = NewRect("Fill Area", sliderRect);
            fillArea.anchorMin = fillArea.anchorMax = new Vector2(0.5f, 0.5f);
            fillArea.pivot = new Vector2(0f, 0.5f);
            fillArea.sizeDelta = new Vector2(handleMax - fillLeft, 77f);
            fillArea.anchoredPosition = new Vector2(fillLeft - trackX, 0f);
            var fillMask = NewRect("Fill", fillArea);
            fillMask.anchorMin = new Vector2(0f, 0f);
            fillMask.anchorMax = new Vector2(0.5f, 1f);
            fillMask.offsetMin = fillMask.offsetMax = Vector2.zero;
            fillMask.gameObject.AddComponent<RectMask2D>();
            var stripes = NewRect("Stripes", fillMask);
            stripes.anchorMin = stripes.anchorMax = new Vector2(0f, 0.5f);
            stripes.pivot = new Vector2(0f, 0.5f);
            var fillSprite = S(f, 51);
            stripes.sizeDelta = fillSprite.rect.size;
            stripes.anchoredPosition = Vector2.zero;
            var stripesImage = stripes.gameObject.AddComponent<Image>();
            stripesImage.sprite = fillSprite;
            stripesImage.raycastTarget = false;

            var slideArea = NewRect("Handle Slide Area", sliderRect);
            slideArea.anchorMin = slideArea.anchorMax = new Vector2(0.5f, 0.5f);
            slideArea.sizeDelta = new Vector2(handleMax - handleMin, S(f, 50).rect.height);
            slideArea.anchoredPosition = new Vector2((handleMin + handleMax) * 0.5f - trackX, 0f);
            var handle = NewRect("Handle", slideArea);
            // Slider stretches the handle over the slide area's height; only its width is set here.
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.sizeDelta = new Vector2(S(f, 50).rect.width, 0f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = S(f, 50);

            slider.fillRect = fillMask;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.7f;
            slider.transition = Selectable.Transition.ColorTint;
            var colors = slider.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1f, 0.96f, 0.86f);
            colors.pressedColor = new Color(0.9f, 0.85f, 0.76f);
            slider.colors = colors;

            sliderRect.gameObject.AddComponent<SliderSound>();
            var feel = sliderRect.gameObject.AddComponent<UIButtonFeel>();
            feel.target = handle;
            feel.hoverScale = 1.12f;
            feel.pressScale = 1.05f;
            feel.clickSound = UIButtonFeel.Sound.None;
            return slider;
        }

        static TMP_Dropdown Dropdown(RectTransform row, string f)
        {
            var field = ButtonImg("Dropdown", row, S(f, 63), 1832f, 2052.5f);
            Object.DestroyImmediate(field.GetComponent<Button>());
            var dropdown = field.gameObject.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = field.GetComponent<Image>();
            ChildImg("Arrow", field, S(f, 62), new Vector2(366.5f, -3.5f));
            var caption = ChildLabel("Label", field, "English", Bold, 98f, Cream, new Vector2(-21.5f, -3.5f), new Vector2(700, 160));

            // The list: one entry today. Same art as the field, opens below it.
            var template = NewRect("Template", field);
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.sizeDelta = new Vector2(0f, 190f);
            template.anchoredPosition = new Vector2(0f, -10f);
            var templateImage = template.gameObject.AddComponent<Image>();
            templateImage.sprite = S(f, 63);
            var scroll = template.gameObject.AddComponent<ScrollRect>();
            var viewport = Stretch(NewRect("Viewport", template));
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 175f);
            var item = NewRect("Item", content);
            item.anchorMin = new Vector2(0f, 0.5f);
            item.anchorMax = new Vector2(1f, 0.5f);
            item.sizeDelta = new Vector2(0f, 175f);
            var itemToggle = item.gameObject.AddComponent<Toggle>();
            var itemBg = Stretch(NewRect("Item Background", item)).gameObject.AddComponent<Image>();
            itemBg.color = new Color(1f, 1f, 1f, 0f);
            itemToggle.targetGraphic = itemBg;
            var colors = itemToggle.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1f, 1f, 1f, 0.15f);
            itemToggle.colors = colors;
            var itemLabel = Stretch(NewRect("Item Label", item)).gameObject.AddComponent<TextMeshProUGUI>();
            Style(itemLabel, "English", Bold, 98f, Cream, TextAlignmentOptions.Midline);
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            template.gameObject.SetActive(false);

            dropdown.template = template;
            dropdown.captionText = caption;
            dropdown.itemText = itemLabel;
            dropdown.options = new List<TMP_Dropdown.OptionData> { new("English") };
            dropdown.value = 0;
            var feel = field.gameObject.AddComponent<UIButtonFeel>();
            feel.hoverScale = 1.03f;
            return dropdown;
        }

        // ---- Gameplay UI -----------------------------------------------------------------------------------------

        static void BuildGameplayUI()
        {
            var canvasObject = new GameObject("GameplayUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SetUpCanvas(canvasObject, 10);
            var ui = canvasObject.AddComponent<GameUI>();
            var root = canvasObject.transform;

            BuildHud(ui, root);

            var circle = Stretch(NewRect("LoseCircle", root));
            var circleImage = circle.gameObject.AddComponent<Image>();
            circleImage.color = Color.black;
            circleImage.material = AssetDatabase.LoadAssetAtPath<Material>(WipeMaterialPath);
            circleImage.raycastTarget = false;
            ui.loseCircle = circle.gameObject.AddComponent<LoseCircle>();

            ui.tutorial = BuildTutorial(root);
            ui.gameOver = BuildEndPanel(root, false);
            ui.win = BuildEndPanel(root, true);

            SavePrefab(canvasObject, GameplayUIPath);
        }

        static void BuildHud(GameUI ui, Transform root)
        {
            const string f = "Game Play Screen";
            var hud = Stretch(NewRect("HUD", root));
            ui.hud = hud.gameObject.AddComponent<CanvasGroup>();
            ui.hud.interactable = false;
            ui.hud.blocksRaycasts = false;

            // Positions from the HUD mockup (940 x 528), scaled to the 1920 x 1080 canvas.
            var cheesePill = AnchoredImg("CheesePill", hud, S(f, 10), new Vector2(0f, 1f), new Vector2(277f, -117.4f), 0.321f);
            ui.cheesePill = cheesePill;
            ui.cheese = ChildLabel("Count", cheesePill, "0/5", ExtraBold, 44f, HudInk,
                new Vector2(312.5f - 277f, 125.6f - 117.4f), new Vector2(160, 64));

            var timerPill = AnchoredImg("TimerPill", hud, S(f, 11), new Vector2(0.5f, 1f), new Vector2(2.5f, -120.5f), 0.3336f);
            ui.timerPill = timerPill;
            ui.timer = ChildLabel("Time", timerPill, "10:00", ExtraBold, 48f, HudInk,
                new Vector2(1000.9f - 962.5f, 125.6f - 120.5f), new Vector2(200, 64));
            ui.timerColor = HudInk;

            BuildEye(hud);
        }

        /// <summary>The exposure eye (unchanged design): bottom middle, only while the kitchen lights are on.</summary>
        static void BuildEye(RectTransform hud)
        {
            var eye = AnchoredRect("Eye", hud, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(150f, 80f));
            var view = eye.gameObject.AddComponent<EyeView>();
            var visuals = Stretch(NewRect("Visuals", eye));
            view.visuals = visuals.gameObject;

            Sprite circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            var lids = Stretch(NewRect("Lids", visuals));
            var lidsImage = lids.gameObject.AddComponent<Image>();
            lidsImage.sprite = circle;
            lidsImage.color = new Color(0.93f, 0.92f, 0.86f);
            view.lids = lids;

            var fill = Stretch(NewRect("Fill", lids)).gameObject.AddComponent<Image>();
            fill.sprite = circle;
            fill.color = new Color(0.85f, 0.18f, 0.12f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            fill.fillAmount = 0f;
            view.fill = fill;

            var pupil = AnchoredRect("Pupil", visuals, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
            var pupilImage = pupil.gameObject.AddComponent<Image>();
            pupilImage.sprite = circle;
            pupilImage.color = new Color(0.06f, 0.05f, 0.05f);
            view.pupil = pupil.gameObject;

            foreach (var image in eye.GetComponentsInChildren<Image>()) image.raycastTarget = false;
            visuals.gameObject.SetActive(false);
        }

        static TutorialPanel BuildTutorial(Transform parent)
        {
            const string f = "Tutorial Screen";
            var (root, popup, panel) = Popup("Tutorial", new Vector2(2058, 2695), 0.55f, 0.95f);
            root.SetParent(parent, false);
            var tutorial = root.gameObject.AddComponent<TutorialPanel>();

            // The cheese sits on the panel's rim, behind the banner.
            Img("Panel", panel, S(f, 16), 1029f, 1400.5f);
            Img("Cheese", panel, S(f, 15), 1059.5f, 200.5f);
            Img("Banner", panel, S(f, 10), 1036.5f, 481f);

            var card1 = Card(panel, "Card_FindCheese", S(f, 13), 1014.5f, S(f, 19), 594f, 1015f,
                "Find the Cheese!", "Explore the busy kitchen and\ncollect all cheese pieces.", 884f, 985f);
            var card2 = Card(panel, "Card_BeatTime", S(f, 14), 1492f, S(f, 18), 599f, 1493.5f,
                "Beat the Time!", "Collect the cheese before\nthe 10 minutes run out!", 1361f, 1460f);
            tutorial.timeText = card2.Find("Body").GetComponent<TMP_Text>();

            // The illustration has "05:00" painted in; the run is 10:00. Cover it with the pill's own cream and draw the
            // real time (TODO.md: ask the designer for a re-export without the number).
            var patch = NewRect("ClockPatch", card2);
            TopLeft(patch, 726f, 1504f, new Vector2(280f, 100f));
            var patchImage = patch.gameObject.AddComponent<Image>();
            patchImage.color = Hex("FEE0AC");
            patchImage.raycastTarget = false;
            tutorial.clockText = Label("Clock", card2, "10:00", ExtraBold, 85f, ClockRed, TextAlignmentOptions.Midline,
                697f, 1500.5f, new Vector2(300, 120));

            var card3 = Card(panel, "Card_StayHidden", S(f, 12), 2035.5f, S(f, 17), 611.5f, 2035f,
                "Stay Hidden!", "Don’t get caught! If the\nkitchen light turns on by the\nowner or a noise, you’ll lose!", 1848f, 1947f);

            var buttons = Group("Buttons", panel);
            var gotIt = ButtonImg("Button_GotIt", buttons, S(f, 11), 1005f, 2472.5f);
            ButtonLabel(gotIt, "Got it!", Bold, 113f, Ink, new Vector2(-13f, -1.5f));
            Feel(gotIt, UIButtonFeel.Sound.Confirm);
            tutorial.gotItButton = gotIt.GetComponent<Button>();

            popup.stagger = new[] { card1, card2, card3, buttons };
            popup.firstSelected = tutorial.gotItButton;
            return tutorial;
        }

        /// <summary>A tutorial card: rounded panel, illustration on the left, heading and body text on the right.</summary>
        static RectTransform Card(RectTransform panel, string name, Sprite card, float cardY, Sprite art, float artX, float artY,
            string heading, string body, float headingCapTop, float bodyCapTop)
        {
            var group = Group(name, panel);
            Img("Card", group, card, 1039.5f, cardY);
            Img("Illustration", group, art, artX, artY);
            // TMP puts the ascender line (0.935 em in Rubik) at the box top; the mockup was measured at the cap line (0.70 em).
            TextBlock("Heading", group, heading, Bold, 66f, 1108f, headingCapTop - 0.235f * 66f, 0f);
            TextBlock("Body", group, body, Regular, 58f, 1109f, bodyCapTop - 0.235f * 58f, 2.8f);
            return group;
        }

        static EndPanel BuildEndPanel(Transform parent, bool win)
        {
            string f = win ? "Win Screen" : "Game Over Screen";
            const string shared = "Game Over Screen"; // star tray and empty stars exist only there
            Vector2 board = win ? new Vector2(2322, 2413) : new Vector2(2242, 2331);
            var (root, popup, panel) = Popup(win ? "Win" : "GameOver", board, win ? 0.55f : 0f, 0.92f);
            root.SetParent(parent, false);
            var end = root.gameObject.AddComponent<EndPanel>();

            if (win)
            {
                Img("Panel", panel, S(f, 43), 1161f, 1318.5f);
                Img("Cheese_Block", panel, S(f, 41), 783f, 369f);
                Img("Cheese_Wedge", panel, S(f, 42), 1607.5f, 312f);
                Img("Ribbon", panel, S(f, 38), 1169.5f, 648f);
                Img("Title", panel, S(f, 37), 1158.5f, 641.5f);
                Img("Mouse", panel, S(f, 34), 1182.5f, 254.5f);
            }
            else
            {
                Img("Panel", panel, S(f, 22), 1125f, 1277.5f);
                Img("Cheese_Block", panel, S(f, 26), 756f, 355.5f);
                Img("Cheese_Wedge", panel, S(f, 27), 1554f, 301f);
                Img("Ribbon", panel, S(f, 23), 1129.5f, 627.5f);
                Img("Title", panel, S(f, 24), 1147.5f, 593f);
                Img("Mouse", panel, S(f, 25), 1142.5f, 245.5f);
            }

            var level = Group("Level", panel);
            Sprite line = win ? S(f, 36) : S(f, 32);
            float lineY = win ? 1036.5f : 1001f;
            Img("Line_Left", level, line, win ? 697f : 695.5f, lineY);
            Img("Line_Right", level, line, win ? 1659f : 1609f, lineY);
            end.levelText = Label("Text", level, "Level 1", ExtraBold, 113f, Ink, TextAlignmentOptions.Midline,
                win ? 1178f : 1159.5f, win ? 1008f : 973.5f, new Vector2(700, 160));

            var messageGroup = Group("Message", panel);
            var message = Label("Text", messageGroup, win ? "You made it!" : "You didn’t make it!", ExtraBold, 105f, Ink,
                TextAlignmentOptions.Midline, win ? 1176.5f : 1157f, win ? 1201f : 1173f, new Vector2(1500, 200));
            message.gameObject.AddComponent<TextArc>().curvature = 22f;

            // Tray and the empty stars; gold stars pop onto them (win only), lined up with each empty star's centre.
            var starsGroup = Group("Stars", panel);
            Vector2 strip = win ? new Vector2(1161.1f, 1525.7f) : new Vector2(1121f, 1485f);
            Img("Tray", starsGroup, S(shared, 29), strip.x + 1f, strip.y + 5f);
            Img("Empty", starsGroup, S(shared, 28), strip.x, strip.y);
            if (win)
            {
                var row = starsGroup.gameObject.AddComponent<StarRow>();
                Vector2[] offsets = { new(-348.6f, 25.6f), new(-0.5f, -5.9f), new(347.6f, 25.6f) };
                Vector2 core = new(-4.9f, -1.7f); // the gold star sits slightly left/up in its glow
                row.stars = new RectTransform[3];
                for (int i = 0; i < 3; i++)
                {
                    Vector2 c = strip + offsets[i] - core;
                    var star = Img($"Star_{i + 1}", starsGroup, S(f, 35), c.x, c.y);
                    star.gameObject.SetActive(false);
                    row.stars[i] = star;
                }
                end.stars = row;
            }

            var buttons = Group("Buttons", panel);
            var home = ButtonImg("Button_Home", buttons, win ? S(f, 40) : S(f, 31), win ? 752f : 726.5f, win ? 1964.5f : 1897.5f);
            ButtonLabel(home, "Home", Bold, 120f, Ink, new Vector2(18f, -10f));
            Feel(home, UIButtonFeel.Sound.Back);
            var retry = ButtonImg("Button_Retry", buttons, win ? S(f, 39) : S(f, 30), win ? 1567f : 1513.5f, win ? 1964.5f : 1897.5f);
            ButtonLabel(retry, "Retry", Bold, 120f, Ink, new Vector2(21f, 1f));
            Feel(retry, UIButtonFeel.Sound.Confirm);
            end.homeButton = home.GetComponent<Button>();
            end.retryButton = retry.GetComponent<Button>();
            Navigate(end.homeButton, null, null, null, end.retryButton);
            Navigate(end.retryButton, null, null, end.homeButton, null);

            popup.stagger = new[] { level, messageGroup, starsGroup, buttons };
            popup.firstSelected = end.retryButton;
            return end;
        }

        /// <summary>Instantiates GameplayUI in the open scene, replacing the old "UI" root, and links it to the rat.</summary>
        public static void PlaceGameplayUI(Transform rat)
        {
            foreach (string n in new[] { "UI", "GameplayUI" })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayUIPath);
            if (prefab == null)
            {
                Debug.LogError("[RatUIBuilder] GameplayUI prefab missing: run Rat / UI / Build UI.");
                return;
            }
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            ui.name = "GameplayUI";
            var gameUI = ui.GetComponent<GameUI>();
            gameUI.loseCircle.rat = rat;
            ui.GetComponentInChildren<EyeView>(true).rat = rat.GetComponent<RatExposure>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(gameUI.loseCircle);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ui.GetComponentInChildren<EyeView>(true));

            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // ---- Title scene -----------------------------------------------------------------------------------------

        static void BuildTitleScene()
        {
            const string f = "Title Screen";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MenuCamera();
            var canvasObject = new GameObject("TitleUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SetUpCanvas(canvasObject, 0);
            var title = canvasObject.AddComponent<TitleScreen>();

            // Everything that dives: the arch (its middle is see-through, the camera's background shows the "inside")
            // and the mouse standing on its floor. Envelope: covers any aspect ratio without stretching.
            var zoom = Stretch(NewRect("ZoomRoot", canvasObject.transform));
            var archBoard = ScreenBoard("ArchBoard", zoom, envelope: true);
            Img("Arch", archBoard, S(f, 1), 960f, 540f);
            Img("Mouse", archBoard, S(f, 2), 271f, 864.3f);
            title.zoomRoot = zoom;
            title.archBoard = archBoard;

            // Logo and Start never crop: fit inside the screen.
            var board = ScreenBoard("Board", canvasObject.transform, envelope: false);
            var logo = Img("Logo", board, S(f, 9), 937.1f, 293.1f, 0.1774f);
            title.logo = logo;
            title.logoGroup = logo.gameObject.AddComponent<CanvasGroup>();

            var start = Group("StartGroup", board);
            FixGroupPivot(start, new Vector2(960f, 826.6f), new Vector2(1920f, 1080f)); // breathe around the button's centre
            title.startGroupRect = start;
            title.startGroup = start.gameObject.AddComponent<CanvasGroup>();
            Img("Shadow", start, S(f, "Shadow Under Start"), 965f, 873f, 0.76f);
            var button = ButtonImg("Button_Start", start, S(f, 16), 960.1f, 826.6f, 0.392f);
            ButtonLabel(button, "Start", BoldItalic, 80f / 0.392f, MenuInk, new Vector2(-1f / 0.392f, -12f / 0.392f));
            var feel = Feel(button, UIButtonFeel.Sound.Confirm);
            feel.hoverScale = 1.06f;
            title.startButton = button.GetComponent<Button>();
            var sparkle = Img("Sparkle", start, S(f, 3), 1240.5f, 744.1f, 0.4677f);
            sparkle.localEulerAngles = new Vector3(0f, 0f, -20.9f);
            title.sparkle = sparkle;

            AddSceneMusic(canvasObject, "Assets/_Game/Audio/Music/music_menu.ogg");
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenesDir + SceneFlow.Title + ".unity");
        }

        // ---- Main menu scene ---------------------------------------------------------------------------------------

        static void BuildMenuScene()
        {
            const string f = "Main Menu Screen";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MenuCamera();
            var canvasObject = new GameObject("MainMenuUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SetUpCanvas(canvasObject, 0);
            var menu = canvasObject.AddComponent<MainMenuScreen>();

            var board = ScreenBoard("Board", canvasObject.transform, envelope: false);
            var content = Group("Content", board); // the intro animates this, the board's own scale is the screen fit
            menu.content = content;
            menu.logo = Img("Logo", content, S(f, 9), 936.8f, 232.1f, 0.1471f);

            menu.playButton = MenuButton(content, "Play", S(f, 12), S(f, 15), 508.2f);
            menu.optionsButton = MenuButton(content, "Options", S(f, 11), S(f, 14), 690.7f);
            menu.quitButton = MenuButton(content, "Quit", S(f, 10), S(f, 13), 864.2f);
            Navigate(menu.playButton, null, menu.optionsButton, null, null);
            Navigate(menu.optionsButton, menu.playButton, menu.quitButton, null, null);
            Navigate(menu.quitButton, menu.optionsButton, null, null, null);

            var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPath);
            var settings = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvasObject.transform);
            menu.settings = settings.GetComponent<SettingsPanel>();

            AddSceneMusic(canvasObject, "Assets/_Game/Audio/Music/music_menu.ogg");
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenesDir + SceneFlow.MainMenu + ".unity");
        }

        /// <summary>Wrapper (pops in) > Button (yellow art, cream art on hover / select / press) > label.</summary>
        static Button MenuButton(RectTransform board, string text, Sprite normal, Sprite hover, float y)
        {
            const float scale = 0.2758f;
            var wrapper = NewRect("Item_" + text, board);
            TopLeft(wrapper, 960f, y, normal.rect.size * scale);
            var rect = NewRect("Button_" + text, wrapper);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = normal;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None; // UIButtonFeel swaps to the cream art
            var label = Stretch(NewRect("Label", rect)).gameObject.AddComponent<TextMeshProUGUI>();
            Style(label, text, SemiBold, 61f, MenuInk, TextAlignmentOptions.Midline);
            var feel = Feel(rect, text == "Play" ? UIButtonFeel.Sound.Confirm : UIButtonFeel.Sound.Click);
            feel.swapImage = image;
            feel.highlightSprite = hover;
            return button;
        }

        static void MenuCamera()
        {
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            var camera = cam.GetComponent<Camera>();
            // Placeholder for the 3D kitchen backdrop (TODO.md): the camera's clear colour is the background.
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Placeholder;
            camera.cullingMask = 0;
            cam.transform.position = new Vector3(0f, 1f, -10f);
        }

        static void AddSceneMusic(GameObject host, string clipPath)
        {
            var music = host.AddComponent<SceneMusic>();
            music.track = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        }

        static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesDir + SceneFlow.Title + ".unity", true),
                new EditorBuildSettingsScene(ScenesDir + SceneFlow.MainMenu + ".unity", true),
                new EditorBuildSettingsScene(RatSceneBuilder.ScenePath, true),
            };
        }

        // ---- building blocks ---------------------------------------------------------------------------------------

        static TMP_FontAsset Font(string weight) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Fonts}Rubik-{weight} SDF.asset");
        static TMP_FontAsset Regular => Font("Regular");
        static TMP_FontAsset SemiBold => Font("SemiBold");
        static TMP_FontAsset Bold => Font("Bold");
        static TMP_FontAsset ExtraBold => Font("ExtraBold");
        static TMP_FontAsset BoldItalic => Font("BoldItalic");

        static Sprite S(string folder, int asset) => S(folder, "Asset " + asset);

        static Sprite S(string folder, string file)
        {
            string path = $"{Screens}{folder}/{file}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError($"[RatUIBuilder] Missing sprite {path}");
            return sprite;
        }

        static void SetUpCanvas(GameObject canvasObject, int order)
        {
            canvasObject.layer = 5; // UI
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // Expand: the canvas is never smaller than 1920 x 1080 in either direction, so the 16:9 design boards always
            // fit at full size; wider or taller screens just get more room around them (21:9, 16:10, 4:3).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        /// <summary>
        /// A 1920 x 1080 design board centred on the screen and scaled uniformly (its children keep their design pixel
        /// positions): fitted inside the screen, or enveloping it for full-screen art.
        /// </summary>
        static RectTransform ScreenBoard(string name, Transform parent, bool envelope)
        {
            var board = NewRect(name, parent);
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0.5f);
            board.sizeDelta = new Vector2(1920, 1080);
            var fit = board.gameObject.AddComponent<ArtboardFit>();
            fit.maxWidth = fit.maxHeight = 1f;
            fit.maxScale = 100f;
            fit.envelope = envelope;
            return board;
        }

        /// <summary>Full-screen modal: backdrop, an artboard of the mockup's size fitted to the screen, the panel inside.</summary>
        static (RectTransform root, UIPopup popup, RectTransform panel) Popup(string name, Vector2 board, float dim, float maxHeight)
        {
            var root = NewRect(name, null);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            var popup = root.gameObject.AddComponent<UIPopup>();

            var backdrop = Stretch(NewRect("Backdrop", root));
            var backdropImage = backdrop.gameObject.AddComponent<Image>();
            backdropImage.color = new Color(0.08f, 0.03f, 0.02f, dim);
            backdropImage.raycastTarget = true; // blocks clicks behind the popup
            popup.backdrop = backdrop.gameObject.AddComponent<CanvasGroup>();

            var artboard = NewRect("Artboard", root);
            artboard.anchorMin = artboard.anchorMax = artboard.pivot = new Vector2(0.5f, 0.5f);
            artboard.sizeDelta = board;
            var fit = artboard.gameObject.AddComponent<ArtboardFit>();
            fit.maxHeight = maxHeight;
            fit.maxWidth = 0.95f;

            var panel = Stretch(NewRect("Panel", artboard));
            popup.panel = panel;
            return (root, popup, panel);
        }

        /// <summary>A full-artboard group, so its children keep artboard coordinates; moved as one by the popup stagger.</summary>
        static RectTransform Group(string name, RectTransform parent) => Stretch(NewRect(name, parent));

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rect = (RectTransform)go.transform;
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }

        static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>Places a rect by its centre in the parent's artboard pixels (origin top-left, y down).</summary>
        static void TopLeft(RectTransform rect, float cx, float cy, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(cx, -cy);
        }

        static RectTransform AnchoredRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        static RectTransform AnchoredImg(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, float scale)
        {
            var rect = AnchoredRect(name, parent, anchor, position, sprite.rect.size * scale);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return rect;
        }

        /// <summary>A sprite at its native size (times scale), centred at artboard pixel (cx, cy).</summary>
        static RectTransform Img(string name, RectTransform parent, Sprite sprite, float cx, float cy, float scale = 1f, bool raycast = false)
        {
            var rect = NewRect(name, parent);
            TopLeft(rect, cx, cy, sprite.rect.size * scale);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = raycast;
            return rect;
        }

        /// <summary>A sprite centred relative to another element's centre (offset in pixels, y down).</summary>
        static RectTransform ChildImg(string name, RectTransform parent, Sprite sprite, Vector2 offset)
        {
            var rect = AnchoredRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(offset.x, -offset.y), sprite.rect.size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return rect;
        }

        static RectTransform ButtonImg(string name, RectTransform parent, Sprite sprite, float cx, float cy, float scale = 1f)
        {
            var rect = Img(name, parent, sprite, cx, cy, scale, raycast: true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.88f, 0.84f, 0.78f);
            colors.disabledColor = Color.white; // UIButtonFeel fades disabled buttons instead
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            return rect;
        }

        static UIButtonFeel Feel(RectTransform rect, UIButtonFeel.Sound sound = UIButtonFeel.Sound.Click)
        {
            var feel = rect.gameObject.AddComponent<UIButtonFeel>();
            feel.clickSound = sound;
            return feel;
        }

        static void ButtonLabel(RectTransform button, string text, TMP_FontAsset font, float size, Color color, Vector2 offset)
        {
            float scale = button.sizeDelta.x / Mathf.Max(1f, button.GetComponent<Image>().sprite.rect.width);
            var label = ChildLabel("Label", button, text, font, size * scale, color, offset * scale, button.sizeDelta);
            label.rectTransform.localScale = Vector3.one;
        }

        static TextMeshProUGUI ChildLabel(string name, RectTransform parent, string text, TMP_FontAsset font, float size, Color color,
            Vector2 offset, Vector2 box)
        {
            var rect = AnchoredRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(offset.x, -offset.y), box);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            Style(tmp, text, font, size, color, TextAlignmentOptions.Midline);
            return tmp;
        }

        /// <summary>A single line centred (by alignment) on artboard pixel (cx, cy).</summary>
        static TextMeshProUGUI Label(string name, RectTransform parent, string text, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions align, float cx, float cy, Vector2 box)
        {
            var rect = NewRect(name, parent);
            TopLeft(rect, cx, cy, box);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            Style(tmp, text, font, size, color, align);
            return tmp;
        }

        /// <summary>Left-aligned paragraph whose box top-left is at artboard pixel (x, top).</summary>
        static void TextBlock(string name, RectTransform parent, string text, TMP_FontAsset font, float size, float x, float top, float lineSpacing)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(860f, 300f);
            rect.anchoredPosition = new Vector2(x, -top);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            Style(tmp, text, font, size, Ink, TextAlignmentOptions.TopLeft);
            tmp.lineSpacing = lineSpacing;
        }

        static void Style(TextMeshProUGUI tmp, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            tmp.text = text;
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
        }

        static void Navigate(Selectable s, Selectable up, Selectable down, Selectable left, Selectable right)
        {
            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
            s.navigation = nav;
        }

        /// <summary>Moves a full-board group's pivot to a point without moving its children (for scaling around it).</summary>
        static void FixGroupPivot(RectTransform group, Vector2 pointPx, Vector2 board)
        {
            group.anchorMin = Vector2.zero;
            group.anchorMax = Vector2.one;
            group.offsetMin = group.offsetMax = Vector2.zero;
            group.pivot = new Vector2(pointPx.x / board.x, 1f - pointPx.y / board.y);
            group.offsetMin = group.offsetMax = Vector2.zero;
        }

        static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void EnsureFolder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;
    }
}
#endif
