using UnityEditor;

namespace DemonDragon.Climb2D.Editor
{
	[CustomEditor(typeof(SegmentedClimbPath2D))]
	[CanEditMultipleObjects]
	public class SegmentedClimbPath2DEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			EditorGUI.BeginChangeCheck();
			base.OnInspectorGUI();
			if (EditorGUI.EndChangeCheck())
				foreach (var t in targets)
					((SegmentedClimbPath2D)t).RebuildForEditor();
		}
	}
}
