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
