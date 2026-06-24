using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;

namespace rpg
{
    /// <summary>
    /// Главный класс MonoGame: создает окно, загружает контент, обновляет игру и рисует сцену пещеры.
    /// В MonoGame обычно один такой класс наследуется от Game и переопределяет Initialize, LoadContent,
    /// Update и Draw. Это основа игрового цикла.
    /// </summary>
    public class Game1 : Game
    {
        // Сервисы MonoGame и общие текстуры, которые используются при отрисовке сцены.

        // Управляет окном, размером буфера, видеонастройками и GraphicsDevice.
        private GraphicsDeviceManager _graphics;

        // SpriteBatch нужен для рисования 2D-спрайтов, прямоугольников и текстур.
        // Почти вся 2D-отрисовка в MonoGame идет через него.
        private SpriteBatch _spriteBatch;

        // Игрок, которым управляет пользователь.
        private Player _player;

        // Карта пещеры: хранит стены, пол, факелы и призраков.
        private CaveMap _caveMap;

        // Белая текстура 1x1 пиксель.
        // Ей удобно рисовать цветные прямоугольники: пол, стены, детали, факелы.
        private Texture2D _pixel;

        // Полноэкранная текстура затемнения поверх сцены.
        private Texture2D _darkness;

        // Круглая мягкая текстура свечения факелов.
        private Texture2D _glow;

        // Маленький процедурный спрайт призрака.
        private Texture2D _ghostTexture;

        // Текстура красного шарика, которым стреляет игрок.
        private Texture2D _projectileTexture;

        // Текстура кляксы-врага.
        private Texture2D _blobTexture;

        // Все активные снаряды на карте.
        private readonly List<Projectile> _projectiles = new List<Projectile>();

        // Все живые кляксы на карте.
        private readonly List<Blob> _blobs = new List<Blob>();

        // Предыдущее состояние мыши нужно, чтобы отличать один клик от зажатой кнопки.
        private MouseState _previousMouse;

        // Позиция камеры в мире.
        // Если камера (100, 50), значит мир рисуется со сдвигом -100, -50.
        private Vector2 _camera;

        /// <summary>
        /// Настраивает базовые параметры игры до запуска основного цикла MonoGame.
        /// </summary>
        public Game1()
        {
            // Создаем менеджер графики и привязываем его к текущей игре.
            _graphics = new GraphicsDeviceManager(this);

            // Папка, откуда Content.Load будет искать скомпилированный контент.
            Content.RootDirectory = "Content";

            // Показываем курсор мыши в окне игры. Для прототипа удобно.
            IsMouseVisible = true;

            // Включаем фиксированный шаг обновления.
            // Это значит, что Update старается вызываться ровно 60 раз в секунду.
            IsFixedTimeStep = true;

            // Целевая длительность одного Update: 1/60 секунды.
            TargetElapsedTime = System.TimeSpan.FromSeconds(1.0 / 60.0);
        }

        /// <summary>
        /// Задает размер игрового окна.
        /// </summary>
        protected override void Initialize()
        {
            // Ширина окна.
            _graphics.PreferredBackBufferWidth = 1280;

            // Высота окна.
            _graphics.PreferredBackBufferHeight = 720;

            // Применяем новые размеры.
            _graphics.ApplyChanges();

            // Вызываем базовую инициализацию MonoGame.
            base.Initialize();
        }

        /// <summary>
        /// Загружает спрайты и создает процедурные текстуры для простых пиксельных эффектов.
        /// </summary>
        protected override void LoadContent()
        {
            // Создаем SpriteBatch после того, как GraphicsDevice уже готов.
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            // Создаем белый пиксель 1x1.
            // Потом мы будем растягивать его в прямоугольники и красить через Color.
            _pixel = new Texture2D(GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });

            // Создаем текстуру затемнения под текущий размер окна.
            _darkness = CreateDarknessTexture(
                GraphicsDevice.Viewport.Width,
                GraphicsDevice.Viewport.Height
            );

            // Создаем круглое свечение для факелов.
            _glow = CreateRadialGlowTexture(192);

            // Создаем спрайт призрака кодом, без отдельного png-файла.
            _ghostTexture = CreateGhostTexture(34, 36);

            // Создаем процедурные текстуры для снарядов и клякс.
            _projectileTexture = CreateProjectileTexture(14);
            _blobTexture = CreateBlobTexture(42, 34);

            // Создаем карту пещеры.
            _caveMap = new CaveMap();

            // Загружаем спрайт-лист игрока из Content/player/player.png.
            // В Content.Load путь пишется без расширения файла.
            Texture2D playerTexture = Content.Load<Texture2D>("player/player");

            // Первая строка спрайт-листа: спокойная анимация стояния.
            // Реальный персонаж внутри спрайт-листа начинается примерно с x=60, y=63.
            // Между кадрами по X шаг 160 пикселей, поэтому берем кадры не от 0, 128, 256,
            // а от 60, 220, 380 и так далее.
            Rectangle[] idleFrames =
            {
                new Rectangle(60, 63, 64, 64),
                new Rectangle(220, 63, 64, 64),
                new Rectangle(380, 63, 64, 64),
                new Rectangle(540, 63, 64, 64),
                new Rectangle(700, 63, 64, 64),
                new Rectangle(860, 63, 64, 64),
                new Rectangle(1020, 63, 64, 64),
                new Rectangle(1180, 63, 64, 64),
            };

            // Вторая строка спрайт-листа: анимация ходьбы.
            Rectangle[] walkFrames =
            {
                new Rectangle(60, 191, 64, 64),
                new Rectangle(220, 191, 64, 64),
                new Rectangle(380, 191, 64, 64),
                new Rectangle(540, 191, 64, 64),
                new Rectangle(700, 191, 64, 64),
                new Rectangle(860, 191, 64, 64),
                new Rectangle(1020, 191, 64, 64),
                new Rectangle(1180, 191, 64, 64),
            };

            Animation idleAnimation = new Animation(playerTexture, idleFrames, 0.14f);
            Animation walkAnimation = new Animation(playerTexture, walkFrames, 0.08f);

            // Создаем игрока в стартовой позиции и передаем ему две надежные анимации.
            _player = new Player(new Vector2(290, 473), idleAnimation, walkAnimation);

            CreateBlobs();
        }

        /// <summary>
        /// Обрабатывает ввод, обновляет движение игрока и двигает камеру.
        /// </summary>
        protected override void Update(GameTime gameTime)
        {
            // Escape закрывает игру.
            if (Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            // Обновляем игрока: ввод, движение, коллизии, анимация.
            _player.Update(gameTime, _caveMap);

            UpdateShooting();
            UpdateProjectiles(gameTime);
            UpdateBlobs(gameTime);

            // После движения игрока обновляем камеру, чтобы она следовала за ним.
            UpdateCamera();

            // Даем MonoGame выполнить его внутреннюю логику.
            base.Update(gameTime);
        }

        /// <summary>
        /// Рисует сцену слоями: пещера, призраки, мягкий свет факелов, игрок, темнота, потом четкое пламя.
        /// </summary>
        protected override void Draw(GameTime gameTime)
        {
            // Очищаем экран темным цветом перед новой отрисовкой.
            // Если этого не делать, старые кадры могут оставлять следы.
            GraphicsDevice.Clear(new Color(6, 7, 10));

            // Матрица камеры сдвигает весь мир в противоположную сторону.
            // Например, если камера смотрит на X=200, весь мир рисуется на -200 пикселей.
            Matrix cameraTransform = Matrix.CreateTranslation(new Vector3(-_camera, 0f));

            // PointClamp сохраняет четкость тайлов, призраков и игрока.
            // Первый слой: сама пещера и статичные призраки.
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: cameraTransform);
            _caveMap.Draw(_spriteBatch, _pixel);
            _caveMap.DrawGhosts(_spriteBatch, _ghostTexture);
            DrawBlobs(_spriteBatch);
            _spriteBatch.End();

            // LinearClamp используется только для свечения, чтобы свет факелов был плавным и круглым.
            // Второй слой: мягкое свечение и деревянные тела факелов.
            // Оно рисуется до игрока, чтобы игрок визуально был поверх света.
            _spriteBatch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: cameraTransform);
            _caveMap.DrawTorches(_spriteBatch, _pixel, _glow, (float)gameTime.TotalGameTime.TotalSeconds, false);
            _spriteBatch.End();

            // Третий слой: игрок.
            // Его рисуем после пещеры и мягкого свечения.
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: cameraTransform);
            _player.Draw(_spriteBatch);
            _spriteBatch.End();

            // Четвертый слой: затемнение поверх всей сцены.
            // Здесь transformMatrix не нужен, потому что затемнение привязано к экрану, а не к миру.
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            _spriteBatch.Draw(_darkness, Vector2.Zero, Color.White);
            _spriteBatch.End();

            // Пятый слой: четкое пламя факелов поверх темноты.
            // Так огонь остается ярким и не становится слишком мутным под затемнением.
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: cameraTransform);
            _caveMap.DrawTorches(_spriteBatch, _pixel, _glow, (float)gameTime.TotalGameTime.TotalSeconds, true);
            DrawProjectiles(_spriteBatch);
            _spriteBatch.End();

            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            DrawHealthBar(_spriteBatch);
            _spriteBatch.End();

            // Даем MonoGame завершить его внутреннюю отрисовку.
            base.Draw(gameTime);
        }

        /// <summary>
        /// Создает несколько клякс в заранее выбранных местах пещеры.
        /// </summary>
        private void CreateBlobs()
        {
            _blobs.Add(new Blob(new Vector2(520, 475)));
            _blobs.Add(new Blob(new Vector2(760, 390)));
            _blobs.Add(new Blob(new Vector2(980, 520)));
            _blobs.Add(new Blob(new Vector2(1220, 760)));
            _blobs.Add(new Blob(new Vector2(420, 730)));
        }

        /// <summary>
        /// Создает красный шарик по клику левой кнопкой мыши.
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
                    _projectiles.Add(new Projectile(_player.Center, direction));
                }
            }

            _previousMouse = mouse;
        }

        /// <summary>
        /// Двигает снаряды, проверяет попадания по кляксам и удаляет потухшие шарики.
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
        /// Обновляет клякс: они проверяют близость игрока и наносят периодический урон.
        /// </summary>
        private void UpdateBlobs(GameTime gameTime)
        {
            foreach (Blob blob in _blobs)
                blob.Update(gameTime, _player);
        }

        /// <summary>
        /// Рисует всех живых клякс.
        /// </summary>
        private void DrawBlobs(SpriteBatch spriteBatch)
        {
            foreach (Blob blob in _blobs)
                blob.Draw(spriteBatch, _blobTexture);
        }

        /// <summary>
        /// Рисует все активные красные шарики.
        /// </summary>
        private void DrawProjectiles(SpriteBatch spriteBatch)
        {
            foreach (Projectile projectile in _projectiles)
                projectile.Draw(spriteBatch, _projectileTexture);
        }

        /// <summary>
        /// Рисует простую полоску здоровья игрока в левом верхнем углу экрана.
        /// </summary>
        private void DrawHealthBar(SpriteBatch spriteBatch)
        {
            const int x = 24;
            const int y = 24;
            const int width = 220;
            const int height = 18;

            spriteBatch.Draw(_pixel, new Rectangle(x - 3, y - 3, width + 6, height + 6), new Color(8, 8, 14));
            spriteBatch.Draw(_pixel, new Rectangle(x, y, width, height), new Color(63, 22, 33));

            int healthWidth = (int)(width * (_player.Health / 100f));
            spriteBatch.Draw(_pixel, new Rectangle(x, y, healthWidth, height), new Color(210, 38, 58));
        }

        /// <summary>
        /// Держит камеру по центру игрока и не выпускает ее за границы пещеры.
        /// </summary>
        private void UpdateCamera()
        {
            // Viewport - текущий видимый размер окна/экрана.
            Viewport viewport = GraphicsDevice.Viewport;

            // Берем центр хитбокса игрока, а не верхний левый угол спрайта.
            // Так камера смотрит примерно на тело персонажа.
            Vector2 playerCenter = new Vector2(_player.Bounds.Center.X, _player.Bounds.Center.Y);

            // Камера должна поставить игрока в центр экрана:
            // позиция игрока минус половина размера экрана.
            _camera = playerCenter - new Vector2(viewport.Width, viewport.Height) * 0.5f;

            // Не даем камере уходить левее/выше карты и правее/ниже карты.
            _camera.X = MathHelper.Clamp(_camera.X, 0f, _caveMap.PixelWidth - viewport.Width);
            _camera.Y = MathHelper.Clamp(_camera.Y, 0f, _caveMap.PixelHeight - viewport.Height);

            // Округляем камеру до целых пикселей, чтобы пиксель-арт не дрожал из-за дробного сдвига.
            _camera.X = (int)_camera.X;
            _camera.Y = (int)_camera.Y;
        }

        /// <summary>
        /// Создает полноэкранный слой темноты, который светлее около центра экрана.
        /// </summary>
        private Texture2D CreateDarknessTexture(int width, int height)
        {
            // Создаем пустую текстуру нужного размера.
            Texture2D texture = new Texture2D(GraphicsDevice, width, height);

            // Массив цветов: один Color на каждый пиксель текстуры.
            Color[] data = new Color[width * height];

            // Центр светлой области. Чуть ниже середины экрана, чтобы игрок/земля читались лучше.
            Vector2 center = new Vector2(width * 0.5f, height * 0.52f);

            // Максимальная дистанция, на которой затемнение станет почти максимальным.
            float maxDistance = new Vector2(width * 0.58f, height * 0.58f).Length();

            // Проходим по каждому пикселю будущей текстуры.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Считаем расстояние текущего пикселя до центра.
                    float distance = Vector2.Distance(new Vector2(x, y), center);

                    // Переводим расстояние в диапазон 0..1.
                    float amount = MathHelper.Clamp(distance / maxDistance, 0f, 1f);

                    // Чем дальше от центра, тем больше alpha, то есть темнее пиксель.
                    byte alpha = (byte)MathHelper.Lerp(45f, 215f, amount * amount);

                    // Черный цвет с разной прозрачностью.
                    data[y * width + x] = new Color((byte)0, (byte)0, (byte)0, alpha);
                }
            }

            // Загружаем массив цветов в текстуру.
            texture.SetData(data);
            return texture;
        }

        /// <summary>
        /// Создает мягкую круглую оранжевую текстуру, которая используется как свет факела.
        /// </summary>
        private Texture2D CreateRadialGlowTexture(int size)
        {
            // Квадратная текстура, в которой центр яркий, а края прозрачные.
            Texture2D texture = new Texture2D(GraphicsDevice, size, size);
            Color[] data = new Color[size * size];

            // Центр круга свечения.
            Vector2 center = new Vector2(size - 1, size - 1) * 0.5f;

            // Радиус чуть меньше половины размера, чтобы край полностью сходил в прозрачность.
            float radius = size * 0.47f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Считаем, насколько пиксель близко к центру свечения.
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float amount = MathHelper.Clamp(1f - distance / radius, 0f, 1f);

                    // Smoothstep-формула делает спад света мягче и круглее.
                    amount = amount * amount * (3f - 2f * amount);

                    // Alpha определяет силу свечения в конкретной точке.
                    byte alpha = (byte)(amount * 105f);

                    // Цвет теплый оранжевый, как от факела.
                    data[y * size + x] = new Color((byte)255, (byte)145, (byte)54, alpha);
                }
            }

            texture.SetData(data);
            return texture;
        }

        /// <summary>
        /// Создает маленький белый спрайт призрака с прозрачным фоном.
        /// </summary>
        private Texture2D CreateGhostTexture(int width, int height)
        {
            // Спрайт призрака создается программно, поэтому отдельная картинка не нужна.
            Texture2D texture = new Texture2D(GraphicsDevice, width, height);
            Color[] data = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Голова - круг сверху.
                    bool head = DistanceSquared(x, y, width / 2, 11) <= 11 * 11;

                    // Тело - прямоугольная центральная часть.
                    bool body = y >= 11 && y <= 27 && x >= 6 && x <= width - 7;

                    // Боковые округлости делают силуэт мягче.
                    bool leftSide = DistanceSquared(x, y, 8, 22) <= 8 * 8;
                    bool rightSide = DistanceSquared(x, y, width - 9, 22) <= 8 * 8;

                    // Нижняя волна из трех кружков делает низ похожим на простыню-призрака.
                    bool bottomWave =
                        (DistanceSquared(x, y, 8, 27) <= 7 * 7) ||
                        (DistanceSquared(x, y, width / 2, 30) <= 7 * 7) ||
                        (DistanceSquared(x, y, width - 9, 27) <= 7 * 7);

                    // Если пиксель попал хотя бы в одну часть силуэта, он принадлежит призраку.
                    bool ghost = head || body || leftSide || rightSide || bottomWave;

                    // Глаза - две дырки, которые вырезаются из белого силуэта.
                    bool eye =
                        DistanceSquared(x, y, width / 2 - 5, 12) <= 3 * 3 ||
                        DistanceSquared(x, y, width / 2 + 5, 12) <= 3 * 3;

                    // Если это тело призрака и не глаз - рисуем белый полупрозрачный пиксель.
                    // Иначе оставляем пиксель полностью прозрачным.
                    data[y * width + x] = ghost && !eye
                        ? new Color((byte)242, (byte)245, (byte)255, (byte)230)
                        : Color.Transparent;
                }
            }

            texture.SetData(data);
            return texture;
        }

        /// <summary>
        /// Создает маленькую круглую красную текстуру для снаряда.
        /// </summary>
        private Texture2D CreateProjectileTexture(int size)
        {
            Texture2D texture = new Texture2D(GraphicsDevice, size, size);
            Color[] data = new Color[size * size];
            int center = size / 2;
            int radius = size / 2 - 1;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int distance = DistanceSquared(x, y, center, center);

                    if (distance <= radius * radius)
                        data[y * size + x] = new Color((byte)235, (byte)35, (byte)44, (byte)255);
                    else
                        data[y * size + x] = Color.Transparent;
                }
            }

            texture.SetData(data);
            return texture;
        }

        /// <summary>
        /// Создает неровную темную кляксу-врага с фиолетовым бликом.
        /// </summary>
        private Texture2D CreateBlobTexture(int width, int height)
        {
            Texture2D texture = new Texture2D(GraphicsDevice, width, height);
            Color[] data = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool main =
                        DistanceSquared(x, y, 20, 18) <= 15 * 15 ||
                        DistanceSquared(x, y, 12, 22) <= 9 * 9 ||
                        DistanceSquared(x, y, 29, 23) <= 10 * 10 ||
                        DistanceSquared(x, y, 22, 10) <= 8 * 8;

                    bool shine =
                        DistanceSquared(x, y, 15, 13) <= 3 * 3 ||
                        DistanceSquared(x, y, 25, 16) <= 2 * 2;

                    if (shine)
                        data[y * width + x] = new Color((byte)91, (byte)62, (byte)143, (byte)255);
                    else if (main)
                        data[y * width + x] = new Color((byte)12, (byte)9, (byte)19, (byte)245);
                    else
                        data[y * width + x] = Color.Transparent;
                }
            }

            texture.SetData(data);
            return texture;
        }

        /// <summary>
        /// Быстро считает квадрат расстояния; используется при рисовании процедурных кругов.
        /// </summary>
        private static int DistanceSquared(int x, int y, int centerX, int centerY)
        {
            // Разница по X и Y между точкой и центром.
            int dx = x - centerX;
            int dy = y - centerY;

            // Квадрат расстояния: dx*dx + dy*dy.
            // Мы не берем корень, потому что для сравнения с радиусом достаточно квадрата,
            // а это быстрее и проще.
            return dx * dx + dy * dy;
        }
    }
}
