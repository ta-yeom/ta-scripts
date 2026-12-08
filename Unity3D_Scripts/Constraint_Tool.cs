using UnityEngine;
using UnityEditor;
using UnityEngine.Animations;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

public class ConstraintToolWindow : EditorWindow
{
    private enum ProcessType
    {
        None,
        Type2FemaleL,
        Type2FemaleM,
        Type2MaleL
    }

    private Object targetObject = null;
    private bool isFBX = false;
    private DefaultAsset savePathAsset = null;
    private string savePath = string.Empty;
    private ProcessType currProcessType = ProcessType.None;

    [MenuItem("Tools/Constraint Tool")]
    public static void ShowWindow()
    {
        GetWindow<ConstraintToolWindow>("Constraint Tool");
    }

    void OnGUI()
    {
        GUILayout.Label("FBX Constraint Processing Tool", EditorStyles.boldLabel);
        targetObject = EditorGUILayout.ObjectField("Target FBX Object", targetObject, typeof(GameObject), true);
        if (targetObject != null)
        {
            string _objectPath = AssetDatabase.GetAssetPath(targetObject);
            isFBX = AssetImporter.GetAtPath(_objectPath) as ModelImporter != null;
        }
        else { isFBX = false; }

        savePathAsset = (DefaultAsset)EditorGUILayout.ObjectField("Prefab Save Path", savePathAsset, typeof(DefaultAsset), false);
        if (savePathAsset != null)
        {
            string _filePath = AssetDatabase.GetAssetPath(savePathAsset);
            if (AssetDatabase.IsValidFolder(_filePath))
                savePath = _filePath;
            else
                Debug.LogWarning("Selected asset is not a valid folder.");
        }
        else { savePath = string.Empty; }

        currProcessType = (ProcessType)EditorGUILayout.EnumPopup("Current Process Type", currProcessType);
        GUILayout.Space(20);
        GUI.enabled = (targetObject != null) && (isFBX) && (savePath != string.Empty) && (currProcessType != ProcessType.None);
        if (GUILayout.Button("Process FBX"))
        {
            ProcessFBX((GameObject)targetObject, savePath, currProcessType);
        }
        GUI.enabled = true;
    }

    void ProcessFBX(GameObject _targetObject, string _savePath, ProcessType _currProcessType)
    {
        // FBX Import 설정 변경 (프로젝트 에셋에 대해)
        string assetPath = AssetDatabase.GetAssetPath(_targetObject);
        if (!string.IsNullOrEmpty(assetPath))
        {
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer != null)
            {
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.isReadable = true;
                importer.weldVertices = false;

                string _pName = "legacyComputeAllNormalsFromSmoothingGroupsWhenMeshHasBlendShapes";
                PropertyInfo prop = importer.GetType().GetProperty(_pName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                prop.SetValue(importer, true);

                importer.importBlendShapeNormals = ModelImporterNormals.Import;

                // Normals 설정
                importer.importNormals = ModelImporterNormals.Import;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                // smoothingAngle 및 tangentCalculationMode는 SerializedObject로 설정
                SerializedObject so = new SerializedObject(importer);
                SerializedProperty smoothingAngleProp = so.FindProperty("m_SmoothingAngle");
                if (smoothingAngleProp != null)
                    smoothingAngleProp.floatValue = 60f;
                SerializedProperty tangentModeProp = so.FindProperty("m_TangentCalculationMode");
                if (tangentModeProp != null)
                    tangentModeProp.intValue = 1; // 1: Calculate MikkTSpace
                so.ApplyModifiedProperties();

                importer.importAnimation = true;
                importer.resampleCurves = false;
                importer.SaveAndReimport();
            }
        }

        GameObject instance;
        bool _isInstantiated = false;
        if (EditorUtility.IsPersistent(_targetObject))
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(_targetObject);
            _isInstantiated = true;
            Debug.Log($"{_targetObject.name} instantiated from asset.");
        }
        else
        {
            instance = _targetObject;
        }

        if (PrefabUtility.IsPartOfPrefabInstance(instance))
        {
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Debug.Log("Prefab instance completely unpacked.");
        }

        Transform selectedTransform = instance.transform;
        List<string> missingMessages = new List<string>();

        // 공통 작업 (본 재배치 및 Constraint 적용)
        Transform targetLUpperArmTwist = FindChildRecursive(selectedTransform, "Bone L UpperArm Twist");
        if (targetLUpperArmTwist != null)
        {
            Transform leftClavicle = FindChildRecursive(selectedTransform, "Bip001 L Clavicle");
            if (leftClavicle != null)
            {
                targetLUpperArmTwist.SetParent(leftClavicle, true);
                targetLUpperArmTwist.SetSiblingIndex(0);
                Debug.Log($"Reparented {targetLUpperArmTwist.name} under {leftClavicle.name}");
            }
            else missingMessages.Add("Bip001 L Clavicle");
        }
        else missingMessages.Add("Bone L UpperArm Twist (Constraint)");

        Transform targetRUpperArmTwist = FindChildRecursive(selectedTransform, "Bone R UpperArm Twist");
        if (targetRUpperArmTwist != null)
        {
            Transform rightClavicle = FindChildRecursive(selectedTransform, "Bip001 R Clavicle");
            if (rightClavicle != null)
            {
                targetRUpperArmTwist.SetParent(rightClavicle, true);
                targetRUpperArmTwist.SetSiblingIndex(0);
                Debug.Log($"Reparented {targetRUpperArmTwist.name} under {rightClavicle.name}");
            }
            else missingMessages.Add("Bip001 R Clavicle");
        }
        else missingMessages.Add("Bone R UpperArm Twist (Constraint)");

        Transform targetLThighTwist = FindChildRecursive(selectedTransform, "Bip001 LThighTwist");
        if (targetLThighTwist != null)
        {
            AddLookAtConstraintToTarget(targetLThighTwist, "Bip001 Pelvis", "Bip001 L Calf", new Vector3(-90f, 90f, 0f));
        }
        else missingMessages.Add("Bip001 LThighTwist");

        Transform targetRThighTwist = FindChildRecursive(selectedTransform, "Bip001 RThighTwist");
        if (targetRThighTwist != null)
        {
            AddLookAtConstraintToTarget(targetRThighTwist, "Bip001 Pelvis", "Bip001 R Calf", new Vector3(90f, 90f, 0f));
        }
        else missingMessages.Add("Bip001 RThighTwist");

        // 타입별 작업
        Transform targetLChest = FindChildRecursive(selectedTransform, "Bone L Chest");
        if (targetLChest == null)
            missingMessages.Add("Bone L Chest");
        Transform targetRChest = FindChildRecursive(selectedTransform, "Bone R Chest");
        if (targetRChest == null)
            missingMessages.Add("Bone R Chest");

        switch (_currProcessType)
        {
            case ProcessType.Type2FemaleM:
                {
                    Transform leftElbow = FindChildRecursive(selectedTransform, "Bone L Elbow");
                    if (leftElbow != null)
                    {
                        AddRotationConstraintToTarget(leftElbow, new string[] { "Bip001 L UpperArm", "Bip001 L Forearm" }, new float[] { 1f, 1f }, Vector3.zero, false);
                    }
                    else missingMessages.Add("Bone L Elbow");

                    Transform rightElbow = FindChildRecursive(selectedTransform, "Bone R Elbow");
                    if (rightElbow != null)
                    {
                        AddRotationConstraintToTarget(rightElbow, new string[] { "Bip001 R UpperArm", "Bip001 R Forearm" }, new float[] { 1f, 1f }, Vector3.zero, false);
                    }
                    else missingMessages.Add("Bone R Elbow");

                    Transform leftHip = FindChildRecursive(selectedTransform, "Bone L Hip");
                    if (leftHip != null)
                    {
                        AddRotationConstraintToTarget(leftHip, new string[] { "Point L Hip", "Bip001 LThighTwist" }, new float[] { 0.7f, 1f }, Vector3.zero, false);
                    }
                    else missingMessages.Add("Bone L Hip");

                    Transform rightHip = FindChildRecursive(selectedTransform, "Bone R Hip");
                    if (rightHip != null)
                    {
                        AddRotationConstraintToTarget(rightHip, new string[] { "Point R Hip", "Bip001 RThighTwist" }, new float[] { 0.7f, 1f }, Vector3.zero, false);
                    }
                    else missingMessages.Add("Bone R Hip");

                    Transform leftSartorius = FindChildRecursive(selectedTransform, "Bone L Sartorius");
                    if (leftSartorius != null)
                    {
                        AddLookAtConstraintToTarget(leftSartorius, "Bip001 Spine", "Point L Thigh", new Vector3(135, 90, 0), true);
                    }
                    else missingMessages.Add("Bone L Sartorius");

                    Transform rightSartorius = FindChildRecursive(selectedTransform, "Bone R Sartorius");
                    if (rightSartorius != null)
                    {
                        AddLookAtConstraintToTarget(rightSartorius, "Bip001 Spine", "Point R Thigh", new Vector3(-139, 90, 0), true);
                    }
                    else missingMessages.Add("Bone R Sartorius");

                    Transform leftSideHip = FindChildRecursive(selectedTransform, "Bone L sidehip");
                    if (leftSideHip != null)
                    {
                        AddLookAtConstraintToTarget(leftSideHip, "Bip001 Spine", "Point L side Thigh", new Vector3(180, 90, 0), true);
                    }
                    else missingMessages.Add("Bone L sidehip");

                    Transform rightSideHip = FindChildRecursive(selectedTransform, "Bone R sidehip");
                    if (rightSideHip != null)
                    {
                        AddLookAtConstraintToTarget(rightSideHip, "Bip001 Spine", "Point R side Thigh", new Vector3(0, 90, 0), true);
                    }
                    else missingMessages.Add("Bone R sidehip");

                    if (targetLChest != null)
                    {
                        AddLookAtConstraintToTarget(targetLChest, "Bip001 Spine2", "Point L Chest End", new Vector3(70, 90, 0), true);
                    }
                    if (targetRChest != null)
                    {
                        AddLookAtConstraintToTarget(targetRChest, "Bip001 Spine2", "Point R Chest End", new Vector3(106.5f, 89.5f, 0f), true);
                    }
                    if (targetLUpperArmTwist != null)
                    {
                        AddLookAtConstraintToTarget(targetLUpperArmTwist, "Bip001 Spine2", "Bip001 L Forearm", new Vector3(103, 90, 0), true);
                    }
                    if (targetRUpperArmTwist != null)
                    {
                        AddLookAtConstraintToTarget(targetRUpperArmTwist, "Bip001 Spine2", "Bip001 R Forearm", new Vector3(-103.2f, 90f, 0f), true);
                    }
                }
                break;

            case ProcessType.Type2MaleL:
                {
                    if (targetLChest != null)
                    {
                        AddLookAtConstraintToTarget(targetLChest, "Bip001 Spine2", "Point L Chest End", new Vector3(187, 90, 0), true);
                    }
                    if (targetRChest != null)
                    {
                        AddLookAtConstraintToTarget(targetRChest, "Bip001 Spine2", "Point R Chest End", new Vector3(173, 90, 0), true);
                    }
                    if (targetLUpperArmTwist != null)
                    {
                        AddLookAtConstraintToTarget(targetLUpperArmTwist, "Bip001 Spine2", "Bip001 L Forearm", new Vector3(112.4f, 90f, 0f));
                    }
                    if (targetRUpperArmTwist != null)
                    {
                        AddLookAtConstraintToTarget(targetRUpperArmTwist, "Bip001 Spine2", "Bip001 R Forearm", new Vector3(-112.2f, 90f, 0f));
                    }
                }
                break;
        }

        if (!AssetDatabase.IsValidFolder(_savePath))
        {
            Debug.LogWarning($"Folder '{_savePath}' does not exist. Creating folder...");
            AssetDatabase.CreateFolder(Path.GetDirectoryName(_savePath), Path.GetFileName(_savePath));
        }

        string prefabPath = $"{_savePath}/{instance.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Debug.Log($"Prefab saved to {prefabPath}");

        if (missingMessages.Count > 0)
        {
            string msg = $"타겟 본 ({string.Join(", ", missingMessages)})이 존재하지 않아 constraint를 적용하지 못하였습니다.";
            EditorUtility.DisplayDialog("Constraint 적용 결과", msg, "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Constraint 적용 결과", "프리팹 제작이 성공하였습니다.", "OK");
        }

        if (_isInstantiated)
        {
            DestroyImmediate(instance);
        }

        Debug.Log("FBX processing complete.");
    }

    static Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child;

            Transform found = FindChildRecursive(child, name);
            if (found != null)
                return found;
        }
        return null;
    }

    static void AddLookAtConstraintToTarget(Transform target, string worldUpObjectName, string sourceObjectName, Vector3 rotationOffset, bool useUpObject = true)
    {
        if (target == null)
        {
            Debug.LogWarning("Target is null. Cannot add LookAtConstraint.");
            return;
        }
        Transform rootTransform = target.root;
        if (rootTransform == null)
        {
            Debug.LogWarning($"Target '{target.name}' does not have a valid root.");
            return;
        }
        if (target.gameObject.TryGetComponent(out LookAtConstraint lookAtConstraint) == false)
        {
            lookAtConstraint = target.gameObject.AddComponent<LookAtConstraint>();
        }
        lookAtConstraint.constraintActive = true;
        lookAtConstraint.useUpObject = useUpObject;
        if (useUpObject)
        {
            Transform worldUpObject = FindChildRecursive(rootTransform, worldUpObjectName);
            if (worldUpObject != null)
            {
                lookAtConstraint.worldUpObject = worldUpObject;
            }
            else
            {
                Debug.LogWarning($"World Up Object '{worldUpObjectName}' not found for target '{target.name}'.");
            }
        }
        Transform sourceTransform = FindChildRecursive(rootTransform, sourceObjectName);
        if (sourceTransform != null)
        {
            ConstraintSource newSource = new ConstraintSource
            {
                sourceTransform = sourceTransform,
                weight = 1.0f
            };
            lookAtConstraint.SetSources(new() { newSource });
        }
        else
        {
            Debug.LogWarning($"{sourceObjectName} not found for target '{target.name}'.");
        }
        lookAtConstraint.rotationOffset = rotationOffset;
        lookAtConstraint.locked = true;
        Debug.Log($"LookAtConstraint added/updated on {target.name} with offset {rotationOffset}");
    }

    static void AddRotationConstraintToTarget(Transform target, string[] sourceNames, float[] sourceWeights, Vector3 rotationOffset, bool lockConstraint = true, string worldUpObjectName = "")
    {
        if (target == null)
        {
            Debug.LogWarning("Target is null. Cannot add RotationConstraint.");
            return;
        }
        Transform rootTransform = target.root;
        if (rootTransform == null)
        {
            Debug.LogWarning("Target '" + target.name + "' does not have a valid root.");
            return;
        }
        RotationConstraint rotConstraint = target.gameObject.AddComponent<RotationConstraint>();
        if (rotConstraint == null)
        {
            Debug.LogWarning("Failed to add RotationConstraint component.");
            return;
        }
        rotConstraint.constraintActive = true;
        List<ConstraintSource> sources = new List<ConstraintSource>();
        for (int i = 0; i < sourceNames.Length; i++)
        {
            string sName = sourceNames[i];
            Transform src = FindChildRecursive(rootTransform, sName);
            if (src != null)
            {
                ConstraintSource cs = new ConstraintSource
                {
                    sourceTransform = src,
                    weight = (i < sourceWeights.Length) ? sourceWeights[i] : 1.0f
                };
                sources.Add(cs);
            }
            else
            {
                Debug.LogWarning($"Rotation Constraint source '{sName}' not found for target '{target.name}'.");
            }
        }
        rotConstraint.SetSources(sources);
        rotConstraint.rotationOffset = rotationOffset;
        rotConstraint.locked = lockConstraint;
        Debug.Log($"RotationConstraint added to {target.name} with offset {rotationOffset}");
    }
}
