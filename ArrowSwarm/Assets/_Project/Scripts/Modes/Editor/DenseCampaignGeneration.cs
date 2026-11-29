namespace ArrowSwarm.Modes.Editor
{
    using UnityEngine;

    /// <summary>Deterministic dense puzzle factories; asset persistence is handled separately.</summary>
    public static class DenseCampaignGeneration
    {
        /// <summary>Samples the cropped Shapes-only layout once for each complete 2x2 tile.</summary>
        public static Color SampleShape(int index, int x, int y, int width, int height)
            => ShapesRevision3Generation.Sample(index, x, y, width, height);

        /// <summary>Creates one fully covered Shapes level, including varied inward-facing heads.</summary>
        public static PuzzleLevel CreateShape(int index) => ShapesRevision3Generation.Create(index);

        /// <summary>Creates a Color Shift board from the active campaign recipe.</summary>
        public static PuzzleLevel CreateColorShift(int index)
        {
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<PuzzleLevel>(
                ModeAuthoringUtility.Data + "ColorShift_" + (index + 1) + ".asset");
            return ColorShiftCampaignGeneration.Create(index + 1, existing == null ? "Color Shift " + (index + 1) : existing.Title);
        }
    }
}
