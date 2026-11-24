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
        private bool _isDarkTheme = true;
        private bool _isWindowLoaded = false;

        public MainWindow()
        {
            InitializeComponent();
            _isWindowLoaded = true;
            _simulationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _simulationTimer.Tick += SimulationTimer_Tick;
            _simulationTimer.Start();
            AddLog("СИСТЕМА", "Инициализация...");
        }

        private void SimulationTimer_Tick(object? sender, EventArgs e) { }
        private void AddLog(string category, string message)
        {
            if (LbLogs == null) return;
            string entry = $"[{_virtualDateTime:HH:mm}] [{category}] {message}";
            LbLogs.Items.Insert(0, entry);
        }

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e) { }
        private void BtnSpeed_Click(object sender, RoutedEventArgs e) { }
        private void BtnClearTray_Click(object sender, RoutedEventArgs e) { }
        private void TbTrayCapacity_TextChanged(object sender, TextChangedEventArgs e) { }
        private void TbFlock_TextChanged(object sender, TextChangedEventArgs e) { }
        private void BtnFeedNow_Click(object sender, RoutedEventArgs e) { }
        private void BtnRefillResources_Click(object sender, RoutedEventArgs e) { }
        private void ThemeToggle_Changed(object sender, RoutedEventArgs e) { }
        private void EggChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e) { }
        private void RbModeSwitch_Click(object sender, RoutedEventArgs e) { }
    }
}
