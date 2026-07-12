using UnityEditor;

namespace DemonDragon.Climb2D.Editor
{
	[CustomEditor(typeof(RigidClimbPath2D))]
	[CanEditMultipleObjects]
	public class RigidClimbPath2DEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			EditorGUI.BeginChangeCheck();
			base.OnInspectorGUI();
			if (EditorGUI.EndChangeCheck())
				foreach (var t in targets)
					((RigidClimbPath2D)t).RebuildForEditor();
		}
	}
}
