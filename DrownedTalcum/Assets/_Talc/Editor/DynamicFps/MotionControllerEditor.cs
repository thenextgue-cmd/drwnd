using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom inspector for <see cref="MotionController"/>.
/// Groups settings into foldouts, greys out options that are currently
/// inactive, and adds a few quality-of-life buttons.
///
/// Place this file inside a folder named "Editor" (e.g. Assets/Editor/).
/// </summary>
[CustomEditor(typeof(MotionController))]
[CanEditMultipleObjects]
public class MotionControllerEditor : Editor
{
	// ─────────────────────────────────────────────────────────────
	//  Serialized properties
	// ─────────────────────────────────────────────────────────────
	private SerializedProperty updateMethod;

	private SerializedProperty moveSway;
	private SerializedProperty moveX;
	private SerializedProperty inverseMoveX;
	private SerializedProperty maxMoveX;
	private SerializedProperty moveAmountX;
	private SerializedProperty smoothMoveX;

	private SerializedProperty moveY;
	private SerializedProperty inverseMoveY;
	private SerializedProperty maxMoveY;
	private SerializedProperty moveAmountY;
	private SerializedProperty smoothMoveY;

	private SerializedProperty tiltSway;
	private SerializedProperty calculateCharacterMovement;

	private SerializedProperty rotationX;
	private SerializedProperty inverseRotationX;
	private SerializedProperty maxXrotation;
	private SerializedProperty rotationAmountX;
	private SerializedProperty smoothRotationX;

	private SerializedProperty rotationY;
	private SerializedProperty inverseRotationY;
	private SerializedProperty maxYrotation;
	private SerializedProperty rotationAmountY;
	private SerializedProperty smoothRotationY;

	private SerializedProperty rotationZ;
	private SerializedProperty inverseRotationZ;
	private SerializedProperty maxZrotation;
	private SerializedProperty rotationAmountZ;
	private SerializedProperty smoothRotationZ;

	// ─────────────────────────────────────────────────────────────
	//  Foldout state
	// ─────────────────────────────────────────────────────────────
	private bool generalFoldout   = true;
	private bool moveSwayFoldout  = true;
	private bool moveXFoldout     = true;
	private bool moveYFoldout     = true;
	private bool tiltSwayFoldout  = true;
	private bool rotationXFoldout = true;
	private bool rotationYFoldout;
	private bool rotationZFoldout;

	// ─────────────────────────────────────────────────────────────
	//  Cached style / reflection
	// ─────────────────────────────────────────────────────────────
	private static GUIStyle headerStyle;

	private static GUIStyle HeaderStyle
	{
		get
		{
			if (headerStyle == null)
			{
				headerStyle = new GUIStyle(EditorStyles.foldout)
				{
					fontStyle = FontStyle.Bold,
					fontSize  = 12
				};
			}
			return headerStyle;
		}
	}

	private FieldInfo motionTriggerField;

	// ─────────────────────────────────────────────────────────────
	//  Setup
	// ─────────────────────────────────────────────────────────────
	private void OnEnable()
	{
		updateMethod = serializedObject.FindProperty("updateMethod");

		moveSway     = serializedObject.FindProperty("moveSway");
		moveX        = serializedObject.FindProperty("moveX");
		inverseMoveX = serializedObject.FindProperty("inverseMoveX");
		maxMoveX     = serializedObject.FindProperty("maxMoveX");
		moveAmountX  = serializedObject.FindProperty("moveAmountX");
		smoothMoveX  = serializedObject.FindProperty("smoothMoveX");

		moveY        = serializedObject.FindProperty("moveY");
		inverseMoveY = serializedObject.FindProperty("inverseMoveY");
		maxMoveY     = serializedObject.FindProperty("maxMoveY");
		moveAmountY  = serializedObject.FindProperty("moveAmountY");
		smoothMoveY  = serializedObject.FindProperty("smoothMoveY");

		tiltSway                   = serializedObject.FindProperty("tiltSway");
		calculateCharacterMovement = serializedObject.FindProperty("calculateCharacterMovement");

		rotationX          = serializedObject.FindProperty("rotationX");
		inverseRotationX   = serializedObject.FindProperty("inverseRotationX");
		maxXrotation       = serializedObject.FindProperty("maxXrotation");
		rotationAmountX    = serializedObject.FindProperty("rotationAmountX");
		smoothRotationX    = serializedObject.FindProperty("smoothRotationX");

		rotationY          = serializedObject.FindProperty("rotationY");
		inverseRotationY   = serializedObject.FindProperty("inverseRotationY");
		maxYrotation       = serializedObject.FindProperty("maxYrotation");
		rotationAmountY    = serializedObject.FindProperty("rotationAmountY");
		smoothRotationY    = serializedObject.FindProperty("smoothRotationY");

		rotationZ          = serializedObject.FindProperty("rotationZ");
		inverseRotationZ   = serializedObject.FindProperty("inverseRotationZ");
		maxZrotation       = serializedObject.FindProperty("maxZrotation");
		rotationAmountZ    = serializedObject.FindProperty("rotationAmountZ");
		smoothRotationZ    = serializedObject.FindProperty("smoothRotationZ");

		motionTriggerField = typeof(MotionController).GetField(
			"motionTrigger",
			BindingFlags.Instance | BindingFlags.NonPublic);
	}

	// ─────────────────────────────────────────────────────────────
	//  Inspector
	// ─────────────────────────────────────────────────────────────
	public override void OnInspectorGUI()
	{
		serializedObject.Update();

		DrawGeneralSection();
		DrawMoveSwaySection();
		DrawTiltSwaySection();

		DrawRotationSection(
			"X Rotation", ref rotationXFoldout,
			rotationX, inverseRotationX, maxXrotation, rotationAmountX, smoothRotationX);

		DrawRotationSection(
			"Y Rotation", ref rotationYFoldout,
			rotationY, inverseRotationY, maxYrotation, rotationAmountY, smoothRotationY);

		DrawRotationSection(
			"Z Rotation", ref rotationZFoldout,
			rotationZ, inverseRotationZ, maxZrotation, rotationAmountZ, smoothRotationZ);

		DrawFooter();
		DrawRuntimeSection();

		serializedObject.ApplyModifiedProperties();
	}

	// ─────────────────────────────────────────────────────────────
	//  Sections
	// ─────────────────────────────────────────────────────────────
	private void DrawGeneralSection()
	{
		generalFoldout = DrawHeader("General Settings", generalFoldout);
		if (!generalFoldout) return;

		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(
			updateMethod,
			new GUIContent("Update Method", "Which Unity update loop drives the motion."));
		EditorGUI.indentLevel--;
	}

	private void DrawMoveSwaySection()
	{
		moveSwayFoldout = DrawHeader("Movement Sway Motion", moveSwayFoldout);
		if (!moveSwayFoldout) return;

		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(moveSway);

		using (new EditorGUI.DisabledScope(!moveSway.boolValue))
		{
			EditorGUI.indentLevel++;

			DrawMoveAxis(
				"X Axis", ref moveXFoldout,
				moveX, inverseMoveX, maxMoveX, moveAmountX, smoothMoveX);

			DrawMoveAxis(
				"Y Axis", ref moveYFoldout,
				moveY, inverseMoveY, maxMoveY, moveAmountY, smoothMoveY);

			EditorGUI.indentLevel--;
		}

		EditorGUI.indentLevel--;
	}

	private void DrawMoveAxis(
		string title,
		ref bool foldout,
		SerializedProperty enabledProp,
		SerializedProperty inverseProp,
		SerializedProperty maxProp,
		SerializedProperty amountProp,
		SerializedProperty smoothProp)
	{
		foldout = EditorGUILayout.Foldout(foldout, title, true);
		if (!foldout) return;

		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(enabledProp, new GUIContent("Enabled"));

		using (new EditorGUI.DisabledScope(!enabledProp.boolValue))
		{
			EditorGUI.indentLevel++;

			EditorGUILayout.PropertyField(inverseProp, new GUIContent("Inverse",         "Flip the direction of this axis."));
			EditorGUILayout.PropertyField(maxProp,     new GUIContent("Max Amount",      "Clamp for the positional offset on this axis."));
			EditorGUILayout.PropertyField(amountProp,  new GUIContent("Move Amount",     "How far the object moves per unit of mouse input."));
			EditorGUILayout.PropertyField(smoothProp,  new GUIContent("Smooth Amount",   "How quickly this axis catches up."));

			EditorGUI.indentLevel--;
		}

		EditorGUI.indentLevel--;
	}

	private void DrawTiltSwaySection()
	{
		tiltSwayFoldout = DrawHeader("Tilt Sway Motion", tiltSwayFoldout);
		if (!tiltSwayFoldout) return;

		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(tiltSway);

		using (new EditorGUI.DisabledScope(!tiltSway.boolValue))
		{
			EditorGUI.indentLevel++;
			EditorGUILayout.PropertyField(
				calculateCharacterMovement,
				new GUIContent("Calculate Character Movement",
				"Hook for scaling the tilt based on character movement."));
			EditorGUI.indentLevel--;
		}

		if (!tiltSway.boolValue)
		{
			EditorGUILayout.HelpBox(
				"Tilt Sway is disabled — the rotation sections below will have no effect.",
				MessageType.Info);
		}

		EditorGUI.indentLevel--;
	}

	private void DrawRotationSection(
		string title,
		ref bool foldout,
		SerializedProperty enabledProp,
		SerializedProperty inverseProp,
		SerializedProperty maxProp,
		SerializedProperty amountProp,
		SerializedProperty smoothProp)
	{
		foldout = DrawHeader(title, foldout);
		if (!foldout) return;

		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(enabledProp);

		using (new EditorGUI.DisabledScope(!enabledProp.boolValue))
		{
			EditorGUI.indentLevel++;

			EditorGUILayout.PropertyField(inverseProp, new GUIContent("Inverse",         "Flip the direction of this axis."));
			EditorGUILayout.PropertyField(maxProp,     new GUIContent("Max Rotation",    "Maximum tilt in degrees."));
			EditorGUILayout.PropertyField(amountProp,  new GUIContent("Rotation Amount", "How much mouse input contributes to the tilt."));
			EditorGUILayout.PropertyField(smoothProp,  new GUIContent("Smooth Rotation", "How quickly the tilt settles."));

			EditorGUI.indentLevel--;
		}

		EditorGUI.indentLevel--;
	}

	// ─────────────────────────────────────────────────────────────
	//  Footer / runtime helpers
	// ─────────────────────────────────────────────────────────────
	private void DrawFooter()
	{
		EditorGUILayout.Space(10f);
		DrawLine();

		using (new EditorGUILayout.HorizontalScope())
		{
			if (GUILayout.Button("Reset To Defaults", GUILayout.Height(22f)))
			{
				if (EditorUtility.DisplayDialog(
					"Reset Motion Controller",
					"Reset all motion settings to their default values?",
					"Reset", "Cancel"))
				{
					ResetToDefaults();
				}
			}

			if (GUILayout.Button("Collapse All", GUILayout.Height(22f), GUILayout.Width(100f)))
			{
				generalFoldout   = false;
				moveSwayFoldout  = false;
				moveXFoldout     = false;
				moveYFoldout     = false;
				tiltSwayFoldout  = false;
				rotationXFoldout = false;
				rotationYFoldout = false;
				rotationZFoldout = false;
				GUI.FocusControl(null);
			}
		}
	}

	private void ResetToDefaults()
	{
		updateMethod.enumValueIndex = (int)MotionController.UpdateMethod.LateUpdate;

		moveSway.boolValue = false;

		moveX.boolValue        = true;
		inverseMoveX.boolValue = false;
		maxMoveX.floatValue    = 0.05f;
		moveAmountX.floatValue = 0.05f;
		smoothMoveX.floatValue = 6f;

		moveY.boolValue        = true;
		inverseMoveY.boolValue = false;
		maxMoveY.floatValue    = 0.05f;
		moveAmountY.floatValue = 0.05f;
		smoothMoveY.floatValue = 6f;

		tiltSway.boolValue                   = true;
		calculateCharacterMovement.boolValue = true;

		rotationX.boolValue        = true;
		inverseRotationX.boolValue = false;
		maxXrotation.floatValue    = 5f;
		rotationAmountX.floatValue = 5f;
		smoothRotationX.floatValue = 4f;

		rotationY.boolValue        = true;
		inverseRotationY.boolValue = false;
		maxYrotation.floatValue    = 10f;
		rotationAmountY.floatValue = 5f;
		smoothRotationY.floatValue = 4f;

		rotationZ.boolValue        = true;
		inverseRotationZ.boolValue = false;
		maxZrotation.floatValue    = 10f;
		rotationAmountZ.floatValue = 5f;
		smoothRotationZ.floatValue = 4f;

		// ApplyModifiedProperties() in OnInspectorGUI handles undo + dirtying.
	}

	private void DrawRuntimeSection()
	{
		if (!Application.isPlaying) return;
		if (targets.Length != 1) return;
		if (motionTriggerField == null) return;

		EditorGUILayout.Space(6f);
		DrawLine();

		var controller = (MotionController)target;
		bool current   = (bool)motionTriggerField.GetValue(controller);

		EditorGUILayout.LabelField("Runtime", EditorStyles.boldLabel);

		EditorGUI.BeginChangeCheck();
		bool next = EditorGUILayout.Toggle(
			new GUIContent("Motion Trigger", "Master on/off switch for the motion effect while playing."),
			current);

		if (EditorGUI.EndChangeCheck())
		{
			Undo.RecordObject(controller, "Toggle Motion Trigger");
			motionTriggerField.SetValue(controller, next);
			EditorUtility.SetDirty(controller);
		}
	}

	// ─────────────────────────────────────────────────────────────
	//  Drawing helpers
	// ─────────────────────────────────────────────────────────────
	private static bool DrawHeader(string title, bool state)
	{
		EditorGUILayout.Space(8f);
		return EditorGUILayout.Foldout(state, title, true, HeaderStyle);
	}

	private static void DrawLine()
	{
		var rect = EditorGUILayout.GetControlRect(false, 1f);
		EditorGUI.DrawRect(rect, EditorGUIUtility.isProSkin
			? new Color(0.1f, 0.1f, 0.1f, 0.6f)
			: new Color(0.6f, 0.6f, 0.6f, 0.6f));
	}
}