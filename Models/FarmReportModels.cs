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
        public string Title { get; set; } = "ÐžÑ‚Ñ‡ÐµÑ‚ Ð¿Ð¾ Ð¿ÐµÑ€ÐµÐ¿ÐµÐ»Ð¸Ð½Ð¾Ð¼Ñƒ ÐºÐ¾Ð¼Ð¿Ð»ÐµÐºÑÑƒ";
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        public string SourceMode { get; set; } = "Ð’ÑÐµ Ð´Ð°Ð½Ð½Ñ‹Ðµ";
        public int TotalRecords { get; set; }
        public int TotalEggs { get; set; }
        public double TotalFeedKg { get; set; }
        public double TotalWaterL { get; set; }

        public List<DailyReportSummary> DailySummaries { get; set; } = new();
        public List<FarmRecordDto> Records { get; set; } = new();
    }
}
