namespace ArrowSwarm.Modes.Editor
{
    using ArrowSwarm.Core;
    using UnityEditor;
    using UnityEngine;

    /// <summary>Shows authored puzzle data and links to the existing level editor.</summary>
    public static class MapPuzzlePreviewInspector
    {
        /// <summary>Draws details for the selected puzzle and its Scene View preview.</summary>
        public static void DrawDetails(MapSceneController controller)
        {
            var level = controller.GetPreviewCatalog()?.Get(controller.PuzzlePreviewLevel);
            if (level == null)
            {
                EditorGUILayout.HelpBox("No level is available for this mode.", MessageType.Warning);
                return;
            }

            string details = $"{level.Title} · {level.Arrows.Count} arrows";
            if (controller.PreviewMode == GameModeId.ColorShift) details += $" · {level.TurnBudget} rotations";
            EditorGUILayout.LabelField(details, EditorStyles.wordWrappedLabel);
            if (Application.isPlaying) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Frame Puzzle")) PuzzleEditorPreview.Show(level);
                if (GUILayout.Button("Open Level Asset"))
                {
                    Selection.activeObject = level;
                    ShapeLevelEditorWindow.Open();
                }
            }
        }
    }
}
