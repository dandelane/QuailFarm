using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml.Serialization;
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

        public void ExportToXml(string filePath, IEnumerable<FarmRecordDto> records, string reportTitle = "Отчет по перепелиному комплексу")
        {
            var list = records?.ToList() ?? new List<FarmRecordDto>();
            var root = new FarmReportRoot
            {
                Title = reportTitle,
                GeneratedAt = DateTime.Now,
                SourceMode = list.Count > 0 ? list[0].Source : "Нет данных",
                TotalRecords = list.Count,
                TotalEggs = list.Sum(x => x.EggsCollected),
                TotalFeedKg = Math.Round(list.Sum(x => x.FeedGivenGrams) / 1000.0, 2),
                TotalWaterL = Math.Round(list.Sum(x => x.WaterGivenMl) / 1000.0, 2),
                DailySummaries = CalculateDailySummaries(list),
                Records = list
            };

            var serializer = new XmlSerializer(typeof(FarmReportRoot));
            using var writer = new StreamWriter(filePath, false, Encoding.UTF8);
            serializer.Serialize(writer, root);
        }

        public void ExportToCsv(string filePath, IEnumerable<FarmRecordDto> records)
        {
            var list = records?.ToList() ?? new List<FarmRecordDto>();
            var sb = new StringBuilder();

            sb.AppendLine("ID;Источник;Дата и время;Температура (°C);Отопление (%);Освещение (Лк);Часов ламп;Корм (г);Вода (мл);Несушек (шт);Петушков (шт);Всего птиц;Собрано яиц (шт);Время сбора;Яйценоскость (%);Яиц на несушку;Корм на птицу (г);Вода на птицу (мл);Заметка");

            foreach (var r in list)
            {
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0};{1};{2:yyyy-MM-dd HH:mm};{3:F1};{4:F0};{5:F0};\"{6}\";{7:F0};{8:F0};{9};{10};{11};{12};{13};{14:F1};{15:F3};{16:F1};{17:F1};\"{18}\"",
                    r.Id, r.Source, r.EventTime, r.Temperature, r.HeatingPower, r.LightLux,
                    r.LightMode?.Replace("\"", "\"\"") ?? "",
                    r.FeedGivenGrams, r.WaterGivenMl, r.FemaleCount, r.MaleCount, r.TotalBirds,
                    r.EggsCollected, r.EggCollectionTime.ToString(@"hh\:mm"),
                    r.EggLayingRate, r.EggsPerHen, r.FeedPerBirdGrams, r.WaterPerBirdMl,
                    r.Notes?.Replace("\"", "\"\"") ?? ""));
            }

            var summaries = CalculateDailySummaries(list);
            if (summaries.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("--- АГРЕГИРОВАННАЯ СВОДКА ПО ДНЯМ ---");
                sb.AppendLine("Дата;Записей;Средняя темп. (°C);Суммарно корма (кг);Суммарно воды (л);Всего яиц (шт);Ср. яйценоскость (%);Ср. корм/голову (г);Ср. вода/голову (мл)");
                foreach (var s in summaries)
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0:yyyy-MM-dd};{1};{2:F1};{3:F2};{4:F2};{5};{6:F1};{7:F1};{8:F1}",
                        s.Date, s.RecordsCount, s.AvgTemperature, s.TotalFeedKg, s.TotalWaterLiters,
                        s.TotalEggsCollected, s.AvgEggLayingRate, s.AvgFeedPerBirdGrams, s.AvgWaterPerBirdMl));
                }
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        public void ExportToJson(string filePath, IEnumerable<FarmRecordDto> records, string reportTitle = "Отчет по перепелиному комплексу")
        {
            var list = records?.ToList() ?? new List<FarmRecordDto>();

            var reportData = new
            {
                Title = reportTitle,
                GeneratedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                TotalRecords = list.Count,
                TotalEggs = list.Sum(x => x.EggsCollected),
                TotalFeedKg = Math.Round(list.Sum(x => x.FeedGivenGrams) / 1000.0, 2),
                TotalWaterLiters = Math.Round(list.Sum(x => x.WaterGivenMl) / 1000.0, 2),
                DailyAggregations = CalculateDailySummaries(list),
                Records = list
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            File.WriteAllText(filePath, JsonSerializer.Serialize(reportData, options), Encoding.UTF8);
        }
    }
}
