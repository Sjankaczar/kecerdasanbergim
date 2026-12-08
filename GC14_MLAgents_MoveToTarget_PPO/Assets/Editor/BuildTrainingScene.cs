using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Actuators;
using Unity.MLAgents;

[InitializeOnLoad]
public static class BuildTrainingScene
{
    private const string ScenePath = "Assets/Scenes/MLAgents_MoveToTarget.unity";

    static BuildTrainingScene()
    {
        EditorApplication.delayCall += EnsureSceneExists;
    }

    private static void EnsureSceneExists()
    {
        string fullScenePath = Path.Combine(Application.dataPath, "Scenes/MLAgents_MoveToTarget.unity");
        if (!File.Exists(fullScenePath))
            Build();
    }

    [MenuItem("GC14/Build MoveToTarget Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Ground";
        floor.transform.position = new Vector3(0f, -0.5f, 0f);
        floor.transform.localScale = new Vector3(14f, 1f, 14f);
        SetColor(floor, new Color(0.20f, 0.34f, 0.28f));

        var agent = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        agent.name = "Agent";
        agent.transform.position = new Vector3(0f, 0.55f, 0f);
        SetColor(agent, new Color(0.15f, 0.55f, 1f));
        var body = agent.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.linearDamping = 1.5f;
        body.angularDamping = 5f;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        var agentScript = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/MoveToTargetAgent.cs");
        var learningAgent = agent.AddComponent(agentScript.GetClass());
        var target = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        target.name = "Target";
        target.transform.position = new Vector3(3f, 0.3f, 3f);
        target.transform.localScale = new Vector3(0.8f, 0.3f, 0.8f);
        target.GetComponent<Collider>().isTrigger = true;
        SetColor(target, new Color(1f, 0.72f, 0.12f));

        var agentSerialized = new SerializedObject(learningAgent);
        agentSerialized.FindProperty("target").objectReferenceValue = target.transform;
        agentSerialized.FindProperty("MaxStep").intValue = 500;
        agentSerialized.ApplyModifiedPropertiesWithoutUndo();

        var behavior = agent.GetComponent<BehaviorParameters>();
        if (behavior == null)
            behavior = agent.AddComponent<BehaviorParameters>();
        behavior.BehaviorName = "MoveToTarget";
        behavior.BrainParameters.VectorObservationSize = 5;
        behavior.BrainParameters.ActionSpec = ActionSpec.MakeContinuous(2);
        behavior.BehaviorType = BehaviorType.Default;
        var requester = agent.AddComponent<DecisionRequester>();
        requester.DecisionPeriod = 5;
        requester.TakeActionsBetweenDecisions = true;

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 12f, -14f);
        cameraObject.transform.rotation = Quaternion.Euler(42f, 0f, 0f);
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 55f;
        cameraObject.AddComponent<AudioListener>();

        var lightObject = new GameObject("Directional Light");
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Selection.activeGameObject = agent;
        Debug.Log("GC14 scene created. Set Behavior Type to Heuristic Only for keyboard testing, then Default for PPO.");
    }

    private static void SetColor(GameObject obj, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader) { color = color };
        obj.GetComponent<Renderer>().sharedMaterial = material;
    }
}
