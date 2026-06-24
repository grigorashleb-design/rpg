using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace rpg
{
    /// <summary>
    /// Игрок: читает ввод, двигается, получает урон и рисует качественную idle/walk-анимацию.
    /// </summary>
    public class Player
    {
        private readonly Animation _idleAnimation;
        private readonly Animation _walkAnimation;
        private Animation _currentAnimation;
        private Vector2 _position;
        private bool _wasMoving;

        /// <summary>
        /// Позиция верхнего левого угла спрайта игрока в мире.
        /// </summary>
        public Vector2 Position => _position;

        /// <summary>
        /// Центр хитбокса игрока. Используется для стрельбы и проверки расстояния до врагов.
        /// </summary>
        public Vector2 Center => new Vector2(Bounds.Center.X, Bounds.Center.Y);

        /// <summary>
        /// Уменьшенный хитбокс внутри подрезанного кадра 64x64.
        /// Он стоит ближе к ногам персонажа, чтобы стены ощущались честнее.
        /// </summary>
        public Rectangle Bounds => new Rectangle((int)_position.X + 14, (int)_position.Y + 32, 34, 24);

        /// <summary>
        /// Здоровье игрока. В начале игры равно 100.
        /// </summary>
        public int Health { get; private set; } = 100;

        /// <summary>
        /// Скорость движения в пикселях в секунду.
        /// 180 хорошо ложится на фиксированные 60 FPS: примерно 3 пикселя за кадр.
        /// </summary>
        public float Speed { get; set; } = 180f;

        /// <summary>
        /// Масштаб отрисовки спрайта игрока.
        /// </summary>
        public float Scale { get; set; } = 1f;

        /// <summary>
        /// Создает игрока с отдельными анимациями стояния и ходьбы.
        /// </summary>
        public Player(Vector2 startPosition, Animation idleAnimation, Animation walkAnimation)
        {
            _position = startPosition;
            _idleAnimation = idleAnimation;
            _walkAnimation = walkAnimation;
            _currentAnimation = _idleAnimation;
        }

        /// <summary>
        /// Читает WASD, двигает игрока, переключает idle/walk и обновляет текущую анимацию.
        /// </summary>
        public void Update(GameTime gameTime, CaveMap caveMap)
        {
            Vector2 direction = ReadMovementDirection();
            bool isMoving = direction != Vector2.Zero;

            if (isMoving)
                direction.Normalize();

            if (isMoving != _wasMoving)
            {
                _currentAnimation = isMoving ? _walkAnimation : _idleAnimation;
                _currentAnimation.Restart();
                _wasMoving = isMoving;
            }

            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector2 velocity = direction * Speed * deltaTime;

            Move(new Vector2(velocity.X, 0f), caveMap);
            Move(new Vector2(0f, velocity.Y), caveMap);

            _currentAnimation.Update(gameTime);
        }

        /// <summary>
        /// Рисует текущую анимацию игрока.
        /// </summary>
        public void Draw(SpriteBatch spriteBatch)
        {
            _currentAnimation.Draw(spriteBatch, _position, Scale);
        }

        /// <summary>
        /// Уменьшает здоровье игрока, но не дает ему уйти ниже нуля.
        /// </summary>
        public void TakeDamage(int damage)
        {
            Health -= damage;

            if (Health < 0)
                Health = 0;
        }

        /// <summary>
        /// Собирает направление движения из клавиш WASD.
        /// </summary>
        private static Vector2 ReadMovementDirection()
        {
            KeyboardState keyboard = Keyboard.GetState();
            Vector2 direction = Vector2.Zero;

            if (keyboard.IsKeyDown(Keys.W))
                direction.Y -= 1;

            if (keyboard.IsKeyDown(Keys.S))
                direction.Y += 1;

            if (keyboard.IsKeyDown(Keys.A))
                direction.X -= 1;

            if (keyboard.IsKeyDown(Keys.D))
                direction.X += 1;

            return direction;
        }

        /// <summary>
        /// Двигает по одной оси и отменяет движение, если игрок вошел в стену.
        /// </summary>
        private void Move(Vector2 offset, CaveMap caveMap)
        {
            _position += offset;

            if (caveMap.IntersectsWall(Bounds))
                _position -= offset;
        }
    }
}
