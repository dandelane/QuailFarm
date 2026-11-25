using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using QuailFarm.Models;
using QuailFarm.Services;

namespace QuailFarm
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _simulationTimer;
        private DateTime _virtualDateTime = new DateTime(2026, 1, 1, 6, 0, 0);
        private bool _isRunning = false;
        private double _speedMultiplier = 1.0;
        private DateTime _lastRealTime = DateTime.Now;

        private int _femaleCount = 400;
        private int _maleCount = 100;
        private int _flockAgeDays = 60;
        private int _trayCapacity = 200;
        private int _currentTrayEggs = 0;
        private int _spoiledEggsCount = 0;

        private double _feedStockKg = 280.0;
        private double _waterStockL = 450.0;
        private int _feedingsRemainingToday = 3;
        private int _lastFedHour = -1;

        private readonly List<double> _dailyEggsHistory = new List<double> { 0.0 };
        private double _todayEggsLaidAccumulator = 0.0;
        private int _currentDayIndex = 1;

        private readonly Dictionary<int, (double avgTemp, double daylightHours, double cloudCover)> _grodnoClimate = new()
        {
            { 1, (-3.5, 8.0, 85.0) },
            { 2, (-2.5, 9.5, 80.0) },
            { 3, (1.8, 11.8, 75.0) },
            { 4, (8.5, 14.0, 65.0) },
            { 5, (14.2, 16.0, 60.0) },
            { 6, (17.5, 17.0, 55.0) },
            { 7, (19.8, 16.5, 55.0) },
            { 8, (18.9, 14.8, 60.0) },
            { 9, (13.7, 12.8, 65.0) },
            { 10, (8.0, 10.5, 75.0) },
            { 11, (2.8, 8.8, 85.0) },
            { 12, (-1.5, 7.8, 90.0) }
        };

        private bool _isDarkTheme = true;
        private bool _isWindowLoaded = false;

        public MainWindow()
        {
            InitializeComponent();
            _isWindowLoaded = true;

            ApplyThemeColors();
            DrawFlockPie();
            RedrawCandleChart();

            AddLog("СИСТЕМА", "Автоматизированная система мониторинга перепелиной фермы инициализирована.");
            AddLog("РЕЖИМ", "Симуляция на паузе. Введите начальные данные и нажмите «Старт».");

            _simulationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _simulationTimer.Tick += SimulationTimer_Tick;
            _simulationTimer.Start();
        }

        private void SimulationTimer_Tick(object? sender, EventArgs e)
        {
            DateTime nowReal = DateTime.Now;
            double dtRealSeconds = (nowReal - _lastRealTime).TotalSeconds;
            _lastRealTime = nowReal;

            if (!_isRunning)
                return;

            double virtualSecondsToAdd = dtRealSeconds * 3600.0 * _speedMultiplier;
            int oldDay = _virtualDateTime.Day;
            _virtualDateTime = _virtualDateTime.AddSeconds(virtualSecondsToAdd);

            if (_virtualDateTime.Day != oldDay)
                OnNewDayStarted();

            UpdateSimulationLogic(virtualSecondsToAdd / 3600.0);
            UpdateUserInterface();
        }

        private void UpdateSimulationLogic(double virtualHoursPassed)
        {
            int month = _virtualDateTime.Month;
            var climate = _grodnoClimate[month];

            double hour = _virtualDateTime.Hour + _virtualDateTime.Minute / 60.0;

            double sunAltitude = Math.Sin(Math.PI * (hour - 5.0) / 14.0);
            if (sunAltitude < 0) sunAltitude = 0;

            double maxOutdoorLux = 45000.0 * (1.0 - climate.cloudCover / 100.0 * 0.7);
            double outdoorLux = maxOutdoorLux * sunAltitude;
            double naturalIndoorLux = outdoorLux * 0.12;

            double targetLux = (hour >= 6.0 && hour < 23.0) ? 30.0 : 0.0;
            double neededArtificial = Math.Max(0.0, targetLux - naturalIndoorLux);
            double dimmerPercent = Math.Clamp((neededArtificial / 30.0) * 100.0, 0.0, 100.0);
            double totalIndoorLux = naturalIndoorLux + (30.0 * (dimmerPercent / 100.0));

            TxtOutdoorTemp.Text = climate.avgTemp.ToString("F1", CultureInfo.InvariantCulture);
            TxtMeteoMonth.Text = _virtualDateTime.ToString("MMMM", new CultureInfo("ru-RU"));
            TxtCloudiness.Text = $"Облачность: {climate.cloudCover:F0}%";
            TxtPrecipitation.Text = climate.avgTemp < 0 ? "Снег, легкий мороз" : "Без осадков, облачно";
            TxtNaturalLux.Text = $"{naturalIndoorLux:F1} Лк в окнах";
            TxtOutdoorLux.Text = $"{outdoorLux:F0} Лк";
            TxtTotalLux.Text = totalIndoorLux.ToString("F1", CultureInfo.InvariantCulture);
            TxtDimmerPercent.Text = $" (ШИМ {dimmerPercent:F0}%)";
            PbDimmer.Value = dimmerPercent;
            TxtLampSupply.Text = $"+ {(30.0 * (dimmerPercent / 100.0)):F1} Лк";

            double hourlyFactor = (hour >= 13.0 && hour <= 21.0) ? 1.8 : 0.3;
            double eggsPerHour = (_femaleCount * 0.80 / 24.0) * hourlyFactor;
            double newEggs = eggsPerHour * virtualHoursPassed;
            _todayEggsLaidAccumulator += newEggs;

            if (_todayEggsLaidAccumulator >= 1.0)
            {
                int wholeEggs = (int)Math.Floor(_todayEggsLaidAccumulator);
                _todayEggsLaidAccumulator -= wholeEggs;

                if (_currentTrayEggs + wholeEggs <= _trayCapacity)
                {
                    _currentTrayEggs += wholeEggs;
                }
                else
                {
                    int fit = Math.Max(0, _trayCapacity - _currentTrayEggs);
                    int lost = wholeEggs - fit;
                    _currentTrayEggs = _trayCapacity;
                    _spoiledEggsCount += lost;
                    AddLog("ВНИМАНИЕ", $"Лоток переполнен! Потеряно {lost} шт. яиц. Нажмите «Очистить лоток».");
                }

                if (_dailyEggsHistory.Count > 0)
                {
                    _dailyEggsHistory[_dailyEggsHistory.Count - 1] += wholeEggs;
                    RedrawCandleChart();
                }
            }

            int currentHourInt = (int)hour;
            if ((currentHourInt == 7 || currentHourInt == 13 || currentHourInt == 19) && _lastFedHour != currentHourInt)
            {
                _lastFedHour = currentHourInt;
                PerformFeeding();
            }

            double waterPerHour = (500 * 0.050 / 24.0) * virtualHoursPassed;
            _waterStockL = Math.Max(0.0, _waterStockL - waterPerHour);
        }

        private void UpdateUserInterface()
        {
            TxtDate.Text = _virtualDateTime.ToString("dd MMMM yyyy", new CultureInfo("ru-RU"));
            TxtTime.Text = _virtualDateTime.ToString("HH:mm");
            TxtAgeInDays.Text = _currentDayIndex.ToString();

            TxtCurrentEggs.Text = _currentTrayEggs.ToString();
            TxtSpoiledEggs.Text = $"(Потеряно: {_spoiledEggsCount} шт.)";

            double fillPercent = _trayCapacity > 0
                ? Math.Round((double)_currentTrayEggs / _trayCapacity * 100.0, 1)
                : 0;
            TxtTrayFillPercent.Text = $"Заполнение: {fillPercent}%";
            PbTrayFill.Value = fillPercent;

            SolidColorBrush trayBrush = fillPercent switch
            {
                >= 90.0 => new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                >= 70.0 => new SolidColorBrush(Color.FromRgb(217, 119, 6)),
                _ => new SolidColorBrush(Color.FromRgb(5, 150, 105))
            };
            TxtTrayFillPercent.Foreground = trayBrush;
            PbTrayFill.Foreground = trayBrush;
            CardTray.BorderBrush = trayBrush;

            TxtFeedStockKg.Text = $"{_feedStockKg:F1} кг";
            PbFeedStock.Value = Math.Clamp(_feedStockKg, 0, 300);
            TxtWaterStockL.Text = $"{_waterStockL:F1} л";
            PbWaterStock.Value = Math.Clamp(_waterStockL, 0, 500);
            TxtFeedingsRemaining.Text = $"Кормлений: {_feedingsRemainingToday}/3";
        }

        private void PerformFeeding()
        {
            double portionKg = (_femaleCount + _maleCount) * 0.035 / 3.0;
            if (_feedStockKg >= portionKg)
            {
                _feedStockKg -= portionKg;
                _feedingsRemainingToday = Math.Max(0, _feedingsRemainingToday - 1);
                AddLog("КОРМЛЕНИЕ", $"Раздача комбикорма: выдано {portionKg:F1} кг. Остаток: {_feedStockKg:F1} кг.");
            }
            else
            {
                AddLog("ТРЕВОГА", "В бункере закончился комбикорм! Нажмите «Пополнить склад».");
            }
        }

        private void OnNewDayStarted()
        {
            _flockAgeDays++;
            _feedingsRemainingToday = 3;
            double eggsYesterday = _dailyEggsHistory.Count > 0 ? _dailyEggsHistory[_dailyEggsHistory.Count - 1] : 0;
            AddLog("ИТОГ ДНЯ", $"Завершен {_currentDayIndex}-й день симуляции. Собрано яиц: {eggsYesterday:F0} шт.");

            SimulationDataStore.AddRecord(new FarmRecordDto
            {
                Id = _currentDayIndex,
                EventTime = _virtualDateTime.AddDays(-1),
                Temperature = 20.0,
                HeatingPower = 25.0,
                LightLux = 30.0,
                LightMode = "17",
                FeedGivenGrams = (_femaleCount + _maleCount) * 35.0,
                WaterGivenMl = (_femaleCount + _maleCount) * 50.0,
                FemaleCount = _femaleCount,
                MaleCount = _maleCount,
                EggsCollected = (int)Math.Round(eggsYesterday),
                EggCollectionTime = new TimeSpan(14, 0, 0),
                Notes = $"Суточный срез симуляции (день {_currentDayIndex - 1})"
            });

            _currentDayIndex++;
            _dailyEggsHistory.Add(0.0);

            if (_dailyEggsHistory.Count > 20)
                _dailyEggsHistory.RemoveAt(0);

            RedrawCandleChart();
        }

        private void RedrawCandleChart()
        {
            if (EggChartCanvas == null) return;
            EggChartCanvas.Children.Clear();

            double w = EggChartCanvas.ActualWidth;
            double h = EggChartCanvas.ActualHeight;
            if (w < 50 || h < 50) return;

            double maxVal = 350.0;
            foreach (var val in _dailyEggsHistory)
            {
                if (val > maxVal) maxVal = val + 20.0;
            }

            Brush axisBrush = _isDarkTheme
                ? new SolidColorBrush(Color.FromRgb(71, 85, 105))
                : new SolidColorBrush(Color.FromRgb(203, 213, 225));
            Brush labelBrush = _isDarkTheme
                ? new SolidColorBrush(Color.FromRgb(148, 163, 184))
                : new SolidColorBrush(Color.FromRgb(100, 116, 139));
            Brush candleFill = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            Brush candleWick = _isDarkTheme
                ? new SolidColorBrush(Color.FromRgb(148, 163, 184))
                : new SolidColorBrush(Color.FromRgb(71, 85, 105));

            double leftMargin = 45;
            double bottomMargin = 25;
            double plotW = w - leftMargin - 15;
            double plotH = h - bottomMargin - 10;

            for (int i = 0; i <= 4; i++)
            {
                double ratio = i / 4.0;
                double y = 10 + plotH * (1.0 - ratio);
                double val = maxVal * ratio;

                EggChartCanvas.Children.Add(new Line
                {
                    X1 = leftMargin, Y1 = y, X2 = w - 10, Y2 = y,
                    Stroke = axisBrush, StrokeThickness = 1,
                    StrokeDashArray = new DoubleCollection { 2, 2 }
                });

                var lbl = new TextBlock
                {
                    Text = $"{val:F0}",
                    Foreground = labelBrush,
                    FontSize = 10
                };
                Canvas.SetLeft(lbl, 5);
                Canvas.SetTop(lbl, y - 7);
                EggChartCanvas.Children.Add(lbl);
            }

            int count = _dailyEggsHistory.Count;
            double slotW = plotW / Math.Max(count, 1);
            double candleWidth = Math.Clamp(slotW * 0.55, 12, 35);

            for (int i = 0; i < count; i++)
            {
                double eggs = _dailyEggsHistory[i];
                double cx = leftMargin + (i + 0.5) * slotW;
                double candleH = (eggs / maxVal) * plotH;
                double topY = 10 + plotH - candleH;

                double wickTopY = 10 + plotH - (320.0 / maxVal) * plotH;
                EggChartCanvas.Children.Add(new Line
                {
                    X1 = cx, Y1 = wickTopY, X2 = cx, Y2 = 10 + plotH,
                    Stroke = candleWick, StrokeThickness = 1.5
                });

                if (candleH > 2)
                {
                    var candle = new Rectangle
                    {
                        Width = candleWidth,
                        Height = candleH,
                        Fill = candleFill,
                        RadiusX = 3,
                        RadiusY = 3
                    };
                    Canvas.SetLeft(candle, cx - candleWidth / 2.0);
                    Canvas.SetTop(candle, topY);
                    EggChartCanvas.Children.Add(candle);
                }

                int dayNum = (_currentDayIndex - count + 1) + i;
                var dayLbl = new TextBlock
                {
                    Text = $"Д{dayNum}",
                    Foreground = labelBrush,
                    FontSize = 10,
                    TextAlignment = TextAlignment.Center,
                    Width = slotW
                };
                Canvas.SetLeft(dayLbl, cx - slotW / 2.0);
                Canvas.SetTop(dayLbl, h - bottomMargin + 5);
                EggChartCanvas.Children.Add(dayLbl);
            }
        }

        private void EggChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RedrawCandleChart();
        }

        private void DrawFlockPie()
        {
            if (PieCanvas == null) return;
            PieCanvas.Children.Clear();

            double cx = PieCanvas.Width / 2.0;
            double cy = PieCanvas.Height / 2.0;
            double r = 40.0;

            int total = _femaleCount + _maleCount;
            if (total <= 0) return;

            double femaleAngle = ((double)_femaleCount / total) * 360.0;

            PieCanvas.Children.Add(CreatePieSector(cx, cy, r, 0, femaleAngle, Color.FromRgb(56, 189, 248)));
            PieCanvas.Children.Add(CreatePieSector(cx, cy, r, femaleAngle, 360.0, Color.FromRgb(245, 158, 11)));

            TxtTotalBirdsCount.Text = total.ToString();
            TxtProductivityPercent.Text = "80%";
        }

        private Path CreatePieSector(double cx, double cy, double r, double startAngle, double endAngle, Color color)
        {
            double rad1 = (startAngle - 90) * Math.PI / 180.0;
            double rad2 = (endAngle - 90) * Math.PI / 180.0;

            Point p1 = new Point(cx + r * Math.Cos(rad1), cy + r * Math.Sin(rad1));
            Point p2 = new Point(cx + r * Math.Cos(rad2), cy + r * Math.Sin(rad2));

            var geo = new PathGeometry();
            var fig = new PathFigure { StartPoint = new Point(cx, cy), IsClosed = true };
            fig.Segments.Add(new LineSegment(p1, true));
            fig.Segments.Add(new ArcSegment(p2, new Size(r, r), 0, (endAngle - startAngle) > 180, SweepDirection.Clockwise, true));
            geo.Figures.Add(fig);

            return new Path
            {
                Data = geo,
                Fill = new SolidColorBrush(color),
                Stroke = _isDarkTheme
                    ? new SolidColorBrush(Color.FromRgb(15, 23, 42))
                    : Brushes.White,
                StrokeThickness = 2
            };
        }

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            _isRunning = !_isRunning;
            if (_isRunning)
            {
                BtnPlayPause.Content = "Пауза";
                BtnPlayPause.Background = new SolidColorBrush(Color.FromRgb(202, 138, 4));
                BtnPlayPause.Foreground = Brushes.White;
                AddLog("СИМУЛЯЦИЯ", "Симуляция запущена.");
            }
            else
            {
                BtnPlayPause.Content = "Старт";
                BtnPlayPause.Background = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                BtnPlayPause.Foreground = Brushes.White;
                AddLog("СИМУЛЯЦИЯ", "Симуляция приостановлена.");
            }
        }

        private void BtnSpeed_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && double.TryParse(btn.Tag?.ToString(), out double s))
            {
                _speedMultiplier = s;
                TxtSpeedDesc.Text = s switch
                {
                    1 => "1 сек = 1 час",
                    5 => "1 сек = 5 часов",
                    _ => "1 сек = 20 часов"
                };
                AddLog("СКОРОСТЬ", $"Установлен масштаб времени {s}x ({TxtSpeedDesc.Text}).");
            }
        }

        private void BtnClearTray_Click(object sender, RoutedEventArgs e)
        {
            int collected = _currentTrayEggs;
            _currentTrayEggs = 0;
            UpdateUserInterface();
            AddLog("СБОР ЯИЦ", $"Лоток полностью очищен. Собрано и отправлено на сортировку {collected} шт. яиц.");
        }

        private void TbTrayCapacity_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isWindowLoaded || TxtTrayError == null || TbTrayCapacity == null) return;

            string input = TbTrayCapacity.Text.Trim();
            if (string.IsNullOrWhiteSpace(input))
            {
                TxtTrayError.Text = "Введите число (ёмкость не может быть пустой)";
                TxtTrayError.Visibility = Visibility.Visible;
                return;
            }

            if (!int.TryParse(input, out int val) || val <= 0)
            {
                TxtTrayError.Text = "Не подходит: ёмкость лотка должна быть числом больше 0";
                TxtTrayError.Visibility = Visibility.Visible;
                return;
            }

            if (val > 10000)
            {
                TxtTrayError.Text = "Максимальный размер лотка — 10 000 шт.";
                TxtTrayError.Visibility = Visibility.Visible;
                return;
            }

            TxtTrayError.Visibility = Visibility.Collapsed;
            _trayCapacity = val;
            UpdateUserInterface();
        }

        private void TbFlock_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isWindowLoaded || TbFemaleCount == null || TbMaleCount == null) return;

            if (int.TryParse(TbFemaleCount.Text, out int f) && f >= 0) _femaleCount = f;
            if (int.TryParse(TbMaleCount.Text, out int m) && m >= 0) _maleCount = m;
            DrawFlockPie();
        }

        private void BtnFeedNow_Click(object sender, RoutedEventArgs e)
        {
            PerformFeeding();
            UpdateUserInterface();
        }

        private void BtnRefillResources_Click(object sender, RoutedEventArgs e)
        {
            _feedStockKg = 300.0;
            _waterStockL = 500.0;
            UpdateUserInterface();
            AddLog("СКЛАД", "Складские запасы пополнены: 300 кг комбикорма и 500 л чистой воды.");
        }

        private void ThemeToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isWindowLoaded || ChkThemeToggle == null) return;

            _isDarkTheme = ChkThemeToggle.IsChecked == true;
            ApplyThemeColors();
            DrawFlockPie();
            RedrawCandleChart();
        }

        private void ApplyThemeColors()
        {
            Color winBg = _isDarkTheme ? Color.FromRgb(30, 41, 59) : Color.FromRgb(241, 245, 249);
            Color cardBg = _isDarkTheme ? Color.FromRgb(15, 23, 42) : Color.FromRgb(255, 255, 255);
            Color subtleBg = _isDarkTheme ? Color.FromRgb(30, 41, 59) : Color.FromRgb(248, 250, 252);
            Color cardBorder = _isDarkTheme ? Color.FromRgb(51, 65, 85) : Color.FromRgb(203, 213, 225);
            Color subtleBorder = _isDarkTheme ? Color.FromRgb(51, 65, 85) : Color.FromRgb(226, 232, 240);
            Color textPrimary = _isDarkTheme ? Color.FromRgb(248, 250, 252) : Color.FromRgb(15, 23, 42);
            Color textSecondary = _isDarkTheme ? Color.FromRgb(148, 163, 184) : Color.FromRgb(100, 116, 139);

            Background = new SolidColorBrush(winBg);

            Border[] cards = { TopPanelCard, CardWeather, CardLight, CardDay, CardTray, CardChart, CardFlock, CardResources, CardLogs };
            foreach (var card in cards)
            {
                if (card == null) continue;
                card.Background = new SolidColorBrush(cardBg);
                card.BorderBrush = new SolidColorBrush(cardBorder);
                TextElement.SetForeground(card, new SolidColorBrush(textPrimary));
            }

            if (ModeSwitchBorder != null)
            {
                ModeSwitchBorder.Background = new SolidColorBrush(subtleBg);
                ModeSwitchBorder.BorderBrush = new SolidColorBrush(cardBorder);
            }

            RealFarmControl?.ApplyTheme(_isDarkTheme);
            UpdateModeSwitchColors();

            Border[] subtles = { PnlDateBox, PnlTimeBox, PnlSpeedBox, PnlSunSubtle };
            foreach (var s in subtles)
            {
                if (s == null) continue;
                s.Background = new SolidColorBrush(subtleBg);
                s.BorderBrush = new SolidColorBrush(subtleBorder);
            }

            TextBlock[] primaryTexts =
            {
                TxtAppTitle, TxtDate, TxtOutdoorTemp, TxtNaturalLux, TxtAgeInDays, TxtCurrentEggs,
                TxtTotalBirdsCount, TxtFeedStockKg, TxtWaterStockL, LblMeteoTitle, LblLightTitle,
                LblDayTitle, LblTrayTitle, LblChartTitle, LblResourcesTitle, LblLogsTitle, LblThemeDark
            };
            foreach (var t in primaryTexts)
            {
                if (t != null) t.Foreground = new SolidColorBrush(textPrimary);
            }

            TextBlock[] secondaryTexts =
            {
                LblDate, LblTime, TxtSpeedDesc, LblThemeLight, TxtMeteoMonth, LblTempUnit,
                TxtPrecipitation, TxtCloudiness, LblIndoorLux, LblOutdoorLux, TxtOutdoorLux,
                TxtAgeStageDesc, LblTotalLuxUnit, TxtDimmerPercent, LblLampSupply, LblDayUnit,
                LblTrayOf, LblTrayPcs, LblFemales, LblFemalesUnit, LblMales, LblMalesUnit,
                LblTotalBirds, LblProductivity, LblStatus, TxtStatusReason, TxtFeedingsRemaining,
                LblFeedStock, LblWaterStock
            };
            foreach (var t in secondaryTexts)
            {
                if (t != null) t.Foreground = new SolidColorBrush(textSecondary);
            }

            TextBox[] boxes = { TbTrayCapacity, TbFemaleCount, TbMaleCount };
            foreach (var b in boxes)
            {
                if (b == null) continue;
                b.Background = new SolidColorBrush(subtleBg);
                b.Foreground = new SolidColorBrush(textPrimary);
                b.BorderBrush = new SolidColorBrush(cardBorder);
            }

            Button[] secondaryButtons = { BtnClearTray, BtnFeedNow, BtnRefillResources, BtnSpeed1x, BtnSpeed5x, BtnSpeed20x };
            foreach (var btn in secondaryButtons)
            {
                if (btn == null) continue;
                btn.Background = new SolidColorBrush(subtleBg);
                btn.Foreground = new SolidColorBrush(textPrimary);
                btn.BorderBrush = new SolidColorBrush(cardBorder);
            }

            if (BtnClearTray != null)
            {
                BtnClearTray.Background = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                BtnClearTray.Foreground = Brushes.White;
                BtnClearTray.BorderBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            }

            if (LbLogs != null)
            {
                LbLogs.Background = new SolidColorBrush(subtleBg);
                LbLogs.BorderBrush = new SolidColorBrush(subtleBorder);
                LbLogs.Foreground = new SolidColorBrush(textPrimary);
            }

            ProgressBar[] pbs = { PbDimmer, PbTrayFill, PbFeedStock, PbWaterStock };
            foreach (var pb in pbs)
            {
                if (pb != null) pb.Background = new SolidColorBrush(subtleBorder);
            }

            if (!_isRunning && BtnPlayPause != null)
            {
                BtnPlayPause.Background = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                BtnPlayPause.Foreground = Brushes.White;
            }
        }

        private void AddLog(string category, string message)
        {
            string entry = $"[{_virtualDateTime:HH:mm}] [{category}] {message}";
            LbLogs.Items.Insert(0, entry);

            if (LbLogs.Items.Count > 100)
                LbLogs.Items.RemoveAt(LbLogs.Items.Count - 1);
        }

        private void RbModeSwitch_Click(object sender, RoutedEventArgs e)
        {
            if (RbModeSim.IsChecked == true)
            {
                GridSimulationView.Visibility = Visibility.Visible;
                GridRealFarmView.Visibility = Visibility.Collapsed;
            }
            else
            {
                GridSimulationView.Visibility = Visibility.Collapsed;
                GridRealFarmView.Visibility = Visibility.Visible;

                if (RealFarmControl.DataContext is ViewModels.RealFarmViewModel vm)
                    vm.LoadRecordsFromDb();
            }

            UpdateModeSwitchColors();
        }

        private void UpdateModeSwitchColors()
        {
            var active = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            var inactive = _isDarkTheme
                ? new SolidColorBrush(Color.FromRgb(148, 163, 184))
                : new SolidColorBrush(Color.FromRgb(100, 116, 139));

            if (RbModeSim.IsChecked == true)
            {
                RbModeSim.Foreground = active;
                RbModeReal.Foreground = inactive;
            }
            else
            {
                RbModeSim.Foreground = inactive;
                RbModeReal.Foreground = active;
            }
        }
    }
}
