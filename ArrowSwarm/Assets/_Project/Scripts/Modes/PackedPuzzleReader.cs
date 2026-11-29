namespace ArrowSwarm.Modes
{
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using UnityEngine;

    /// <summary>Random access to baked puzzle paths. Coordinates start at the lower left of the board.</summary>
    public sealed class PackedPuzzleReader
    {
        internal const uint ShapesFormat = 0x31585341;
        public const uint ColorShiftFormat = 0x31435341;
        private static readonly Vector2Int[] Steps =
            { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
        private readonly byte[] _bytes;
        private readonly int[] _offsets;
        private readonly bool _colorShift;
        public int Count => _offsets.Length - 1;

        /// <summary>Loads and validates the common offset table for either supported puzzle pack.</summary>
        public PackedPuzzleReader(byte[] bytes)
        {
            _bytes = bytes;
            using var input = new BinaryReader(new MemoryStream(bytes, false));
            uint format = input.ReadUInt32();
            if (format != ShapesFormat && format != ColorShiftFormat) throw new InvalidDataException("Unknown puzzle pack format.");
            _colorShift = format == ColorShiftFormat;
            int count = input.ReadUInt16();
            _offsets = new int[count + 1];
            for (int i = 0; i <= count; i++)
            {
                _offsets[i] = input.ReadInt32();
                if (_offsets[i] < 0 || _offsets[i] > bytes.Length || (i > 0 && _offsets[i] <= _offsets[i - 1]))
                    throw new InvalidDataException("Invalid puzzle pack offsets.");
            }
            if (_offsets[0] != input.BaseStream.Position || _offsets[count] != bytes.Length)
                throw new InvalidDataException("Incomplete puzzle pack.");
        }

        /// <summary>Decodes one puzzle and returns a transient level instance the caller owns.</summary>
        public PuzzleLevel Read(int index)
        {
            int start = _offsets[index], size = _offsets[index + 1] - start;
            using var input = new BinaryReader(new MemoryStream(_bytes, start, size, false));
            string title = Encoding.UTF8.GetString(input.ReadBytes(input.ReadByte()));
            int width = input.ReadByte(), height = input.ReadByte(), count = input.ReadByte();
            Color[] palette = null;
            int turns = 0, orientation = 0;
            if (_colorShift)
            {
                int colors = input.ReadByte();
                if (colors < 2 || colors > 4) throw new InvalidDataException("Invalid Color Shift palette.");
                palette = new Color[colors];
                for (int i = 0; i < colors; i++) palette[i] = ReadColor(input);
                turns = input.ReadByte();
                orientation = input.ReadByte();
            }
            var arrows = new List<PuzzleArrowData>(count);
            for (int i = 0; i < count; i++)
            {
                int id = _colorShift ? input.ReadByte() : 0;
                if (_colorShift && id >= palette.Length) throw new InvalidDataException("Invalid Color Shift arrow color.");
                Color ink = _colorShift ? palette[id] : ReadColor(input);
                arrows.Add(ReadArrow(input, ink, id));
            }
            if (input.BaseStream.Position != size)
                throw new InvalidDataException("Unexpected trailing data in " + title);
            var level = ScriptableObject.CreateInstance<PuzzleLevel>();
            level.name = title;
            level.hideFlags = HideFlags.DontSave;
            level.Author(_colorShift ? GameModeId.ColorShift : GameModeId.Shapes, title, width, height, arrows,
                palette, turns, orientation: orientation);
            return level;
        }

        private static Color ReadColor(BinaryReader input) => new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), 255);

        private static PuzzleArrowData ReadArrow(BinaryReader input, Color color, int id)
        {
            int length = input.ReadByte();
            if (length < 2) throw new InvalidDataException("Missing puzzle arrow neck.");
            var point = new Vector2Int(input.ReadByte(), input.ReadByte());
            var points = new List<Vector2Int>(length) { point };
            int directions = 0;
            for (int i = 0; i < length - 1; i++)
            {
                if ((i & 3) == 0) directions = input.ReadByte();
                point += Steps[directions & 3];
                points.Add(point);
                directions >>= 2;
            }
            return new PuzzleArrowData(points, points[0] - points[1], color, id);
        }
    }
}
