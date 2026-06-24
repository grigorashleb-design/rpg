using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace rpg
{
    /// <summary>
    /// Надежная покадровая анимация из одного спрайт-листа.
    /// Она не двигает персонажа, а только выбирает, какой кадр сейчас рисовать.
    /// </summary>
    public class Animation
    {
        private readonly Texture2D _texture;
        private readonly Rectangle[] _frames;
        private readonly float _secondsPerFrame;
        private int _currentFrame;
        private float _timer;

        /// <summary>
        /// Создает анимацию из текстуры, кадров и скорости проигрывания.
        /// </summary>
        public Animation(Texture2D texture, Rectangle[] frames, float secondsPerFrame)
        {
            if (texture == null)
                throw new System.ArgumentNullException(nameof(texture));

            if (frames == null)
                throw new System.ArgumentNullException(nameof(frames));

            if (frames.Length == 0)
                throw new System.ArgumentException("Animation must contain at least one frame.", nameof(frames));

            _texture = texture;
            _frames = frames;
            _secondsPerFrame = secondsPerFrame;
        }

        /// <summary>
        /// Обновляет таймер и переключает кадры.
        /// while нужен, чтобы анимация не ломалась при редких просадках FPS.
        /// </summary>
        public void Update(GameTime gameTime)
        {
            _timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            while (_timer >= _secondsPerFrame)
            {
                _timer -= _secondsPerFrame;
                _currentFrame = (_currentFrame + 1) % _frames.Length;
            }
        }

        /// <summary>
        /// Сбрасывает анимацию на первый кадр.
        /// Вызывается только при смене состояния, например idle -> walk.
        /// </summary>
        public void Restart()
        {
            _currentFrame = 0;
            _timer = 0f;
        }

        /// <summary>
        /// Рисует текущий кадр в целых пикселях, чтобы пиксель-арт не мылся.
        /// </summary>
        public void Draw(SpriteBatch spriteBatch, Vector2 position, float scale)
        {
            Vector2 pixelPosition = new Vector2((int)position.X, (int)position.Y);

            spriteBatch.Draw(
                _texture,
                pixelPosition,
                _frames[_currentFrame],
                Color.White,
                0f,
                Vector2.Zero,
                scale,
                SpriteEffects.None,
                0f
            );
        }
    }
}
