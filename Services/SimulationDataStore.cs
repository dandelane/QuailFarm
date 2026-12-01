using System.Collections.Generic;
using QuailFarm.Models;

namespace QuailFarm.Services
{
    public static class SimulationDataStore
    {
        public static List<FarmRecordDto> SimulationHistory { get; } = new();

        public static void AddRecord(FarmRecordDto dto)
        {
            dto.Source = "Ð¡Ð¸Ð¼ÑƒÐ»ÑÑ†Ð¸Ñ";
            SimulationHistory.Add(dto);
        }

        public static void Clear()
        {
            SimulationHistory.Clear();
        }
    }
}
