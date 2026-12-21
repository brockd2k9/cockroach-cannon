using UnityEngine;
using UnityEngine.UI;

namespace CockroachCannon
{
    public struct RunResults
    {
        public float distance;
        public float best;
        public bool isNewRecord;
        public int distanceCoins;
        public int bonusCoins;
        public int totalCoinsEarned;
        public int walletCoins;
        public int objectsHit;
        public int boosts;
        public float maxHeight;
        public float topSpeed;
        public EndReason reason;
    }

    /// <summary>
    /// All screens (main menu, aiming, HUD, pause, results, settings, upgrades) built in code with uGUI.
    /// Panels are shown per <see cref="GameState"/>; layout adapts to portrait vs landscape.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        GameManager game;
        Canvas canvas;
        CanvasScaler scaler;
        bool? portrait;

        RectTransform mainMenu, aimPanel, hud, pausePanel, resultsPanel, settingsPanel, upgradesPanel;

        // main menu
        Text menuBest, menuCoins;
        // aim
        Slider angleSlider, powerSlider;
        Text angleText, powerText, aimBest;
        RectTransform angleGroup, powerGroup, fireButton;
        // hud
        Text hudDistance, hudSpeed, hudBest, hudCounters;
        Button pauseButton;
        // results
        Text resTitle, resDistance, resBest, resCoins, resDetails, resRecord;
        // settings
        Slider masterSlider, sfxSlider;
        Text resetLabel;
        float resetArmedUntil;
        // upgrades
        Text upgradesCoins;

        // cached HUD values to avoid per-frame string allocations
        int lastDistTenths = -1, lastSpeed = -1, lastHits = -1, lastBoosts = -1;

        public bool IsSettingsOpen => settingsPanel.gameObject.activeSelf;

        public void Build(GameManager gm)
        {
            game = gm;
            UIFactory.EnsureEventSystem();

            var canvasGo = new GameObject("UI", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Transform root = canvasGo.transform;
            BuildHud(root);
            BuildAim(root);
            BuildMainMenu(root);
            BuildPause(root);
            BuildResults(root);
            BuildSettings(root);
            BuildUpgrades(root);
            ApplyLayout(true);
        }

        // ------------------------------------------------------------------ building

        RectTransform FullPanel(Transform parent, string name, Color? dim = null)
        {
            RectTransform rt = UIFactory.NewRect(name, parent);
            UIFactory.Stretch(rt);
            if (dim.HasValue)
            {
                Image img = rt.gameObject.AddComponent<Image>();
                img.sprite = ProceduralArt.UiPixel;
                img.color = dim.Value;
            }
            return rt;
        }

        void BuildMainMenu(Transform root)
        {
            mainMenu = FullPanel(root, "MainMenu", new Color(0.1f, 0.06f, 0.03f, 0.25f));

            RectTransform titleBox = UIFactory.NewRect("Title", mainMenu);
            UIFactory.Place(titleBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1000f, 330f));
            titleBox.gameObject.AddComponent<UIPulse>().amount = 0.03f;
            titleBox.GetComponent<UIPulse>().wobbleDegrees = 2.5f;
            titleBox.GetComponent<UIPulse>().speed = 3f;
            Text t1 = UIFactory.Label(titleBox, "COCKROACH", 132, Palette.Yellow);
            UIFactory.Place(t1.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1000f, 150f));
            Text t2 = UIFactory.Label(titleBox, "CANNON!", 150, Palette.Red);
            UIFactory.Place(t2.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1000f, 170f));
            t2.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -3f);

            Text tag = UIFactory.Label(mainMenu, "How far can one roach fly?", 40, Palette.White);
            UIFactory.Place(tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(900f, 60f));

            RectTransform col = UIFactory.NewRect("Buttons", mainMenu);
            UIFactory.Place(col, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(520f, 420f));
            Button play = UIFactory.Button(col, "PLAY", Palette.Green, 72, () => game.StartGame());
            UIFactory.Place((RectTransform)play.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(520f, 160f));
            play.gameObject.AddComponent<UIPulse>().amount = 0.035f;
            Button upg = UIFactory.Button(col, "UPGRADES", Palette.Orange, 46, () => ShowUpgrades(true));
            UIFactory.Place((RectTransform)upg.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(460f, 100f));
            Button set = UIFactory.Button(col, "SETTINGS", Palette.Blue, 46, () => ShowSettings(true));
            UIFactory.Place((RectTransform)set.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(460f, 100f));

            menuBest = UIFactory.Label(mainMenu, "BEST: 0.0 m", 46, Palette.White);
            UIFactory.Place(menuBest.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(900f, 60f));
            menuCoins = UIFactory.Label(mainMenu, "COINS: 0", 38, Palette.Yellow);
            UIFactory.Place(menuCoins.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(900f, 50f));
        }

        void BuildAim(Transform root)
        {
            aimPanel = FullPanel(root, "Aim");

            aimBest = UIFactory.Label(aimPanel, "BEST 0.0 m", 44, Palette.White, TextAnchor.UpperLeft);
            UIFactory.Place(aimBest.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -36f), new Vector2(600f, 60f));

            Text hint = UIFactory.Label(aimPanel, "Set ANGLE and POWER, then FIRE!", 38, Palette.Cream);
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1000f, 60f));
            hint.gameObject.AddComponent<UIPulse>().amount = 0.04f;

            Button menu = UIFactory.Button(aimPanel, "MENU", Palette.Blue, 34, () => game.GoToMainMenu());
            UIFactory.Place((RectTransform)menu.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(170f, 90f));

            angleGroup = SliderGroup(aimPanel, "ANGLE", out angleSlider, out angleText, game.Config.minAngle, game.Config.maxAngle, Palette.Yellow);
            angleSlider.onValueChanged.AddListener(v => game.SetAngle(v));
            powerGroup = SliderGroup(aimPanel, "POWER", out powerSlider, out powerText, Mathf.RoundToInt(game.Config.minPower * 100f), Mathf.RoundToInt(game.Config.maxPower * 100f), Palette.Red);
            powerSlider.onValueChanged.AddListener(v => game.SetPower(v / 100f));

            Button fire = UIFactory.Button(aimPanel, "FIRE!", Palette.Red, 78, () => game.Fire());
            fireButton = (RectTransform)fire.transform;
            fire.gameObject.AddComponent<UIPulse>().amount = 0.05f;
        }

        RectTransform SliderGroup(Transform parent, string title, out Slider slider, out Text valueText, float min, float max, Color fill)
        {
            RectTransform group = UIFactory.Card(parent, title + "Group", new Color(1f, 0.95f, 0.84f, 0.92f));
            Text label = UIFactory.Label(group, title, 38, Palette.White, TextAnchor.MiddleLeft);
            UIFactory.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -10f), new Vector2(300f, 56f));
            valueText = UIFactory.Label(group, "", 44, Palette.Yellow, TextAnchor.MiddleRight);
            UIFactory.Place(valueText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -8f), new Vector2(260f, 60f));
            slider = UIFactory.Slider(group, min, max, min, true, fill);
            RectTransform srt = (RectTransform)slider.transform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.offsetMin = new Vector2(30f, 14f);
            srt.offsetMax = new Vector2(-30f, 14f + 84f);
            return group;
        }

        void BuildHud(Transform root)
        {
            hud = FullPanel(root, "HUD");
            hudDistance = UIFactory.Label(hud, "0.0 m", 96, Palette.White);
            UIFactory.Place(hudDistance.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(700f, 110f));
            hudSpeed = UIFactory.Label(hud, "SPEED 0 m/s", 40, Palette.Cream);
            UIFactory.Place(hudSpeed.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(600f, 54f));
            hudBest = UIFactory.Label(hud, "BEST 0.0 m", 36, Palette.Yellow, TextAnchor.UpperLeft);
            UIFactory.Place(hudBest.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -36f), new Vector2(500f, 50f));
            hudCounters = UIFactory.Label(hud, "HITS 0   BOOSTS 0", 32, Palette.White, TextAnchor.UpperLeft);
            UIFactory.Place(hudCounters.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -90f), new Vector2(600f, 50f));
            pauseButton = UIFactory.Button(root, "II", Palette.Blue, 48, () => game.TogglePause());
            UIFactory.Place((RectTransform)pauseButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(110f, 110f));
        }

        void BuildPause(Transform root)
        {
            pausePanel = FullPanel(root, "Pause", new Color(0.05f, 0.03f, 0.02f, 0.6f));
            RectTransform card = UIFactory.Card(pausePanel, "Card", Palette.Cream);
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 640f));
            Text title = UIFactory.Label(card, "PAUSED", 90, Palette.Yellow);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(600f, 110f));
            Button resume = UIFactory.Button(card, "RESUME", Palette.Green, 56, () => game.Resume());
            UIFactory.Place((RectTransform)resume.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(460f, 120f));
            Button restart = UIFactory.Button(card, "RESTART", Palette.Orange, 48, () => game.Restart());
            UIFactory.Place((RectTransform)restart.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(420f, 100f));
            Button menu = UIFactory.Button(card, "MAIN MENU", Palette.Blue, 44, () => game.GoToMainMenu());
            UIFactory.Place((RectTransform)menu.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(420f, 100f));
        }

        void BuildResults(Transform root)
        {
            resultsPanel = FullPanel(root, "Results", new Color(0.05f, 0.03f, 0.02f, 0.45f));
            RectTransform card = UIFactory.Card(resultsPanel, "Card", Palette.Cream);
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 960f));

            resTitle = UIFactory.Label(card, "SPLAT!", 96, Palette.Red);
            UIFactory.Place(resTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(820f, 120f));

            Text dl = UIFactory.Label(card, "FINAL DISTANCE", 38, Palette.White);
            UIFactory.Place(dl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(820f, 50f));
            resDistance = UIFactory.Label(card, "0.0 m", 120, Palette.Yellow);
            UIFactory.Place(resDistance.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(820f, 140f));

            resRecord = UIFactory.Label(card, "NEW RECORD!", 64, Palette.Red);
            UIFactory.Place(resRecord.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(820f, 80f));
            resRecord.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);
            var pulse = resRecord.gameObject.AddComponent<UIPulse>();
            pulse.amount = 0.1f;
            pulse.speed = 9f;

            resBest = UIFactory.Label(card, "BEST DISTANCE  0.0 m", 44, Palette.White);
            UIFactory.Place(resBest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -450f), new Vector2(820f, 56f));
            resCoins = UIFactory.Label(card, "COINS EARNED  +0", 50, Palette.Yellow);
            UIFactory.Place(resCoins.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -515f), new Vector2(820f, 60f));
            resDetails = UIFactory.Label(card, "", 30, Palette.Ink, TextAnchor.UpperCenter, false);
            UIFactory.Place(resDetails.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -590f), new Vector2(820f, 120f));

            Button restart = UIFactory.Button(card, "RESTART", Palette.Green, 60, () => game.Restart());
            UIFactory.Place((RectTransform)restart.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-200f, 50f), new Vector2(370f, 130f));
            restart.gameObject.AddComponent<UIPulse>().amount = 0.03f;
            Button menu = UIFactory.Button(card, "MAIN MENU", Palette.Blue, 44, () => game.GoToMainMenu());
            UIFactory.Place((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 50f), new Vector2(370f, 130f));
        }

        void BuildSettings(Transform root)
        {
            settingsPanel = FullPanel(root, "Settings", new Color(0.05f, 0.03f, 0.02f, 0.6f));
            RectTransform card = UIFactory.Card(settingsPanel, "Card", Palette.Cream);
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 820f));
            Text title = UIFactory.Label(card, "SETTINGS", 84, Palette.Yellow);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760f, 100f));

            Text ml = UIFactory.Label(card, "MASTER VOLUME", 38, Palette.White, TextAnchor.MiddleLeft);
            UIFactory.Place(ml.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -160f), new Vector2(600f, 50f));
            masterSlider = UIFactory.Slider(card, 0f, 1f, SaveManager.MasterVolume, false, Palette.Green);
            UIFactory.Place((RectTransform)masterSlider.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(680f, 84f));
            masterSlider.onValueChanged.AddListener(_ => OnVolumeChanged());

            Text sl = UIFactory.Label(card, "SOUND FX VOLUME", 38, Palette.White, TextAnchor.MiddleLeft);
            UIFactory.Place(sl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -330f), new Vector2(600f, 50f));
            sfxSlider = UIFactory.Slider(card, 0f, 1f, SaveManager.SfxVolume, false, Palette.Orange);
            UIFactory.Place((RectTransform)sfxSlider.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(680f, 84f));
            sfxSlider.onValueChanged.AddListener(_ => OnVolumeChanged());

            Button reset = UIFactory.Button(card, "RESET PROGRESS", Palette.Red, 38, OnResetPressed);
            UIFactory.Place((RectTransform)reset.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -520f), new Vector2(520f, 100f));
            resetLabel = reset.GetComponentInChildren<Text>();

            Button back = UIFactory.Button(card, "BACK", Palette.Blue, 50, () => ShowSettings(false));
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(360f, 110f));
        }

        void BuildUpgrades(Transform root)
        {
            upgradesPanel = FullPanel(root, "Upgrades", new Color(0.05f, 0.03f, 0.02f, 0.6f));
            RectTransform card = UIFactory.Card(upgradesPanel, "Card", Palette.Cream);
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 860f));
            Text title = UIFactory.Label(card, "UPGRADES", 84, Palette.Orange);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760f, 100f));
            upgradesCoins = UIFactory.Label(card, "COINS: 0", 46, Palette.Yellow);
            UIFactory.Place(upgradesCoins.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(760f, 60f));

            string[] items = { "BIGGER CANNON", "ROCKET BOOTS", "THICKER SHELL" };
            for (int i = 0; i < items.Length; i++)
            {
                Button b = UIFactory.Button(card, items[i] + "  -  SOON", new Color(0.7f, 0.66f, 0.6f), 36, null);
                b.interactable = false;
                UIFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -240f - i * 120f), new Vector2(640f, 96f));
            }
            Text note = UIFactory.Label(card, "Coming in a future update. Keep stacking coins!", 28, Palette.Ink, TextAnchor.MiddleCenter, false);
            UIFactory.Place(note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -600f), new Vector2(760f, 50f));

            Button back = UIFactory.Button(card, "BACK", Palette.Blue, 50, () => ShowUpgrades(false));
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(360f, 110f));
        }

        // ------------------------------------------------------------------ state

        public void ShowState(GameState state)
        {
            bool paused = state == GameState.Paused;
            GameState underlying = paused ? game.StateBeforePause : state;

            mainMenu.gameObject.SetActive(state == GameState.MainMenu);
            aimPanel.gameObject.SetActive(underlying == GameState.Aiming && !paused);
            hud.gameObject.SetActive(underlying == GameState.Flying || state == GameState.GameOver);
            pauseButton.gameObject.SetActive(state == GameState.Flying);
            pausePanel.gameObject.SetActive(paused);
            resultsPanel.gameObject.SetActive(state == GameState.GameOver);
            if (state != GameState.MainMenu)
            {
                settingsPanel.gameObject.SetActive(false);
                upgradesPanel.gameObject.SetActive(false);
            }
            if (state == GameState.MainMenu) RefreshMenu();
            if (state == GameState.Aiming) RefreshAim();
            if (state == GameState.Flying) ResetHudCache();
        }

        void ShowSettings(bool show)
        {
            settingsPanel.gameObject.SetActive(show);
            if (show)
            {
                masterSlider.SetValueWithoutNotify(SaveManager.MasterVolume);
                sfxSlider.SetValueWithoutNotify(SaveManager.SfxVolume);
                resetArmedUntil = 0f;
                resetLabel.text = "RESET PROGRESS";
            }
            else SaveManager.Save();
        }

        void ShowUpgrades(bool show)
        {
            upgradesPanel.gameObject.SetActive(show);
            if (show) upgradesCoins.text = "COINS: " + SaveManager.TotalCoins;
        }

        void OnVolumeChanged()
        {
            SaveManager.MasterVolume = masterSlider.value;
            SaveManager.SfxVolume = sfxSlider.value;
            game.Audio.SetVolumes(masterSlider.value, sfxSlider.value);
        }

        void OnResetPressed()
        {
            if (Time.unscaledTime < resetArmedUntil)
            {
                SaveManager.ResetProgress();
                resetLabel.text = "PROGRESS RESET";
                resetArmedUntil = 0f;
                RefreshMenu();
            }
            else
            {
                resetArmedUntil = Time.unscaledTime + 3f;
                resetLabel.text = "TAP AGAIN TO CONFIRM";
            }
        }

        public void RefreshMenu()
        {
            menuBest.text = "BEST: " + FormatDistance(SaveManager.BestDistance);
            menuCoins.text = "COINS: " + SaveManager.TotalCoins;
        }

        public void RefreshAim()
        {
            aimBest.text = "BEST " + FormatDistance(SaveManager.BestDistance);
            angleSlider.SetValueWithoutNotify(game.Cannon.Angle);
            powerSlider.SetValueWithoutNotify(game.Cannon.PowerPercent);
            SetAimLabels(game.Cannon.Angle, game.Cannon.PowerPercent);
        }

        public void SetAimLabels(float angle, int powerPercent)
        {
            angleText.text = Mathf.RoundToInt(angle) + "°";
            powerText.text = powerPercent + "%";
        }

        void ResetHudCache()
        {
            lastDistTenths = lastSpeed = lastHits = lastBoosts = -1;
            hudBest.text = "BEST " + FormatDistance(SaveManager.BestDistance);
        }

        public void UpdateHud(float distance, float speed, int hits, int boosts)
        {
            int tenths = Mathf.FloorToInt(distance * 10f);
            if (tenths != lastDistTenths)
            {
                lastDistTenths = tenths;
                hudDistance.text = FormatDistance(tenths / 10f);
            }
            int sp = Mathf.RoundToInt(speed);
            if (sp != lastSpeed)
            {
                lastSpeed = sp;
                hudSpeed.text = "SPEED " + sp + " m/s";
            }
            if (hits != lastHits || boosts != lastBoosts)
            {
                lastHits = hits;
                lastBoosts = boosts;
                hudCounters.text = "HITS " + hits + "   BOOSTS " + boosts;
            }
        }

        public void ShowResults(RunResults r)
        {
            switch (r.reason)
            {
                case EndReason.Spikes: resTitle.text = "SKEWERED!"; break;
                case EndReason.OutOfBounds: resTitle.text = "LOST IN SPACE!"; break;
                case EndReason.Timeout: resTitle.text = "STILL GOING?!"; break;
                default: resTitle.text = r.distance < 15f ? "PFFT..." : r.distance > 150f ? "LEGENDARY!" : "SPLAT!"; break;
            }
            resDistance.text = FormatDistance(r.distance);
            resRecord.gameObject.SetActive(r.isNewRecord);
            resBest.text = "BEST DISTANCE  " + FormatDistance(r.best);
            resCoins.text = "COINS EARNED  +" + r.totalCoinsEarned;
            resDetails.text =
                $"Distance coins {r.distanceCoins}  +  Bonus coins {r.bonusCoins}\n" +
                $"Objects hit {r.objectsHit}   Boosts {r.boosts}\n" +
                $"Max height {r.maxHeight:0.0} m   Top speed {r.topSpeed:0} m/s";
            hudDistance.text = FormatDistance(r.distance);
        }

        public static string FormatDistance(float meters) => meters.ToString("0.0") + " m";

        // ------------------------------------------------------------------ layout

        void Update()
        {
            ApplyLayout(false);
        }

        void ApplyLayout(bool force)
        {
            bool isPortrait = Screen.height > Screen.width;
            if (!force && portrait.HasValue && portrait.Value == isPortrait) return;
            portrait = isPortrait;

            scaler.referenceResolution = isPortrait ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = isPortrait ? 0f : 1f;

            if (isPortrait)
            {
                StretchBottom(powerGroup, 30f, 150f);
                StretchBottom(angleGroup, 200f, 150f);
                UIFactory.Place(fireButton, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 380f), new Vector2(420f, 170f));
            }
            else
            {
                UIFactory.Place(powerGroup, Vector2.zero, Vector2.zero, new Vector2(30f, 30f), new Vector2(760f, 150f));
                UIFactory.Place(angleGroup, Vector2.zero, Vector2.zero, new Vector2(30f, 200f), new Vector2(760f, 150f));
                UIFactory.Place(fireButton, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(360f, 220f));
            }
        }

        static void StretchBottom(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-60f, height);
        }
    }
}
