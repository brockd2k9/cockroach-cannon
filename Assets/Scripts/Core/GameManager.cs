using System.Collections;
using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Composition root and game-flow controller. Builds every system at startup (camera, world, cannon,
    /// cockroach, UI, audio, FX), owns the state machine and implements Fire / Pause / Restart / Menu.
    /// Drop this component on an empty GameObject in any scene to get the whole game.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] GameConfig config = new GameConfig();

        public GameConfig Config => config;
        public GameStateManager States { get; } = new GameStateManager();
        public GameState State => States.Current;
        public GameState StateBeforePause => States.StateBeforePause;
        public RunStats Stats { get; } = new RunStats();
        public DistanceTracker Distance { get; } = new DistanceTracker();

        public CannonController Cannon { get; private set; }
        public CockroachController Roach { get; private set; }
        public CameraFollow CameraRig { get; private set; }
        public WorldGenerator World { get; private set; }
        public UIManager UI { get; private set; }
        public AudioManager Audio { get; private set; }
        public EffectsManager Fx { get; private set; }

        public RunResults LastResults { get; private set; }
        public bool IsRunEnding => runEnding;
        public int CompletedRuns { get; private set; }

        bool runEnding;
        Coroutine resultsRoutine;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameManager] Duplicate GameManager destroyed.");
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Build();
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            ObjectInteraction.AnyInteraction -= OnInteraction;
            UIFactory.ButtonClicked = null;
            Services.Audio = null;
            Services.Fx = null;
            Services.Camera = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        // ------------------------------------------------------------------ construction

        void Build()
        {
            PhysicsSetup.Apply(config);
            Application.targetFrameRate = 60;

            // The game creates its own camera; disable any template camera to avoid duplicate listeners.
            foreach (Camera c in Camera.allCameras) c.gameObject.SetActive(false);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            cam.orthographic = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            camGo.AddComponent<AudioListener>();
            CameraRig = camGo.AddComponent<CameraFollow>();

            Audio = new GameObject("Audio").AddComponent<AudioManager>();
            Audio.transform.SetParent(transform, false);
            Audio.Init();

            Fx = new GameObject("Effects").AddComponent<EffectsManager>();
            Fx.transform.SetParent(transform, false);
            Fx.Init();

            World = new GameObject("World").AddComponent<WorldGenerator>();
            World.transform.SetParent(transform, false);
            World.Init(config, cam);

            Cannon = new GameObject("Cannon").AddComponent<CannonController>();
            Cannon.transform.SetParent(transform, false);
            Cannon.transform.position = new Vector3(0f, WorldGenerator.GroundY, 0f);
            Cannon.Init(config);

            Roach = CockroachFactory.Create(config, transform);
            Cannon.LoadedRoach = Roach;
            Roach.RunEnded += OnRunEnded;
            Roach.Impact += OnRoachImpact;

            UI = new GameObject("UIRoot").AddComponent<UIManager>();
            UI.transform.SetParent(transform, false);
            UI.Build(this);

            Services.Audio = Audio;
            Services.Fx = Fx;
            Services.Camera = CameraRig;
            UIFactory.ButtonClicked = () => Audio.Play(Sfx.Click, 0.8f);
            ObjectInteraction.AnyInteraction += OnInteraction;
            States.Changed += OnStateChanged;

            PrepareNewRun();
            States.Force(GameState.MainMenu);
        }

        // ------------------------------------------------------------------ public flow API (UI + tests)

        public void StartGame()
        {
            if (State != GameState.MainMenu) return;
            PrepareNewRun();
            States.TryChange(GameState.Aiming);
        }

        public void SetAngle(float degrees)
        {
            if (State != GameState.Aiming) return;
            Cannon.SetAngle(degrees);
            UI.SetAimLabels(Cannon.Angle, Cannon.PowerPercent);
        }

        /// <param name="fraction">0..1 (clamped to the configured 10%-100%).</param>
        public void SetPower(float fraction)
        {
            if (State != GameState.Aiming) return;
            Cannon.SetPower(fraction);
            UI.SetAimLabels(Cannon.Angle, Cannon.PowerPercent);
        }

        /// <summary>Fires the cannon. Returns false if firing is not allowed right now (e.g. already flying).</summary>
        public bool Fire()
        {
            if (State != GameState.Aiming || Roach.IsLaunched) return false;
            if (!States.TryChange(GameState.Flying)) return false;

            Vector2 dir = Cannon.Direction;
            Vector2 start = Cannon.MuzzlePosition + dir * 0.15f;
            float spin = Random.Range(config.minLaunchSpin, config.maxLaunchSpin) * (Random.value < 0.65f ? 1f : -1f);
            LaunchRoach(start, Cannon.Angle, Cannon.LaunchVelocity, spin);

            Cannon.PlayFireAnimation();
            Fx.MuzzleBlast(Cannon.MuzzlePosition, dir);
            Audio.Play(Sfx.Cannon);
            Audio.Play(Sfx.Whee, 0.7f, Random.Range(0.95f, 1.1f));
            CameraRig.Shake(0.35f + 0.25f * Cannon.Power, 0.25f);
            return true;
        }

        /// <summary>Testing/debug hook: launch from an arbitrary point (skips the cannon).</summary>
        public bool LaunchFromPosition(Vector2 position, Vector2 velocity, float spin = 0f)
        {
            if (State != GameState.Aiming || Roach.IsLaunched) return false;
            if (!States.TryChange(GameState.Flying)) return false;
            LaunchRoach(position, 0f, velocity, spin);
            return true;
        }

        void LaunchRoach(Vector2 position, float angle, Vector2 velocity, float spin)
        {
            Roach.Launch(position, angle, velocity, spin);
            Distance.Begin(position);
            CameraRig.SetTarget(Roach.transform, Roach.Body);
            Cannon.SetAimingVisible(false);
        }

        public void Pause()
        {
            if (State == GameState.Flying || State == GameState.Aiming) States.TryChange(GameState.Paused);
        }

        public void Resume()
        {
            if (State == GameState.Paused) States.TryChange(StateBeforePause);
        }

        public void TogglePause()
        {
            if (State == GameState.Paused) Resume();
            else Pause();
        }

        /// <summary>Immediately start a fresh run at the cannon (from game over, pause, or mid-flight).</summary>
        public void Restart()
        {
            if (State == GameState.MainMenu) return;
            PrepareNewRun();
            States.Force(GameState.Aiming);
        }

        public void GoToMainMenu()
        {
            PrepareNewRun();
            States.Force(GameState.MainMenu);
        }

        // ------------------------------------------------------------------ internals

        void PrepareNewRun()
        {
            if (resultsRoutine != null) StopCoroutine(resultsRoutine);
            resultsRoutine = null;
            runEnding = false;

            Stats.Reset();
            Distance.Reset();
            Fx.ClearAll();
            Roach.ResetForCannon();
            Cannon.SetAimingVisible(true);
            CameraRig.ResetToStart(Cannon.transform.position);
            int seed = config.fixedSeed != 0 ? config.fixedSeed : Random.Range(1, int.MaxValue);
            World.ResetWorld(seed);
            Roach.PlaceInCannon(Cannon.PivotPosition + Cannon.Direction * Cannon.loadDistance, Cannon.Angle);
        }

        void OnStateChanged(GameState from, GameState to)
        {
            Time.timeScale = to == GameState.Paused ? 0f : Mathf.Max(0.01f, config.runTimeScale);
            AudioListener.pause = to == GameState.Paused;
            Cannon.ControlsEnabled = to == GameState.Aiming;
            UI.ShowState(to);
        }

        void OnRunEnded(EndReason reason)
        {
            bool flying = State == GameState.Flying || (State == GameState.Paused && StateBeforePause == GameState.Flying);
            if (!flying || runEnding) return;
            runEnding = true;
            Distance.Sample(Roach.Body.position, 0f);
            Distance.Stop();
            CameraRig.Shake(0.15f, 0.15f);
            resultsRoutine = StartCoroutine(ShowResultsAfterDelay(reason));
        }

        IEnumerator ShowResultsAfterDelay(EndReason reason)
        {
            // scaled time: pausing during the delay also pauses this
            yield return new WaitForSeconds(config.resultsDelay);
            while (State == GameState.Paused) yield return null;
            resultsRoutine = null;
            FinishRun(reason);
        }

        void FinishRun(EndReason reason)
        {
            if (State != GameState.Flying) return;
            float distance = Distance.MaxDistance;
            int distanceCoins = ScoreCalculator.DistanceCoins(distance, config);
            int total = distanceCoins + Stats.BonusCoins;
            bool record = SaveManager.RecordRun(distance, total);
            CompletedRuns++;

            var r = new RunResults
            {
                distance = distance,
                best = SaveManager.BestDistance,
                isNewRecord = record,
                distanceCoins = distanceCoins,
                bonusCoins = Stats.BonusCoins,
                totalCoinsEarned = total,
                walletCoins = SaveManager.TotalCoins,
                objectsHit = Stats.ObjectsHit,
                boosts = Stats.BoostsTriggered,
                maxHeight = Distance.MaxHeight,
                topSpeed = Distance.TopSpeed,
                reason = reason
            };
            LastResults = r;
            States.TryChange(GameState.GameOver);
            UI.ShowResults(r);
            Audio.Play(record ? Sfx.NewRecord : Sfx.Results);
        }

        void OnInteraction(ObjectInteraction obj, CockroachController roach, bool first)
        {
            if (roach != Roach || State != GameState.Flying) return;
            Stats.Register(obj.Kind, obj.CountsAsBoost, obj.BonusCoins, obj.BonusPoints, first);
            if (!first) return;
            string text = obj.BonusCoins > 0 ? obj.DisplayName + "\n+" + obj.BonusCoins + " coins" : obj.DisplayName;
            Color color = obj.Kind == ObjectKind.Spikes ? Palette.Red : Palette.Yellow;
            Fx.Popup(text, roach.Body.position + Vector2.up * 1.5f, color);
        }

        void OnRoachImpact(float speed, Vector2 point, bool ground)
        {
            if (speed > 3f) Audio.Play(Sfx.Thud, Mathf.Clamp01(speed / 18f), Random.Range(0.85f, 1.2f));
            if (ground && speed > 6f) Fx.Dust(point, speed);
            if (speed > 16f) CameraRig.Shake(0.25f, 0.15f);
        }

        void Update()
        {
            if (State == GameState.Flying && Distance.Active)
            {
                Distance.Sample(Roach.Body.position, Roach.Velocity.magnitude);
            }
            if (State == GameState.Flying)
                UI.UpdateHud(Distance.MaxDistance, Distance.Active ? Distance.CurrentSpeed : 0f, Stats.ObjectsHit, Stats.BoostsTriggered);
            HandleKeyboard();
        }

        void HandleKeyboard()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (UI.IsSettingsOpen) return;
                TogglePause();
            }
            switch (State)
            {
                case GameState.MainMenu:
                    if (Input.GetKeyDown(KeyCode.Return)) StartGame();
                    break;
                case GameState.Aiming:
                    float dt = Time.unscaledDeltaTime;
                    float angleDir = (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) ? 1f : 0f)
                                     - (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) ? 1f : 0f);
                    float powerDir = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                                     - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1f : 0f);
                    if (angleDir != 0f || powerDir != 0f)
                    {
                        SetAngle(Cannon.Angle + angleDir * 45f * dt);
                        SetPower(Cannon.Power + powerDir * 0.5f * dt);
                        UI.RefreshAim();
                    }
                    if (Input.GetKeyDown(KeyCode.Space)) Fire();
                    break;
                case GameState.GameOver:
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.R)) Restart();
                    break;
                case GameState.Flying:
                    if (Input.GetKeyDown(KeyCode.R)) Restart();
                    break;
            }
#endif
        }
    }
}
