using System;
using System.Collections.Generic;
using AdaptiveDuelArena.AI;
using UnityEngine;

namespace AdaptiveDuelArena.Core
{
    [Serializable]
    public class HighScoreEntry
    {
        public string playerName;
        public int level;
        public int score;
        public string styleTitle;
    }

    [Serializable]
    public class HighScoreTable
    {
        public List<HighScoreEntry> entries = new List<HighScoreEntry>();
    }

    [Serializable]
    public class PlayerStyleProfile
    {
        public string playerName;
        public float dodgeLeftPercent;
        public float farRangePercent;
        public string styleTitle;
        public int runsCompleted;
    }

    public readonly struct ScoreSubmissionResult
    {
        public readonly bool IsNewBest;
        public readonly int Rank;
        public readonly HighScoreTable Table;

        public ScoreSubmissionResult(bool isNewBest, int rank, HighScoreTable table)
        {
            IsNewBest = isNewBest;
            Rank = rank;
            Table = table;
        }
    }

    /// <summary>
    /// Stateless PlayerPrefs JSON persistence for the Top 5 leaderboard, last player name,
    /// and fair playstyle profile tracking (used for titles/flavor, never inflating Level 1 AI difficulty).
    /// </summary>
    public static class HighScoreManager
    {
        private const string TopScoresKey = "ADA_Top5HighScores_v1";
        private const string LastPlayerNameKey = "ADA_LastPlayerName_v1";
        private const string ProfilePrefix = "ADA_PlayerStyle_v1_";
        private const int MaxEntries = 5;

        public static string GetLastPlayerName()
        {
            string saved = PlayerPrefs.GetString(LastPlayerNameKey, "Player");
            return SanitizePlayerName(saved);
        }

        public static void SaveLastPlayerName(string rawName)
        {
            PlayerPrefs.SetString(LastPlayerNameKey, SanitizePlayerName(rawName));
            PlayerPrefs.Save();
        }

        public static string SanitizePlayerName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return "Player";
            string trimmed = rawName.Trim();
            return trimmed.Length > 16 ? trimmed.Substring(0, 16) : trimmed;
        }

        public static HighScoreTable LoadTopScores()
        {
            string json = PlayerPrefs.GetString(TopScoresKey, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return new HighScoreTable();
            }

            try
            {
                HighScoreTable loaded = JsonUtility.FromJson<HighScoreTable>(json);
                return loaded != null && loaded.entries != null ? loaded : new HighScoreTable();
            }
            catch
            {
                return new HighScoreTable();
            }
        }

        public static HighScoreEntry GetBestEntry()
        {
            HighScoreTable table = LoadTopScores();
            return table.entries.Count > 0 ? table.entries[0] : null;
        }

        public static string FormatBestSummary()
        {
            HighScoreEntry best = GetBestEntry();
            if (best == null) return "Best: No record yet";
            return $"Best: {best.playerName} - Lv.{best.level} | {best.score:N0}";
        }

        // Inserts a finished run into the Top 5 table, persists to PlayerPrefs, and reports if a new #1 record was set.
        public static ScoreSubmissionResult RecordRun(string playerName, int level, int score, string styleTitle)
        {
            string cleanName = SanitizePlayerName(playerName);
            HighScoreTable table = LoadTopScores();
            int previousBest = table.entries.Count > 0 ? table.entries[0].score : -1;

            HighScoreEntry newEntry = new HighScoreEntry
            {
                playerName = cleanName,
                level = Mathf.Max(1, level),
                score = Mathf.Max(0, score),
                styleTitle = string.IsNullOrWhiteSpace(styleTitle) ? "Tactician" : styleTitle
            };

            table.entries.Add(newEntry);
            table.entries.Sort((a, b) =>
            {
                int scoreCmp = b.score.CompareTo(a.score);
                return scoreCmp != 0 ? scoreCmp : b.level.CompareTo(a.level);
            });

            if (table.entries.Count > MaxEntries)
            {
                table.entries.RemoveRange(MaxEntries, table.entries.Count - MaxEntries);
            }

            int rank = table.entries.IndexOf(newEntry) + 1;
            bool isNewBest = score > 0 && score > previousBest && rank == 1;

            PlayerPrefs.SetString(TopScoresKey, JsonUtility.ToJson(table));
            PlayerPrefs.Save();

            return new ScoreSubmissionResult(isNewBest, rank, table);
        }

        public static void ResetHighScores()
        {
            PlayerPrefs.DeleteKey(TopScoresKey);
            PlayerPrefs.Save();
        }

        // Maps AI-observed combat patterns into a short readable playstyle title.
        public static string ResolveStyleTitle(PlayerPatternSnapshot snapshot, PlayerStyleProfile priorProfile = null)
        {
            if (!snapshot.hasData)
            {
                return priorProfile != null && !string.IsNullOrEmpty(priorProfile.styleTitle)
                    ? priorProfile.styleTitle
                    : "Challenger";
            }

            bool strongDodgeBias = Mathf.Abs(snapshot.dodgeLeftPercent - 50f) >= 14f;

            if (snapshot.PrefersFarRange)
            {
                return strongDodgeBias ? "Shadow Sniper" : "Sniper";
            }

            if (snapshot.PrefersCloseRange)
            {
                return strongDodgeBias ? "Blitz Rusher" : "Aggressive";
            }

            if (strongDodgeBias || snapshot.recordedDodges >= 5)
            {
                return "Dodger";
            }

            return "Tactician";
        }

        // Loads a player's saved playstyle profile for recognition/titles (never used to buff Level 1 AI).
        public static PlayerStyleProfile LoadPlayerStyleProfile(string playerName)
        {
            string key = ProfilePrefix + SanitizePlayerName(playerName).ToLowerInvariant();
            string json = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;

            try
            {
                return JsonUtility.FromJson<PlayerStyleProfile>(json);
            }
            catch
            {
                return null;
            }
        }

        public static void SavePlayerStyleProfile(string playerName, PlayerPatternSnapshot snapshot, string styleTitle)
        {
            string cleanName = SanitizePlayerName(playerName);
            string key = ProfilePrefix + cleanName.ToLowerInvariant();
            PlayerStyleProfile existing = LoadPlayerStyleProfile(cleanName);

            PlayerStyleProfile updated = new PlayerStyleProfile
            {
                playerName = cleanName,
                dodgeLeftPercent = snapshot.hasData ? snapshot.dodgeLeftPercent : (existing != null ? existing.dodgeLeftPercent : 50f),
                farRangePercent = snapshot.hasData ? snapshot.farRangePercent : (existing != null ? existing.farRangePercent : 50f),
                styleTitle = string.IsNullOrWhiteSpace(styleTitle) ? "Tactician" : styleTitle,
                runsCompleted = (existing != null ? existing.runsCompleted : 0) + 1
            };

            PlayerPrefs.SetString(key, JsonUtility.ToJson(updated));
            PlayerPrefs.Save();
        }
    }
}
