using UnityEditor;
using UnityEngine;

namespace DemonDragon.Climb2D.Editor
{
	[CustomEditor(typeof(ChainGenerator2D))]
	[CanEditMultipleObjects]
	public class ChainGenerator2DEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			EditorGUI.BeginChangeCheck();
			base.OnInspectorGUI();
			bool changed = EditorGUI.EndChangeCheck();

			bool generate = GUILayout.Button("Generate");
			EditorGUILayout.Space(5);
			bool clear = GUILayout.Button("Clear Segments");

			foreach (var t in targets)
			{
				var generator = (ChainGenerator2D)t;
				if (changed) generator.AutoUpdate();
				if (generate) generator.Generate();
				if (clear) generator.Clear();
			}
		}
	}
}
