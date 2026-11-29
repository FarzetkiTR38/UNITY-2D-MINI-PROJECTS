namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using UnityEditor;
    using UnityEngine;

    /// <summary>Bakes the 1,000-level campaign, preserving established asset and save identities.</summary>
    public static partial class ColorShiftCampaignAuthoring
    {
        private const string CatalogPath = ModeAuthoringUtility.Data + "ColorShiftCatalog.asset";
        private const string PackPath = ModeAuthoringUtility.Data + "ColorShiftExpansion.bytes";
        private const string Report = "Captures/ColorShiftFlow";
        private static int _number;
        private static PuzzleLevel[] _originals, _intro;
        private static byte[][] _records;
        private static readonly HashSet<string> Geometries = new HashSet<string>();
        public static string Status { get; private set; } = "Idle";

        /// <summary>Generates one board per editor update and validates the complete run before writing assets.</summary>
        [MenuItem("Arrow Swarm/Puzzles/Build 1000 Color Shift Levels")]
        public static void Begin()
        {
            if (_records != null || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Use an idle Edit Mode session.");
            var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>(CatalogPath);
            if (catalog == null || catalog.AuthoredCount != 50) throw new InvalidOperationException("Expected fifty original Color Shift assets.");
            _originals = new PuzzleLevel[catalog.AuthoredCount];
            for (int i = 0; i < _originals.Length; i++) _originals[i] = catalog.Get(i + 1);
            _intro = new PuzzleLevel[_originals.Length];
            _records = new byte[ColorShiftCampaignGeneration.Count - _originals.Length][];
            _number = 1; Geometries.Clear(); Status = "Generating 0/1000";
            EditorApplication.update += Tick;
            AssemblyReloadEvents.beforeAssemblyReload += Interrupt;
            EditorApplication.playModeStateChanged += PlayModeChanged;
        }

        private static void Tick()
        {
            PuzzleLevel level = null;
            try
            {
                int index = _number - 1;
                var original = index < _originals.Length ? _originals[index] : null;
                level = ColorShiftCampaignGeneration.Create(_number, original != null ? original.Title : "Color Shift " + _number, Geometries);
                Geometries.Add(DenseCampaignVerification.GeometrySignature(level));
                DenseCampaignVerification.AssertLevel(level, index);
                if (original != null) { _intro[index] = level; level = null; }
                else _records[index - _originals.Length] = PackLevel(level);
                Status = "Generating " + _number + "/1000";
                if (_number++ < ColorShiftCampaignGeneration.Count) return;
                Save();
                Finish("PASS: saved 1000 solved Color Shift levels");
            }
            catch (Exception ex) { Finish("FAIL at " + _number + ": " + ex.Message); Debug.LogException(ex); }
            finally { if (level != null) UnityEngine.Object.DestroyImmediate(level); }
        }

        private static void Save()
        {
            using var archive = new MemoryStream();
            using var writer = new BinaryWriter(archive);
            writer.Write(PackedPuzzleReader.ColorShiftFormat);
            writer.Write((ushort)_records.Length);
            int offset = 6 + 4 * (_records.Length + 1);
            foreach (var row in _records) { writer.Write(offset); offset += row.Length; }
            writer.Write(offset);
            foreach (var row in _records) writer.Write(row);
            var bytes = archive.ToArray();
            var reader = new PackedPuzzleReader(bytes);
            for (int i = 0; i < reader.Count; i++)
            {
                var decoded = reader.Read(i);
                try { Replay(decoded); }
                finally { UnityEngine.Object.DestroyImmediate(decoded); }
            }
            var backups = new string[_intro.Length];
            byte[] previous = File.Exists(PackPath) ? File.ReadAllBytes(PackPath) : null;
            var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>(CatalogPath);
            string catalogBackup = EditorJsonUtility.ToJson(catalog);
            var previousPack = AssetDatabase.LoadAssetAtPath<TextAsset>(PackPath);
            int edited = 0;
            try
            {
                File.WriteAllBytes(PackPath, bytes);
                AssetDatabase.ImportAsset(PackPath, ImportAssetOptions.ForceSynchronousImport);
                for (int i = 0; i < _intro.Length; i++)
                {
                    var old = _originals[i]; var next = _intro[i];
                    backups[i] = EditorJsonUtility.ToJson(old); edited++;
                    old.Author(next.Mode, next.Title, next.Width, next.Height, next.Arrows, next.WallColors,
                        next.TurnBudget, old.SourceImage, next.InitialOrientation);
                    EditorUtility.SetDirty(old);
                    AssetDatabase.SaveAssetIfDirty(old);
                }
                catalog.AuthorColorShiftExpansion(AssetDatabase.LoadAssetAtPath<TextAsset>(PackPath));
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            catch
            {
                if (previous != null) { File.WriteAllBytes(PackPath, previous); AssetDatabase.ImportAsset(PackPath); }
                else AssetDatabase.DeleteAsset(PackPath);
                for (int i = 0; i < edited; i++)
                {
                    EditorJsonUtility.FromJsonOverwrite(backups[i], _originals[i]);
                    EditorUtility.SetDirty(_originals[i]); AssetDatabase.SaveAssetIfDirty(_originals[i]);
                }
                EditorJsonUtility.FromJsonOverwrite(catalogBackup, catalog);
                catalog.AuthorColorShiftExpansion(previousPack);
                EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssetIfDirty(catalog);
                throw;
            }
        }

        private static byte[] PackLevel(PuzzleLevel level)
        {
            using var record = new MemoryStream();
            using var writer = new BinaryWriter(record);
            byte[] name = Encoding.UTF8.GetBytes(level.Title);
            writer.Write((byte)name.Length); writer.Write(name);
            writer.Write((byte)level.Width); writer.Write((byte)level.Height); writer.Write((byte)level.Arrows.Count);
            writer.Write((byte)level.WallColors.Length);
            foreach (Color32 c in level.WallColors) { writer.Write(c.r); writer.Write(c.g); writer.Write(c.b); }
            writer.Write((byte)level.TurnBudget); writer.Write((byte)level.InitialOrientation);
            foreach (var arrow in level.Arrows)
            {
                writer.Write((byte)arrow.ColorId); writer.Write((byte)arrow.Points.Count);
                writer.Write((byte)arrow.Head.x); writer.Write((byte)arrow.Head.y);
                for (int start = 1; start < arrow.Points.Count; start += 4)
                {
                    int packed = 0;
                    for (int k = start; k < Mathf.Min(start + 4, arrow.Points.Count); k++)
                    {
                        var step = arrow.Points[k] - arrow.Points[k - 1];
                        int code = (PuzzleRules.WallSide(step) ^ 1);
                        packed |= code << (2 * (k - start));
                    }
                    writer.Write((byte)packed);
                }
            }
            return record.ToArray();
        }

        private static void PlayModeChanged(PlayModeStateChange change)
        { if (change == PlayModeStateChange.ExitingEditMode) Interrupt(); }
        private static void Interrupt() => Finish("ABORT: authoring interrupted before persistence.");
        private static void Finish(string status)
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Interrupt;
            foreach (var level in _intro) if (level != null) UnityEngine.Object.DestroyImmediate(level);
            _intro = _originals = null; _records = null;
            Status = status;
            Debug.Log("[ArrowSwarm] " + status);
        }
    }
}
