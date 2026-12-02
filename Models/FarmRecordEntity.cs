using System;
using System.ComponentModel.DataAnnotations;

namespace QuailFarm.Models
{

    public class FarmRecordEntity
    {
        [Key]
        public int Id { get; set; }

        public DateTime EventTime { get; set; } = DateTime.Now;

        public double Temperature { get; set; } = 20.0;
        public double HeatingPower { get; set; } = 0.0;
        public double LightLux { get; set; } = 30.0;
        public string LightMode { get; set; } = "17";

        public double FeedGivenGrams { get; set; } = 12000;
        public double WaterGivenMl { get; set; } = 25000;

        public int FemaleCount { get; set; } = 400;
        public int MaleCount { get; set; } = 100;

        public int EggsCollected { get; set; } = 320;
        public TimeSpan EggCollectionTime { get; set; } = new TimeSpan(14, 0, 0);

        public string Notes { get; set; } = "";
    }
}
