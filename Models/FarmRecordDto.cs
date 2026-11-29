using System;
using System.Xml.Serialization;

namespace QuailFarm.Models
{
    public class FarmRecordDto
    {
        public int Id { get; set; }
        public DateTime EventTime { get; set; } = DateTime.Now;

        public double Temperature { get; set; }
        public double HeatingPower { get; set; }
        public double LightLux { get; set; }
        public string LightMode { get; set; } = "";

        public double FeedGivenGrams { get; set; }
        public double WaterGivenMl { get; set; }

        public int FemaleCount { get; set; }
        public int MaleCount { get; set; }
        public int TotalBirds => FemaleCount + MaleCount;

        public int EggsCollected { get; set; }

        [XmlIgnore]
        public TimeSpan EggCollectionTime { get; set; }

        [XmlElement("EggCollectionTime")]
        public string EggCollectionTimeString
        {
            get => EggCollectionTime.ToString(@"hh\:mm");
            set
            {
                if (TimeSpan.TryParse(value, out var ts))
                    EggCollectionTime = ts;
            }
        }

        public string Notes { get; set; } = "";
        public string Source { get; set; } = "Ð ÑƒÑ‡Ð½Ð¾Ð¹ Ð²Ð²Ð¾Ð´";

        public double EggLayingRate => FemaleCount > 0
            ? Math.Round(((double)EggsCollected / FemaleCount) * 100.0, 1)
            : 0.0;

        public double EggsPerHen => FemaleCount > 0
            ? Math.Round((double)EggsCollected / FemaleCount, 3)
            : 0.0;

        public double FeedPerBirdGrams => TotalBirds > 0
            ? Math.Round(FeedGivenGrams / TotalBirds, 1)
            : 0.0;

        public double WaterPerBirdMl => TotalBirds > 0
            ? Math.Round(WaterGivenMl / TotalBirds, 1)
            : 0.0;

        public static FarmRecordDto FromEntity(FarmRecordEntity entity, string source = "Ð ÑƒÑ‡Ð½Ð¾Ð¹ Ð²Ð²Ð¾Ð´")
        {
            return new FarmRecordDto
            {
                Id = entity.Id,
                EventTime = entity.EventTime,
                Temperature = entity.Temperature,
                HeatingPower = entity.HeatingPower,
                LightLux = entity.LightLux,
                LightMode = entity.LightMode,
                FeedGivenGrams = entity.FeedGivenGrams,
                WaterGivenMl = entity.WaterGivenMl,
                FemaleCount = entity.FemaleCount,
                MaleCount = entity.MaleCount,
                EggsCollected = entity.EggsCollected,
                EggCollectionTime = entity.EggCollectionTime,
                Notes = entity.Notes,
                Source = source
            };
        }

        public FarmRecordEntity ToEntity()
        {
            return new FarmRecordEntity
            {
                Id = Id,
                EventTime = EventTime,
                Temperature = Temperature,
                HeatingPower = HeatingPower,
                LightLux = LightLux,
                LightMode = LightMode,
                FeedGivenGrams = FeedGivenGrams,
                WaterGivenMl = WaterGivenMl,
                FemaleCount = FemaleCount,
                MaleCount = MaleCount,
                EggsCollected = EggsCollected,
                EggCollectionTime = EggCollectionTime,
                Notes = Notes
            };
        }
    }
}
