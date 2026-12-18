using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace TirGame
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm()); // Запускаем главное окно
        }
    }

    // Главное окно игры
    public class MainForm : Form
    {
        private Game _game; // Объект игры
        private Timer _timer; // Таймер для обновления (60 FPS)
        private DateTime _lastTick; // Время последнего кадра (для deltaTime)

        // Элементы интерфейса
        private Label _lblScore, _lblMisses;
        private Button _btnStart, _btnPause, _btnRecords;
        private ComboBox _cmbDifficulty;
        private PictureBox _gameField;

        private Point _mousePos = new Point(-100, -100); // Позиция мыши для прицела
        private float _flashTimer = 0f; // Таймер вспышки выстрела

        public MainForm()
        {
            Text = "Тир | Аркада";
            ClientSize = new Size(900, 650);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(30, 30, 40);

            // --- Верхняя панель (меню) ---
            Panel topPanel = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Color.FromArgb(40, 40, 55) };
            
            _lblScore = new Label { Text = "СЧЁТ: 0", ForeColor = Color.White, Location = new Point(20, 18), AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold) };
            _lblMisses = new Label { Text = "ПРОМАХИ: 0/5", ForeColor = Color.LightCoral, Location = new Point(150, 18), AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold) };

            _btnStart = CreateStyledButton("СТАРТ", new Point(350, 12), Color.MediumSeaGreen);
            _btnStart.Click += BtnStart_Click;

            _btnPause = CreateStyledButton("ПАУЗА", new Point(480, 12), Color.Goldenrod);
            _btnPause.Enabled = false; // Нельзя нажать паузу до старта
            _btnPause.Click += (s, e) => { if (_game != null) _game.IsPaused = !_game.IsPaused; };

            _btnRecords = CreateStyledButton("РЕКОРДЫ", new Point(610, 12), Color.CornflowerBlue);
            _btnRecords.Click += BtnRecords_Click;

            _cmbDifficulty = new ComboBox { Location = new Point(740, 15), Width = 120, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11), FlatStyle = FlatStyle.Flat };
            _cmbDifficulty.Items.AddRange(new object[] { "Легко", "Сложно" });
            _cmbDifficulty.SelectedIndex = 0;

            topPanel.Controls.AddRange(new Control[] { _lblScore, _lblMisses, _btnStart, _btnPause, _btnRecords, _cmbDifficulty });

            // --- Игровое поле ---
            _gameField = new PictureBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(20, 20, 25) };
            _gameField.Paint += GameField_Paint;
            _gameField.MouseClick += GameField_MouseClick;
            // Обновляем прицел, когда двигаем мышью
            _gameField.MouseMove += (s, e) => { _mousePos = e.Location; _gameField.Invalidate(); };
            // Убираем прицел, когда мышь уходит за пределы поля
            _gameField.MouseLeave += (s, e) => { _mousePos = new Point(-100, -100); _gameField.Invalidate(); };

            Controls.Add(_gameField);
            Controls.Add(topPanel);

            // --- Таймер игры (16 мс ≈ 60 кадров в секунду) ---
            _timer = new Timer { Interval = 16 };
            _timer.Tick += Timer_Tick;
            _lastTick = DateTime.Now;
        }

        // Вспомогательный метод для создания красивых кнопок
        private Button CreateStyledButton(string text, Point location, Color backColor)
        {
            return new Button
            {
                Text = text, Location = location, Size = new Size(120, 35),
                FlatStyle = FlatStyle.Flat, BackColor = backColor, ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand
            };
        }

        // Нажатие на кнопку "СТАРТ"
        private void BtnStart_Click(object sender, EventArgs e)
        {
            // Определяем сложность по выбранному пункту в ComboBox
            var level = _cmbDifficulty.SelectedIndex == 0 ? DifficultyLevel.Easy : DifficultyLevel.Hard;
            
            // Создаем новую игру
            _game = new Game(_gameField.Width, _gameField.Height, level);

            // Блокируем кнопку старта, включаем паузу, блокируем выбор сложности
            _btnStart.Enabled = false;
            _btnPause.Enabled = true;
            _cmbDifficulty.Enabled = false;

            _lastTick = DateTime.Now;
            _timer.Start(); // Запускаем игровой цикл
        }

        // Игровой цикл (вызывается каждые 16 мс)
        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_game == null) return;
            
            // Считаем время, прошедшее с прошлого кадра (deltaTime)
            var now = DateTime.Now;
            float dt = (float)(now - _lastTick).TotalSeconds;
            _lastTick = now;

            // Уменьшаем таймер вспышки
            if (_flashTimer > 0) _flashTimer -= dt;

            // Обновляем игру (если не проиграли)
            if (!_game.IsGameOver)
            {
                _game.Update(dt);
                _lblScore.Text = $"СЧЁТ: {_game.Score}";
                _lblMisses.Text = $"ПРОМАХИ: {_game.Misses}/{Game.MaxMisses}";
            }
            
            _gameField.Invalidate(); // Перерисовываем поле

            // Если игра окончена
            if (_game.IsGameOver)
            {
                _timer.Stop(); // Останавливаем таймер
                
                // Включаем кнопки обратно
                _btnStart.Enabled = true;
                _btnPause.Enabled = false;
                _cmbDifficulty.Enabled = true;

                // Пауза 1.5 секунды, чтобы игрок увидел "GAME OVER"
                System.Threading.Thread.Sleep(1500);

                // Создаем окошко для ввода имени
                Form prompt = new Form() { Width = 400, Height = 160, Text = "Игра окончена", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
                Label textLabel = new Label() { Left = 20, Top = 20, Text = "Отличный результат! Введите ваше имя:", AutoSize = true };
                TextBox textBox = new TextBox() { Left = 20, Top = 50, Width = 340, Font = new Font("Segoe UI", 12) };
                Button confirmation = new Button() { Text = "Сохранить", Left = 260, Width = 100, Top = 85, DialogResult = DialogResult.OK, BackColor = Color.MediumSeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                
                prompt.Controls.Add(textBox);
                prompt.Controls.Add(confirmation);
                prompt.Controls.Add(textLabel);
                prompt.AcceptButton = confirmation; // Нажатие Enter = нажатие на кнопку

                // Если нажали ОК и ввели имя, сохраняем рекорд
                if (prompt.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(textBox.Text))
                {
                    ScoreTable.Add(textBox.Text, _game.Score);
                }
                
                _game = null; // Сбрасываем игру
                _gameField.Invalidate();
            }
        }

        // Отрисовка всего игрового поля
        private void GameField_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias; // Включаем сглаживание

            // --- 1. Рисуем фон (стена и пол) ---
            int wallHeight = (int)(_gameField.Height * 0.7);
            
            // Стена (верхняя часть)
            using (var wallBrush = new LinearGradientBrush(new Rectangle(0, 0, _gameField.Width, wallHeight), Color.FromArgb(80, 70, 60), Color.FromArgb(50, 45, 40), 90f))
            {
                g.FillRectangle(wallBrush, 0, 0, _gameField.Width, wallHeight);
            }

            // Пол (нижняя часть)
            using (var floorBrush = new LinearGradientBrush(new Rectangle(0, wallHeight, _gameField.Width, _gameField.Height - wallHeight), Color.FromArgb(60, 40, 20), Color.FromArgb(30, 20, 10), 90f))
            {
                g.FillRectangle(floorBrush, 0, wallHeight, _gameField.Width, _gameField.Height - wallHeight);
            }

            // Линия стыка стены и пола
            using (var pen = new Pen(Color.FromArgb(20, 15, 10), 4))
            {
                g.DrawLine(pen, 0, wallHeight, _gameField.Width, wallHeight);
            }

            // --- 2. Рисуем мишени и взрывы ---
            if (_game != null)
            {
                foreach (var target in _game.Targets) 
                {
                    // Тень под мишенью
                    using (var shadowBrush = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                        g.FillEllipse(shadowBrush, target.X + 3, target.Y + 5, target.Width, target.Height);
                    
                    target.Draw(g);
                }

                // Частицы взрыва
                foreach (var p in _game.Particles)
                {
                    int alpha = Math.Min(255, (int)(p.Lifetime * 2 * 255)); // Прозрачность зависит от времени жизни
                    using (var pBrush = new SolidBrush(Color.FromArgb(alpha, p.Color)))
                    {
                        g.FillEllipse(pBrush, p.X, p.Y, 6, 6);
                    }
                }

                // Экран паузы
                if (_game.IsPaused)
                {
                    using (var brush = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
                        g.FillRectangle(brush, _gameField.ClientRectangle);
                        
                    TextRenderer.DrawText(g, "ПАУЗА", new Font("Segoe UI", 48, FontStyle.Bold), _gameField.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }

            // --- 3. Рисуем прицел и вспышку ---
            if (_game != null && !_game.IsGameOver && _mousePos.X > 0 && _mousePos.Y > 0)
            {
                using (var pen = new Pen(Color.Red, 2))
                {
                    // Горизонтальная линия
                    g.DrawLine(pen, _mousePos.X - 15, _mousePos.Y, _mousePos.X + 15, _mousePos.Y);
                    // Вертикальная линия
                    g.DrawLine(pen, _mousePos.X, _mousePos.Y - 15, _mousePos.X, _mousePos.Y + 15);
                }
            }

            // Вспышка от выстрела
            if (_flashTimer > 0)
            {
                using (var brush = new SolidBrush(Color.FromArgb((int)(_flashTimer * 255), Color.Yellow)))
                {
                    g.FillEllipse(brush, _mousePos.X - 20, _mousePos.Y - 20, 40, 40);
                }
            }

            // --- 4. Экран Game Over ---
            if (_game != null && _game.IsGameOver)
            {
                // Красная заливка
                using (var brush = new SolidBrush(Color.FromArgb(180, 200, 0, 0)))
                {
                    g.FillRectangle(brush, _gameField.ClientRectangle);
                }

                // Текст
                TextRenderer.DrawText(g, "GAME OVER", new Font("Segoe UI", 56, FontStyle.Bold), _gameField.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, "Ваш счёт: " + _game.Score, new Font("Segoe UI", 24, FontStyle.Regular), _gameField.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);
            }
        }

        // Клик по игровому полю (выстрел)
        private void GameField_MouseClick(object sender, MouseEventArgs e)
        {
            if (_game != null && !_game.IsPaused && !_game.IsGameOver)
            {
                _flashTimer = 0.1f; // Включаем вспышку на 0.1 секунды
                _game.Shoot(e.Location);
                _gameField.Invalidate();
            }
        }

        // Клик по кнопке "РЕКОРДЫ"
        private void BtnRecords_Click(object sender, EventArgs e)
        {
            var records = ScoreTable.Load();
            if (records.Count == 0)
            {
                MessageBox.Show("Рекордов пока нет. Сыграйте первую игру!", "Таблица рекордов", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Формируем текстовый список рекордов
            string result = "ТОП-10 ИГРОКОВ\n\n";
            for (int i = 0; i < records.Count; i++)
                result += $"{i + 1}. {records[i].PlayerName} — {records[i].Score} очков\n";
            
            MessageBox.Show(result, "Таблица рекордов", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}