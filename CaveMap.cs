using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace rpg
{
    /// <summary>
    /// Хранит пещеру: карту стен, коллизии, декоративные объекты и логику отрисовки тайлов.
    /// Здесь нет управления игроком. Этот класс отвечает только за мир: где стены, где пол,
    /// где стоят факелы/призраки и как все это нарисовать.
    /// </summary>
    public class CaveMap
    {
        /// <summary>
        /// Размер одного тайла пещеры в пикселях.
        /// </summary>
        public const int TileSize = 32;

        // true значит каменная стена; false значит пол, по которому можно ходить.
        // Двумерный массив читается как _walls[x, y], где x - колонка, y - строка.
        private readonly bool[,] _walls;

        // Массив позиций призраков в координатах тайлов.
        // Позиции создаются один раз в конструкторе.
        private readonly Point[] _ghosts;

        // Позиции факелов указаны в координатах тайлов, а не пикселей.
        private readonly Point[] _torches =
        {
            new Point(13, 14),
            new Point(28, 10),
            new Point(43, 14),
            new Point(19, 25),
            new Point(39, 25),
        };

        /// <summary>
        /// Ширина карты в тайлах.
        /// </summary>
        public int Width { get; } = 56;

        /// <summary>
        /// Высота карты в тайлах.
        /// </summary>
        public int Height { get; } = 34;

        /// <summary>
        /// Ширина карты в пикселях.
        /// </summary>
        public int PixelWidth => Width * TileSize;

        /// <summary>
        /// Высота карты в пикселях.
        /// </summary>
        public int PixelHeight => Height * TileSize;

        /// <summary>
        /// Собирает пещеру: сначала все заполняет камнем, потом вырезает комнаты и добавляет декор.
        /// </summary>
        public CaveMap()
        {
            // Создаем массив стен размером Width на Height.
            _walls = new bool[Width, Height];

            // Сначала заполняем всю карту стенами.
            // Потом будем "вырезать" комнаты внутри этого камня.
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                    _walls[x, y] = true;
            }

            // Вырезаем несколько больших эллипсов.
            // Пересечение эллипсов дает форму одной неровной пещеры.
            CarveEllipse(20, 16, 17, 10);
            CarveEllipse(36, 15, 16, 11);
            CarveEllipse(28, 23, 14, 7);
            CarveEllipse(12, 23, 8, 6);
            CarveEllipse(45, 24, 7, 5);

            // Возвращаем часть стен обратно в виде каменных островков/препятствий.
            AddRockEllipse(18, 13, 3, 2);
            AddRockEllipse(31, 12, 2, 3);
            AddRockEllipse(39, 20, 3, 2);
            AddRockEllipse(25, 25, 2, 2);
            AddRockEllipse(10, 20, 2, 2);

            // Дополнительный проход слева, чтобы стартовая зона была открытой.
            CarveEllipse(9, 16, 4, 4);

            // Расставляем 5 призраков на свободных местах пола.
            _ghosts = CreateGhostPositions(5);
        }

        /// <summary>
        /// Проверяет, касается ли прямоугольник хотя бы одного тайла стены.
        /// </summary>
        public bool IntersectsWall(Rectangle bounds)
        {
            // Переводим пиксельные координаты прямоугольника в координаты тайлов.
            // Например, если TileSize = 32, то пиксель X=70 находится в тайле X=2.
            int left = bounds.Left / TileSize;
            int right = (bounds.Right - 1) / TileSize;
            int top = bounds.Top / TileSize;
            int bottom = (bounds.Bottom - 1) / TileSize;

            // Проверяем все тайлы, которые покрывает прямоугольник.
            // Обычно это 1-4 тайла, но метод работает и для больших прямоугольников.
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    // Если хотя бы один тайл оказался стеной, значит столкновение есть.
                    if (IsWall(x, y))
                        return true;
                }
            }

            // Ни одного тайла стены не нашли - можно двигаться.
            return false;
        }

        /// <summary>
        /// Рисует все тайлы пола и стен пещеры.
        /// </summary>
        public void Draw(SpriteBatch spriteBatch, Texture2D pixel)
        {
            // Проходим по всей карте сверху вниз и слева направо.
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    // Переводим координаты тайла в пиксельный прямоугольник на экране/в мире.
                    Rectangle tile = new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize);

                    // Если в массиве true - рисуем стену, иначе пол.
                    if (_walls[x, y])
                        DrawWall(spriteBatch, pixel, tile, x, y);
                    else
                        DrawFloor(spriteBatch, pixel, tile, x, y);
                }
            }
        }

        /// <summary>
        /// Рисует либо тело факела с мягким светом, либо четкое пиксельное пламя.
        /// </summary>
        public void DrawTorches(SpriteBatch spriteBatch, Texture2D pixel, Texture2D glow, float time, bool drawFlameOnly)
        {
            // Проходим по всем заранее заданным позициям факелов.
            foreach (Point torch in _torches)
            {
                // Переводим позицию факела из тайлов в пиксели.
                // +16 ставит факел примерно в центр тайла по X.
                // +17 чуть опускает основание факела.
                Vector2 basePosition = new Vector2(torch.X * TileSize + 16, torch.Y * TileSize + 17);

                // phase делает так, чтобы разные факелы мерцали не абсолютно одинаково.
                float phase = torch.X * 0.73f + torch.Y * 0.41f;

                // flicker - плавное мерцание через синус.
                // Амплитуда 0.035 маленькая, поэтому свет живой, но не дерганый.
                float flicker = 1f + (float)System.Math.Sin(time * 2.2f + phase) * 0.035f;

                if (!drawFlameOnly)
                {
                    // В первом проходе рисуем мягкое свечение и деревянную основу факела.
                    float glowScale = 1.22f * flicker;
                    spriteBatch.Draw(
                        glow,                                                        // Круглая текстура света.
                        basePosition - new Vector2(glow.Width, glow.Height) * glowScale * 0.5f, // Центрируем свет на факеле.
                        null,                                                        // Рисуем всю текстуру целиком.
                        Color.White,                                                 // Не перекрашиваем glow.
                        0f,                                                          // Не поворачиваем.
                        Vector2.Zero,                                                // Начало текстуры - верхний левый угол.
                        glowScale,                                                   // Масштаб света с легким мерцанием.
                        SpriteEffects.None,                                          // Не отражаем.
                        0f                                                           // Глубина слоя не используется.
                    );

                    DrawTorchBody(spriteBatch, pixel, basePosition);
                }
                else
                {
                    // Во втором проходе рисуем только пламя.
                    // Это нужно, чтобы пламя осталось четким поверх слоя темноты.
                    DrawTorchFlame(spriteBatch, pixel, basePosition, flicker);
                }
            }
        }

        /// <summary>
        /// Рисует статичных призраков на сгенерированных позициях пола.
        /// </summary>
        public void DrawGhosts(SpriteBatch spriteBatch, Texture2D ghostTexture)
        {
            foreach (Point ghost in _ghosts)
            {
                // Переводим координаты тайла в позицию спрайта.
                // По X центрируем призрака внутри тайла.
                // По Y ставим низ призрака на нижний край тайла.
                Vector2 position = new Vector2(
                    ghost.X * TileSize + TileSize / 2 - ghostTexture.Width / 2,
                    ghost.Y * TileSize + TileSize - ghostTexture.Height
                );

                // Призраки статичные, поэтому просто рисуем их без анимации.
                spriteBatch.Draw(ghostTexture, position, Color.White);
            }
        }

        /// <summary>
        /// Считает все позиции за пределами карты стенами, чтобы игрок не мог выйти из пещеры.
        /// </summary>
        private bool IsWall(int x, int y)
        {
            // Если координаты за пределами карты, считаем это стеной.
            // Так игрок не сможет выйти за границы массива.
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return true;

            // Иначе возвращаем реальное значение из карты стен.
            return _walls[x, y];
        }

        /// <summary>
        /// Убирает стены внутри грубого эллипса, создавая комнату пещеры.
        /// </summary>
        private void CarveEllipse(int centerX, int centerY, int radiusX, int radiusY)
        {
            // Обходим только область вокруг эллипса, а не всю карту.
            for (int y = centerY - radiusY; y <= centerY + radiusY; y++)
            {
                for (int x = centerX - radiusX; x <= centerX + radiusX; x++)
                {
                    // Не трогаем самый край карты, чтобы снаружи всегда оставалась стена.
                    if (x <= 0 || y <= 0 || x >= Width - 1 || y >= Height - 1)
                        continue;

                    // Нормализуем координаты относительно радиусов эллипса.
                    // Если dx*dx + dy*dy < 1, точка внутри эллипса.
                    float dx = (x - centerX) / (float)radiusX;
                    float dy = (y - centerY) / (float)radiusY;

                    // Небольшой псевдослучайный шум делает край пещеры не идеально круглым.
                    float roughness = Hash01(x, y) * 0.18f;

                    // Если точка внутри эллипса с учетом roughness, делаем ее полом.
                    if (dx * dx + dy * dy < 1f + roughness)
                        _walls[x, y] = false;
                }
            }
        }

        /// <summary>
        /// Добавляет каменные островки внутри уже вырезанных комнат.
        /// </summary>
        private void AddRockEllipse(int centerX, int centerY, int radiusX, int radiusY)
        {
            // Логика похожа на CarveEllipse, но наоборот:
            // не убираем стены, а добавляем их внутрь уже открытой зоны.
            for (int y = centerY - radiusY; y <= centerY + radiusY; y++)
            {
                for (int x = centerX - radiusX; x <= centerX + radiusX; x++)
                {
                    // Оставляем запас от края карты.
                    if (x <= 1 || y <= 1 || x >= Width - 2 || y >= Height - 2)
                        continue;

                    float dx = (x - centerX) / (float)radiusX;
                    float dy = (y - centerY) / (float)radiusY;

                    // Если точка внутри эллипса, превращаем ее в стену/камень.
                    if (dx * dx + dy * dy <= 1f)
                        _walls[x, y] = true;
                }
            }
        }

        /// <summary>
        /// Рисует один проходимый тайл пола с мелкими пиксельными деталями.
        /// </summary>
        private void DrawFloor(SpriteBatch spriteBatch, Texture2D pixel, Rectangle tile, int x, int y)
        {
            // Получаем стабильное псевдослучайное значение для этого тайла.
            // Оно не меняется каждый кадр, поэтому пол не мерцает.
            float shade = Hash01(x, y);

            // Выбираем один из двух близких оттенков, чтобы пол не был однотонным.
            Color baseColor = shade > 0.72f ? new Color(55, 52, 101) : new Color(44, 42, 86);

            // Рисуем основной цвет тайла пола.
            spriteBatch.Draw(pixel, tile, baseColor);

            // Верхняя и нижняя тонкие полосы добавляют тайлам пиксельную структуру.
            spriteBatch.Draw(pixel, new Rectangle(tile.X, tile.Y, TileSize, 2), new Color(31, 31, 67));
            spriteBatch.Draw(pixel, new Rectangle(tile.X, tile.Bottom - 2, TileSize, 2), new Color(25, 25, 58));

            // Иногда рисуем маленькую светлую точку/камешек.
            if (Hash01(x * 3, y * 7) > 0.62f)
            {
                Rectangle speck = new Rectangle(tile.X + 7, tile.Y + 18, 3, 3);
                spriteBatch.Draw(pixel, speck, new Color(86, 80, 137));
            }

            // Иногда рисуем темный камешек.
            if (Hash01(x * 11, y * 5) > 0.82f)
            {
                Rectangle pebble = new Rectangle(tile.X + 20, tile.Y + 10, 6, 3);
                spriteBatch.Draw(pixel, pebble, new Color(29, 30, 69));
            }
        }

        /// <summary>
        /// Рисует один тайл стены с темной нижней тенью и светлыми краями уступа.
        /// </summary>
        private void DrawWall(SpriteBatch spriteBatch, Texture2D pixel, Rectangle tile, int x, int y)
        {
            // Стены тоже получают немного разные оттенки, чтобы поверхность была живее.
            Color rock = Hash01(x, y) > 0.5f ? new Color(22, 27, 72) : new Color(27, 32, 84);
            spriteBatch.Draw(pixel, tile, rock);

            // Светлая верхняя кромка стены.
            spriteBatch.Draw(pixel, new Rectangle(tile.X, tile.Y, TileSize, 4), new Color(54, 59, 123));

            // Темная нижняя часть дает ощущение объема.
            spriteBatch.Draw(pixel, new Rectangle(tile.X, tile.Bottom - 8, TileSize, 8), new Color(7, 10, 31));

            // Иногда добавляем горизонтальную трещину/полосу на камне.
            if (Hash01(x * 9, y * 13) > 0.6f)
                spriteBatch.Draw(pixel, new Rectangle(tile.X + 5, tile.Y + 13, 22, 2), new Color(38, 44, 101));

            // Если под стеной находится пол, рисуем яркую нижнюю кромку.
            // Так уступы лучше читаются.
            if (!IsWall(x, y + 1))
                spriteBatch.Draw(pixel, new Rectangle(tile.X, tile.Bottom - 5, TileSize, 5), new Color(82, 85, 155));
        }

        /// <summary>
        /// Рисует деревянную основу факела.
        /// </summary>
        private void DrawTorchBody(SpriteBatch spriteBatch, Texture2D pixel, Vector2 basePosition)
        {
            // Переводим позицию факела в int, потому что пиксельные прямоугольники должны быть четкими.
            int x = (int)basePosition.X;
            int y = (int)basePosition.Y;

            // Темная основа палки.
            spriteBatch.Draw(pixel, new Rectangle(x - 3, y - 1, 6, 15), new Color(65, 40, 34));

            // Светлая центральная полоска, чтобы факел не был плоским.
            spriteBatch.Draw(pixel, new Rectangle(x - 1, y - 1, 2, 15), new Color(119, 69, 42));

            // Маленькая перекладина/крепление под огнем.
            spriteBatch.Draw(pixel, new Rectangle(x - 5, y - 2, 10, 4), new Color(38, 24, 28));
        }

        /// <summary>
        /// Рисует четкое пиксельное пламя над основой факела.
        /// </summary>
        private void DrawTorchFlame(SpriteBatch spriteBatch, Texture2D pixel, Vector2 basePosition, float flicker)
        {
            // Пламя рисуем простыми прямоугольниками разных цветов.
            // flicker сейчас используется при расчете света, а не двигает само пламя,
            // чтобы огонь не дергался слишком сильно.
            int x = (int)basePosition.X;
            int y = (int)basePosition.Y;

            // Внешний красно-оранжевый слой.
            spriteBatch.Draw(pixel, new Rectangle(x - 6, y - 15, 12, 13), new Color(255, 92, 44));

            // Средний оранжевый слой.
            spriteBatch.Draw(pixel, new Rectangle(x - 4, y - 19, 8, 9), new Color(255, 166, 64));

            // Яркое желтое ядро.
            spriteBatch.Draw(pixel, new Rectangle(x - 2, y - 16, 4, 8), new Color(255, 231, 126));

            // Маленький верхний язычок огня.
            spriteBatch.Draw(pixel, new Rectangle(x - 1, y - 22, 2, 4), new Color(255, 204, 77));
        }

        /// <summary>
        /// Создает стабильные позиции призраков на полу, подальше от факелов и друг от друга.
        /// </summary>
        private Point[] CreateGhostPositions(int count)
        {
            // Создаем массив нужного размера.
            Point[] positions = new Point[count];

            // found - сколько призраков уже удалось поставить.
            int found = 0;

            // attempts - сколько попыток поиска позиции сделали.
            // Ограничение нужно, чтобы случайно не получить бесконечный цикл.
            int attempts = 0;

            while (found < count && attempts < Width * Height * 3)
            {
                // Берем псевдослучайные координаты внутри карты с небольшим отступом от краев.
                int x = 4 + (int)(Hash01(attempts * 17, 91) * (Width - 8));
                int y = 5 + (int)(Hash01(attempts * 31, 47) * (Height - 10));
                attempts++;

                // Нельзя ставить призрака в стену.
                // Также проверяем тайл ниже, чтобы призрак не висел над пустотой/краем.
                if (IsWall(x, y) || IsWall(x, y + 1))
                    continue;

                // Не ставим призрака слишком близко к факелу или другому призраку.
                if (IsNearTorch(x, y) || IsNearExistingGhost(positions, found, x, y))
                    continue;

                // Позиция подходит - записываем ее и увеличиваем счетчик.
                positions[found] = new Point(x, y);
                found++;
            }

            // Возвращаем массив найденных позиций.
            return positions;
        }

        /// <summary>
        /// Не дает призракам появляться слишком близко к свету факелов.
        /// </summary>
        private bool IsNearTorch(int x, int y)
        {
            // Проверяем расстояние до каждого факела.
            foreach (Point torch in _torches)
            {
                // Здесь используется манхэттенское расстояние:
                // |dx| + |dy|. Для такой простой проверки его достаточно.
                if (System.Math.Abs(torch.X - x) + System.Math.Abs(torch.Y - y) < 5)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Не дает нескольким призракам появиться в одной маленькой области.
        /// </summary>
        private static bool IsNearExistingGhost(Point[] positions, int count, int x, int y)
        {
            // Проверяем только уже найденные позиции: от 0 до count - 1.
            for (int i = 0; i < count; i++)
            {
                // Если новый призрак слишком близко к старому, позиция не подходит.
                if (System.Math.Abs(positions[i].X - x) + System.Math.Abs(positions[i].Y - y) < 6)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Детерминированное псевдослучайное число от 0 до 1 на основе двух целых чисел.
        /// </summary>
        private static float Hash01(int x, int y)
        {
            // Простая хеш-функция из двух координат.
            // Она дает стабильное число: для тех же x/y результат всегда одинаковый.
            uint value = (uint)(x * 73428767 ^ y * 912931 ^ 0x51f15e5);
            value = (value << 13) ^ value;
            value = value * (value * value * 15731u + 789221u) + 1376312589u;

            // Берем младшие 16 бит и переводим их в float от 0 до 1.
            return (value & 0xffffu) / 65535f;
        }
    }
}
