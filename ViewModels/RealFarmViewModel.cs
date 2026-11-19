using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using QuailFarm.Data;
using QuailFarm.Models;
using QuailFarm.Services;

namespace QuailFarm.ViewModels
{
    public partial class RealFarmViewModel : ObservableObject
    {
        private readonly ReportService _reportService = new();

        public ObservableCollection<FarmRecordDto> Records { get; } = new();

        [ObservableProperty]
        private FarmRecordDto? _selectedRecord;

        [ObservableProperty]
        private int _editingId = 0;

        [ObservableProperty]
        private bool _isEditingMode = false;

        [ObservableProperty]
        private DateTime _inputDate = DateTime.Today;

        [ObservableProperty]
        private string _inputTime = DateTime.Now.ToString("HH:mm");

        [ObservableProperty]
        private double _temperature = 20.0;

        [ObservableProperty]
        private double _heatingPower = 20.0;

        [ObservableProperty]
        private double _lightLux = 30.0;

        [ObservableProperty]
        private string _lightMode = "17";

        [ObservableProperty]
        private double _feedGivenGrams = 12000.0;

        [ObservableProperty]
        private double _waterGivenMl = 25000.0;

        [ObservableProperty]
        private int _femaleCount = 400;

        [ObservableProperty]
        private int _maleCount = 100;

        [ObservableProperty]
        private int _eggsCollected = 320;

        [ObservableProperty]
        private string _eggCollectionTime = "14:00";

        [ObservableProperty]
        private string _notes = "";

        [ObservableProperty]
        private int _totalRecordsCount;

        [ObservableProperty]
        private int _totalEggsAllTime;

        [ObservableProperty]
        private double _avgEggLayingRate;

        [ObservableProperty]
        private double _avgFeedPerBird;

        [ObservableProperty]
        private double _avgWaterPerBird;

        [ObservableProperty]
        private int _selectedSourceFilterIndex = 0;

        public RealFarmViewModel()
        {
            LoadRecordsFromDb();
        }

        public void LoadRecordsFromDb()
        {
            try
            {
                using var db = new FarmDbContext();
                db.EnsureDatabaseCreated();

                var entities = db.FarmRecords
                    .OrderByDescending(x => x.EventTime)
                    .ToList();

                Records.Clear();

                if (SelectedSourceFilterIndex == 0 || SelectedSourceFilterIndex == 1)
                {
                    foreach (var entity in entities)
                        Records.Add(FarmRecordDto.FromEntity(entity, "Реальный учет"));
                }

                if (SelectedSourceFilterIndex == 0 || SelectedSourceFilterIndex == 2)
                {
                    foreach (var simDto in SimulationDataStore.SimulationHistory)
                        Records.Add(simDto);
                }

                RecalculateSummaryKpi();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки БД: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        partial void OnSelectedSourceFilterIndexChanged(int value) => LoadRecordsFromDb();

        partial void OnSelectedRecordChanged(FarmRecordDto? value)
        {
            if (value != null)
                FillFormFromDto(value);
        }

        private void FillFormFromDto(FarmRecordDto dto)
        {
            EditingId = dto.Id;
            IsEditingMode = dto.Id > 0 && dto.Source == "Реальный учет";
            InputDate = dto.EventTime.Date;
            InputTime = dto.EventTime.ToString("HH:mm");
            Temperature = dto.Temperature;
            HeatingPower = dto.HeatingPower;
            LightLux = dto.LightLux;
            LightMode = dto.LightMode;
            FeedGivenGrams = dto.FeedGivenGrams;
            WaterGivenMl = dto.WaterGivenMl;
            FemaleCount = dto.FemaleCount;
            MaleCount = dto.MaleCount;
            EggsCollected = dto.EggsCollected;
            EggCollectionTime = dto.EggCollectionTime.ToString(@"hh\:mm");
            Notes = dto.Notes;
        }

        private void RecalculateSummaryKpi()
        {
            TotalRecordsCount = Records.Count;
            if (Records.Count == 0)
            {
                TotalEggsAllTime = 0;
                AvgEggLayingRate = 0;
                AvgFeedPerBird = 0;
                AvgWaterPerBird = 0;
                return;
            }

            TotalEggsAllTime = Records.Sum(r => r.EggsCollected);
            AvgEggLayingRate = Math.Round(Records.Average(r => r.EggLayingRate), 1);
            AvgFeedPerBird = Math.Round(Records.Average(r => r.FeedPerBirdGrams), 1);
            AvgWaterPerBird = Math.Round(Records.Average(r => r.WaterPerBirdMl), 1);
        }

        [RelayCommand]
        private void SaveRecord()
        {
            if (!TimeSpan.TryParse(InputTime, out var timeOfDay))
            {
                MessageBox.Show("Время события: формат ЧЧ:ММ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TimeSpan.TryParse(EggCollectionTime, out var eggTime))
            {
                MessageBox.Show("Время сбора яиц: формат ЧЧ:ММ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (FemaleCount < 0 || MaleCount < 0 || EggsCollected < 0)
            {
                MessageBox.Show("Числа не могут быть отрицательными", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(LightMode.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var lampHours)
                || lampHours < 0 || lampHours > 24)
            {
                MessageBox.Show("Часы ламп: число от 0 до 24", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            LightMode = lampHours.ToString("0.##", CultureInfo.InvariantCulture);

            var fullDateTime = InputDate.Date + timeOfDay;

            try
            {
                using var db = new FarmDbContext();
                db.EnsureDatabaseCreated();

                if (IsEditingMode && EditingId > 0)
                {
                    var existing = db.FarmRecords.FirstOrDefault(x => x.Id == EditingId);
                    if (existing != null)
                    {
                        existing.EventTime = fullDateTime;
                        existing.Temperature = Temperature;
                        existing.HeatingPower = HeatingPower;
                        existing.LightLux = LightLux;
                        existing.LightMode = LightMode;
                        existing.FeedGivenGrams = FeedGivenGrams;
                        existing.WaterGivenMl = WaterGivenMl;
                        existing.FemaleCount = FemaleCount;
                        existing.MaleCount = MaleCount;
                        existing.EggsCollected = EggsCollected;
                        existing.EggCollectionTime = eggTime;
                        existing.Notes = Notes;
                        db.SaveChanges();
                        MessageBox.Show("Запись обновлена", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    db.FarmRecords.Add(new FarmRecordEntity
                    {
                        EventTime = fullDateTime,
                        Temperature = Temperature,
                        HeatingPower = HeatingPower,
                        LightLux = LightLux,
                        LightMode = LightMode,
                        FeedGivenGrams = FeedGivenGrams,
                        WaterGivenMl = WaterGivenMl,
                        FemaleCount = FemaleCount,
                        MaleCount = MaleCount,
                        EggsCollected = EggsCollected,
                        EggCollectionTime = eggTime,
                        Notes = Notes
                    });
                    db.SaveChanges();
                    MessageBox.Show("Запись сохранена", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                CancelEditing();
                LoadRecordsFromDb();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void DeleteRecord(FarmRecordDto? recordToDelete)
        {
            var target = recordToDelete ?? SelectedRecord;
            if (target == null)
            {
                MessageBox.Show("Выберите запись", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (target.Source == "Симуляция")
            {
                MessageBox.Show("Записи симуляции нельзя удалить из БД", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Удалить запись №{target.Id} от {target.EventTime:dd.MM.yyyy HH:mm}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                using var db = new FarmDbContext();
                var entity = db.FarmRecords.FirstOrDefault(x => x.Id == target.Id);
                if (entity != null)
                {
                    db.FarmRecords.Remove(entity);
                    db.SaveChanges();
                }

                CancelEditing();
                LoadRecordsFromDb();
                MessageBox.Show("Запись удалена", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void CancelEditing()
        {
            EditingId = 0;
            IsEditingMode = false;
            SelectedRecord = null;
            InputDate = DateTime.Today;
            InputTime = DateTime.Now.ToString("HH:mm");
            Notes = "";
        }

        [RelayCommand]
        private void ExportReport()
        {
            if (Records.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var saveDlg = new SaveFileDialog
            {
                Title = "Экспорт отчета",
                Filter = "Excel CSV (*.csv)|*.csv|XML (*.xml)|*.xml|JSON (*.json)|*.json",
                FileName = $"Отчет_Ферма_{DateTime.Now:yyyyMMdd_HHmm}"
            };

            if (saveDlg.ShowDialog() != true)
                return;

            string filePath = saveDlg.FileName;
            string ext = Path.GetExtension(filePath).ToLowerInvariant();

            try
            {
                switch (ext)
                {
                    case ".csv":
                        _reportService.ExportToCsv(filePath, Records);
                        break;
                    case ".xml":
                        _reportService.ExportToXml(filePath, Records);
                        break;
                    case ".json":
                        _reportService.ExportToJson(filePath, Records);
                        break;
                    default:
                        if (saveDlg.FilterIndex == 1) _reportService.ExportToCsv(filePath, Records);
                        else if (saveDlg.FilterIndex == 2) _reportService.ExportToXml(filePath, Records);
                        else _reportService.ExportToJson(filePath, Records);
                        break;
                }

                var res = MessageBox.Show(
                    $"Отчет сохранён:\n{filePath}\n\nОткрыть папку?",
                    "Экспорт", MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (res == MessageBoxResult.Yes)
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{filePath}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
