using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace rpg
{
    /// <summary>
    /// Полноценная фабрика игровых сущностей.
    /// 
    /// Ее задача - быть "источником истины" для Game1:
    /// - здесь загружаются текстуры из Content;
    /// - здесь создаются процедурные текстуры;
    /// - здесь собираются анимации игрока;
    /// - здесь создаются игровые сущности: игрок, кляксы, снаряды.
    /// 
    /// Game1 после этого не должен знать, как именно устроены текстуры и кадры анимации.
    /// Он только просит фабрику создать нужный объект или дать уже подготовленную текстуру.
    /// </summary>
    public class EntityFactory
    {
        private readonly GraphicsDevice _graphicsDevice;
        private readonly ContentManager _content;

        private Texture2D _playerTexture;
        private Texture2D _pixelTexture;
        private Texture2D _darknessTexture;
        private Texture2D _glowTexture;
        private Texture2D _ghostTexture;
        private Texture2D _blobTexture;
        private Texture2D _projectileTexture;

        /// <summary>
        /// Белый пиксель 1x1. Нужен для рисования прямоугольников карты и интерфейса.
        /// </summary>
        public Texture2D PixelTexture => _pixelTexture;

        /// <summary>
        /// Полупрозрачная темная текстура поверх экрана.
        /// </summary>
        public Texture2D DarknessTexture => _darknessTexture;

        /// <summary>
        /// Мягкое круглое свечение факелов.
        /// </summary>
        public Texture2D GlowTexture => _glowTexture;

        /// <summary>
        /// Текстура белого призрака.
        /// </summary>
        public Texture2D GhostTexture => _ghostTexture;

        /// <summary>
        /// Текстура черной кляксы-врага.
        /// </summary>
        public Texture2D BlobTexture => _blobTexture;

        /// <summary>
        /// Текстура красного снаряда игрока.
        /// </summary>
        public Texture2D ProjectileTexture => _projectileTexture;

        /// <summary>
        /// GraphicsDevice нужен для процедурных Texture2D, ContentManager - для загрузки файлов из Content.
        /// </summary>
        public EntityFactory(GraphicsDevice graphicsDevice, ContentManager content)
        {
            _graphicsDevice = graphicsDevice;
            _content = content;
        }

        /// <summary>
        /// Загружает и создает все текстуры, которые принадлежат фабрике.
        /// Вызывается один раз из Game1.LoadContent, когда GraphicsDevice уже готов.
        /// </summary>
        public void LoadContent(int viewportWidth, int viewportHeight)
        {
            _playerTexture = _content.Load<Texture2D>("player/player");

            _pixelTexture = new Texture2D(_graphicsDevice, 1, 1);
            _pixelTexture.SetData(new[] { Color.White });

            _darknessTexture = CreateDarknessTexture(viewportWidth, viewportHeight);
            _glowTexture = CreateRadialGlowTexture(192);
            _ghostTexture = CreateGhostTexture(34, 36);
            _blobTexture = CreateBlobTexture(42, 34);
            _projectileTexture = CreateProjectileTexture(14);
        }

        /// <summary>
        /// Создает игрока и сразу собирает для него idle/walk анимации из загруженного спрайт-листа.
        /// </summary>
        public Player CreatePlayer(Vector2 startPosition)
        {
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

            Animation idleAnimation = new Animation(_playerTexture, idleFrames, 0.14f);
            Animation walkAnimation = new Animation(_playerTexture, walkFrames, 0.08f);

            return new Player(startPosition, idleAnimation, walkAnimation);
        }

        /// <summary>
        /// Создает одну кляксу в указанной мировой позиции.
        /// </summary>
        public Blob CreateBlob(Vector2 position)
        {
            return new Blob(position);
        }

        /// <summary>
        /// Создает стартовый набор клякс для текущей пещеры.
        /// </summary>
        public List<Blob> CreateStartingBlobs()
        {
            return new List<Blob>
            {
                CreateBlob(new Vector2(520, 475)),
                CreateBlob(new Vector2(760, 390)),
                CreateBlob(new Vector2(980, 520)),
                CreateBlob(new Vector2(1220, 760)),
                CreateBlob(new Vector2(420, 730)),
            };
        }

        /// <summary>
        /// Создает новый снаряд в указанной позиции и задает ему направление полета.
        /// </summary>
        public Projectile CreateProjectile(Vector2 startPosition, Vector2 direction)
        {
            return new Projectile(startPosition, direction);
        }

        private Texture2D CreateDarknessTexture(int width, int height)
        {
            Texture2D texture = new Texture2D(_graphicsDevice, width, height);
            Color[] data = new Color[width * height];
            Vector2 center = new Vector2(width * 0.5f, height * 0.52f);
            float maxDistance = new Vector2(width * 0.58f, height * 0.58f).Length();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float amount = MathHelper.Clamp(distance / maxDistance, 0f, 1f);
                    byte alpha = (byte)MathHelper.Lerp(45f, 215f, amount * amount);
                    data[y * width + x] = new Color((byte)0, (byte)0, (byte)0, alpha);
                }
            }

            texture.SetData(data);
            return texture;
        }

        private Texture2D CreateRadialGlowTexture(int size)
        {
            Texture2D texture = new Texture2D(_graphicsDevice, size, size);
            Color[] data = new Color[size * size];
            Vector2 center = new Vector2(size - 1, size - 1) * 0.5f;
            float radius = size * 0.47f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float amount = MathHelper.Clamp(1f - distance / radius, 0f, 1f);
                    amount = amount * amount * (3f - 2f * amount);
                    byte alpha = (byte)(amount * 105f);
                    data[y * size + x] = new Color((byte)255, (byte)145, (byte)54, alpha);
                }
            }

            texture.SetData(data);
            return texture;
        }

        private Texture2D CreateGhostTexture(int width, int height)
        {
            Texture2D texture = new Texture2D(_graphicsDevice, width, height);
            Color[] data = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool head = DistanceSquared(x, y, width / 2, 11) <= 11 * 11;
                    bool body = y >= 11 && y <= 27 && x >= 6 && x <= width - 7;
                    bool leftSide = DistanceSquared(x, y, 8, 22) <= 8 * 8;
                    bool rightSide = DistanceSquared(x, y, width - 9, 22) <= 8 * 8;
                    bool bottomWave =
                        DistanceSquared(x, y, 8, 27) <= 7 * 7 ||
                        DistanceSquared(x, y, width / 2, 30) <= 7 * 7 ||
                        DistanceSquared(x, y, width - 9, 27) <= 7 * 7;
                    bool ghost = head || body || leftSide || rightSide || bottomWave;
                    bool eye =
                        DistanceSquared(x, y, width / 2 - 5, 12) <= 3 * 3 ||
                        DistanceSquared(x, y, width / 2 + 5, 12) <= 3 * 3;

                    data[y * width + x] = ghost && !eye
                        ? new Color((byte)242, (byte)245, (byte)255, (byte)230)
                        : Color.Transparent;
                }
            }

            texture.SetData(data);
            return texture;
        }

        private Texture2D CreateBlobTexture(int width, int height)
        {
            Texture2D texture = new Texture2D(_graphicsDevice, width, height);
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

        private Texture2D CreateProjectileTexture(int size)
        {
            Texture2D texture = new Texture2D(_graphicsDevice, size, size);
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

        private static int DistanceSquared(int x, int y, int centerX, int centerY)
        {
            int dx = x - centerX;
            int dy = y - centerY;
            return dx * dx + dy * dy;
        }
    }
}
