// GameFlowKit.cs - shared helpers for the one-time installers (editor only). Nothing here runs in the game.
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class GameFlowKit
{
    public const string Dir = "Assets/GameFlow";
    public const string Stage16 = "Assets/SnakeRoom/Textures/Stage16/";
    public const string RigPrefab = "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Variant.prefab";
    public const string BookPrefab = "Assets/Prefabs/Dungeon/Puzzle/SpellBookLectern.prefab";
    public const string FontBold = "Assets/Fonts/Hebrew/DavidLibre-Bold SDF.asset";
    public const string FontBody = "Assets/Fonts/Hebrew/Alef-Regular SDF.asset";

    public static readonly Color Gold = new Color(1f, 0.82f, 0.45f);

    // ------------------------------------------------------------ files
    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    public static T Load<T>(string path) where T : UnityEngine.Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) Debug.LogWarning("[GameFlow] Missing asset (the look will be plainer): " + path);
        return a;
    }

    public static Texture2D Tex(string file) { return Load<Texture2D>(Stage16 + file); }

    // ------------------------------------------------------------ materials (URP)
    public static Material Lit(string name, Texture tex, Color tint, Vector2 tiling, float smooth = 0.25f, Color? emission = null)
    {
        var m = GetOrCreate(name, "Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Additive glow (flames, light shafts, sparkles). particles = the shader that follows the particle colour.</summary>
    public static Material Glow(string name, Texture tex, Color tint, bool particles)
    {
        var m = GetOrCreate(name, particles ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", 5f);
        m.SetFloat("_DstBlend", 1f);
        m.SetFloat("_SrcBlendAlpha", 1f);
        m.SetFloat("_DstBlendAlpha", 1f);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material Unlit(string name, Texture tex, Color tint)
    {
        var m = GetOrCreate(name, "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GetOrCreate(string name, string shaderName)
    {
        EnsureFolder(Dir + "/Materials");
        string path = Dir + "/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find(shaderName);
        if (shader == null) throw new Exception("Shader not found: " + shaderName);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else m.shader = shader;
        return m;
    }

    // ------------------------------------------------------------ objects
    public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    public static GameObject Quad(string name, Transform parent, Vector3 pos, Vector3 euler, Vector2 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    public static Transform Empty(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    public static Light MakeLight(string name, Transform parent, Vector3 pos, LightType type, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = type;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // ------------------------------------------------------------ particles
    public static ParticleSystem Particles(string name, Transform parent, Vector3 pos, Material mat, float rate, float life, float speed,
        float size, Color color, Vector3 boxSize, float gravity = 0f, bool loop = true, int burst = 0, float spread = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = loop;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;                                  // light enough for Quest 2
        main.playOnAwake = true;
        var em = ps.emission;
        em.rateOverTime = burst > 0 ? 0f : rate;
        if (burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
        var shape = ps.shape;
        shape.shapeType = spread > 0f ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Box;
        if (spread > 0f) { shape.angle = spread; shape.radius = 0.1f; }
        else shape.scale = boxSize;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    // ------------------------------------------------------------ UI (world-space canvas, XRI ray + mouse)
    public static Canvas WorldCanvas(string name, Transform parent, Vector3 pos, Vector3 euler, Vector2 pixels, float metersWide)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = pixels;
        rt.localScale = Vector3.one * (metersWide / pixels.x);
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 3f;
        go.AddComponent<GraphicRaycaster>();                                                       // mouse (PC test)
        go.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();     // the VR ray
        go.AddComponent<CanvasGroup>();
        return canvas;
    }

    public static Image Panel(string name, Transform parent, Vector2 size, Vector2 anchoredPos, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>A dark panel with a thin gold frame (like the HUD of the Basilisk room): dark fill, four gold edge strips.</summary>
    public static RectTransform FramedPanel(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var fill = Panel(name, parent, size, pos, new Color(0.02f, 0.03f, 0.06f, 0.92f));
        Edges(fill.transform, size, 4f);
        return (RectTransform)fill.transform;
    }

    public static void Edges(Transform parent, Vector2 size, float b)
    {
        var gold = new Color(1f, 0.82f, 0.45f, 0.95f);
        Panel("EdgeTop", parent, new Vector2(size.x, b), new Vector2(0f, size.y / 2f - b / 2f), gold);
        Panel("EdgeBottom", parent, new Vector2(size.x, b), new Vector2(0f, -size.y / 2f + b / 2f), gold);
        Panel("EdgeLeft", parent, new Vector2(b, size.y), new Vector2(-size.x / 2f + b / 2f, 0f), gold);
        Panel("EdgeRight", parent, new Vector2(b, size.y), new Vector2(size.x / 2f - b / 2f, 0f), gold);
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, Vector2 boxSize, Vector2 pos,
        bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = boxSize;
        rt.anchoredPosition = pos;
        var t = go.AddComponent<TextMeshProUGUI>();
        var font = Load<TMP_FontAsset>(bold ? FontBold : FontBody);
        if (font != null) t.font = font;
        t.isRightToLeftText = true;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    public static Button MakeButton(string name, Transform parent, string label, Vector2 size, Vector2 pos, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.color = Color.white;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = new Color(0.06f, 0.07f, 0.12f, 0.96f);
        colors.highlightedColor = new Color(0.20f, 0.17f, 0.08f, 1f);
        colors.pressedColor = new Color(0.45f, 0.35f, 0.12f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        colors.fadeDuration = 0.12f;
        btn.colors = colors;
        Edges(go.transform, size, 5f);
        Text("Label", go.transform, label, fontSize, Color.white, size, Vector2.zero, true);
        return btn;
    }

    // ------------------------------------------------------------ animation
    public static void Curve(AnimationClip clip, Transform root, Transform target, Type type, string prop, params float[] timeValuePairs)
    {
        var c = new AnimationCurve();
        for (int i = 0; i + 1 < timeValuePairs.Length; i += 2) c.AddKey(timeValuePairs[i], timeValuePairs[i + 1]);
        for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(target, root), type, prop), c);
    }

    public static void Switch(AnimationClip clip, Transform root, Transform target, float onAt, float offAt = -1f)
    {
        var keys = new System.Collections.Generic.List<Keyframe>();
        keys.Add(new Keyframe(0f, 0f, 0f, float.PositiveInfinity));
        keys.Add(new Keyframe(onAt, 1f, float.PositiveInfinity, float.PositiveInfinity));
        if (offAt > 0f) keys.Add(new Keyframe(offAt, 0f, float.PositiveInfinity, float.PositiveInfinity));
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(target, root), typeof(GameObject), "m_IsActive"), new AnimationCurve(keys.ToArray()));
    }

    /// <summary>A clip built in memory. FinishClip writes it to Assets/GameFlow/Animation and checks that the curves really were saved.</summary>
    public static AnimationClip NewClip(string name)
    {
        return new AnimationClip { name = name, frameRate = 30f };
    }

    public static void FinishClip(AnimationClip clip, float length, string eventFunction)
    {
        if (!string.IsNullOrEmpty(eventFunction))
            AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { time = length, functionName = eventFunction } });
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.startTime = 0f;
        s.stopTime = length;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        EnsureFolder(Dir + "/Animation");
        string path = Dir + "/Animation/" + clip.name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        EditorUtility.SetDirty(clip);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path);
        var loaded = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        int curves = loaded != null ? AnimationUtility.GetCurveBindings(loaded).Length : -1;
        int events = loaded != null ? AnimationUtility.GetAnimationEvents(loaded).Length : -1;
        string msg = "[GameFlow] Clip " + path + ": " + curves + " curves, " + events + " events, length " + (loaded != null ? loaded.length.ToString("0.00") : "?") + " s";
        if (curves <= 0) Debug.LogError(msg + "  <-- NO CURVES were saved (the clip is empty)");
        else Debug.Log(msg);
    }

    /// <summary>Controller with an Idle state and a "Play" trigger that starts the clip (cutscene), or with the clip as the first state (autoPlay).</summary>
    public static AnimatorController NewController(string name, AnimationClip clip, bool autoPlay)
    {
        EnsureFolder(Dir + "/Animation");
        string path = Dir + "/Animation/" + name + ".controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        if (autoPlay)
        {
            var s = sm.AddState(clip.name);
            s.motion = clip;
            sm.defaultState = s;
        }
        else
        {
            ctrl.AddParameter("Play", AnimatorControllerParameterType.Trigger);
            var idle = sm.AddState("Idle");
            var play = sm.AddState(clip.name);
            play.motion = clip;
            sm.defaultState = idle;
            var tr = idle.AddTransition(play);
            tr.AddCondition(AnimatorConditionMode.If, 0f, "Play");
            tr.hasExitTime = false;
            tr.duration = 0f;
        }
        return ctrl;
    }
}
