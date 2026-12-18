using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TirGame
{
    // Базовый класс для любого объекта на экране (мишень, частица и т.д.)
    public abstract class GameObject
    {
        public float X { get; set; } // Координата X (левая граница)
        public float Y { get; set; } // Координата Y (верхняя граница)
        public int Width { get; set; } = 40; // Ширина объекта
        public int Height { get; set; } = 40; // Высота объекта
        public bool IsAlive { get; set; } = true; // Живой ли объект (если false - удаляется)

        // Прямоугольник, описывающий объект (нужен для проверки попадания мышкой)
        public Rectangle Bounds => new Rectangle((int)X, (int)Y, Width, Height);

        public abstract void Update(float deltaTime); // Обновление логики каждый кадр
        public abstract void Draw(Graphics g); // Отрисовка на экране
    }

    // Базовый класс для всех мишеней. Наследуется от GameObject.
    public abstract class Target : GameObject
    {
        public int Points { get; protected set; } // Сколько очков дает мишень
        public float Lifetime { get; set; } // Сколько секунд мишень висит на экране
        public Color FillColor { get; protected set; } // Цвет мишени
        public int FieldHeight { get; set; } = 600; // Высота поля (нужна, чтобы рисовать ножку до пола)

        public override void Update(float deltaTime)
        {
            // Уменьшаем время жизни. Если оно вышло - мишень "умирает"
            Lifetime -= deltaTime;
            if (Lifetime <= 0) IsAlive = false;
        }

        public override void Draw(Graphics g)
        {
            var rect = Bounds;

            // --- Рисуем ножку (стойку) мишени ---
            int legWidth = 6;
            int floorLevel = (int)(FieldHeight * 0.7); // Уровень пола (на 70% высоты экрана)
            // Длина ножки = от низа мишени до уровня пола. Math.Max защищает от отрицательной длины.
            int legHeight = Math.Max(10, floorLevel - (rect.Y + rect.Height) - 5); 

            var legRect = new Rectangle(rect.X + rect.Width / 2 - legWidth / 2, rect.Y + rect.Height, legWidth, legHeight);
            
            // Заливаем ножку серым и обводим черным
            using (var legBrush = new SolidBrush(Color.DarkGray))
                g.FillRectangle(legBrush, legRect);
            using (var pen = new Pen(Color.Black, 1))
                g.DrawRectangle(pen, legRect);

            // --- Рисуем саму мишень (круги) ---
            // Белый фон
            using (var brush = new SolidBrush(Color.White))
                g.FillEllipse(brush, rect);

            // Красные кольца
            using (var pen = new Pen(Color.Red, 3))
            {
                g.DrawEllipse(pen, rect); // Внешнее кольцо
                
                // Внутреннее кольцо (в 2 раза меньше)
                var inner = new Rectangle(rect.X + rect.Width / 4, rect.Y + rect.Height / 4, rect.Width / 2, rect.Height / 2);
                g.DrawEllipse(pen, inner);
                
                // Яблочко по центру (красная точка)
                var center = new Rectangle(rect.X + rect.Width / 2 - 4, rect.Y + rect.Height / 2 - 4, 8, 8);
                g.FillEllipse(new SolidBrush(Color.Red), center);
            }
        }
    }

    // Статичная мишень. Просто стоит на месте.
    public class StaticTarget : Target
    {
        public StaticTarget(float x, float y, float lifetime, int fieldHeight)
        {
            X = x; Y = y; Points = 1; Lifetime = lifetime; Width = 50; Height = 50;
            FieldHeight = fieldHeight;
        }
    }

    // Движущаяся мишень. Ездит влево-вправо.
    public class MovingTarget : Target
    {
        private readonly float _speed; // Скорость движения
        private int _direction = 1; // Направление (1 - вправо, -1 - влево)
        private readonly int _fieldWidth; // Ширина поля (чтобы знать, где отскакивать)

        public MovingTarget(float x, float y, float lifetime, float speed, int fieldWidth, int fieldHeight)
        {
            X = x; Y = y; Points = 2; Lifetime = lifetime; Width = 50; Height = 50;
            _speed = speed;
            _fieldWidth = fieldWidth;
            FieldHeight = fieldHeight;
            
            // Случайно выбираем, поедет она сначала вправо или влево
            _direction = (new Random()).Next(2) == 0 ? 1 : -1;
        }

        public override void Update(float deltaTime)
        {
            base.Update(deltaTime);
            
            // Двигаем мишень по горизонтали
            X += _speed * _direction * deltaTime;
            
            // Если доехали до левого края, едем вправо
            if (X <= 0) { X = 0; _direction = 1; }
            // Если доехали до правого края, едем влево
            if (X >= _fieldWidth - Width) { X = _fieldWidth - Width; _direction = -1; }
        }
    }

    // Бонусная мишень. Маленькая и дает больше очков.
    public class BonusTarget : Target
    {
        public BonusTarget(float x, float y, float lifetime, int fieldHeight)
        {
            X = x; Y = y; Width = 30; Height = 30; Points = 3; Lifetime = lifetime;
            FieldHeight = fieldHeight;
        }

        public override void Draw(Graphics g)
        {
            var rect = Bounds;

            // Ножка (золотая)
            int legWidth = 4;
            int floorLevel = (int)(FieldHeight * 0.7);
            int legHeight = Math.Max(10, floorLevel - (rect.Y + rect.Height) - 5);
            var legRect = new Rectangle(rect.X + rect.Width / 2 - legWidth / 2, rect.Y + rect.Height, legWidth, legHeight);

            using (var legBrush = new SolidBrush(Color.Goldenrod))
                g.FillRectangle(legBrush, legRect);

            // Сама мишень (голубая)
            using (var brush = new SolidBrush(Color.FromArgb(50, 200, 255)))
                g.FillEllipse(brush, rect);
                
            // Кольца (синие)
            using (var pen = new Pen(Color.DarkBlue, 3))
            {
                g.DrawEllipse(pen, rect);
                var inner = new Rectangle(rect.X + rect.Width / 4, rect.Y + rect.Height / 4, rect.Width / 2, rect.Height / 2);
                g.DrawEllipse(pen, inner);
                var center = new Rectangle(rect.X + rect.Width / 2 - 4, rect.Y + rect.Height / 2 - 4, 8, 8);
                g.FillEllipse(new SolidBrush(Color.DarkBlue), center);
            }
        }
    }

    // Частица для эффекта взрыва (разлетающиеся точки)
    public class Particle
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float VelX { get; set; } // Скорость по X
        public float VelY { get; set; } // Скорость по Y
        public float Lifetime { get; set; } = 0.5f; // Живет полсекунды
        public Color Color { get; set; }

        public void Update(float dt)
        {
            X += VelX * dt;
            Y += VelY * dt;
            Lifetime -= dt;
        }
    }

    // Перечисление уровней сложности
    public enum DifficultyLevel { Easy, Hard }

    // Класс, хранящий настройки сложности
    public class Difficulty
    {
        public DifficultyLevel Level { get; }
        public float SpawnInterval { get; } // Как часто появляются мишени
        public float TargetLifetime { get; } // Сколько живут мишени
        public float MovingSpeed { get; } // Скорость движущихся мишеней

        public Difficulty(DifficultyLevel level)
        {
            Level = level;
            if (level == DifficultyLevel.Easy)
            {
                SpawnInterval = 1.5f; TargetLifetime = 3.0f; MovingSpeed = 80f;
            }
            else
            {
                SpawnInterval = 1.0f; TargetLifetime = 2.0f; MovingSpeed = 120f;
            }
        }
    }

    // Главный класс игры. Управляет мишенями, очками и взрывами.
    public class Game
    {
        public List<Target> Targets { get; } = new List<Target>(); // Список всех мишеней на экране
        public List<Particle> Particles { get; } = new List<Particle>(); // Список всех взрывов
        public Difficulty Difficulty { get; set; }
        
        public int Score { get; private set; } // Текущий счет
        public int Misses { get; private set; } // Количество промахов
        public bool IsPaused { get; set; } // На паузе ли игра
        public bool IsGameOver => Misses >= MaxMisses; // Проиграли ли мы
        public const int MaxMisses = 5; // Максимальное число промахов

        private readonly Random _rnd = new Random();
        private float _spawnTimer; // Таймер до появления следующей мишени
        private int _fieldWidth, _fieldHeight;

        public Game(int fieldWidth, int fieldHeight, DifficultyLevel level)
        {
            _fieldWidth = fieldWidth; 
            _fieldHeight = fieldHeight; 
            Difficulty = new Difficulty(level);
        }

        public void Update(float deltaTime)
        {
            if (IsPaused || IsGameOver) return;

            // Проверяем, не пора ли заспавнить новую мишень
            _spawnTimer += deltaTime;
            if (_spawnTimer >= Difficulty.SpawnInterval)
            {
                _spawnTimer = 0; 
                SpawnTarget();
            }

            // Обновляем все мишени и удаляем мертвые
            for (int i = Targets.Count - 1; i >= 0; i--)
            {
                var t = Targets[i];
                t.Update(deltaTime);
                
                if (!t.IsAlive)
                {
                    // Если мишень улетела (кончилось время), это промах
                    if (t.Lifetime <= 0) Misses++;
                    Targets.RemoveAt(i);
                }
            }

            // Обновляем частицы взрывов
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                Particles[i].Update(deltaTime);
                if (Particles[i].Lifetime <= 0) Particles.RemoveAt(i);
            }
        }

        private void SpawnTarget()
        {
            int kind = _rnd.Next(3); // 0 - статичная, 1 - движущаяся, 2 - бонусная
            
            // Высота мишени (0.55 = чуть ниже середины экрана)
            float y = _fieldHeight * 0.55f; 

            // Три фиксированные позиции по горизонтали (левая, центральная, правая)
            float[] xPositions = { 
                _fieldWidth * 0.2f,   
                _fieldWidth * 0.5f,   
                _fieldWidth * 0.8f    
            };

            // Выбираем случайную позицию
            float x = xPositions[_rnd.Next(xPositions.Length)];
            
            // Центрируем мишень (так как X - это левый край, а не центр)
            x -= 25; 
            y -= 25;

            switch (kind)
            {
                case 0: 
                    Targets.Add(new StaticTarget(x, y, Difficulty.TargetLifetime, _fieldHeight)); 
                    break;
                case 1:
                    Targets.Add(new MovingTarget(x, y, Difficulty.TargetLifetime, Difficulty.MovingSpeed, _fieldWidth, _fieldHeight));
                    break;
                default: 
                    // Бонусная мишень всегда появляется по центру
                    Targets.Add(new BonusTarget(_fieldWidth * 0.5f - 15, y, Difficulty.TargetLifetime * 0.7f, _fieldHeight)); 
                    break;
            }
        }

        // Обработка выстрела (клика мышкой)
        public void Shoot(Point p)
        {
            if (IsPaused || IsGameOver) return;
            
            bool hit = false;
            for (int i = Targets.Count - 1; i >= 0; i--)
            {
                // Проверяем, попали ли мы в прямоугольник мишени
                if (Targets[i].Bounds.Contains(p))
                {
                    Score += Targets[i].Points;
                    
                    // Создаем взрыв в центре мишени
                    CreateExplosion(Targets[i].X + Targets[i].Width / 2, Targets[i].Y + Targets[i].Height / 2, Targets[i].FillColor);
                    
                    Targets.RemoveAt(i);
                    hit = true;
                    break;
                }
            }

            // Если не попали ни в одну мишень - это промах
            if (!hit) Misses++;
        }

        // Создает 10 частиц, разлетающихся в разные стороны
        private void CreateExplosion(float x, float y, Color color)
        {
            for (int i = 0; i < 10; i++)
            {
                float angle = (float)(_rnd.NextDouble() * Math.PI * 2); // Случайный угол
                float speed = (float)(_rnd.NextDouble() * 150 + 50); // Случайная скорость
                Particles.Add(new Particle { X = x, Y = y, VelX = (float)Math.Cos(angle) * speed, VelY = (float)Math.Sin(angle) * speed, Color = color });
            }
        }
    }
}