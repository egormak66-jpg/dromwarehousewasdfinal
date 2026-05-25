using UnityEditor;
using UnityEngine;

namespace RageRunGames.EasyFlyingSystem
{
    [CustomEditor(typeof(EgorDroneBrain))] // <-- Исправлено: теперь работает с новым мозгом
    public class FlyControllerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector(); // Показывает все поля из EgorDroneBrain

            EgorDroneBrain brain = (EgorDroneBrain)target;

            GUILayout.Space(10);
            GUI.color = Color.yellow;
            GUILayout.Label("ML-Agents Drone Controller", EditorStyles.boldLabel);
            GUI.color = Color.white;

            if (GUILayout.Button("🔄 Reset Episode"))
            {
                brain.EndEpisode(); // Перезапускает эпизод вручную
            }

            if (GUILayout.Button("🎮 Test Heuristic (WASD + Space/Ctrl)"))
            {
                Debug.Log("Heuristic mode enabled. Use WASD to move, Space/LeftCtrl for up/down.");
            }

            GUILayout.Space(10);
            EditorGUILayout.HelpBox("Make sure 'Decision Requester' and 'Behavior Parameters' are attached.", MessageType.Info);
        }
    }
}