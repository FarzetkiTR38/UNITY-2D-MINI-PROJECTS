namespace ArrowSwarm.Modes
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Explicit ordered campaign assets, with no implicit Defense fallback.</summary>
    [CreateAssetMenu(menuName = "Arrow Swarm/Puzzle Catalog")]
    public sealed class PuzzleCatalog : ScriptableObject
    {
        [SerializeField] private PuzzleLevel[] _levels;
        [SerializeField] private TextAsset _shapesExpansion;
        [SerializeField] private TextAsset _colorShiftExpansion;
        private PackedPuzzleReader _pack;
        private readonly Dictionary<int, PuzzleLevel> _decoded = new Dictionary<int, PuzzleLevel>();

        /// <summary>Number of individually referenced ScriptableObjects at the start of this campaign.</summary>
        public int AuthoredCount => _levels?.Length ?? 0;
        public int Count => AuthoredCount + (Expansion?.Count ?? 0);
        private PackedPuzzleReader Expansion
        {
            get
            {
                var packed = _shapesExpansion != null ? _shapesExpansion : _colorShiftExpansion;
                return packed == null ? null : _pack ?? (_pack = new PackedPuzzleReader(packed.bytes));
            }
        }

        /// <summary>Loads only the requested puzzle. Level numbers are one based.</summary>
        public PuzzleLevel Get(int level)
        {
            if (level < 1) return null;
            if (level <= AuthoredCount) return _levels[level - 1];
            var pack = Expansion;
            int index = level - AuthoredCount - 1;
            if (pack == null || index >= pack.Count) return null;
            if (!_decoded.TryGetValue(level, out var puzzle) || puzzle == null)
                _decoded[level] = puzzle = pack.Read(index);
            return puzzle;
        }

        /// <summary>Reclaims a transient puzzle after gameplay or an editor inspection leaves it.</summary>
        public void ReleaseExpanded(int level)
        {
            if (!_decoded.TryGetValue(level, out var puzzle)) return;
            _decoded.Remove(level);
            DisposePuzzle(puzzle);
        }

        private void OnDisable()
        {
            ClearPackedLevels();
        }

        private void ClearPackedLevels()
        {
            foreach (var puzzle in _decoded.Values) DisposePuzzle(puzzle);
            _decoded.Clear();
            _pack = null;
        }

        private static void DisposePuzzle(PuzzleLevel puzzle)
        {
            if (puzzle == null) return;
            if (Application.isPlaying) Destroy(puzzle);
            else DestroyImmediate(puzzle);
        }

        /// <summary>Assigns authored campaign order.</summary>
        public void Author(PuzzleLevel[] levels) => _levels = levels;

        /// <summary>Assigns the Color Shift extension and invalidates decoded levels after a rebake.</summary>
        public void AuthorColorShiftExpansion(TextAsset packedLevels)
        {
            ClearPackedLevels();
            _colorShiftExpansion = packedLevels;
        }
    }
}
