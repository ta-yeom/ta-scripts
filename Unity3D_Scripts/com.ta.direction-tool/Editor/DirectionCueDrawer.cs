using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TA.DirectionTool.Editor
{
    [CustomPropertyDrawer(typeof(DirectionCue))]
    public sealed class DirectionCueDrawer : PropertyDrawer
    {
        static readonly string[] Fields = { "label", "frame", "effect", "sound", "anchorPath", "follow", "position", "rotation", "scale", "lifetime" };
        static readonly string[] Labels = { "이벤트 이름", "발생 프레임", "이펙트 프리팹", "사운드", "부착 위치", "부착 위치 추종", "위치 보정", "회전 보정", "크기 배율", "유지 시간(초)" };

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var labelProp = property.FindPropertyRelative("label");
            var frameProp = property.FindPropertyRelative("frame");
            var foldout = new Foldout
            {
                text = FormatHeader(labelProp, frameProp),
                value = property.isExpanded
            };
            foldout.RegisterValueChangedCallback(evt => property.isExpanded = evt.newValue);
            foldout.TrackPropertyValue(labelProp, _ => foldout.text = FormatHeader(labelProp, frameProp));
            foldout.TrackPropertyValue(frameProp, _ => foldout.text = FormatHeader(labelProp, frameProp));

            var fieldsContainer = new VisualElement();
            fieldsContainer.AddToClassList("cue-drawer-fields");
            foldout.Add(fieldsContainer);

            var profile = property.serializedObject.targetObject as DirectionProfile;
            for (int i = 0; i < Fields.Length; i++)
            {
                string field = Fields[i];
                string display = Labels[i];
                var valueProp = property.FindPropertyRelative(field);

                if (field == "anchorPath" && profile != null && profile.character != null)
                {
                    var paths = profile.character.GetComponentsInChildren<Transform>(true)
                        .Select(t => AnimationUtility.CalculateTransformPath(t, profile.character.transform)).ToList();
                    if (!paths.Contains(valueProp.stringValue)) paths.Add(valueProp.stringValue);
                    var names = paths.Select(p => string.IsNullOrEmpty(p) ? "캐릭터 중심" : p).ToList();
                    int selected = Mathf.Max(0, paths.IndexOf(valueProp.stringValue));
                    var dropdown = new DropdownField(display, names, selected);
                    dropdown.RegisterValueChangedCallback(evt =>
                    {
                        int idx = names.IndexOf(evt.newValue);
                        if (idx < 0 || idx >= paths.Count) return;
                        valueProp.serializedObject.Update();
                        valueProp.stringValue = paths[idx];
                        valueProp.serializedObject.ApplyModifiedProperties();
                    });
                    dropdown.TrackPropertyValue(valueProp, prop =>
                    {
                        int idx = paths.IndexOf(prop.stringValue);
                        if (idx >= 0 && idx < names.Count) dropdown.SetValueWithoutNotify(names[idx]);
                    });
                    fieldsContainer.Add(dropdown);
                }
                else
                {
                    var propField = new PropertyField(valueProp, display);
                    propField.BindProperty(valueProp);
                    fieldsContainer.Add(propField);
                }
            }

            return foldout;
        }

        static string FormatHeader(SerializedProperty labelProp, SerializedProperty frameProp) =>
            $"{labelProp.stringValue}  ·  {frameProp.intValue}f";

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            (property.isExpanded ? 11 : 1) * (EditorGUIUtility.singleLineHeight + 4);

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(rect, label, property);
            float oldLabelWidth = EditorGUIUtility.labelWidth;
            bool oldWideMode = EditorGUIUtility.wideMode;
            int oldIndent = EditorGUI.indentLevel;
            try
            {
                rect.height = EditorGUIUtility.singleLineHeight;
                string name = property.FindPropertyRelative("label").stringValue;
                int frame = property.FindPropertyRelative("frame").intValue;
                property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, $"{name}  ·  {frame}f", true);
                if (!property.isExpanded) return;
                EditorGUI.indentLevel = 0;
                EditorGUIUtility.wideMode = true;
                EditorGUIUtility.labelWidth = 115;
                var profile = property.serializedObject.targetObject as DirectionProfile;
                foreach (string field in Fields)
                {
                    rect.y += EditorGUIUtility.singleLineHeight + 4;
                    var value = property.FindPropertyRelative(field);
                    var labelRect = new Rect(rect.x, rect.y, Mathf.Min(130, rect.width * .3f), rect.height);
                    var inputRect = new Rect(labelRect.xMax + 8, rect.y, Mathf.Max(1, rect.xMax - labelRect.xMax - 8), rect.height);
                    EditorGUI.LabelField(labelRect, Labels[System.Array.IndexOf(Fields, field)]);
                    if (field == "anchorPath" && profile != null && profile.character != null)
                    {
                        var paths = profile.character.GetComponentsInChildren<Transform>(true)
                            .Select(t => AnimationUtility.CalculateTransformPath(t, profile.character.transform)).ToList();
                        if (!paths.Contains(value.stringValue)) paths.Add(value.stringValue);
                        var names = paths.Select(p => string.IsNullOrEmpty(p) ? "캐릭터 중심" : p).ToArray();
                        int selected = paths.IndexOf(value.stringValue);
                        int next = EditorGUI.Popup(inputRect, selected, names);
                        if (next >= 0) value.stringValue = paths[next];
                    }
                    else if (value.propertyType == SerializedPropertyType.Vector3)
                    {
                        var vector = value.vector3Value;
                        float width = (inputRect.width - 12) / 3;
                        for (int axis = 0; axis < 3; axis++)
                        {
                            var cell = new Rect(inputRect.x + axis * (width + 6), inputRect.y, width, inputRect.height);
                            EditorGUI.LabelField(new Rect(cell.x, cell.y, 16, cell.height), "XYZ"[axis].ToString());
                            vector[axis] = EditorGUI.FloatField(new Rect(cell.x + 17, cell.y, Mathf.Max(1, cell.width - 17), cell.height), vector[axis]);
                        }
                        value.vector3Value = vector;
                    }
                    else EditorGUI.PropertyField(inputRect, value, GUIContent.none);
                }
            }
            finally { EditorGUI.indentLevel = oldIndent; EditorGUIUtility.labelWidth = oldLabelWidth; EditorGUIUtility.wideMode = oldWideMode; EditorGUI.EndProperty(); }
        }
    }
}
