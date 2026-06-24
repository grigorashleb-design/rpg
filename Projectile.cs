using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace rpg
{
    /// <summary>
    /// Красный шарик, которым стреляет игрок.
    /// Летит по прямой, исчезает при попадании в стену или кляксу.
    /// </summary>
    public class Projectile
    {
        private const float Speed = 520f;

        private Vector2 _position;
        private readonly Vector2 _velocity;

        /// <summary>
        /// Жив ли снаряд. Если false, Game1 потом удалит его из списка.
        /// </summary>
        public bool IsActive { get; private set; } = true;

        /// <summary>
        /// Прямоугольник столкновения шарика.
        /// </summary>
        public Rectangle Bounds => new Rectangle((int)_position.X - 5, (int)_position.Y - 5, 10, 10);

        /// <summary>
        /// Создает шарик в стартовой позиции и задает направление полета.
        /// </summary>
        public Projectile(Vector2 startPosition, Vector2 direction)
        {
            _position = startPosition;
            _velocity = direction * Speed;
        }

        /// <summary>
        /// Двигает шарик и выключает его, если он влетел в стену.
        /// </summary>
        public void Update(GameTime gameTime, CaveMap caveMap)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _position += _velocity * deltaTime;

            if (caveMap.IntersectsWall(Bounds))
                IsActive = false;
        }

        /// <summary>
        /// Выключает шарик после попадания во врага.
        /// </summary>
        public void Deactivate()
        {
            IsActive = false;
        }

        /// <summary>
        /// Рисует красный шарик.
        /// </summary>
        public void Draw(SpriteBatch spriteBatch, Texture2D texture)
        {
            spriteBatch.Draw(texture, _position - new Vector2(texture.Width, texture.Height) * 0.5f, Color.White);
        }
    }
}
