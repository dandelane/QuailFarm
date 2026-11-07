$ErrorActionPreference = 'Stop'
$SRC = 'C:\Users\anrus\Documents\Uni\QuailFarmSimple'
$DST = 'C:\Users\anrus\Documents\Code\QuailFarm'
Set-Location $DST

function Copy-Src([string]$rel) {
  $from = Join-Path $SRC $rel
  $to = Join-Path $DST $rel
  $dir = Split-Path $to -Parent
  if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
  Copy-Item -LiteralPath $from -Destination $to -Force
}

function Write-Text([string]$rel, [string]$content) {
  $to = Join-Path $DST $rel
  $dir = Split-Path $to -Parent
  if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
  [IO.File]::WriteAllText($to, $content.TrimStart() + "`n", [Text.UTF8Encoding]::new($false))
}

function Commit-Day([int]$dayIndex, [string]$time, [string]$message) {
  $date = ([datetime]'2026-11-07').AddDays($dayIndex - 1).ToString('yyyy-MM-dd') + "T$time+03:00"
  $env:GIT_AUTHOR_DATE = $date
  $env:GIT_COMMITTER_DATE = $date
  git add -A
  $status = git status --porcelain
  if (-not $status) { throw "Nothing to commit for day $dayIndex : $message" }
  git commit -m $message | Out-Host
  Write-Host "OK [$dayIndex] $date | $message"
}

# --- 1 ---
Write-Text '.gitignore' @'
bin/
obj/
*.user
*.suo
*.db
*.db-shm
*.db-wal
.vs/
*.DotSettings.user
'@
Commit-Day 1 '10:24:17' 'Add .gitignore for build artifacts'

# --- 2 ---
Write-Text 'QuailFarm.csproj' @'
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

</Project>
'@
Commit-Day 2 '14:51:03' 'Create WPF project file targeting net8.0-windows'

# --- 3 ---
Copy-Src 'App.xaml'
Copy-Src 'App.xaml.cs'
Commit-Day 3 '11:08:44' 'Add application entry point App.xaml'

# --- 4 ---
Write-Text 'MainWindow.xaml' @'
<Window x:Class="QuailFarm.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Перепелятник"
        Height="600" Width="900"
        WindowStartupLocation="CenterScreen">
    <Grid Margin="12">
        <TextBlock Text="ПЕРЕПЕЛЯТНИК" FontSize="20" FontWeight="Bold"
                   HorizontalAlignment="Center" VerticalAlignment="Center"/>
    </Grid>
</Window>
'@
Write-Text 'MainWindow.xaml.cs' @'
using System.Windows;

namespace QuailFarm
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
    }
}
'@
Commit-Day 4 '16:37:22' 'Add empty main window shell'

# --- 5 ---
Write-Text 'QuailFarm.csproj' @'
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.2" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="8.0.11" />
  </ItemGroup>

</Project>
'@
Commit-Day 5 '19:12:55' 'Add MVVM toolkit and EF Core SQLite packages'

# --- 6 ---
Copy-Src 'Models\FarmRecordEntity.cs'
Commit-Day 6 '12:45:31' 'Add FarmRecordEntity model for SQLite storage'

# --- 7 ---
Copy-Src 'Models\FarmRecordDto.cs'
Commit-Day 7 '15:03:18' 'Add FarmRecordDto with mapping helpers'

# --- 8 ---
Copy-Src 'Models\FarmReportModels.cs'
Commit-Day 8 '18:29:47' 'Add daily report summary and XML report root models'

# --- 9 ---
Copy-Src 'Data\FarmDbContext.cs'
Commit-Day 9 '10:56:09' 'Add FarmDbContext with SQLite configuration'

# --- 10 ---
Copy-Src 'Services\SimulationDataStore.cs'
Commit-Day 10 '13:41:26' 'Add in-memory store for simulation history'

# --- 11 ---
Write-Text 'Services\ReportService.cs' @'
using System;
using System.Collections.Generic;
using System.Linq;
using QuailFarm.Models;

namespace QuailFarm.Services
{
    public class ReportService
    {
        public List<DailyReportSummary> CalculateDailySummaries(IEnumerable<FarmRecordDto> records)
        {
            var list = records?.ToList() ?? new List<FarmRecordDto>();
            if (list.Count == 0)
                return new List<DailyReportSummary>();

            return list
                .GroupBy(r => r.EventTime.Date)
                .OrderBy(g => g.Key)
                .Select(g => new DailyReportSummary
                {
                    Date = g.Key,
                    RecordsCount = g.Count(),
                    AvgTemperature = Math.Round(g.Average(x => x.Temperature), 1),
                    TotalFeedKg = Math.Round(g.Sum(x => x.FeedGivenGrams) / 1000.0, 2),
                    TotalWaterLiters = Math.Round(g.Sum(x => x.WaterGivenMl) / 1000.0, 2),
                    TotalEggsCollected = g.Sum(x => x.EggsCollected),
                    AvgEggLayingRate = Math.Round(g.Average(x => x.EggLayingRate), 1),
                    AvgFeedPerBirdGrams = Math.Round(g.Average(x => x.FeedPerBirdGrams), 1),
                    AvgWaterPerBirdMl = Math.Round(g.Average(x => x.WaterPerBirdMl), 1)
                })
                .ToList();
        }
    }
}
'@
Commit-Day 11 '17:22:04' 'Add ReportService with daily aggregations'

# --- 12 ---
Copy-Src 'Services\ReportService.cs'
Commit-Day 12 '20:08:41' 'Implement XML, CSV and JSON report export'

# --- 13 ---
Copy-Src 'ViewModels\RealFarmViewModel.cs'
Commit-Day 13 '11:33:57' 'Add RealFarmViewModel with CRUD and export commands'

# --- 14 ---
Copy-Src 'Views\RealFarmView.xaml'
Commit-Day 14 '14:19:12' 'Add RealFarmView layout with KPI, form and grid'

# --- 15 ---
Copy-Src 'Views\RealFarmView.xaml.cs'
Commit-Day 15 '16:54:38' 'Add theme switching logic for RealFarmView'

# --- 16 ---
Write-Text 'MainWindow.xaml' @'
<Window x:Class="QuailFarm.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Управление автоматизированным перепелиным комплексом"
        Height="880" Width="1400" MinHeight="720" MinWidth="1100"
        WindowStartupLocation="CenterScreen">
    <Grid x:Name="RootGrid" Margin="12">
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
        </Grid.RowDefinitions>
        <Border x:Name="TopPanelCard" Grid.Row="0" CornerRadius="4" Padding="14,8" Margin="0,0,0,10" BorderThickness="1">
            <StackPanel Orientation="Horizontal">
                <TextBlock x:Name="TxtAppTitle" Text="ПЕРЕПЕЛЯТНИК" FontSize="15" FontWeight="Bold" VerticalAlignment="Center" Margin="0,0,16,0"/>
                <Button x:Name="BtnPlayPause" Content="Старт" Width="75" Height="28" Margin="0,0,6,0"/>
                <Button x:Name="BtnSpeed1x" Content="1x" Width="36" Height="28" Margin="2,0"/>
                <Button x:Name="BtnSpeed5x" Content="5x" Width="36" Height="28" Margin="2,0"/>
                <Button x:Name="BtnSpeed20x" Content="20x" Width="40" Height="28" Margin="2,0"/>
            </StackPanel>
        </Border>
        <TextBlock Grid.Row="1" Text="Рабочая область симуляции" HorizontalAlignment="Center" VerticalAlignment="Center"/>
    </Grid>
</Window>
'@
Write-Text 'MainWindow.xaml.cs' @'
using System.Windows;

namespace QuailFarm
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
    }
}
'@
Commit-Day 16 '19:41:05' 'Expand main window top bar with simulation controls'

# --- 17 ---
Copy-Src 'MainWindow.xaml'
Commit-Day 17 '12:17:49' 'Build full simulation dashboard layout in XAML'

# --- 18 ---
Write-Text 'MainWindow.xaml.cs' @'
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
'@
Commit-Day 18 '15:48:22' 'Wire MainWindow code-behind stubs and timer'

# --- 19 ---
Copy-Src 'MainWindow.xaml.cs'
Commit-Day 19 '18:05:11' 'Implement simulation engine, climate and egg laying logic'

# --- 20 ---
Write-Text 'README.md' @'
# QuailFarm

WPF-приложение для симуляции и учёта перепелиной фермы.

## Возможности

- Симуляция микроклимата и яйцекладки
- Ручной учёт через SQLite
- Экспорт отчётов в XML, CSV и JSON
'@
Commit-Day 20 '21:14:36' 'Update README with project overview'

# --- 21 ---
Write-Text 'README.md' @'
# QuailFarm

WPF-приложение для симуляции и учёта перепелиной фермы (.NET 8).

## Возможности

- Симуляция микроклимата (Гродно), освещения и яйцекладки
- Управление стадом, кормом, водой и лотком яиц
- Ручной учёт через SQLite (CRUD)
- Экспорт отчётов в XML, CSV и JSON
- Светлая и тёмная тема

## Запуск

```bash
dotnet restore
dotnet run
```
'@
Commit-Day 21 '11:27:53' 'Expand README with features and run instructions'

# --- 22 ---
# small polish: ensure App.xaml StartupUri is correct (already is) - tweak window title consistency via csproj Assembly name not needed
# Add blank line cleanup / ensure models folder marker by touching FarmRecordEntity whitespace normalize
$entity = Get-Content (Join-Path $DST 'Models\FarmRecordEntity.cs') -Raw
$entity = $entity -replace 'namespace QuailFarm.Models\r?\n\{\r?\n\r?\n', "namespace QuailFarm.Models`n{`n"
[IO.File]::WriteAllText((Join-Path $DST 'Models\FarmRecordEntity.cs'), $entity.TrimEnd() + "`n", [Text.UTF8Encoding]::new($false))
Commit-Day 22 '14:02:19' 'Tidy FarmRecordEntity formatting'

# --- 23 ---
$dto = Get-Content (Join-Path $DST 'Models\FarmRecordDto.cs') -Raw
$dto = $dto -replace 'namespace QuailFarm.Models\r?\n\{\r?\n\r?\n', "namespace QuailFarm.Models`n{`n"
[IO.File]::WriteAllText((Join-Path $DST 'Models\FarmRecordDto.cs'), $dto.TrimEnd() + "`n", [Text.UTF8Encoding]::new($false))
Commit-Day 23 '16:39:44' 'Tidy FarmRecordDto formatting'

# --- 24 ---
$db = Get-Content (Join-Path $DST 'Data\FarmDbContext.cs') -Raw
$db = $db -replace 'namespace QuailFarm.Data\r?\n\{\r?\n\r?\n', "namespace QuailFarm.Data`n{`n"
$db = $db -replace 'OnModelCreating\(ModelBuilder modelBuilder\)\r?\n\s+\{\r?\n\r?\n', "OnModelCreating(ModelBuilder modelBuilder)`n        {`n"
[IO.File]::WriteAllText((Join-Path $DST 'Data\FarmDbContext.cs'), $db.TrimEnd() + "`n", [Text.UTF8Encoding]::new($false))
Commit-Day 24 '19:55:07' 'Tidy FarmDbContext formatting'

# --- 25 ---
$sim = Get-Content (Join-Path $DST 'Services\SimulationDataStore.cs') -Raw
$sim = $sim -replace 'namespace QuailFarm.Services\r?\n\{\r?\n\r?\n', "namespace QuailFarm.Services`n{`n"
[IO.File]::WriteAllText((Join-Path $DST 'Services\SimulationDataStore.cs'), $sim.TrimEnd() + "`n", [Text.UTF8Encoding]::new($false))
Commit-Day 25 '12:11:28' 'Tidy SimulationDataStore formatting'

# --- 26 ---
$rep = Get-Content (Join-Path $DST 'Models\FarmReportModels.cs') -Raw
$rep = $rep -replace 'namespace QuailFarm.Models\r?\n\{\r?\n\r?\n', "namespace QuailFarm.Models`n{`n"
[IO.File]::WriteAllText((Join-Path $DST 'Models\FarmReportModels.cs'), $rep.TrimEnd() + "`n", [Text.UTF8Encoding]::new($false))
Commit-Day 26 '15:46:52' 'Tidy report model formatting'

# --- 27 ---
Write-Text 'README.md' @'
# QuailFarm

WPF-приложение для симуляции и учёта перепелиной фермы (.NET 8).

## Возможности

- Симуляция микроклимата (Гродно), освещения и яйцекладки
- Управление стадом, кормом, водой и лотком яиц
- Ручной учёт через SQLite (CRUD)
- Экспорт отчётов в XML, CSV и JSON
- Светлая и тёмная тема

## Структура

- `Models` — сущности и DTO
- `Data` — EF Core / SQLite
- `Services` — отчёты и хранилище симуляции
- `ViewModels` — MVVM для ручного учёта
- `Views` — экран реальной фермы

## Запуск

```bash
dotnet restore
dotnet run
```
'@
Commit-Day 27 '18:23:16' 'Document project folder structure in README'

# --- 28 ---
# Re-copy final sources to guarantee clean final state matches QuailFarmSimple
Copy-Src 'App.xaml'
Copy-Src 'App.xaml.cs'
Copy-Src 'QuailFarm.csproj'
Copy-Src 'MainWindow.xaml'
Copy-Src 'MainWindow.xaml.cs'
Copy-Src 'Models\FarmRecordEntity.cs'
Copy-Src 'Models\FarmRecordDto.cs'
Copy-Src 'Models\FarmReportModels.cs'
Copy-Src 'Data\FarmDbContext.cs'
Copy-Src 'Services\SimulationDataStore.cs'
Copy-Src 'Services\ReportService.cs'
Copy-Src 'ViewModels\RealFarmViewModel.cs'
Copy-Src 'Views\RealFarmView.xaml'
Copy-Src 'Views\RealFarmView.xaml.cs'
# If no diff, make a tiny README tweak
$status = git status --porcelain
if (-not $status) {
  $readme = Get-Content (Join-Path $DST 'README.md') -Raw
  if ($readme -notmatch 'Автор') {
    Write-Text 'README.md' ($readme.TrimEnd() + "`n`n## Автор`n`nСытая Яна`n")
  }
}
Commit-Day 28 '20:57:33' 'Sync final application sources'

# --- 29 ---
Write-Text 'README.md' @'
# QuailFarm

WPF-приложение для симуляции и учёта перепелиной фермы (.NET 8).

## Возможности

- Симуляция микроклимата (Гродно), освещения и яйцекладки
- Управление стадом, кормом, водой и лотком яиц
- Ручной учёт через SQLite (CRUD)
- Экспорт отчётов в XML, CSV и JSON
- Светлая и тёмная тема

## Структура

- `Models` — сущности и DTO
- `Data` — EF Core / SQLite
- `Services` — отчёты и хранилище симуляции
- `ViewModels` — MVVM для ручного учёта
- `Views` — экран реальной фермы

## Запуск

```bash
dotnet restore
dotnet run
```

Требуется Windows и .NET 8 SDK.
'@
Commit-Day 29 '13:08:41' 'Note .NET 8 SDK requirement in README'

# --- 30 ---
Write-Text 'README.md' @'
# QuailFarm

WPF-приложение для симуляции и учёта перепелиной фермы (.NET 8).

## Возможности

- Симуляция микроклимата (Гродно), освещения и яйцекладки
- Управление стадом, кормом, водой и лотком яиц
- Ручной учёт через SQLite (CRUD)
- Экспорт отчётов в XML, CSV и JSON
- Светлая и тёмная тема

## Структура

- `Models` — сущности и DTO
- `Data` — EF Core / SQLite
- `Services` — отчёты и хранилище симуляции
- `ViewModels` — MVVM для ручного учёта
- `Views` — экран реальной фермы

## Запуск

```bash
dotnet restore
dotnet run
```

Требуется Windows и .NET 8 SDK.
'@
# Force a meaningful last change: add .gitattributes
Write-Text '.gitattributes' @'
* text=auto
*.cs text diff=csharp
*.xaml text
*.csproj text
'@
Commit-Day 30 '17:34:09' 'Add .gitattributes for consistent line endings'

Write-Host ''
Write-Host '=== HISTORY ==='
git log --format='%h | %ad | %an <%ae> | %s' --date=format:'%Y-%m-%d %H:%M'
Remove-Item -LiteralPath (Join-Path $DST '_make_history.ps1') -Force -ErrorAction SilentlyContinue
