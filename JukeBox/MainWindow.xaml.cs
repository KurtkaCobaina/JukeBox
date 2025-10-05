using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace JukeBox
{
    public partial class MainWindow : Window
    {
        private string selectedTrackPath = null;
        private bool isPlaying = false;
        private Storyboard vinylAnimation;
        private DispatcherTimer progressTimer;
        private bool isUserDraggingSlider = false;
        private bool billInserted = false;

        public MainWindow()
        {
            InitializeComponent();
            InitializeAnimations();

            progressTimer = new DispatcherTimer();
            progressTimer.Interval = TimeSpan.FromSeconds(0.5);
            progressTimer.Tick += ProgressTimer_Tick;

            mediaPlayer.MediaEnded += MediaPlayer_MediaEnded;
        }

        private void InitializeAnimations()
        {
            // Инициализация начального состояния
            Bill.Opacity = 0;
            BillAcceptIndicator.Opacity = 0;
            BillInsertEffect.Opacity = 0;
        }

        private void MediaPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            if (mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                double duration = mediaPlayer.NaturalDuration.TimeSpan.TotalSeconds;
                ProgressSlider.Maximum = duration;
            }
        }

        private void ProgressTimer_Tick(object sender, EventArgs e)
        {
            if (!isUserDraggingSlider && isPlaying)
            {
                double currentTime = mediaPlayer.Position.TotalSeconds;
                ProgressSlider.Value = currentTime;
                UpdateTimeDisplay();
            }
        }

        private void UpdateTimeDisplay()
        {
            TimeSpan current = mediaPlayer.Position;
            TimeSpan total = mediaPlayer.NaturalDuration.HasTimeSpan ? mediaPlayer.NaturalDuration.TimeSpan : TimeSpan.Zero;

            TimeDisplay.Text = $"{current:mm\\:ss} / {total:mm\\:ss}";
        }

        private void ProgressSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
        {
            isUserDraggingSlider = true;
        }

        private void ProgressSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
        {
            isUserDraggingSlider = false;
            if (mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                mediaPlayer.Position = TimeSpan.FromSeconds(ProgressSlider.Value);
            }
        }

        private void SelectTrack_Click(object sender, RoutedEventArgs e)
        {
            if (!billInserted)
            {
                TrackDisplay.Text = "Вставьте купюру для выбора трека!";
                return;
            }

            if (isPlaying)
            {
                // Если трек уже играет, вставьте купюру еще раз для смены
                TrackDisplay.Text = "Вставьте купюру для смены трека!";
                return;
            }

            Button button = sender as Button;
            if (button == null) return;

            int trackNumber;
            if (!int.TryParse(button.Content.ToString(), out trackNumber)) return;

            // Применяем смещение -1 (трек 1 соответствует файлу 02, трек 2 - файлу 03 и т.д.)
            int fileNumber = trackNumber + 1;

            // Анимация вставки купюры при выборе трека
            AnimateBillInsert(() =>
            {
                string musicFolder = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "..", "..", "Music"
                );
                musicFolder = System.IO.Path.GetFullPath(musicFolder);

                string fileName = $"{fileNumber:D2} - *.mp3";
                string[] files = System.IO.Directory.GetFiles(musicFolder, fileName);

                if (files.Length > 0)
                {
                    selectedTrackPath = files[0];
                    string trackName = System.IO.Path.GetFileNameWithoutExtension(selectedTrackPath);
                    TrackDisplay.Text = $"Выбран: {trackName}";

                    // Автоматическое воспроизведение после выбора трека
                    PlaySelectedTrack();
                }
                else
                {
                    TrackDisplay.Text = $"Трек {trackNumber} не найден! (Искали файл: {fileName})";
                    selectedTrackPath = null;
                }
            });
        }

        private void AnimateBillInsert(Action onCompleted = null)
        {
            var sb = new Storyboard();

            // Сброс состояния купюры
            Bill.Opacity = 0.9;
            Bill.Width = 30;
            Bill.Height = 15;
            Canvas.SetLeft(Bill, 40);

            // Анимация движения купюры к слоту
            var moveAnim = new DoubleAnimation
            {
                From = 40,
                To = 150,
                Duration = TimeSpan.FromSeconds(1.2),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            // Эффект "заглатывания" купюры
            var widthAnim = new DoubleAnimation
            {
                From = 30,
                To = 20,
                Duration = TimeSpan.FromSeconds(0.3),
                BeginTime = TimeSpan.FromSeconds(1.2),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            var heightAnim = new DoubleAnimation
            {
                From = 15,
                To = 8,
                Duration = TimeSpan.FromSeconds(0.3),
                BeginTime = TimeSpan.FromSeconds(1.2),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            // Исчезновение купюры
            var opacityAnim = new DoubleAnimation
            {
                From = 0.9,
                To = 0,
                Duration = TimeSpan.FromSeconds(0.2),
                BeginTime = TimeSpan.FromSeconds(1.5),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            // Эффект свечения слота
            var slotGlowAnim = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.3),
                BeginTime = TimeSpan.FromSeconds(1.4),
                AutoReverse = true
            };

            // Индикатор принятия купюры
            var indicatorAnim = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.5),
                BeginTime = TimeSpan.FromSeconds(1.6),
                AutoReverse = true
            };

            Storyboard.SetTarget(moveAnim, Bill);
            Storyboard.SetTargetProperty(moveAnim, new PropertyPath("(Canvas.Left)"));

            Storyboard.SetTarget(widthAnim, Bill);
            Storyboard.SetTargetProperty(widthAnim, new PropertyPath("Width"));

            Storyboard.SetTarget(heightAnim, Bill);
            Storyboard.SetTargetProperty(heightAnim, new PropertyPath("Height"));

            Storyboard.SetTarget(opacityAnim, Bill);
            Storyboard.SetTargetProperty(opacityAnim, new PropertyPath("Opacity"));

            Storyboard.SetTarget(slotGlowAnim, BillInsertEffect);
            Storyboard.SetTargetProperty(slotGlowAnim, new PropertyPath("Opacity"));

            Storyboard.SetTarget(indicatorAnim, BillAcceptIndicator);
            Storyboard.SetTargetProperty(indicatorAnim, new PropertyPath("Opacity"));

            sb.Children.Add(moveAnim);
            sb.Children.Add(widthAnim);
            sb.Children.Add(heightAnim);
            sb.Children.Add(opacityAnim);
            sb.Children.Add(slotGlowAnim);
            sb.Children.Add(indicatorAnim);

            if (onCompleted != null)
            {
                sb.Completed += (s, e) =>
                {
                    billInserted = true;
                    onCompleted();
                };
            }

            sb.Begin();
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            // Если трек играет и купюра не возвращена - ставим на паузу
            if (isPlaying && billInserted)
            {
                PauseTrack();
            }
            // Если трек не играет, но купюра вставлена и трек выбран - запускаем воспроизведение
            else if (!isPlaying && billInserted && !string.IsNullOrEmpty(selectedTrackPath))
            {
                PlaySelectedTrack();
            }
            else if (!billInserted)
            {
                TrackDisplay.Text = "Вставьте купюру для воспроизведения!";
            }
            else if (string.IsNullOrEmpty(selectedTrackPath))
            {
                TrackDisplay.Text = "Сначала выберите трек!";
            }
        }

        private void PauseTrack()
        {
            if (isPlaying)
            {
                mediaPlayer.Pause();
                if (vinylAnimation != null)
                {
                    vinylAnimation.Pause();
                }
                isPlaying = false;
                progressTimer.Stop();
                TrackDisplay.Text = "Пауза";
            }
        }

        private void PlaySelectedTrack()
        {
            if (isPlaying)
            {
                // Остановка текущего трека
                mediaPlayer.Stop();
                if (vinylAnimation != null)
                {
                    vinylAnimation.Stop();
                }
                isPlaying = false;
            }

            try
            {
                // Если медиа уже загружено, просто продолжаем воспроизведение
                if (mediaPlayer.Source == null || mediaPlayer.Source.ToString() != selectedTrackPath)
                {
                    mediaPlayer.Source = new Uri(selectedTrackPath);
                }

                mediaPlayer.Play();

                isPlaying = true;
                progressTimer.Start();

                // Запускаем или возобновляем анимацию винила
                if (vinylAnimation != null)
                {
                    vinylAnimation.Resume();
                }
                else
                {
                    StartVinylAnimation();
                }

                string trackName = System.IO.Path.GetFileNameWithoutExtension(selectedTrackPath);
                TrackDisplay.Text = $"Играет: {trackName}";
            }
            catch (Exception ex)
            {
                TrackDisplay.Text = "Ошибка воспроизведения!";
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void StartVinylAnimation()
        {
            vinylAnimation = new Storyboard();

            var rotationAnim = new DoubleAnimation
            {
                From = 0,
                To = 360,
                Duration = TimeSpan.FromSeconds(2),
                RepeatBehavior = RepeatBehavior.Forever
            };

            Storyboard.SetTarget(rotationAnim, VinylTransform);
            Storyboard.SetTargetProperty(rotationAnim, new PropertyPath(RotateTransform.AngleProperty));

            var highlightRotationAnim = new DoubleAnimation
            {
                From = 0,
                To = 360,
                Duration = TimeSpan.FromSeconds(2),
                RepeatBehavior = RepeatBehavior.Forever
            };

            Storyboard.SetTarget(highlightRotationAnim, HighlightTransform);
            Storyboard.SetTargetProperty(highlightRotationAnim, new PropertyPath(RotateTransform.AngleProperty));

            vinylAnimation.Children.Add(rotationAnim);
            vinylAnimation.Children.Add(highlightRotationAnim);

            vinylAnimation.Begin();
        }

        private void MediaPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            StopPlayback();
            TrackDisplay.Text = "Трек закончен. Вставьте купюру для нового выбора.";
        }

        private void StopPlayback()
        {
            if (vinylAnimation != null)
            {
                vinylAnimation.Stop();
            }

            progressTimer.Stop();
            isPlaying = false;
            billInserted = false;
        }

        private void ReturnBill_Click(object sender, RoutedEventArgs e)
        {
            if (isPlaying)
            {
                mediaPlayer.Stop();
            }

            StopPlayback();
            TrackDisplay.Text = "Купюра возвращена.";
            selectedTrackPath = null;

            AnimateBillReturn();
        }

        private void AnimateBillReturn()
        {
            var sb = new Storyboard();

            // Появление купюры из слота
            var appearAnim = new DoubleAnimation
            {
                From = 0,
                To = 0.9,
                Duration = TimeSpan.FromSeconds(0.2),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            // Увеличение до нормального размера
            var widthAnim = new DoubleAnimation
            {
                From = 20,
                To = 30,
                Duration = TimeSpan.FromSeconds(0.3),
                BeginTime = TimeSpan.FromSeconds(0.2),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            var heightAnim = new DoubleAnimation
            {
                From = 8,
                To = 15,
                Duration = TimeSpan.FromSeconds(0.3),
                BeginTime = TimeSpan.FromSeconds(0.2),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            // Движение обратно
            var moveAnim = new DoubleAnimation
            {
                From = 150,
                To = 40,
                Duration = TimeSpan.FromSeconds(1.2),
                BeginTime = TimeSpan.FromSeconds(0.5),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            // Финальное исчезновение
            var finalOpacityAnim = new DoubleAnimation
            {
                From = 0.9,
                To = 0,
                Duration = TimeSpan.FromSeconds(0.3),
                BeginTime = TimeSpan.FromSeconds(1.7),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            Storyboard.SetTarget(appearAnim, Bill);
            Storyboard.SetTargetProperty(appearAnim, new PropertyPath("Opacity"));

            Storyboard.SetTarget(widthAnim, Bill);
            Storyboard.SetTargetProperty(widthAnim, new PropertyPath("Width"));

            Storyboard.SetTarget(heightAnim, Bill);
            Storyboard.SetTargetProperty(heightAnim, new PropertyPath("Height"));

            Storyboard.SetTarget(moveAnim, Bill);
            Storyboard.SetTargetProperty(moveAnim, new PropertyPath("(Canvas.Left)"));

            Storyboard.SetTarget(finalOpacityAnim, Bill);
            Storyboard.SetTargetProperty(finalOpacityAnim, new PropertyPath("Opacity"));

            sb.Children.Add(appearAnim);
            sb.Children.Add(widthAnim);
            sb.Children.Add(heightAnim);
            sb.Children.Add(moveAnim);
            sb.Children.Add(finalOpacityAnim);

            sb.Begin();
        }

        private void InsertBill_Click(object sender, RoutedEventArgs e)
        {
            if (!billInserted && !isPlaying)
            {
                AnimateBillInsert(() =>
                {
                    billInserted = true;
                    TrackDisplay.Text = "Купюра принята! Выберите трек.";
                });
            }
            else if (isPlaying)
            {
                // Если трек играет, вставка купюры останавливает его и позволяет выбрать новый
                mediaPlayer.Stop();
                if (vinylAnimation != null)
                {
                    vinylAnimation.Stop();
                }
                isPlaying = false;
                progressTimer.Stop();

                AnimateBillInsert(() =>
                {
                    billInserted = true;
                    TrackDisplay.Text = "Купюра принята! Выберите новый трек.";
                });
            }
            else
            {
                TrackDisplay.Text = "Купюра уже вставлена!";
            }
        }
    }
}