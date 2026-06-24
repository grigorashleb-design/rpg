using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace rpg
{
    /// <summary>
    /// Клякса-враг. Стоит на месте, умирает от одного красного шарика,
    /// а вблизи наносит игроку 10 HP раз в 2 секунды.
    /// </summary>
    public class Blob
    {
        private const float AttackRange = 54f;
        private const float AttackDelay = 2f;
        private const int Damage = 10;

        private readonly Vector2 _position;
        private float _attackTimer;

        /// <summary>
        /// Жива ли клякса. Если false, Game1 удалит ее из списка.
        /// </summary>
        public bool IsAlive { get; private set; } = true;

        /// <summary>
        /// Прямоугольник столкновения кляксы.
        /// </summary>
        public Rectangle Bounds => new Rectangle((int)_position.X - 17, (int)_position.Y - 15, 34, 30);

        /// <summary>
        /// Создает кляксу в мировой позиции.
        /// </summary>
        public Blob(Vector2 position)
        {
            _position = position;
        }

        /// <summary>
        /// Проверяет расстояние до игрока и наносит периодический урон, если игрок рядом.
        /// </summary>
        public void Update(GameTime gameTime, Player player)
        {
            if (!IsAlive)
                return;

            Vector2 blobCenter = new Vector2(Bounds.Center.X, Bounds.Center.Y);
            float distance = Vector2.Distance(blobCenter, player.Center);

            if (distance > AttackRange)
            {
                _attackTimer = 0f;
                return;
            }

            _attackTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (_attackTimer >= AttackDelay)
            {
                _attackTimer -= AttackDelay;
                player.TakeDamage(Damage);
            }
        }

        /// <summary>
        /// Убивает кляксу с первого попадания.
        /// </summary>
        public void Kill()
        {
            IsAlive = false;
        }

        /// <summary>
        /// Рисует кляксу.
        /// </summary>
        public void Draw(SpriteBatch spriteBatch, Texture2D texture)
        {
            spriteBatch.Draw(texture, _position - new Vector2(texture.Width, texture.Height) * 0.5f, Color.White);
        }
    }
}
