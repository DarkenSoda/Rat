using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Placeholder readout (timer and cheese counter) so the Day 1 loop can be seen.
    /// To be replaced by the real HUD (timer, cheese counter, eye) with the UI work.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        GUIStyle _style;

        void OnGUI()
        {
            var run = GameRun.Instance;
            if (run == null) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
                _style.normal.textColor = Color.white;
            }

            int seconds = Mathf.CeilToInt(run.TimeLeft);
            string text = $"{seconds / 60}:{seconds % 60:00}    Cheese {run.Delivered}/{run.cheeseRequired}";
            if (run.State == RunState.Won) text += "    HOME!";
            else if (run.State == RunState.TimeUp) text += "    MORNING";

            GUI.Label(new Rect(0, 8, Screen.width, 36), text, _style);
        }
    }
}
