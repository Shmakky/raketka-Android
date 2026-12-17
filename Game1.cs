using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Raketka;

public sealed partial class Game1 : Game
{
    private const int FrameWidth = 48;
    private const int FrameHeight = 64;
    private const int FrameCount = 4;
    private const int Scale = 2;
    private const int ShipWidth = FrameWidth * Scale;
    private const int ShipHeight = FrameHeight * Scale;
    private const int SmallAsteroidSize = 96;
    private const int MediumAsteroidSize = 144;
    private const int LargeAsteroidSize = 192;
    private static readonly int[] AsteroidSizes = { SmallAsteroidSize, MediumAsteroidSize, LargeAsteroidSize };
    private const int ExplosionFrameSize = 64;
    private const int ExplosionFrameCount = 6;
    private const int SmallExplosionDrawSize = 156;
    private const float ExplosionSecondsPerFrame = 0.055f;
    private const double SecondsPerFrame = 0.08;
    private const float MouseSpeed = 320f;
    private const float KeyboardSpeed = 270f;
    private const float AsteroidSpeed = 140f;
    private const int StartingAsteroids = 6;
    private const int MaxAsteroids = 18;
    private const float SecondsPerExtraAsteroid = 20f;
    private const float StartingSpeedMultiplier = 1.25f;
    private const float SpeedIncreasePerSecond = 0.0075f;
    private const float MaxSpeedMultiplier = 2.4f;
    private const float ShotSpeed = 620f;
    private const int UfoWidth = 128;
    private const int UfoHeight = 64;
    private const int UfoPoints = 1000;
    private const float FirstUfoDelay = 25f;
    private const float UfoShotInterval = 1.05f;
    private const float AssaultUfoShotInterval = 0.72f;
    private const float UfoShotSpread = MathHelper.Pi / 15f;
    private const float EnemyShotSpeed = 340f;
    private const float PickupFallSpeed = 175f;
    private const int PickupWidth = 48;
    private const float BonusPulseFrequency = 1.4f;
    private const float LifeIconPulseSeconds = 10f;
    private const int MaxShotPower = 3;
    private const float SecondsBetweenShots = 0.15f;
    private const float SecondsBeforeRestart = 1.2f;
    private const int StartingLives = 5;
    private const int HudMargin = 24;
    private const int ScoreBoardSize = ScoreBoardStore.Size;
    private const int ScoreBoardSidePadding = 24;
    private const int ScoreBoardColumnWidth = 568;
    private const int ScoreBoardWidth = 2 * (ScoreBoardSidePadding + ScoreBoardColumnWidth);
    private const int ScoreDigitCount = 8;
    private const int ScoreMaxValue = 99_999_999;
    private const float ScoreBoardNameGap = 56f;
    private const float ScoreRefreshSeconds = 3f;
    private const float ScoreBoardHoldSeconds = 5f;
    private const float TitleCreditSeconds = 5f;
    private const float TitleScoreBoardSeconds = 8f;
    private const int ScoreNameLength = ScoreBoardStore.NameLength;
    private const int MaxBackgroundObjects = 5;
    private static readonly Color BackgroundObjectTint = new(255, 255, 255, 145);
    private static readonly string[] BackgroundSpriteFiles =
    {
        "1-ruzova-pruhovana-planeta.png",
        "2-ruzova-planeta-s-prstencem.png",
        "3-tyrkysova-pruhovana-planeta.png",
        "4-tyrkysova-hvezda.png",
        "5-zlata-hvezda.png",
        "6-zelena-kraterova-planeta.png",
        "7-modra-planeta-s-prstencem.png",
        "8-fialova-planeta.png",
    };

    private readonly GraphicsDeviceManager graphics;
    private readonly Vector2[] stars = new Vector2[90];
    private readonly Random backgroundRandom = new();
    private readonly List<BackgroundObject> backgroundObjects = new(MaxBackgroundObjects);
    private readonly Texture2D[] backgroundTextures = new Texture2D[BackgroundSpriteFiles.Length];
    private float backgroundSpawnDelay;
    private readonly Asteroid[] asteroids = new Asteroid[MaxAsteroids];
    private readonly List<Asteroid> asteroidFragments = new();
    private readonly List<Shot> shots = new();
    private readonly List<Shot> enemyShots = new();
    private readonly List<Pickup> pickups = new();
    private readonly Dictionary<int, double> lifeIconPulseEnds = new();
    private readonly List<Explosion> explosions = new();
    private readonly Random asteroidRandom = new();
    private int screenWidth;
    private int screenHeight;
    private Vector2 ship;
    private Point? previousMousePosition;
    private Vector2? mouseTarget;
    private SpriteBatch spriteBatch = null!;
    private Texture2D rocketSheet = null!;
    private Texture2D asteroidTexture = null!;
    private Texture2D ufoTexture = null!;
    private Texture2D extraLifeTexture = null!;
    private Texture2D powerBoostTexture = null!;
    private Texture2D pickupGlow = null!;
    private Texture2D explosionSheet = null!;
    private SoundEffect shotSound = null!;
    private SoundEffect extraLifeSound = null!;
    private SoundEffect powerBoostSound = null!;
    private SoundEffect musicTrack = null!;
    private SoundEffectInstance music = null!;
    private SoundEffect alarmSound = null!;
    private SoundEffectInstance ufoAlarm = null!;
    private SoundEffect[] explosionSounds = null!;
    private Texture2D pixel = null!;
    private AssetPack assets = null!;
    private SpriteFont scoreFont = null!;
    private Dictionary<char, SpriteFont.Glyph> scoreGlyphs = null!;
    private float scoreDigitAdvance;
    private List<ScoreEntry> scoreBoard = new();
    private readonly ScoreBoardStore scoreStore = ScoreBoardStore.CreateDefault();
    private Task<List<ScoreEntry>>? scoreRead;
    private Task<List<ScoreEntry>>? scoreWrite;
    private float scoreRefreshDelay;
    private float scoreBoardHoldRemaining;
    private bool scoreBoardUnavailable;
    private bool scoreSaveFailed;
    private Guid submittedScoreId;
    private bool confirmationWasDown;
    private bool enteringScoreName;
    private bool checkingScoreRank;
    private string scoreName = "";
    private int latestScoreRank = -1;
    private Texture2D lifeIcon = null!;
    private double animationTime;
    private double roundTime;
    private float shotCooldown;
    private int shotPower = 1;
    private float restartDelay;
    private int score;
    private bool titleScreen = true;
    private int creditLetterTop;
    private int lives;
    private int activeAsteroidCount;
    private float activePlaySeconds;
    private readonly Ufo[] ufos = new Ufo[2];
    private float ufoSpawnDelay;
    private bool ufoAssaultActive;

    // Touch controls
    private const float TouchSpeed = 380f;
    private int dragTouchId = -1;
    private Vector2? touchTarget;
    private bool touchConfirmPressed;
    private readonly List<TouchCharButton> nameButtons = new();
    private Rectangle nameOkButton;
    private Rectangle nameBackButton;
    private bool nameLayoutReady;

    private readonly record struct TouchCharButton(Rectangle Bounds, char Character, string Label);

    private bool AnyUfoActive => ufos[0].Active || ufos[1].Active;
    private bool MaximumDifficulty =>
        activeAsteroidCount == MaxAsteroids && AsteroidSpeedMultiplier >= MaxSpeedMultiplier;
    private bool CanShowScoreBoard => lives == 0 && restartDelay == 0f && roundTitle == RoundTitle.None;

    private Span<Asteroid> ActiveAsteroids => asteroids.AsSpan(0, activeAsteroidCount);
    private float AsteroidSpeedMultiplier =>
        Math.Min(MaxSpeedMultiplier, StartingSpeedMultiplier + activePlaySeconds * SpeedIncreasePerSecond);

    private record struct Asteroid(
        Vector2 Position, int Size, float HorizontalSpeed, float Rotation, float SpinSpeed)
    {
        public float VerticalSpeed { get; set; } = AsteroidSpeed;
        public Vector2 Center => Position + new Vector2(Size / 2f);
    }
    private readonly record struct BackgroundObject(
        Texture2D Texture, Vector2 Position, Point Size, float Speed);
    private readonly record struct Explosion(Vector2 Center, int Size, float Age);
    private readonly record struct Shot(Vector2 Position, Vector2 Velocity);

    private enum PickupKind { ExtraLife, PowerBoost }
    private readonly record struct Pickup(Vector2 Center, PickupKind Kind);

    private struct Ufo
    {
        public bool Active;
        public Vector2 Center;
        public float LaneY;
        public float SpeedX;
        public float Age;
        public float ShotDelay;
    }

    public Game1()
    {
        graphics = new GraphicsDeviceManager(this);
        graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        graphics.IsFullScreen = true;
        IsMouseVisible = false;
    }

    protected override void LoadContent()
    {
        screenWidth = GraphicsDevice.Viewport.Width;
        screenHeight = GraphicsDevice.Viewport.Height;

        spriteBatch = new SpriteBatch(GraphicsDevice);
        assets = new AssetPack(Services);
        scoreFont = assets.Load<SpriteFont>("scorefont");
        LoadRoundTitles();
        scoreGlyphs = scoreFont.GetGlyphs();
        for (char digit = '0'; digit <= '9'; digit++)
            scoreDigitAdvance = MathF.Max(scoreDigitAdvance, scoreFont.MeasureString(digit.ToString()).X);
        if (scoreGlyphs.TryGetValue('S', out SpriteFont.Glyph creditLetter))
            creditLetterTop = creditLetter.Cropping.Y;
        lifeIcon = assets.LoadTexture(GraphicsDevice, "zivot.png");
        rocketSheet = assets.LoadTexture(GraphicsDevice, "raketka.png");
        asteroidTexture = assets.LoadTexture(GraphicsDevice, "asteroid.png");
        ufoTexture = assets.LoadTexture(GraphicsDevice, "ufo.png");
        extraLifeTexture = assets.LoadTexture(GraphicsDevice, "1up.png");
        powerBoostTexture = assets.LoadTexture(GraphicsDevice, "power-boost.png");
        explosionSheet = assets.LoadTexture(GraphicsDevice, "vybuch.png");
        shotSound = assets.LoadSound("shoot.wav");
        extraLifeSound = assets.LoadSound("zivot.wav");
        powerBoostSound = assets.LoadSound("powerboost.wav");
        musicTrack = assets.LoadSound("retro.wav");
        music = musicTrack.CreateInstance();
        music.IsLooped = true;
        music.Volume = 0.60f;
        alarmSound = assets.LoadSound("alarm.wav");
        ufoAlarm = alarmSound.CreateInstance();
        ufoAlarm.Volume = 0.45f;
        explosionSounds = new[]
        {
            assets.LoadSound("vybuch1.wav"),
            assets.LoadSound("vybuch2.wav")
        };
        pixel = new Texture2D(GraphicsDevice, 1, 1);
        pixel.SetData(new[] { Color.White });
        pickupGlow = CreatePickupGlow();

        var starRandom = new Random(42);
        for (int i = 0; i < stars.Length; i++)
            stars[i] = new Vector2(starRandom.Next(screenWidth), starRandom.Next(screenHeight));

        for (int i = 0; i < backgroundTextures.Length; i++)
            backgroundTextures[i] = assets.LoadTexture(GraphicsDevice, BackgroundSpriteFiles[i]);

        backgroundObjects.Clear();
        SpawnBackgroundObject(screenHeight * 0.22f);
        SpawnBackgroundObject(screenHeight * 0.62f);
        backgroundSpawnDelay = 4f;

        TouchPanel.EnabledGestures = GestureType.Tap;
        music.Play();
    }

    protected override void Update(GameTime gameTime)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        UpdateScoreBoard(elapsed);

        KeyboardState keyboard = Keyboard.GetState();
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
            return;
        }

        UpdateTouchInput();
        MouseState mouse = Mouse.GetState();
        animationTime = (animationTime + gameTime.ElapsedGameTime.TotalSeconds)
            % (FrameCount * SecondsPerFrame);

        if (titleScreen)
        {
            UpdateTitleScreen(keyboard, mouse, elapsed);
            base.Update(gameTime);
            return;
        }

        UpdateRoundTitle(elapsed);
        if (roundTitle != RoundTitle.Start)
        {
            if (lives > 0 && restartDelay == 0f)
                AdvanceDifficulty(elapsed);
            UpdateAsteroids(elapsed);
        }
        UpdateExplosions(elapsed);
        UpdateRound(keyboard, mouse, elapsed);

        UpdateBackground(elapsed, AsteroidSpeedMultiplier);
        base.Update(gameTime);
    }

    private void UpdateTitleScreen(KeyboardState keyboard, MouseState mouse, float elapsed)
    {
        UpdateBackground(elapsed, 0.55f);
        if (ConfirmationPressed(keyboard, mouse))
            StartNewGame();
    }

    private bool ConfirmationPressed(KeyboardState keyboard, MouseState mouse)
    {
        bool isDown = keyboard.IsKeyDown(Keys.Enter) || mouse.LeftButton == ButtonState.Pressed;
        bool pressed = (isDown && !confirmationWasDown) || touchConfirmPressed;
        confirmationWasDown = isDown;
        touchConfirmPressed = false;
        return pressed;
    }

    private float ScoreBoardScale => Math.Min(HudScale, Math.Min((screenWidth - 32f) / ScoreBoardWidth, (screenHeight - 32f) / 474f));

    private int ScoreBoardTop(float scale) => (int)(12f * scale);

    private void EnsureNameLayout()
    {
        if (nameLayoutReady)
            return;
        nameLayoutReady = true;
        nameButtons.Clear();
        float scale = ScoreBoardScale;
        int top = ScoreBoardTop(scale) + (int)(474f * scale) + Math.Max(10, (int)(14f * scale));
        int bottomMargin = Math.Max(10, (int)(12f * scale));
        int gap = Math.Max(4, (int)(6f * scale));
        const int cols = 10;
        int btn = Math.Min((screenHeight - bottomMargin - top - 4 * gap) / 5, (screenWidth - 24 - (cols - 1) * gap) / cols);
        btn = Math.Clamp(btn, 36, 96);
        string[] rows = { "1234567890", "QWERTZUIOP", "ASDFGHJKL", "YXCVBNM" };
        for (int row = 0; row < rows.Length; row++)
        {
            int rowW = rows[row].Length * btn + (rows[row].Length - 1) * gap;
            int rowX = screenWidth / 2 - rowW / 2;
            int y = top + row * (btn + gap);
            for (int col = 0; col < rows[row].Length; col++)
            {
                char character = rows[row][col];
                var bounds = new Rectangle(rowX + col * (btn + gap), y, btn, btn);
                nameButtons.Add(new TouchCharButton(bounds, character, character.ToString()));
            }
        }
        int totalW = cols * btn + (cols - 1) * gap;
        int startX = screenWidth / 2 - totalW / 2;
        int actionY = top + 4 * (btn + gap);
        int actionW = (int)(btn * 2.4f);
        nameBackButton = new Rectangle(startX, actionY, actionW, btn);
        nameOkButton = new Rectangle(startX + totalW - actionW, actionY, actionW, btn);
    }

    private void UpdateTouchInput()
    {
        TouchCollection touches = TouchPanel.GetState();
        bool moveFound = false;

        foreach (TouchLocation touch in touches)
        {
            Point p = touch.Position.ToPoint();

            if (touch.State == TouchLocationState.Pressed)
            {
                // Name entry has priority over gameplay controls when visible.
                if (enteringScoreName && CanShowScoreBoard && scoreWrite is null)
                {
                    EnsureNameLayout();
                    foreach (TouchCharButton b in nameButtons)
                    {
                        if (b.Bounds.Contains(p) && scoreName.Length < ScoreNameLength)
                        {
                            scoreName += b.Character;
                            break;
                        }
                    }
                    if (nameBackButton.Contains(p))
                    {
                        if (scoreName.Length > 0)
                            scoreName = scoreName[..^1];
                    }
                    else if (nameOkButton.Contains(p))
                    {
                        touchConfirmPressed = true;
                    }
                    continue;
                }

                // Non-gameplay tap = confirm/start
                if (titleScreen || lives == 0 || roundTitle != RoundTitle.None)
                {
                    touchConfirmPressed = true;
                    continue;
                }

                if (dragTouchId == -1)
                {
                    dragTouchId = touch.Id;
                    SetTouchTarget(touch.Position);
                    moveFound = true;
                    continue;
                }
            }
            else if (touch.State == TouchLocationState.Moved || touch.State == TouchLocationState.Released)
            {
                if (touch.Id == dragTouchId)
                {
                    if (touch.State == TouchLocationState.Released)
                    {
                        dragTouchId = -1;
                        touchTarget = null;
                    }
                    else
                    {
                        SetTouchTarget(touch.Position);
                        moveFound = true;
                    }
                }
            }
        }

        if (dragTouchId != -1 && !moveFound)
        {
            bool exists = false;
            foreach (TouchLocation touch in touches)
                if (touch.Id == dragTouchId) { exists = true; break; }
            if (!exists)
                dragTouchId = -1;
        }
    }

    private void SetTouchTarget(Vector2 position)
    {
        mouseTarget = null;
        touchTarget = position;
    }

    private void UpdateBackground(float elapsed, float speedMultiplier)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            float speed = i % 3 == 0 ? 105f : 45f;
            stars[i].Y = (stars[i].Y + speed * speedMultiplier * elapsed) % screenHeight;
        }

        for (int i = backgroundObjects.Count - 1; i >= 0; i--)
        {
            BackgroundObject item = backgroundObjects[i];
            Vector2 position = item.Position + new Vector2(0f, item.Speed * speedMultiplier * elapsed);
            if (position.Y >= screenHeight)
                backgroundObjects.RemoveAt(i);
            else
                backgroundObjects[i] = item with { Position = position };
        }

        backgroundSpawnDelay -= elapsed;
        if (backgroundSpawnDelay <= 0f && backgroundObjects.Count < MaxBackgroundObjects)
        {
            SpawnBackgroundObject(0f);
            backgroundSpawnDelay = 4f + 4f * backgroundRandom.NextSingle();
        }
    }

    private void SpawnBackgroundObject(float entryY)
    {
        Texture2D texture = backgroundTextures[backgroundRandom.Next(backgroundTextures.Length)];
        float screenScale = Math.Clamp(screenHeight / 1080f, 0.65f, 1.5f);
        float scale = (0.65f + 0.45f * backgroundRandom.NextSingle()) * screenScale;
        var size = new Point(
            Math.Max(1, (int)MathF.Round(texture.Width * scale)),
            Math.Max(1, (int)MathF.Round(texture.Height * scale)));
        float x = Math.Max(0, screenWidth - size.X) * backgroundRandom.NextSingle();
        float speed = (42f + 25f * backgroundRandom.NextSingle()) * screenScale;
        backgroundObjects.Add(new BackgroundObject(texture, new Vector2(x, entryY - size.Y), size, speed));
    }

    private void StartNewGame()
    {
        titleScreen = false;
        score = 0;
        latestScoreRank = -1;
        submittedScoreId = Guid.Empty;
        scoreSaveFailed = false;
        scoreBoardHoldRemaining = 0f;
        enteringScoreName = false;
        checkingScoreRank = false;
        scoreName = "";
        nameLayoutReady = false;
        dragTouchId = -1;
        touchTarget = null;
        lives = StartingLives;
        lifeIconPulseEnds.Clear();
        roundTime = 0;
        activePlaySeconds = 0f;
        activeAsteroidCount = StartingAsteroids;
        restartDelay = 0f;
        shots.Clear();
        enemyShots.Clear();
        pickups.Clear();
        explosions.Clear();
        ClearUfos();
        ufoSpawnDelay = FirstUfoDelay;
        ufoAssaultActive = false;
        RespawnShip();
        BeginRoundTitle(RoundTitle.Start);
    }

    private void RespawnShip()
    {
        ship = new Vector2((screenWidth - ShipWidth) / 2f, Math.Max(0, screenHeight - ShipHeight - 62));
        shotPower = 1;
        shotCooldown = 0f;
        previousMousePosition = null;
        mouseTarget = null;
        asteroidFragments.Clear();
        for (int i = 0; i < activeAsteroidCount; i++)
            SpawnAsteroid(i, extraGap: i * 120, initialSize: AsteroidSizes[i % AsteroidSizes.Length]);
    }

    private void UpdateRound(KeyboardState keyboard, MouseState mouse, float elapsed)
    {
        roundTime += elapsed;
        bool confirm = ConfirmationPressed(keyboard, mouse);
        if (restartDelay > 0f)
        {
            restartDelay = Math.Max(0f, restartDelay - elapsed);
            if (restartDelay == 0f && lives > 0)
                RespawnShip();
            return;
        }

        if (lives == 0)
        {
            if (scoreBoardHoldRemaining > 0f && !enteringScoreName && scoreWrite is null)
            {
                scoreBoardHoldRemaining = Math.Max(0f, scoreBoardHoldRemaining - elapsed);
                if (scoreBoardHoldRemaining == 0f)
                {
                    titleScreen = true;
                    return;
                }
            }

            if (confirm && CanShowScoreBoard && !checkingScoreRank && scoreWrite is null)
            {
                if (enteringScoreName)
                    SubmitScore();
                else
                    StartNewGame();
            }
            return;
        }

        MoveShip(keyboard, mouse, elapsed);
        if (roundTitle != RoundTitle.Start)
        {
            UpdateUfos(elapsed);
            UpdateEnemyShots(elapsed);
        }
        if (roundTitle != RoundTitle.Start && (ShipTouchesAsteroid() || UfoThreatHitsShip()))
        {
            var center = ship + new Vector2(ShipWidth / 2f, ShipHeight * 0.42f);
            StartExplosion(center, SmallExplosionDrawSize);
            lives--;
            lifeIconPulseEnds.Remove(lives);
            if (lives == 0)
            {
                BeginRoundTitle(RoundTitle.GameOver);
                checkingScoreRank = true;
                scoreRefreshDelay = 0f;
            }
            restartDelay = SecondsBeforeRestart;
            shots.Clear();
            enemyShots.Clear();
            pickups.Clear();
            if (AnyUfoActive)
            {
                ClearUfos();
                ufoSpawnDelay = ufoAssaultActive ? 1.5f : Random.Shared.Next(22, 36);
            }
            return;
        }

        UpdatePickups(elapsed);
        UpdateShots(elapsed);
    }

    // Keyboard name input kept for desktop/debug; Android uses on-screen buttons.
    private void OnScoreNameInput(object? sender, TextInputEventArgs input)
    {
        if (!enteringScoreName || !CanShowScoreBoard || scoreWrite is not null)
            return;

        if (input.Character == '\b')
        {
            if (scoreName.Length > 0)
                scoreName = scoreName[..^1];
            return;
        }

        char character = char.ToUpperInvariant(input.Character);
        if (scoreName.Length < ScoreNameLength &&
            (ScoreBoardStore.IsNameLetter(character) || (character == ' ' && scoreName.Length > 0)))
            scoreName += character;
    }

    private void SubmitScore()
    {
        string name = scoreName.Trim();
        if (name.Length == 0)
            name = "HRÁČ";
        if (submittedScoreId == Guid.Empty)
            submittedScoreId = Guid.NewGuid();

        var entry = new ScoreEntry(name, score, submittedScoreId);
        scoreSaveFailed = false;
        scoreWrite = Task.Run(() => scoreStore.Submit(entry));
    }

    private void UpdateScoreBoard(float elapsed)
    {
        if (scoreRead is { IsCompleted: true })
        {
            try
            {
                List<ScoreEntry> board = scoreRead.GetAwaiter().GetResult();
                if (scoreWrite is null)
                    ApplyScoreBoard(board);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                scoreBoardUnavailable = true;
            }
            scoreRead = null;
            if (checkingScoreRank)
            {
                enteringScoreName = scoreBoardUnavailable || ScoreBoardStore.Rank(scoreBoard, score) < ScoreBoardSize;
                checkingScoreRank = false;
            }
        }

        if (scoreWrite is { IsCompleted: true })
        {
            try
            {
                ApplyScoreBoard(scoreWrite.GetAwaiter().GetResult());
                enteringScoreName = false;
                scoreBoardHoldRemaining = ScoreBoardHoldSeconds;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                scoreSaveFailed = true;
                scoreBoardUnavailable = true;
            }
            scoreWrite = null;
        }

        scoreRefreshDelay -= elapsed;
        if ((titleScreen || lives == 0) && scoreRead is null && scoreWrite is null && scoreRefreshDelay <= 0f)
        {
            scoreRefreshDelay = ScoreRefreshSeconds;
            scoreRead = Task.Run(scoreStore.Read);
        }
    }

    private void ApplyScoreBoard(List<ScoreEntry> board)
    {
        scoreBoard = board;
        scoreBoardUnavailable = false;
        latestScoreRank = submittedScoreId == Guid.Empty
            ? -1
            : scoreBoard.FindIndex(entry => entry.Id == submittedScoreId);
    }

    private Rectangle ShipBounds()
    {
        // Společný box kolem trupu a křídel končí nad plamenem.
        return new Rectangle(
            (int)ship.X + 2 * Scale, (int)ship.Y + 3 * Scale, 44 * Scale, 45 * Scale);
    }

    private bool ShipTouchesAsteroid()
    {
        Rectangle shipBounds = ShipBounds();

        foreach (Asteroid asteroid in ActiveAsteroids)
        {
            if (shipBounds.Intersects(AsteroidBounds(asteroid)))
                return true;
        }

        foreach (Asteroid fragment in asteroidFragments)
        {
            if (shipBounds.Intersects(AsteroidBounds(fragment)))
                return true;
        }

        return false;
    }

    private void MoveShip(KeyboardState keyboard, MouseState mouse, float elapsed)
    {
        if (touchTarget is Vector2 touchPoint)
        {
            Vector2 shipCenter = ship + new Vector2(ShipWidth / 2f, ShipHeight / 2f);
            Vector2 offset = touchPoint - shipCenter;
            float distance = offset.Length();
            if (distance > 6f)
            {
                float step = Math.Min(distance, TouchSpeed * elapsed);
                ship = ClampShip(ship + offset * (step / distance));
            }
            return;
        }

        bool mouseMoved = previousMousePosition is Point previous && previous != mouse.Position;
        previousMousePosition = mouse.Position;

        var direction = Vector2.Zero;
        if (keyboard.IsKeyDown(Keys.Left)) direction.X--;
        if (keyboard.IsKeyDown(Keys.Right)) direction.X++;
        if (keyboard.IsKeyDown(Keys.Up)) direction.Y--;
        if (keyboard.IsKeyDown(Keys.Down)) direction.Y++;

        if (direction != Vector2.Zero)
        {
            mouseTarget = null;
            direction.Normalize();
            ship = ClampShip(ship + direction * KeyboardSpeed * elapsed);
            return;
        }

        if (mouseMoved)
            mouseTarget = ClampShip(new Vector2(mouse.X - ShipWidth / 2f, mouse.Y - ShipHeight / 2f));

        if (mouseTarget is Vector2 target)
        {
            Vector2 offset = target - ship;
            float distance = offset.Length();
            float step = MouseSpeed * elapsed;

            if (distance <= step)
            {
                ship = target;
                mouseTarget = null;
            }
            else
            {
                ship += offset * (step / distance);
            }
        }
    }

    private Vector2 ClampShip(Vector2 position)
    {
        return new Vector2(
            MathHelper.Clamp(position.X, 0, Math.Max(0, screenWidth - ShipWidth)),
            MathHelper.Clamp(position.Y, 0, Math.Max(0, screenHeight - ShipHeight)));
    }

    private void SpawnAsteroid(int index, int extraGap = 0, int? initialSize = null)
    {
        int size = initialSize ?? AsteroidSizes[asteroidRandom.Next(AsteroidSizes.Length)];
        int maxX = Math.Max(0, screenWidth - size);
        var position = new Vector2(
            asteroidRandom.Next(maxX + 1),
            -size - extraGap - asteroidRandom.Next(30, 180));
        float horizontalSpeed = asteroidRandom.Next(-1, 2) * asteroidRandom.Next(35, 91);
        float spinSpeed = asteroidRandom.Next(-1, 2) * (0.4f + asteroidRandom.NextSingle() * 0.8f);
        asteroids[index] = new Asteroid(position, size, horizontalSpeed, 0f, spinSpeed);
    }

    private void AdvanceDifficulty(float elapsed)
    {
        activePlaySeconds += elapsed;
        int targetCount = (int)Math.Min(MaxAsteroids,
            StartingAsteroids + activePlaySeconds / SecondsPerExtraAsteroid);

        while (activeAsteroidCount < targetCount)
        {
            SpawnAsteroid(activeAsteroidCount, extraGap: 100);
            activeAsteroidCount++;
        }
    }

    private void UpdateAsteroids(float elapsed)
    {
        float scaledElapsed = elapsed * AsteroidSpeedMultiplier;
        for (int i = 0; i < activeAsteroidCount; i++)
        {
            if (MoveAsteroid(ref asteroids[i], elapsed, scaledElapsed))
                SpawnAsteroid(i);
        }

        for (int i = asteroidFragments.Count - 1; i >= 0; i--)
        {
            Asteroid fragment = asteroidFragments[i];
            if (MoveAsteroid(ref fragment, elapsed, scaledElapsed))
                asteroidFragments.RemoveAt(i);
            else
                asteroidFragments[i] = fragment;
        }
    }

    private bool MoveAsteroid(ref Asteroid asteroid, float elapsed, float scaledElapsed)
    {
        Vector2 nextPosition = asteroid.Position
            + new Vector2(asteroid.HorizontalSpeed, asteroid.VerticalSpeed) * scaledElapsed;
        float maxX = Math.Max(0, screenWidth - asteroid.Size);

        if (nextPosition.X < 0f || nextPosition.X > maxX)
            asteroid.HorizontalSpeed = -asteroid.HorizontalSpeed;

        nextPosition.X = MathHelper.Clamp(nextPosition.X, 0f, maxX);
        asteroid.Position = nextPosition;
        asteroid.Rotation = MathHelper.WrapAngle(asteroid.Rotation + asteroid.SpinSpeed * elapsed);
        return asteroid.Position.Y >= screenHeight;
    }

    private static Rectangle AsteroidBounds(Asteroid asteroid)
    {
        // Okraje spritu jsou průhledné. Při otočení se zvětší obalový obdélník.
        float halfWidth = asteroid.Size * 0.44f;
        float halfHeight = asteroid.Size * 0.40f;
        float cosine = MathF.Abs(MathF.Cos(asteroid.Rotation));
        float sine = MathF.Abs(MathF.Sin(asteroid.Rotation));
        float extentX = halfWidth * cosine + halfHeight * sine;
        float extentY = halfWidth * sine + halfHeight * cosine;
        Vector2 center = asteroid.Center;

        int left = (int)MathF.Floor(center.X - extentX);
        int right = (int)MathF.Ceiling(center.X + extentX);
        int top = (int)MathF.Floor(center.Y - extentY);
        int bottom = (int)MathF.Ceiling(center.Y + extentY);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    private void UpdateUfos(float elapsed)
    {
        if (MaximumDifficulty && !ufoAssaultActive)
        {
            ufoAssaultActive = true;
            ufoSpawnDelay = Math.Min(ufoSpawnDelay, 1.5f);
        }

        ufoSpawnDelay -= elapsed;
        if (ufoSpawnDelay <= 0f)
        {
            int concurrentUfos = ufoAssaultActive ? ufos.Length : 1;
            for (int i = 0; i < concurrentUfos; i++)
            {
                if (!ufos[i].Active)
                {
                    SpawnUfo(i);
                    break;
                }
            }
        }

        for (int i = 0; i < ufos.Length; i++)
        {
            if (ufos[i].Active)
                UpdateUfo(i, elapsed);
        }
    }

    private void SpawnUfo(int index)
    {
        Ufo other = ufos[1 - index];
        bool fromLeft = other.Active ? other.SpeedX < 0f : Random.Shared.Next(2) == 0;
        float speed = Math.Max(190f, screenWidth * 0.16f);
        float laneY = screenHeight * 0.18f + index * Math.Max(UfoHeight + 36f, screenHeight * 0.16f);

        ufos[index] = new Ufo
        {
            Active = true,
            Center = new Vector2(fromLeft ? -UfoWidth / 2f : screenWidth + UfoWidth / 2f, laneY),
            LaneY = laneY,
            SpeedX = fromLeft ? speed : -speed,
            ShotDelay = 0.85f
        };

        if (ufoAssaultActive)
            ufoSpawnDelay = 2.5f + Random.Shared.NextSingle();
        if (ufoAlarm.State != SoundState.Playing)
            ufoAlarm.Play();
    }

    private void UpdateUfo(int index, float elapsed)
    {
        ref Ufo ufo = ref ufos[index];
        ufo.Age += elapsed;
        ufo.Center.X += ufo.SpeedX * elapsed;
        ufo.Center.Y = ufo.LaneY + MathF.Sin(ufo.Age * 2f) * 18f;
        Rectangle bounds = UfoBounds(ufo);
        if ((ufo.SpeedX > 0f && bounds.Left >= screenWidth) || (ufo.SpeedX < 0f && bounds.Right <= 0))
        {
            EndUfoPass(index);
            return;
        }

        ufo.ShotDelay -= elapsed;
        if (ufo.ShotDelay > 0f || bounds.Left < 0 || bounds.Right > screenWidth)
            return;

        Vector2 muzzle = ufo.Center + new Vector2(0, UfoHeight / 3f);
        Vector2 target = ship + new Vector2(ShipWidth / 2f, ShipHeight / 2f);
        Vector2 direction = target - muzzle;
        float aimAngle = direction == Vector2.Zero ? MathHelper.PiOver2 : MathF.Atan2(direction.Y, direction.X);

        for (int offset = -1; offset <= 1; offset++)
        {
            float angle = aimAngle + offset * UfoShotSpread;
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * EnemyShotSpeed;
            enemyShots.Add(new Shot(muzzle, velocity));
        }
        ufo.ShotDelay = ufoAssaultActive ? AssaultUfoShotInterval : UfoShotInterval;
    }

    private void EndUfoPass(int index)
    {
        ufos[index].Active = false;
        ufoSpawnDelay = ufoAssaultActive ? Math.Max(ufoSpawnDelay, 0.9f) : Random.Shared.Next(22, 36);
        if (!AnyUfoActive)
            ufoAlarm.Stop();
    }

    private void ClearUfos()
    {
        Array.Clear(ufos);
        ufoAlarm.Stop();
    }

    private static Rectangle UfoBounds(Ufo ufo)
    {
        return new Rectangle(
            (int)(ufo.Center.X - UfoWidth / 2f), (int)(ufo.Center.Y - UfoHeight / 2f), UfoWidth, UfoHeight);
    }

    private void UpdateEnemyShots(float elapsed)
    {
        var visibleArea = new Rectangle(0, 0, screenWidth, screenHeight);

        for (int i = enemyShots.Count - 1; i >= 0; i--)
        {
            Shot shot = enemyShots[i];
            Vector2 position = shot.Position + shot.Velocity * elapsed;
            if (visibleArea.Intersects(EnemyShotBounds(position)))
                enemyShots[i] = shot with { Position = position };
            else
                enemyShots.RemoveAt(i);
        }
    }

    private bool UfoThreatHitsShip()
    {
        Rectangle shipBounds = ShipBounds();
        foreach (Ufo ufo in ufos)
        {
            if (ufo.Active && shipBounds.Intersects(UfoBounds(ufo)))
                return true;
        }

        foreach (Shot shot in enemyShots)
        {
            if (shipBounds.Intersects(EnemyShotBounds(shot.Position)))
                return true;
        }

        return false;
    }

    private bool HitUfo(Rectangle shot)
    {
        for (int i = 0; i < ufos.Length; i++)
        {
            Ufo ufo = ufos[i];
            if (ufo.Active && shot.Intersects(UfoBounds(ufo)))
            {
                StartExplosion(ufo.Center, SmallExplosionDrawSize);
                score += UfoPoints;
                DropPickup(ufo.Center);
                EndUfoPass(i);
                return true;
            }
        }

        return false;
    }

    private static Rectangle EnemyShotBounds(Vector2 position)
    {
        return new Rectangle((int)position.X - 5, (int)position.Y - 5, 10, 10);
    }

    private void DropPickup(Vector2 center)
    {
        int roll = Random.Shared.Next(5);
        if (roll >= 2)
            return;

        float halfWidth = PickupWidth / 2f;
        center.X = MathHelper.Clamp(center.X, halfWidth, Math.Max(halfWidth, screenWidth - halfWidth));
        pickups.Add(new Pickup(center, roll == 0 ? PickupKind.ExtraLife : PickupKind.PowerBoost));
    }

    private void UpdatePickups(float elapsed)
    {
        Rectangle shipBounds = ShipBounds();
        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            Pickup pickup = pickups[i];
            pickup = pickup with { Center = pickup.Center + new Vector2(0f, PickupFallSpeed * elapsed) };
            Rectangle bounds = PickupBounds(pickup);
            if (bounds.Intersects(shipBounds))
            {
                if (pickup.Kind == PickupKind.ExtraLife)
                {
                    lifeIconPulseEnds[lives] = roundTime + LifeIconPulseSeconds;
                    lives++;
                    extraLifeSound.Play(volume: 0.8f, pitch: 0f, pan: 0f);
                }
                else
                {
                    shotPower = Math.Min(shotPower + 1, MaxShotPower);
                    powerBoostSound.Play(volume: 0.65f, pitch: 0f, pan: 0f);
                }
                pickups.RemoveAt(i);
            }
            else if (bounds.Top >= screenHeight)
                pickups.RemoveAt(i);
            else
                pickups[i] = pickup;
        }
    }

    private Texture2D PickupTexture(PickupKind kind) =>
        kind == PickupKind.ExtraLife ? extraLifeTexture : powerBoostTexture;

    private Rectangle PickupBounds(Pickup pickup)
    {
        Texture2D texture = PickupTexture(pickup.Kind);
        int height = PickupWidth * texture.Height / texture.Width;
        return new Rectangle((int)pickup.Center.X - PickupWidth / 2, (int)pickup.Center.Y - height / 2,
            PickupWidth, height);
    }

    private Texture2D CreatePickupGlow()
    {
        const int size = 96;
        var colors = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var offset = new Vector2(x + 0.5f, y + 0.5f) * (2f / size) - Vector2.One;
                float radius = offset.Length();
                float ringDistance = radius - 0.62f;
                float ring = MathF.Exp(-34f * ringDistance * ringDistance);
                float edgeFade = Math.Clamp((1f - radius) * 5f, 0f, 1f);
                colors[y * size + x] = new Color(255, 255, 255, (int)(210f * ring * edgeFade));
            }
        }

        var texture = new Texture2D(GraphicsDevice, size, size);
        texture.SetData(colors);
        return texture;
    }

    private void UpdateShots(float elapsed)
    {
        shotCooldown = Math.Max(0f, shotCooldown - elapsed);

        if (roundTitle != RoundTitle.Start && shotCooldown == 0f)
        {
            FireVolley();
            shotCooldown = SecondsBetweenShots;
            shotSound.Play(volume: 0.4f, pitch: 0f, pan: 0f);
        }

        var visibleArea = new Rectangle(0, 0, screenWidth, screenHeight);
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i];
            shot = shot with { Position = shot.Position + shot.Velocity * elapsed };
            Rectangle bounds = ShotBounds(shot.Position);

            if (!visibleArea.Intersects(bounds) || HitAsteroid(bounds) || HitUfo(bounds))
                shots.RemoveAt(i);
            else
                shots[i] = shot;
        }
    }

    private void FireVolley()
    {
        Vector2 muzzle = ship + new Vector2(ShipWidth / 2f, 0f);
        var forward = new Vector2(0f, -ShotSpeed);
        if (shotPower == 2)
        {
            var offset = new Vector2(8f, 0f);
            shots.Add(new Shot(muzzle - offset, forward));
            shots.Add(new Shot(muzzle + offset, forward));
            return;
        }

        shots.Add(new Shot(muzzle, forward));
        if (shotPower == MaxShotPower)
        {
            float sideways = MathF.Sin(UfoShotSpread) * ShotSpeed;
            float upward = -MathF.Cos(UfoShotSpread) * ShotSpeed;
            shots.Add(new Shot(muzzle, new Vector2(-sideways, upward)));
            shots.Add(new Shot(muzzle, new Vector2(sideways, upward)));
        }
    }

    private void StartExplosion(Vector2 center, int size)
    {
        explosions.Add(new Explosion(center, size, 0f));
        SoundEffect sound = explosionSounds[Random.Shared.Next(explosionSounds.Length)];
        sound.Play(volume: 0.55f, pitch: 0f, pan: 0f);
    }

    private void UpdateExplosions(float elapsed)
    {
        for (int i = explosions.Count - 1; i >= 0; i--)
        {
            Explosion explosion = explosions[i];
            float age = explosion.Age + elapsed;

            if (age >= ExplosionFrameCount * ExplosionSecondsPerFrame)
                explosions.RemoveAt(i);
            else
                explosions[i] = explosion with { Age = age };
        }
    }

    private bool HitAsteroid(Rectangle shot)
    {
        for (int i = 0; i < activeAsteroidCount; i++)
        {
            Asteroid asteroid = asteroids[i];
            if (shot.Intersects(AsteroidBounds(asteroid)))
            {
                DestroyAsteroid(asteroid);
                SpawnAsteroid(i);
                return true;
            }
        }

        for (int i = asteroidFragments.Count - 1; i >= 0; i--)
        {
            Asteroid fragment = asteroidFragments[i];
            if (shot.Intersects(AsteroidBounds(fragment)))
            {
                asteroidFragments.RemoveAt(i);
                DestroyAsteroid(fragment);
                return true;
            }
        }

        return false;
    }

    private void DestroyAsteroid(Asteroid asteroid)
    {
        int explosionSize = SmallExplosionDrawSize * asteroid.Size / SmallAsteroidSize;
        StartExplosion(asteroid.Center, explosionSize);

        score += asteroid.Size switch
        {
            SmallAsteroidSize => 500,
            MediumAsteroidSize => 250,
            LargeAsteroidSize => 100,
            _ => 0
        };

        if (asteroid.Size == LargeAsteroidSize)
        {
            SpawnAsteroidFragment(asteroid, MediumAsteroidSize, -1);
            SpawnAsteroidFragment(asteroid, MediumAsteroidSize, 1);
        }
        else if (asteroid.Size == MediumAsteroidSize)
        {
            SpawnAsteroidFragment(asteroid, SmallAsteroidSize, -1);
            SpawnAsteroidFragment(asteroid, SmallAsteroidSize, 1);
        }
    }

    private void SpawnAsteroidFragment(Asteroid parent, int size, int direction)
    {
        Vector2 center = parent.Center;
        float maxX = Math.Max(0, screenWidth - size);
        float x = MathHelper.Clamp(center.X - size / 2f + direction * size * 0.3f, 0f, maxX);
        float y = center.Y - size / 2f + asteroidRandom.Next(-12, 13);
        float horizontalSpeed = direction * asteroidRandom.Next(135, 231);
        float spinSpeed = direction * (0.8f + asteroidRandom.NextSingle() * 1.4f);
        asteroidFragments.Add(new Asteroid(new Vector2(x, y), size, horizontalSpeed, parent.Rotation, spinSpeed)
        {
            VerticalSpeed = asteroidRandom.Next(90, 201)
        });
    }

    private static Rectangle ShotBounds(Vector2 position)
    {
        return new Rectangle((int)position.X - 2, (int)position.Y, 4, 12);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(8, 11, 25));
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);

        DrawStars();
        foreach (BackgroundObject item in backgroundObjects)
        {
            var destination = new Rectangle(item.Position.ToPoint(), item.Size);
            spriteBatch.Draw(item.Texture, destination, BackgroundObjectTint);
        }

        if (titleScreen)
        {
            float time = (float)gameTime.TotalGameTime.TotalSeconds;
            DrawTitleRocket(time);
            spriteBatch.End();
            DrawTitleText(time);
            base.Draw(gameTime);
            return;
        }

        var asteroidOrigin = new Vector2(asteroidTexture.Width / 2f, asteroidTexture.Height / 2f);
        foreach (Asteroid asteroid in ActiveAsteroids)
            DrawAsteroid(asteroid, asteroidOrigin);

        foreach (Asteroid fragment in asteroidFragments)
            DrawAsteroid(fragment, asteroidOrigin);

        foreach (Ufo ufo in ufos)
        {
            if (ufo.Active)
                spriteBatch.Draw(ufoTexture, UfoBounds(ufo), Color.White);
        }

        foreach (Shot shot in enemyShots)
        {
            Rectangle bounds = EnemyShotBounds(shot.Position);
            spriteBatch.Draw(pixel, bounds, Color.MediumVioletRed);
            bounds.Inflate(-2, -2);
            spriteBatch.Draw(pixel, bounds, new Color(255, 180, 218));
        }

        foreach (Shot shot in shots)
            spriteBatch.Draw(pixel, ShotBounds(shot.Position), Color.Cyan);

        foreach (Explosion explosion in explosions)
        {
            int explosionFrame = Math.Min(ExplosionFrameCount - 1, (int)(explosion.Age / ExplosionSecondsPerFrame));
            var explosionSource = new Rectangle(
                explosionFrame * ExplosionFrameSize, 0, ExplosionFrameSize, ExplosionFrameSize);
            var explosionDestination = new Rectangle(
                (int)explosion.Center.X - explosion.Size / 2,
                (int)explosion.Center.Y - explosion.Size / 2,
                explosion.Size, explosion.Size);
            spriteBatch.Draw(explosionSheet, explosionDestination, explosionSource, Color.White);
        }

        float glowTime = (float)gameTime.TotalGameTime.TotalSeconds;
        float pulse = 0.5f + 0.5f * MathF.Sin(glowTime * MathHelper.TwoPi * BonusPulseFrequency);
        foreach (Pickup pickup in pickups)
        {
            Rectangle bounds = PickupBounds(pickup);
            Rectangle halo = bounds;
            int padding = 13 + (int)(6f * pulse);
            halo.Inflate(padding, padding);
            byte alpha = (byte)(135f + 120f * pulse);
            Color tint = pickup.Kind == PickupKind.ExtraLife
                ? new Color((byte)104, (byte)255, (byte)101, alpha)
                : new Color((byte)88, (byte)202, (byte)255, alpha);
            spriteBatch.Draw(pickupGlow, halo, tint);
            spriteBatch.Draw(PickupTexture(pickup.Kind), bounds, Color.White);
        }

        if (restartDelay == 0f && lives > 0)
            DrawRocket(new Rectangle((int)ship.X, (int)ship.Y, ShipWidth, ShipHeight));

        DrawLives();
        DrawRoundTitle();
        spriteBatch.End();
        DrawHudText();
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);
        DrawTouchControlsOverlay();
        spriteBatch.End();
        base.Draw(gameTime);
    }

    private void DrawStars()
    {
        for (int i = 0; i < stars.Length; i++)
        {
            bool bright = i % 3 == 0;
            int size = bright ? 2 : 1;
            var color = bright ? new Color(178, 210, 242) : new Color(74, 91, 131);
            var position = new Rectangle((int)stars[i].X, (int)stars[i].Y, size, size);
            spriteBatch.Draw(pixel, position, color);
        }
    }

    private void DrawTouchControlsOverlay()
    {
        if (titleScreen || (lives == 0 && !enteringScoreName))
        {
            DrawCenteredHudText(SupportedHudLabel(scoreFont, "DOTYKEM ZACNI", "TAP START"), screenHeight * 0.96f, 0.72f * HudScale);
        }

        // On-screen name entry keyboard.
        if (enteringScoreName && CanShowScoreBoard && scoreWrite is null)
        {
            EnsureNameLayout();
            foreach (TouchCharButton b in nameButtons)
                DrawButton(b.Bounds, b.Label, new Color(35, 55, 90, 200), new Color(120, 190, 255, 220));
            DrawButton(nameBackButton, "DEL", new Color(80, 45, 45, 210), new Color(255, 150, 130, 220));
            DrawButton(nameOkButton, "OK", new Color(35, 90, 55, 210), new Color(140, 255, 160, 220));
        }
    }

    private void DrawButton(Rectangle bounds, string label, Color fill, Color border)
    {
        spriteBatch.Draw(pixel, bounds, fill);
        int t = Math.Max(1, bounds.Width / 28);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, t), border);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Bottom - t, bounds.Width, t), border);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, t, bounds.Height), border);
        spriteBatch.Draw(pixel, new Rectangle(bounds.Right - t, bounds.Y, t, bounds.Height), border);
        if (label.Length == 0) return;
        float scale = Math.Min(bounds.Height * 0.85f / Math.Max(1f, scoreFont.MeasureString(label).Y), bounds.Width * 0.8f / Math.Max(1f, scoreFont.MeasureString(label).X));
        Vector2 origin = scoreFont.MeasureString(label) / 2f;
        Vector2 center = new Vector2(bounds.Center.X, bounds.Center.Y);
        spriteBatch.DrawString(scoreFont, label, center + new Vector2(1, 1), Color.Black, 0f, origin, scale, SpriteEffects.None, 0f);
        spriteBatch.DrawString(scoreFont, label, center, Color.White, 0f, origin, scale, SpriteEffects.None, 0f);
    }

    private void DrawRocket(Rectangle destination)
    {
        int frame = (int)(animationTime / SecondsPerFrame);
        var source = new Rectangle(frame * FrameWidth, 0, FrameWidth, FrameHeight);
        spriteBatch.Draw(rocketSheet, destination, source, Color.White);
    }

    private void DrawTitleRocket(float time)
    {
        int height = (int)(screenHeight * 0.27f);
        int width = height * FrameWidth / FrameHeight;
        int y = (int)(screenHeight * 0.29f - height / 2f + MathF.Sin(time * 2f) * 7f * HudScale);
        DrawRocket(new Rectangle((screenWidth - width) / 2, y, width, height));
    }

    private void DrawTitleText(float time)
    {
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        DrawWavyTitle(time);
        if (ShowTitleScoreBoard(time))
            DrawTitleScoreBoard();
        else
            DrawTitleCredit();

        string start = SupportedHudLabel(scoreFont, "DOTYKEM ZACNI HRU", "TAP TO START");
        DrawCenteredHudText(start, screenHeight * 0.91f, HudScale);
        spriteBatch.End();
    }

    private static bool ShowTitleScoreBoard(float time) =>
        time % (TitleCreditSeconds + TitleScoreBoardSeconds) >= TitleCreditSeconds;

    private void DrawTitleScoreBoard()
    {
        float scale = Math.Min(HudScale, Math.Min((screenWidth - 48f) / ScoreBoardWidth, screenHeight / 910f));
        int width = (int)(ScoreBoardWidth * scale);
        var panel = new Rectangle((screenWidth - width) / 2, (int)(screenHeight * 0.585f),
            width, (int)(231f * scale));

        spriteBatch.Draw(pixel, panel, new Color(16, 23, 45));
        string heading = scoreBoardUnavailable ? "ZEBRICEK NEDOSTUPNY" : "SCORE BOARD";
        DrawCenteredHudText(SupportedHudLabel(scoreFont, heading, "SCORE"),
            panel.Y + 24f * scale, 0.88f * scale);
        DrawScoreBoardRows(panel.X, panel.Y + 49f * scale, scale);
    }

    private void DrawWavyTitle(float time)
    {
        string title = SupportedHudLabel(scoreFont, "RAKETKA", "");
        if (title.Length == 0)
            return;

        float scale = 2.45f * HudScale;
        float gap = 3f * HudScale;
        float width = gap * (title.Length - 1);
        foreach (char character in title)
            width += scoreFont.MeasureString(character.ToString()).X * scale;

        float x = (screenWidth - width) / 2f;
        for (int i = 0; i < title.Length; i++)
        {
            string letter = title[i].ToString();
            float phase = time * 3f - i * 0.62f;
            float wave = MathF.Sin(phase);
            float blend = (MathF.Sin(phase + 0.9f) + 1f) / 2f;
            Color color = Color.Lerp(new Color(84, 232, 255), new Color(255, 116, 204), blend);
            var position = new Vector2(x, screenHeight * 0.52f + wave * 9f * HudScale);
            var origin = new Vector2(0f, scoreFont.MeasureString(letter).Y / 2f);

            spriteBatch.DrawString(scoreFont, letter, position + new Vector2(3, 4),
                new Color(38, 22, 79), 0f, origin, scale, SpriteEffects.None, 0f);
            spriteBatch.DrawString(scoreFont, letter, position,
                color, 0f, origin, scale, SpriteEffects.None, 0f);

            x += scoreFont.MeasureString(letter).X * scale + gap;
        }
    }

    private void DrawTitleCredit()
    {
        const string prefix = "od Petra ";
        const string credit = "od Petra Smejkala";
        const string upperPrefix = "OD PETRA ";
        const string upperCredit = "OD PETRA SMEJKALA";
        string text = SupportedHudLabel(scoreFont, credit, SupportedHudLabel(scoreFont, upperCredit, ""));
        if (text.Length == 0)
            return;

        float scale = HudScale;
        float y = screenHeight * 0.64f;
        DrawCenteredHudText(text, y, scale);

        // Tento font nemá Š. Háček se kreslí jako tři pixely nad jeho S.
        string displayedPrefix = text == credit ? prefix : upperPrefix;
        Vector2 layout = scoreFont.MeasureString(text);
        Vector2 letter = scoreFont.MeasureString("S");
        float center = (screenWidth - layout.X * scale) / 2f
            + (scoreFont.MeasureString(displayedPrefix).X + letter.X / 2f) * scale;
        int pixelSize = Math.Max(1, (int)MathF.Round(2f * scale));
        int left = (int)center - pixelSize / 2;
        int top = (int)(y - layout.Y * scale / 2f + creditLetterTop * scale) - pixelSize * 2 - 1;
        DrawScoreAccent('\u030C', left, top, pixelSize, Color.White);
    }

    private void DrawAsteroid(Asteroid asteroid, Vector2 origin)
    {
        var scale = new Vector2(
            asteroid.Size / (float)asteroidTexture.Width,
            asteroid.Size / (float)asteroidTexture.Height);
        spriteBatch.Draw(asteroidTexture, asteroid.Center, null, Color.White,
            asteroid.Rotation, origin, scale, SpriteEffects.None, 0f);
    }

    private float HudScale => Math.Max(1f, screenHeight / 1080f);

    private void DrawLives()
    {
        int width = (int)MathF.Round(lifeIcon.Width * HudScale);
        int height = (int)MathF.Round(lifeIcon.Height * HudScale);
        int gap = (int)MathF.Round(6f * HudScale);

        for (int i = 0; i < lives; i++)
        {
            var bounds = new Rectangle(HudMargin + i * (width + gap), HudMargin, width, height);
            Color tint = Color.White;
            if (lifeIconPulseEnds.TryGetValue(i, out double endTime) && endTime > roundTime)
            {
                float secondsSincePickup = LifeIconPulseSeconds - (float)(endTime - roundTime);
                float pulse = 0.5f + 0.5f * MathF.Cos(secondsSincePickup * MathHelper.TwoPi * BonusPulseFrequency);
                tint.A = (byte)(140f + 115f * pulse);
            }
            spriteBatch.Draw(lifeIcon, bounds, tint);
        }
    }

    private void DrawHudText()
    {
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        if (CanShowScoreBoard)
            DrawScoreBoard();
        else
            DrawLabeledScore(new Vector2(screenWidth - HudMargin, HudMargin), HudScale,
                new Color(255, 232, 161), centered: false);

        spriteBatch.End();
    }

    private void DrawLabeledScore(Vector2 anchor, float scale, Color color, bool centered)
    {
        const string label = "SCORE ";
        Vector2 labelSize = scoreFont.MeasureString(label) * scale;
        float totalWidth = labelSize.X + ScoreNumberWidth(scale);
        Vector2 position = centered
            ? anchor - new Vector2(totalWidth / 2f, labelSize.Y / 2f)
            : new Vector2((int)(anchor.X - totalWidth), anchor.Y);
        var shadow = new Vector2(2f);
        var numberPosition = position + new Vector2(labelSize.X, 0f);

        spriteBatch.DrawString(scoreFont, label, position + shadow,
            Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        DrawScoreNumber(score, numberPosition + shadow, scale, Color.Black);
        spriteBatch.DrawString(scoreFont, label, position,
            color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        DrawScoreNumber(score, numberPosition, scale, color);
    }

    private void DrawScoreBoard()
    {
        float scale = ScoreBoardScale;
        int width = (int)(ScoreBoardWidth * scale);
        int height = (int)(474f * scale);
        var panel = new Rectangle((screenWidth - width) / 2, ScoreBoardTop(scale), width, height);
        spriteBatch.Draw(pixel, panel, new Color(16, 23, 45));
        spriteBatch.Draw(pixel, new Rectangle(panel.X, panel.Y, panel.Width, Math.Max(1, (int)(3f * scale))),
            new Color(78, 208, 236));

        DrawCenteredHudText(SupportedHudLabel(scoreFont, "GAME OVER", ""), panel.Y + 42f * scale, 1.4f * scale);
        DrawLabeledScore(new Vector2(panel.Center.X, panel.Y + 88f * scale), scale, Color.White, centered: true);
        string heading = scoreBoardUnavailable ? "ZEBRICEK NEDOSTUPNY" : "SCORE BOARD";
        DrawCenteredHudText(SupportedHudLabel(scoreFont, heading, "SCORE"), panel.Y + 133f * scale, scale);

        DrawScoreBoardRows(panel.X, panel.Y + 170f * scale, scale);

        if (enteringScoreName)
        {
            string prompt = scoreSaveFailed ? "ULOZENI SE NEZDARILO" : "ZADEJ JMENO";
            DrawCenteredHudText(SupportedHudLabel(scoreFont, prompt, ""), panel.Y + 370f * scale, 0.78f * scale);
            var field = new Rectangle(panel.Center.X - (int)(133f * scale), panel.Y + (int)(380f * scale),
                (int)(266f * scale), (int)(50f * scale));
            spriteBatch.Draw(pixel, field, new Color(28, 44, 71));
            float nameScale = 1.2f * scale;
            DrawScoreName(scoreName, new Vector2(field.X + 10f * scale, field.Y + (field.Height - scoreFont.LineSpacing * nameScale) / 2f),
                nameScale, field.Width - 20f * scale, Color.White);
            string instruction = scoreWrite is not null ? "UKLADAM SKORE" : "DOTYKEM ULOZIS";
            DrawCenteredHudText(SupportedHudLabel(scoreFont, instruction, ""),
                panel.Y + 448f * scale, 0.76f * scale);
        }
        else if (checkingScoreRank)
        {
            DrawCenteredHudText(SupportedHudLabel(scoreFont, "NACITAM ZEBRICEK", ""),
                panel.Y + 410f * scale, 0.78f * scale);
        }
        else
        {
            DrawCenteredHudText(SupportedHudLabel(scoreFont, "DOTYKEM POKRACUJ", "TAP TO CONTINUE"),
                panel.Y + 410f * scale, scale);
        }
    }

    private void DrawScoreBoardRows(float left, float top, float scale)
    {
        const int rowsPerColumn = ScoreBoardSize / 2;
        for (int i = 0; i < ScoreBoardSize; i++)
        {
            float x = left + (ScoreBoardSidePadding + i / rowsPerColumn * ScoreBoardColumnWidth) * scale;
            float y = top + i % rowsPerColumn * 37f * scale;
            DrawScoreBoardRow(i, x, y, scale);
        }
    }

    private void DrawScoreBoardRow(int index, float x, float y, float scale)
    {
        float textScale = 0.75f * scale;
        Color color = index == latestScoreRank ? new Color(131, 244, 250) : new Color(222, 230, 250);

        if (index == latestScoreRank)
        {
            var highlight = new Rectangle((int)(x - 6f * scale), (int)(y - 3f * scale),
                (int)((ScoreBoardColumnWidth - 4) * scale), (int)(31f * scale));
            spriteBatch.Draw(pixel, highlight, new Color(36, 57, 82));
        }

        spriteBatch.DrawString(scoreFont, (index + 1).ToString("D2", CultureInfo.InvariantCulture),
            new Vector2(x, y), new Color(143, 166, 202), 0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        if (index >= scoreBoard.Count)
            return;

        ScoreEntry entry = scoreBoard[index];
        float pointsX = x + (ScoreBoardColumnWidth - 16f) * scale - ScoreNumberWidth(textScale);
        float nameX = x + ScoreBoardNameGap * scale;
        float nameWidth = pointsX - nameX - 12f * scale;
        DrawScoreName(entry.Name, new Vector2(nameX, y), textScale, nameWidth, color);
        DrawScoreNumber(entry.Points, new Vector2(pointsX, y), textScale, color);
    }

    private float ScoreNumberWidth(float scale) => ScoreDigitCount * scoreDigitAdvance * scale;

    private void DrawScoreNumber(int value, Vector2 position, float scale, Color color)
    {
        string text = Math.Clamp(value, 0, ScoreMaxValue)
            .ToString($"D{ScoreDigitCount}", CultureInfo.InvariantCulture);
        float cell = scoreDigitAdvance * scale;
        for (int i = 0; i < text.Length; i++)
        {
            string digit = text[i].ToString();
            float digitWidth = scoreFont.MeasureString(digit).X * scale;
            var digitPosition = new Vector2(
                MathF.Round(position.X + i * cell + (cell - digitWidth) / 2f),
                position.Y);
            spriteBatch.DrawString(scoreFont, digit, digitPosition, color,
                0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }

    private void DrawScoreName(string name, Vector2 position, float scale, float maxWidth, Color color)
    {
        if (name.Length == 0 || maxWidth <= 0f)
            return;

        string decomposed = name.Normalize(NormalizationForm.FormD);
        var display = new StringBuilder(name.Length);
        foreach (char character in decomposed)
        {
            if (char.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            display.Append(scoreGlyphs.ContainsKey(character) ? character : ' ');
        }

        string plain = display.ToString();
        float width = scoreFont.MeasureString(plain).X;
        if (width > 0f)
            scale = Math.Min(scale, maxWidth / width);
        spriteBatch.DrawString(scoreFont, plain, position, color,
            0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

        int letterIndex = -1;
        foreach (char character in decomposed)
        {
            if (char.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                letterIndex++;
                continue;
            }

            if (letterIndex < 0 || plain[letterIndex] == ' ')
                continue;

            char letter = plain[letterIndex];
            float prefixWidth = scoreFont.MeasureString(plain[..letterIndex]).X;
            float letterWidth = scoreFont.MeasureString(letter.ToString()).X;
            int center = (int)(position.X + (prefixWidth + letterWidth / 2f) * scale);
            int dot = Math.Max(1, (int)MathF.Round(2f * scale));
            int top = (int)(position.Y + scoreGlyphs[letter].Cropping.Y * scale) - dot * 2 - 1;
            DrawScoreAccent(character, center - dot / 2, top, dot, color);
        }
    }

    private void DrawScoreAccent(char accent, int x, int y, int dot, Color color)
    {
        switch (accent)
        {
            case '\u030C':
                spriteBatch.Draw(pixel, new Rectangle(x - dot, y, dot, dot), color);
                spriteBatch.Draw(pixel, new Rectangle(x + dot, y, dot, dot), color);
                spriteBatch.Draw(pixel, new Rectangle(x, y + dot, dot, dot), color);
                break;
            case '\u0301':
                spriteBatch.Draw(pixel, new Rectangle(x + dot / 2, y, dot, dot), color);
                spriteBatch.Draw(pixel, new Rectangle(x - dot / 2, y + dot, dot, dot), color);
                break;
            case '\u030A':
                spriteBatch.Draw(pixel, new Rectangle(x, y - dot, dot, dot), color);
                spriteBatch.Draw(pixel, new Rectangle(x - dot, y, dot, dot), color);
                spriteBatch.Draw(pixel, new Rectangle(x + dot, y, dot, dot), color);
                spriteBatch.Draw(pixel, new Rectangle(x, y + dot, dot, dot), color);
                break;
        }
    }

    private static string SupportedHudLabel(SpriteFont font, string text, string fallback)
    {
        foreach (char character in text)
        {
            if (!font.Characters.Contains(character))
                return fallback;
        }

        return text;
    }

    private void DrawCenteredHudText(string text, float y, float scale)
    {
        if (text.Length == 0)
            return;

        var center = new Vector2(screenWidth / 2f, y);
        Vector2 origin = scoreFont.MeasureString(text) / 2f;
        spriteBatch.DrawString(scoreFont, text, center + new Vector2(2, 2),
            Color.Black, 0f, origin, scale, SpriteEffects.None, 0f);
        spriteBatch.DrawString(scoreFont, text, center, Color.White,
            0f, origin, scale, SpriteEffects.None, 0f);
    }

    protected override void UnloadContent()
    {
        foreach (SoundEffect explosionSound in explosionSounds)
            explosionSound.Dispose();

        music.Dispose();
        musicTrack.Dispose();
        ufoAlarm.Dispose();
        alarmSound.Dispose();
        shotSound.Dispose();
        extraLifeSound.Dispose();
        powerBoostSound.Dispose();
        backgroundObjects.Clear();
        foreach (Texture2D texture in backgroundTextures)
            texture.Dispose();

        explosionSheet.Dispose();
        lifeIcon.Dispose();
        ufoTexture.Dispose();
        extraLifeTexture.Dispose();
        powerBoostTexture.Dispose();
        pickupGlow.Dispose();
        asteroidTexture.Dispose();
        rocketSheet.Dispose();
        pixel.Dispose();
        spriteBatch.Dispose();
        assets.Dispose();
        base.UnloadContent();
    }

    private sealed class AssetPack(IServiceProvider services) : ContentManager(services)
    {
        private static readonly byte[] PackBytes = LoadPackBytes();

        private static byte[] LoadPackBytes()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "raketka.dat");
            if (File.Exists(path))
                return File.ReadAllBytes(path);

            using Stream stream = TitleContainer.OpenStream("raketka.dat");
            using var data = new MemoryStream();
            stream.CopyTo(data);
            return data.ToArray();
        }

        internal Texture2D LoadTexture(GraphicsDevice device, string name)
        {
            using Stream stream = OpenAsset(name);
            return Texture2D.FromStream(device, stream);
        }

        internal SoundEffect LoadSound(string name)
        {
            using Stream stream = OpenAsset(name);
            return SoundEffect.FromStream(stream);
        }

        protected override Stream OpenStream(string assetName) => OpenAsset(assetName + ".xnb");

        private static Stream OpenAsset(string name)
        {
            using var packStream = new MemoryStream(PackBytes, writable: false);
            using ZipArchive pack = new ZipArchive(packStream, ZipArchiveMode.Read, leaveOpen: false);
            ZipArchiveEntry entry = pack.GetEntry(name)
                ?? throw new ContentLoadException($"Soubor {name} chybí v raketka.dat.");
            using Stream source = entry.Open();
            var data = new MemoryStream(checked((int)entry.Length));
            try
            {
                source.CopyTo(data);
                data.Position = 0;
                return data;
            }
            catch
            {
                data.Dispose();
                throw;
            }
        }
    }
}
