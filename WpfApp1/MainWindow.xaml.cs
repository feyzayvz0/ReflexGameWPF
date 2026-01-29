using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using XamlAnimatedGif; // Gif Kütüphanesi

namespace ReflexGameWPF
{
    public partial class MainWindow : Window
    {
        // Zamanlayıcılar
        DispatcherTimer gameLoopTimer = new DispatcherTimer();
        DispatcherTimer spawnTimer = new DispatcherTimer();
        DispatcherTimer countdownTimer = new DispatcherTimer();

        Random random = new Random();
        int score = 0;
        int level = 1;
        int lives = 5;
        int timeLeft = 30;
        int missedClicks = 0;
        string username = "";

      
        List<MovingObject> movingObjects = new List<MovingObject>();

        
        Rectangle player;
        bool isLevel5Active = false;

        public MainWindow()
        {
            InitializeComponent();
            LoadLeaderboard();

           
            SetBackground("city.gif");

            UsernameBox.Text = "Kullanıcı Adı";
            UsernameBox.Foreground = Brushes.Gray;
            

            gameLoopTimer.Interval = TimeSpan.FromMilliseconds(16);
            gameLoopTimer.Tick += GameLoop_Tick;
            spawnTimer.Tick += SpawnTimer_Tick;
            countdownTimer.Interval = TimeSpan.FromSeconds(1);
            countdownTimer.Tick += Countdown_Tick;
        }

        private void UsernameBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (UsernameBox.Text == "Kullanıcı Adı")
            {
                UsernameBox.Text = "";
                UsernameBox.Foreground = Brushes.Black;
            }
        }

        private void UsernameBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UsernameBox.Text))
            {
                UsernameBox.Text = "Kullanıcı Adı";
                UsernameBox.Foreground = Brushes.Gray;
            }
        }

        private void StartGame_Click(object sender, RoutedEventArgs e)
        {
            username = UsernameBox.Text;

            if (string.IsNullOrWhiteSpace(username) || username == "Kullanıcı Adı")
            {
                MessageBox.Show("Lütfen geçerli bir kullanıcı adı girin!");
                return;
            }

            LoginScreen.Visibility = Visibility.Collapsed;
            GameOverScreen.Visibility = Visibility.Collapsed;
            GameScreen.Visibility = Visibility.Visible;

            ResetGameVariables();
            StartLevel(1);
        }

        private void ResetGameVariables()
        {
            score = 0;
            lives = 5;
            missedClicks = 0;
            level = 1;
            UpdateUI();
        }

        private void StartLevel(int lvl)
        {
            level = lvl;
            timeLeft = 30;
            isLevel5Active = false;
            missedClicks = 0;

            GameCanvas.Children.Clear();
            movingObjects.Clear();
            UpdateUI();

            string bgImage = "city.gif";

            switch (level)
            {
                case 1: bgImage = "level1.png"; break;
                case 2: bgImage = "level2.png"; break;
                case 3: bgImage = "level3.png"; break;
                case 4: bgImage = "level4.png"; break;
                case 5: bgImage = "levell5.png"; break;
            }
            SetBackground(bgImage);

            SetArenaShape(level);

            countdownTimer.Start();
            gameLoopTimer.Start();

            int spawnMs = 500;
            if (level == 3) spawnMs = 800;
            if (level == 5) spawnMs = 1200;
            spawnTimer.Interval = TimeSpan.FromMilliseconds(spawnMs);

            if (level == 5) SetupLevel5();
            else spawnTimer.Start();
        }


        private void SetArenaShape(int currentLevel)
        {
            Geometry geom = null;
            double newSize = 600;

            if (currentLevel == 1)
            { // KARE
                ArenaGrid.Width = newSize; ArenaGrid.Height = newSize;
                geom = new RectangleGeometry(new Rect(0, 0, newSize, newSize));
            }
            else if (currentLevel == 2)
            { // YUVARLAK
                ArenaGrid.Width = newSize; ArenaGrid.Height = newSize;
                geom = new EllipseGeometry(new Rect(0, 0, newSize, newSize));
            }
            else if (currentLevel == 3)
            { // YILDIZ
                ArenaGrid.Width = newSize; ArenaGrid.Height = newSize;
                geom = Geometry.Parse("M 300,0 L 390,210 L 600,210 L 435,345 L 495,570 L 300,420 L 105,570 L 165,345 L 0,210 L 210,210 Z");
            }
            else if (currentLevel == 4)
            { // ELMAS
                ArenaGrid.Width = newSize; ArenaGrid.Height = newSize;
                geom = Geometry.Parse($"M {newSize / 2},0 L {newSize},{newSize / 2} L {newSize / 2},{newSize} L 0,{newSize / 2} Z");
            }
            else if (currentLevel == 5)
            { // DİKDÖRTGEN
                ArenaGrid.Width = 700; ArenaGrid.Height = 400;
                geom = new RectangleGeometry(new Rect(0, 0, 700, 400));
            }
            ArenaBorder.Data = geom;
            GameCanvas.Clip = geom;
        }

        private void SpawnTimer_Tick(object sender, EventArgs e)
        {
            if (level < 5) SpawnTarget();
            else SpawnEnemyForLevel5();
        }

        private void SpawnTarget()
        {
            double w = ArenaGrid.Width - 40;
            double h = ArenaGrid.Height - 40;
            Shape target = null;
            double size = 40;

            if (level == 1) target = new Rectangle() { Width = size, Height = size, Fill = GetRandomColor() };
            else if (level == 2) target = new Ellipse() { Width = size, Height = size, Fill = GetRandomColor() };
            else if (level == 3)
            {
                target = CreateStar(size);
                movingObjects.Add(new MovingObject { Element = target, DX = (random.NextDouble() < 0.5 ? -1 : 1) * 3, DY = (random.NextDouble() < 0.5 ? -1 : 1) * 3 });
            }
            else if (level == 4)
            {
                target = CreateDiamond(size);
                DoubleAnimation shrink = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(3));
                ScaleTransform scaleTrans = new ScaleTransform(1, 1, size / 2, size / 2);
                target.RenderTransform = scaleTrans;
                scaleTrans.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
                scaleTrans.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
            }

            if (target == null) target = new Ellipse() { Width = size, Height = size, Fill = Brushes.Red };

            Canvas.SetLeft(target, random.Next(0, (int)w));
            Canvas.SetTop(target, random.Next(0, (int)h));
            target.MouseLeftButtonDown += Target_Hit;
            GameCanvas.Children.Add(target);

            double life = 1.5;
            if (level == 3) life = 10;
            DispatcherTimer lifeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(life) };
            lifeTimer.Tick += (s, args) => {
                if (GameCanvas.Children.Contains(target))
                {
                    GameCanvas.Children.Remove(target);
                    if (level == 3) movingObjects.RemoveAll(x => x.Element == target);
                }
                lifeTimer.Stop();
            };
            lifeTimer.Start();
        }

        private void Target_Hit(object sender, MouseButtonEventArgs e)
        {
            if (level == 5) return;
            PlaySound("hit.mp3");
            score++;
            UpdateUI();
            var s = sender as Shape;
            GameCanvas.Children.Remove(s);
            if (level == 3) movingObjects.RemoveAll(x => x.Element == s);
            e.Handled = true;
        }

        private void GameCanvas_MissClick(object sender, MouseButtonEventArgs e)
        {
            if (level == 5) return;
            PlaySound("miss.mp3");
            missedClicks++;
            if (missedClicks >= 3)
            {
                lives--;
                missedClicks = 0;
                ShowMissWarning();
                if (lives <= 0) EndGame();
            }
            UpdateUI();
        }

        private void SetupLevel5()
        {
            isLevel5Active = true;
            GameCanvas.Children.Clear();
            movingObjects.Clear();
            spawnTimer.Start();

            player = new Rectangle { Width = 50, Height = 50 };
            try
            {
                var uri = new Uri("pack://application:,,,/Images/imlec.png");
                player.Fill = new ImageBrush(new System.Windows.Media.Imaging.BitmapImage(uri));
            }
            catch
            {
                player.Fill = Brushes.Lime; player.Stroke = Brushes.White; player.StrokeThickness = 3;
            }
            Canvas.SetLeft(player, ArenaGrid.Width / 2 - 25);
            Canvas.SetTop(player, ArenaGrid.Height / 2 - 25);
            GameCanvas.Children.Add(player);
            MessageBox.Show("SEVİYE 5 BAŞLIYOR!\nWASD tuşlarıyla kaçış!");
        }

        private void SpawnEnemyForLevel5()
        {
            Ellipse enemy = new Ellipse { Width = 20, Height = 20, Fill = Brushes.Red };
            Canvas.SetLeft(enemy, random.Next(0, (int)ArenaGrid.Width - 20));
            Canvas.SetTop(enemy, random.Next(0, (int)ArenaGrid.Height - 20));
            GameCanvas.Children.Add(enemy);
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += (s, args) => { if (GameCanvas.Children.Contains(enemy)) GameCanvas.Children.Remove(enemy); t.Stop(); };
            t.Start();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (!isLevel5Active || player == null) return;
            double x = Canvas.GetLeft(player); double y = Canvas.GetTop(player);
            double speed = 60;
            if (e.Key == Key.W) y -= speed; if (e.Key == Key.S) y += speed;
            if (e.Key == Key.A) x -= speed; if (e.Key == Key.D) x += speed;

            if (x < 0) x = 0; if (y < 0) y = 0;
            if (x > ArenaGrid.Width - player.Width) x = ArenaGrid.Width - player.Width;
            if (y > ArenaGrid.Height - player.Height) y = ArenaGrid.Height - player.Height;
            Canvas.SetLeft(player, x); Canvas.SetTop(player, y);
        }

        //YANSIMA ALGORİTMASI
        private void GameLoop_Tick(object sender, EventArgs e)
        {
            if (level == 3)
            {
                foreach (var obj in movingObjects)
                {
                    double x = Canvas.GetLeft(obj.Element); double y = Canvas.GetTop(obj.Element);
                    if (x <= 0 || x >= ArenaGrid.Width - 40) obj.DX *= -1;
                    if (y <= 0 || y >= ArenaGrid.Height - 40) obj.DY *= -1;
                    Canvas.SetLeft(obj.Element, x + obj.DX); Canvas.SetTop(obj.Element, y + obj.DY);
                }
            }
            if (level == 5 && player != null)
            {
                Rect r1 = new Rect(Canvas.GetLeft(player), Canvas.GetTop(player), 30, 30);
                List<UIElement> toRemove = new List<UIElement>();
                foreach (UIElement child in GameCanvas.Children)
                {
                    if (child == player) continue;
                    Rect r2 = new Rect(Canvas.GetLeft(child), Canvas.GetTop(child), 20, 20);
                    if (r1.IntersectsWith(r2)) { score++; toRemove.Add(child); }
                }
                foreach (var i in toRemove) GameCanvas.Children.Remove(i);
                UpdateUI();
            }
        }

        private void Countdown_Tick(object sender, EventArgs e)
        {
            timeLeft--;
            UpdateUI();
            if (timeLeft <= 0)
            {
                countdownTimer.Stop(); spawnTimer.Stop();
                if (level < 5)
                {
                    MessageBox.Show($"Tebrikler! Seviye {level} tamamlandı.");
                    StartLevel(level + 1);
                }
                else EndGame();
            }
        }

        private void EndGame()
        {
            gameLoopTimer.Stop(); spawnTimer.Stop(); countdownTimer.Stop();
            PlaySound("gameover.mp3");
            GameScreen.Visibility = Visibility.Collapsed;
            GameOverScreen.Visibility = Visibility.Visible;
            FinalScoreText.Text = $"{username}, Skor: {score}";
            SaveScore(username, score);

            SetBackground("over.gif");
        }

        private void ReturnMenu_Click(object sender, RoutedEventArgs e)
        {
            GameOverScreen.Visibility = Visibility.Collapsed;
            LoginScreen.Visibility = Visibility.Visible;
            LoadLeaderboard();
            SetBackground("city.gif");
        }

        private void SetBackground(string imageName)
        {
            try
            {
                var uri = new Uri($"pack://application:,,,/Images/{imageName}", UriKind.Absolute);
                AnimationBehavior.SetSourceUri(BackgroundImageControl, uri);
            }
            catch (Exception ex)
            {                System.Diagnostics.Debug.WriteLine("Resim hatası: " + ex.Message);
            }
        }

        // --- SES OYNATMA FONKSİYONU ---
        private void PlaySound(string soundName)
        {
            try
            {
               
                MediaPlayer player = new MediaPlayer();
                player.Open(new Uri($"Sounds/{soundName}", UriKind.Relative));
                player.Play();
            }
            catch
            {
            }
        }

        //LİDERLİK TABLOSU
        private void SaveScore(string user, int point)
        {
            string path = "leaderboard.txt";
            List<string> scores = new List<string>();
            if (File.Exists(path)) scores = File.ReadAllLines(path).ToList();
            scores.Add($"{user}:{point}");
            var sorted = scores.Select(line => {
                var parts = line.Split(':');
                return new { Name = parts[0], Score = int.Parse(parts[1]) };
            }).OrderByDescending(x => x.Score).Take(5).Select(x => $"{x.Name}:{x.Score}").ToList();
            File.WriteAllLines(path, sorted);
        }

        private void LoadLeaderboard()
        {
            LeaderboardList.Items.Clear();
            if (File.Exists("leaderboard.txt"))
            {
                var lines = File.ReadAllLines("leaderboard.txt");
                foreach (var l in lines) LeaderboardList.Items.Add(l.Replace(":", " - "));
            }
        }

        private void UpdateUI()
        {
            TxtScore.Text = "Skor: " + score; TxtLevel.Text = "Seviye: " + level; TxtTime.Text = "Süre: " + timeLeft;
            string h = ""; for (int i = 0; i < lives; i++) h += "❤️"; for (int i = lives; i < 5; i++) h += "💔";
            TxtLives.Text = "Can: " + h;
        }

        private void ShowMissWarning()
        {
            MissWarningText.Visibility = Visibility.Visible;
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            t.Tick += (s, args) => { MissWarningText.Visibility = Visibility.Collapsed; t.Stop(); };
            t.Start();
        }

        private Brush GetRandomColor() { return new SolidColorBrush(Color.FromRgb((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256))); }
        private Polygon CreateStar(double size)
        {
            Polygon p = new Polygon { Fill = Brushes.Gold, Stretch = Stretch.Fill, Width = size, Height = size };
            p.Points = new PointCollection() { new Point(50, 0), new Point(60, 35), new Point(100, 35), new Point(70, 60), new Point(80, 100), new Point(50, 75), new Point(20, 100), new Point(30, 60), new Point(0, 35), new Point(40, 35) };
            return p;
        }
        private Polygon CreateDiamond(double size)
        {
            Polygon p = new Polygon { Fill = Brushes.Cyan, Stretch = Stretch.Fill, Width = size, Height = size };
            p.Points = new PointCollection() { new Point(50, 0), new Point(100, 50), new Point(50, 100), new Point(0, 50) };
            return p;
        }

        class MovingObject { public Shape Element; public double DX, DY; }
    }
}