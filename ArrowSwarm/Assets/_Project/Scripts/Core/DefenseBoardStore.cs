namespace ArrowSwarm.Core
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Arrow;
    using UnityEngine;

    /// <summary>Keeps the most recently opened Defense board separately from live attempt and player progress.</summary>
    internal sealed class DefenseBoardStore
    {
        internal const string PreferenceKey = "ArrowSwarm_DefenseBoard";
        private const int SchemaVersion = 1;
        private readonly bool _persistent;
        private string _savedBoard;

        internal DefenseBoardStore(bool persistent)
        {
            _persistent = persistent;
        }

        internal void Clear() => _savedBoard = null;

        internal LevelGenerator.LevelData Load(int level, GameConfig config)
        {
            string json = _savedBoard ?? (_persistent ? PlayerPrefs.GetString(PreferenceKey) : "");
            var map = config.GetMapForLevel(level);
            if (map != null && TryRestore(json, level, map, config.ArrowColors?.Length ?? 0, out var restored))
            {
                // Deserialization gives each attempt its own placements and wave arrays.
                _savedBoard = json;
                return restored;
            }

            var generated = LevelGenerator.Generate(level, config);
            if (!generated.IsValid) return generated;

            // Replace the previous board only after a playable board has been generated.
            _savedBoard = JsonUtility.ToJson(new Snapshot
            {
                version = SchemaVersion,
                mapIndex = generated.Map.MapIndex,
                width = generated.Map.GridWidth,
                height = generated.Map.GridHeight,
                parameters = generated.Params,
                placements = generated.ArrowPlacements,
                generationAttempts = generated.GenerationAttempts
            });
            if (_persistent) Save();
            return generated;
        }

        private void Save()
        {
            try
            {
                PlayerPrefs.SetString(PreferenceKey, _savedBoard);
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException error)
            {
                Debug.LogWarning($"[ArrowSwarm] Could not save the Defense board locally: {error.Message}");
            }
        }

        private static bool TryRestore(string json, int level, MapData map, int paletteSize, out LevelGenerator.LevelData board)
        {
            board = default;
            if (string.IsNullOrEmpty(json)) return false;

            Snapshot snapshot;
            try { snapshot = JsonUtility.FromJson<Snapshot>(json); }
            catch (ArgumentException) { return false; }

            if (snapshot == null || snapshot.version != SchemaVersion || snapshot.parameters.Level != level ||
                snapshot.mapIndex != map.MapIndex || snapshot.width != map.GridWidth || snapshot.height != map.GridHeight ||
                !HasValidWaves(snapshot.parameters) ||
                !HasValidPlacements(snapshot.placements, map, paletteSize)) return false;

            board = new LevelGenerator.LevelData
            {
                Level = level,
                Params = snapshot.parameters,
                Map = map,
                ArrowPlacements = snapshot.placements,
                IsValid = true,
                GenerationAttempts = snapshot.generationAttempts
            };
            return true;
        }

        private static bool HasValidWaves(LevelParams parameters)
        {
            var waves = parameters.WaveConfig.Waves;
            if (waves == null || waves.Length == 0 || parameters.MobSpeed <= 0f || parameters.SpawnInterval <= 0f ||
                parameters.WaveConfig.WavePauseDuration < 0f) return false;
            foreach (var wave in waves)
                if (wave.MobCount < 1 || wave.MobHP < 1) return false;
            return true;
        }

        private static bool HasValidPlacements(List<SolvabilityChecker.ArrowPlacement> placements, MapData map, int paletteSize)
        {
            if (placements == null || placements.Count == 0) return false;
            var occupied = new bool[map.GridWidth, map.GridHeight];
            foreach (var arrow in placements)
            {
                if (arrow.PathPoints == null || arrow.PathPoints.Count < 2 ||
                    arrow.HeadDirection < ArrowDirection.Up || arrow.HeadDirection > ArrowDirection.Right ||
                    (paletteSize > 1 && (arrow.ColorIndex < 0 || arrow.ColorIndex >= paletteSize))) return false;

                for (int i = 0; i < arrow.PathPoints.Count; i++)
                {
                    var point = arrow.PathPoints[i];
                    if (point.x < 0 || point.x >= map.GridWidth || point.y < 0 || point.y >= map.GridHeight ||
                        occupied[point.x, point.y]) return false;
                    if (i > 0)
                    {
                        var step = point - arrow.PathPoints[i - 1];
                        if (Mathf.Abs(step.x) + Mathf.Abs(step.y) != 1) return false;
                    }
                    occupied[point.x, point.y] = true;
                }
            }
            return true;
        }

        [Serializable]
        private sealed class Snapshot
        {
            public int version, mapIndex, width, height, generationAttempts;
            public LevelParams parameters;
            public List<SolvabilityChecker.ArrowPlacement> placements;
        }
    }
}
