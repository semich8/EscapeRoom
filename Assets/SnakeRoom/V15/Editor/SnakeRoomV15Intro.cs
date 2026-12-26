using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>V15: the introduction happens in the REAL lobby. Copies EntranceLobby from the open SnakeRoom scene into Intro_Cutscene at the same world place (its light volumes are fixed in the world) and hangs the same stone gate on the old animation clip.</summary>
public static partial class SnakeRoomV13
{
    [MenuItem("Tools/Basilisk/V15/Rebuild the intro from the real lobby")]
    public static void IntroV15()
    {
        if (Application.isPlaying) return; var sr = UnityEngine.SceneManagement.SceneManager.GetSceneByName("SnakeRoom"); if (!sr.isLoaded) { Debug.LogError("[V15] open SnakeRoom first"); return; }
        var srcRoom = sr.GetRootGameObjects().First(g => g.name == "SnakeRoom").transform; var src = srcRoom.Find("EntranceLobby"); var it = EditorSceneManager.OpenScene("Assets/Scenes/Intro_Cutscene.unity", OpenSceneMode.Additive);
        try
        {
            var world = it.GetRootGameObjects().First(g => g.name == "World").transform; var hall = world.Find("Corridor"); var slab = hall.Find("StoneSlab"); var ic = world.GetComponent<IntroCutsceneController>();
            world.position = srcRoom.TransformPoint(new Vector3(0, 0, -13.6f)); world.rotation = srcRoom.rotation;
            foreach (var t in hall.Cast<Transform>().ToArray()) if (t != slab) Object.DestroyImmediate(t.gameObject); foreach (var c in hall.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(c);
            foreach (var t in slab.Cast<Transform>().ToArray()) Object.DestroyImmediate(t.gameObject); foreach (var c in slab.GetComponents<Component>()) if (c is Renderer || c is MeshFilter || c is Collider) Object.DestroyImmediate(c);
            var lob = Object.Instantiate(src.gameObject); lob.name = "RealLobby"; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lob, it); lob.transform.SetPositionAndRotation(src.position, src.rotation); lob.transform.SetParent(hall, true);
            foreach (var m in lob.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null && !(m is SnakeRoomHearth)) Object.DestroyImmediate(m); foreach (var l in lob.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l); foreach (var a in lob.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            foreach (var r in lob.GetComponentsInChildren<Renderer>(true)) if (!r.enabled && r.GetComponent<Collider>() == null && r.transform.childCount == 0 && !PrefabUtility.IsPartOfPrefabInstance(r)) Object.DestroyImmediate(r.gameObject);
            // the gate: the very mesh of the lobby, now carried by the animated object (its clip only moves the height)
            var gate = lob.GetComponentsInChildren<Transform>(true).First(t => t.name == "V13_GateSlab" || t.name == "GateSlab"); slab.localScale = Vector3.one; slab.localRotation = Quaternion.identity; slab.localPosition = new Vector3(0, 1.34f, 0); gate.SetParent(slab, true); foreach (var t in slab.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); slab.localPosition = new Vector3(0, 4.09f, 0);
            // the passage the player came from
            var stone = lob.GetComponentsInChildren<Renderer>(true).First(r => r.name.EndsWith("GateWall")).sharedMaterial; var dark = AssetDatabase.FindAssets("GF_Intro_V9_Void t:Material").Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).First(); var pas = new GameObject("PassageBehind").transform; pas.SetParent(hall, false);
            System.Action<string, Vector3, Vector3, Material> box = (n, p, s, m) => { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(pas, false); g.transform.localPosition = p; g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = m; };
            box("SideL", new Vector3(-1.15f, 1.31f, -.75f), new Vector3(.2f, 2.7f, .9f), stone); box("SideR", new Vector3(1.15f, 1.31f, -.75f), new Vector3(.2f, 2.7f, .9f), stone); box("Floor", new Vector3(0, -.06f, -.65f), new Vector3(2.3f, .1f, 1.2f), stone); box("Dark", new Vector3(0, 1.5f, -1.25f), new Vector3(3.2f, 3.6f, .05f), dark); box("Roof", new Vector3(0, 2.72f, -.75f), new Vector3(2.4f, .1f, .9f), dark); box("ChamberDark", new Vector3(0, 1.6f, 6.1f), new Vector3(5f, 4.5f, .05f), dark);
            // each torch with its halo and its pool of light goes out as one
            var groups = new List<GameObject>(); foreach (var side in new[] { -1f, 1f }) { var g = new GameObject(side < 0 ? "TorchLightL" : "TorchLightR"); g.transform.SetParent(hall, false); foreach (var t in lob.GetComponentsInChildren<Transform>(true).Where(q => q.name.StartsWith("V15_Torch") || q.name.Contains("LobbyHalo") || q.name.Contains("LobbyPool")).ToArray()) if (t.parent != null && !t.parent.name.StartsWith("TorchLight") && Mathf.Sign(hall.InverseTransformPoint(t.position).x) == side) t.SetParent(g.transform, true); groups.Add(g); }
            // the old curves overshot between far keys (the head leaned sideways for a second before the slam): no overshoot any more
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/GameFlow/Animation/Intro_Cutscene.anim"); foreach (var b in AnimationUtility.GetCurveBindings(clip)) { var cv = AnimationUtility.GetEditorCurve(clip, b); for (int i = 0; i < cv.length; i++) { AnimationUtility.SetKeyBroken(cv, i, false); AnimationUtility.SetKeyLeftTangentMode(cv, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(cv, i, AnimationUtility.TangentMode.ClampedAuto); } AnimationUtility.SetEditorCurve(clip, b, cv); } EditorUtility.SetDirty(clip); AssetDatabase.SaveAssets();
            ic.torchObjects = groups.ToArray(); ic.slab = slab; ic.dust.transform.localPosition = new Vector3(0, .12f, .30f); EditorUtility.SetDirty(ic); EditorSceneManager.MarkSceneDirty(it); EditorSceneManager.SaveScene(it);
            Debug.Log("[V15] intro rebuilt: " + lob.GetComponentsInChildren<Renderer>(true).Length + " lobby pieces, torch groups " + string.Join(",", groups.Select(g => g.transform.childCount)));
        }
        finally { EditorSceneManager.CloseScene(it, true); }
    }
}
