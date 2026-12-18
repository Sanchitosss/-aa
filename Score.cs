using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace TirGame
{
    // Класс для хранения одной записи о рекорде
    public class ScoreRecord
    {
        public string PlayerName { get; set; } = "";
        public int Score { get; set; }
        public DateTime Date { get; set; }
    }

    // Класс для работы с таблицей рекордов (сохранение в файл и загрузка)
    public static class ScoreTable
    {
        private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scores.json");

        public static List<ScoreRecord> Load()
        {
            if (!File.Exists(FilePath)) return new List<ScoreRecord>();
            
            try 
            { 
                string json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<List<ScoreRecord>>(json) ?? new List<ScoreRecord>(); 
            }
            catch 
            { 
                return new List<ScoreRecord>(); 
            }
        }

        public static void Save(List<ScoreRecord> records)
        {
            string json = JsonSerializer.Serialize(records);
            File.WriteAllText(FilePath, json);
        }

        public static void Add(string name, int score)
        {
            var records = Load();
            records.Add(new ScoreRecord { PlayerName = name, Score = score, Date = DateTime.Now });
            
            // Сортируем по убыванию очков
            records.Sort((a, b) => b.Score.CompareTo(a.Score));
            
            // Оставляем только топ-10
            if (records.Count > 10) records.RemoveRange(10, records.Count - 10);
            
            Save(records);
        }
    }
}