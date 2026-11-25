namespace ArrowSwarm.Audio
{
    using UnityEngine;

    /// <summary>Inspector-authored note ladder for consecutive kills by one arrow (do-re-mi...).</summary>
    public partial class SFXLibrary
    {
        [Header("--- Combo Ladder ---")]
        [Tooltip("Semitone offset per consecutive kill of one arrow; the last note holds for longer chains.")]
        [SerializeField] private int[] _comboSemitones = { 0, 2, 4, 5, 7, 9, 11, 12 };

        /// <summary>Exact pitch for the given 1-based kill step of one arrow (major scale, capped at the top note).</summary>
        /// <summary>Number of notes on the combo ladder.</summary>
        public int ComboSteps => _comboSemitones != null ? _comboSemitones.Length : 0;

        public float GetComboPitch(int step)
        {
            if (_comboSemitones == null || _comboSemitones.Length == 0 || step <= 0) return 1f;
            int semitone = _comboSemitones[Mathf.Min(step, _comboSemitones.Length) - 1];
            return Mathf.Pow(2f, semitone / 12f);
        }
    }
}
