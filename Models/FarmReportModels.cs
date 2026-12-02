using System;
using System.Collections.Generic;

namespace QuailFarm.Models
{

    public class DailyReportSummary
    {
        public DateTime Date { get; set; }
        public int RecordsCount { get; set; }
        public double AvgTemperature { get; set; }
        public double TotalFeedKg { get; set; }
        public double TotalWaterLiters { get; set; }
        public int TotalEggsCollected { get; set; }
        public double AvgEggLayingRate { get; set; }
        public double AvgFeedPerBirdGrams { get; set; }
        public double AvgWaterPerBirdMl { get; set; }
    }

    public class FarmReportRoot
    {
        public string Title { get; set; } = "Отчет по перепелиному комплексу";
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        public string SourceMode { get; set; } = "Все данные";
        public int TotalRecords { get; set; }
        public int TotalEggs { get; set; }
        public double TotalFeedKg { get; set; }
        public double TotalWaterL { get; set; }

        public List<DailyReportSummary> DailySummaries { get; set; } = new();
        public List<FarmRecordDto> Records { get; set; } = new();
    }
}
