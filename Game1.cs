using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;

namespace rpg
{
    /// <summary>
    /// Главный игровой цикл MonoGame.
    /// 
    /// Game1 отвечает за порядок игры:
    /// - создать окно;
    /// - вызвать загрузку ресурсов;
    /// - каждый кадр обновить игрока, врагов, снаряды и камеру;
    /// - каждый кадр нарисовать сцену.
    /// 
    /// Game1 больше не является местом, где создаются текстуры и сущности.
    /// Этим занимается EntityFactory.
    /// </summary>
    public class Game1 : Game
    {
        private readonly GraphicsDeviceManager _graphics;

        private SpriteBatch _spriteBatch;
        private EntityFactory _entityFactory;
        private CaveMap _caveMap;
        private Player _player;

        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<Blob> _blobs = new List<Blob>();

        private MouseState _previousMouse;
        private Vector2 _camera;

        /// <summary>
        /// Настраивает базовые параметры игры до запуска основного цикла.
        /// </summary>
        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            IsFixedTimeStep = true;
            TargetElapsedTime = System.TimeSpan.FromSeconds(1.0 / 60.0);
        }

        /// <summary>
        /// Задает размер окна.
        /// </summary>
        protected override void Initialize()
        {
            _graphics.PreferredBackBufferWidth = 1280;
            _graphics.PreferredBackBufferHeight = 720;
            _graphics.ApplyChanges();

            base.Initialize();
        }

        /// <summary>
        /// Загружает все, что нужно для старта игры.
        /// </summary>
        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            _entityFactory = new EntityFactory(GraphicsDevice, Content);
            _entityFactory.LoadContent(
                GraphicsDevice.Viewport.Width,
                GraphicsDevice.Viewport.Height
            );

            _caveMap = new CaveMap();
            _player = _entityFactory.CreatePlayer(new Vector2(290, 473));
            CreateBlobs();
        }

        /// <summary>
        /// Обновляет игровую логику один раз за кадр.
        /// </summary>
        protected override void Update(GameTime gameTime)
        {
            if (Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            _player.Update(gameTime, _caveMap);

            UpdateShooting();
            UpdateProjectiles(gameTime);
            UpdateBlobs(gameTime);
            UpdateCamera();

            base.Update(gameTime);
        }

        /// <summary>
        /// Рисует сцену слоями.
        /// </summary>
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(new Color(6, 7, 10));

            Matrix cameraTransform = Matrix.CreateTranslation(new Vector3(-_camera, 0f));

            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: cameraTransform);
            _caveMap.Draw(_spriteBatch, _entityFactory.PixelTexture);
            _caveMap.DrawGhosts(_spriteBatch, _entityFactory.GhostTexture);
            DrawBlobs(_spriteBatch);
            _spriteBatch.End();

            _spriteBatch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: cameraTransform);
            _caveMap.DrawTorches(
                _spriteBatch,
                _entityFactory.PixelTexture,
                _entityFactory.GlowTexture,
                (float)gameTime.TotalGameTime.TotalSeconds,
                false
            );
            _spriteBatch.End();

            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: cameraTransform);
            _player.Draw(_spriteBatch);
            _spriteBatch.End();

            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            _spriteBatch.Draw(_entityFactory.DarknessTexture, Vector2.Zero, Color.White);
            _spriteBatch.End();

            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: cameraTransform);
            _caveMap.DrawTorches(
                _spriteBatch,
                _entityFactory.PixelTexture,
                _entityFactory.GlowTexture,
                (float)gameTime.TotalGameTime.TotalSeconds,
                true
            );
            DrawProjectiles(_spriteBatch);
            _spriteBatch.End();

            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            DrawHealthBar(_spriteBatch);
            _spriteBatch.End();

            base.Draw(gameTime);
        }

        /// <summary>
        /// Просит фабрику создать стартовых врагов.
        /// </summary>
        private void CreateBlobs()
        {
            _blobs.AddRange(_entityFactory.CreateStartingBlobs());
        }

        /// <summary>
        /// Создает снаряд при одиночном клике левой кнопкой мыши.
        /// </summary>
        private void UpdateShooting()
        {
            MouseState mouse = Mouse.GetState();
            bool leftClicked = mouse.LeftButton == ButtonState.Pressed &&
                _previousMouse.LeftButton == ButtonState.Released;

            if (leftClicked)
            {
                Vector2 mouseWorldPosition = new Vector2(mouse.X, mouse.Y) + _camera;
                Vector2 direction = mouseWorldPosition - _player.Center;

                if (direction != Vector2.Zero)
                {
                    direction.Normalize();
                    _projectiles.Add(_entityFactory.CreateProjectile(_player.Center, direction));
                }
            }

            _previousMouse = mouse;
        }

        /// <summary>
        /// Двигает снаряды, проверяет попадания по кляксам и удаляет неактивные снаряды.
        /// </summary>
        private void UpdateProjectiles(GameTime gameTime)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                projectile.Update(gameTime, _caveMap);

                for (int j = _blobs.Count - 1; j >= 0; j--)
                {
                    Blob blob = _blobs[j];

                    if (!blob.IsAlive)
                        continue;

                    if (projectile.Bounds.Intersects(blob.Bounds))
                    {
                        blob.Kill();
                        projectile.Deactivate();
                        break;
                    }
                }

                if (!projectile.IsActive)
                    _projectiles.RemoveAt(i);
            }

            _blobs.RemoveAll(blob => !blob.IsAlive);
        }

        /// <summary>
        /// Обновляет врагов.
        /// </summary>
        private void UpdateBlobs(GameTime gameTime)
        {
            foreach (Blob blob in _blobs)
                blob.Update(gameTime, _player);
        }

        /// <summary>
        /// Рисует врагов.
        /// </summary>
        private void DrawBlobs(SpriteBatch spriteBatch)
        {
            foreach (Blob blob in _blobs)
                blob.Draw(spriteBatch, _entityFactory.BlobTexture);
        }

        /// <summary>
        /// Рисует снаряды.
        /// </summary>
        private void DrawProjectiles(SpriteBatch spriteBatch)
        {
            foreach (Projectile projectile in _projectiles)
                projectile.Draw(spriteBatch, _entityFactory.ProjectileTexture);
        }

        /// <summary>
        /// Рисует полоску здоровья игрока.
        /// </summary>
        private void DrawHealthBar(SpriteBatch spriteBatch)
        {
            const int x = 24;
            const int y = 24;
            const int width = 220;
            const int height = 18;

            spriteBatch.Draw(_entityFactory.PixelTexture, new Rectangle(x - 3, y - 3, width + 6, height + 6), new Color(8, 8, 14));
            spriteBatch.Draw(_entityFactory.PixelTexture, new Rectangle(x, y, width, height), new Color(63, 22, 33));

            int healthWidth = (int)(width * (_player.Health / 100f));
            spriteBatch.Draw(_entityFactory.PixelTexture, new Rectangle(x, y, healthWidth, height), new Color(210, 38, 58));
        }

        /// <summary>
        /// Держит камеру рядом с игроком и не выпускает ее за границы карты.
        /// </summary>
        private void UpdateCamera()
        {
            Viewport viewport = GraphicsDevice.Viewport;
            Vector2 playerCenter = new Vector2(_player.Bounds.Center.X, _player.Bounds.Center.Y);

            _camera = playerCenter - new Vector2(viewport.Width, viewport.Height) * 0.5f;
            _camera.X = MathHelper.Clamp(_camera.X, 0f, _caveMap.PixelWidth - viewport.Width);
            _camera.Y = MathHelper.Clamp(_camera.Y, 0f, _caveMap.PixelHeight - viewport.Height);

            _camera.X = (int)_camera.X;
            _camera.Y = (int)_camera.Y;
        }
    }
}
