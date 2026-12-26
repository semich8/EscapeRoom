using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Part of "Install All": the Salazar audio. The project has NO audio files at all (every sound is synthesized), so nothing was added except
/// the synthesized music loop and the infrastructure: Assets/Resources/SalazarAudio/SalazarMixer.mixer with the groups Music, Ambience, SFX, UI
/// (Salazar sources are routed to them), and a drop-in folder for real recordings (Assets/Resources/SalazarAudio/Salazar_Music.* etc.).
/// Unity has no public API to create an Audio Mixer asset, so this uses the editor's internal AudioMixerController through reflection. If a
/// future Unity version changes that, the installer says so and the mixer must be created by hand (Assets > Create > Audio Mixer).
/// </summary>
public static partial class SalazarInstaller
{
    const string MixerFolder = "Assets/Resources/SalazarAudio";
    const string MixerPath = MixerFolder + "/SalazarMixer.mixer";

    [MenuItem("Tools/Basilisk/Final Polish/Audio/Create the Salazar audio mixer (Music, Ambience, SFX, UI)")]
    public static void CreateMixerMenu() { EnsureMixer(); }

    static bool EnsureMixer()
    {
        GameFlowKit.EnsureFolder("Assets/Resources");
        GameFlowKit.EnsureFolder(MixerFolder);
        var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (existing != null && HasGroups(existing))
        {
            Debug.Log(Tag + " AUDIO: the mixer already exists with its 4 groups.");
            return true;
        }
        try
        {
            if (existing != null) AssetDatabase.DeleteAsset(MixerPath);
            var asm = typeof(Editor).Assembly;
            var ctrlType = asm.GetType("UnityEditor.Audio.AudioMixerController");
            var groupType = asm.GetType("UnityEditor.Audio.AudioMixerGroupController");
            if (ctrlType == null || groupType == null) throw new Exception("the editor's mixer classes were not found");
            const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var create = ctrlType.GetMethod("CreateMixerControllerAtPath", all);
            if (create == null) throw new Exception("CreateMixerControllerAtPath was not found");
            var controller = create.Invoke(null, new object[] { MixerPath });
            if (controller == null) throw new Exception("the mixer was not created");
            var master = ctrlType.GetProperty("masterGroup", all)?.GetValue(controller);
            var newGroup = ctrlType.GetMethod("CreateNewGroup", all);
            var addChild = ctrlType.GetMethod("AddChildToParent", all);
            if (master == null || newGroup == null || addChild == null) throw new Exception("masterGroup / CreateNewGroup / AddChildToParent were not found");
            foreach (var n in new[] { "Music", "Ambience", "SFX", "UI" })
            {
                var g = newGroup.Invoke(controller, new object[] { n, true });
                addChild.Invoke(controller, new object[] { g, master });
            }
            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);
        }
        catch (Exception e)
        {
            Debug.LogWarning(Tag + " AUDIO: the mixer could not be created from code (" + e.Message + "). Create it by hand: Project window > Assets/Resources/SalazarAudio > right click > Create > Audio Mixer, name it SalazarMixer, "
                             + "and add 4 child groups under Master named Music, Ambience, SFX, UI. The game works without it (only the routing is missing).");
            return false;
        }
        var made = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        bool ok = made != null && HasGroups(made);
        if (ok) Debug.Log(Tag + " AUDIO: created " + MixerPath + " with the groups Music, Ambience, SFX, UI.");
        else Debug.LogWarning(Tag + " AUDIO: " + MixerPath + " was written but its groups could not be read back; open it in the Audio Mixer window and check the 4 groups.");
        return ok;
    }

    static bool HasGroups(AudioMixer m)
    {
        return m.FindMatchingGroups("Master/Music").Length == 1 && m.FindMatchingGroups("Master/Ambience").Length == 1
            && m.FindMatchingGroups("Master/SFX").Length == 1 && m.FindMatchingGroups("Master/UI").Length == 1;
    }

    const string MusicSettingsPath = MixerFolder + "/SalazarMusicSettings.asset";

    /// <summary>V8: the settings asset with the two music fields (BasiliskMusic / TreasureMusic). Made once; an existing one (with the user's clips) is never touched.</summary>
    static void EnsureMusicSettings()
    {
        GameFlowKit.EnsureFolder("Assets/Resources");
        GameFlowKit.EnsureFolder(MixerFolder);
        var existing = AssetDatabase.LoadAssetAtPath<SalazarMusicSettings>(MusicSettingsPath);
        if (existing != null) { Debug.Log(Tag + " AUDIO: the music settings asset already exists (your clips, if any, are kept)."); return; }
        var so = ScriptableObject.CreateInstance<SalazarMusicSettings>();
        AssetDatabase.CreateAsset(so, MusicSettingsPath);
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + " AUDIO: created " + MusicSettingsPath + " (seven empty fields: Lobby, Basilisk Encounter, Post Basilisk, Corridor And Abyss, Treasure, Success, Failure; empty = the previous piece continues).");
    }

    static void BuildAudio(Transform root)
    {
        EnsureMixer();
        EnsureMusicSettings();
        var old = root.GetComponent<SalazarAmbience>();
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var amb = root.gameObject.AddComponent<SalazarAmbience>();
        amb.roomEnterX = 28.2f + AbyssShift + 0.5f;
        amb.fireSpots = new[] { new Vector3(29.5f, 1.9f, 1.2f), new Vector3(29.5f, 1.9f, 6.8f), new Vector3(34.5f, 1.9f, 1.2f), new Vector3(34.5f, 1.9f, 6.8f) };
    }

    static string Nm(AudioClip c) { return c != null ? c.name : "(empty)"; }

    static void VerifyAudio(ref int problems)
    {
        int before = problems;
        var m = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (m == null) Debug.LogWarning("[Salazar] VERIFY AUDIO (warning): " + MixerPath + " does not exist (no routing; sounds still play). Run Tools > Basilisk > Final Polish > Audio > Create the Salazar audio mixer.");
        else if (!HasGroups(m)) { Debug.LogError("[Salazar] VERIFY AUDIO: the mixer lacks one of the groups Music / Ambience / SFX / UI."); problems++; }
        else Debug.Log("[Salazar] VERIFY AUDIO: mixer with Music, Ambience, SFX, UI groups found (Resources/SalazarAudio).");
        var ms = AssetDatabase.LoadAssetAtPath<SalazarMusicSettings>(MusicSettingsPath);
        if (ms == null) { Debug.LogError("[Salazar] VERIFY AUDIO: the music settings asset " + MusicSettingsPath + " is missing. Run Install All."); problems++; }
        else
        {
            Debug.Log("[Salazar] VERIFY AUDIO: music settings (your pieces; empty = the previous piece continues): Lobby=" + Nm(ms.lobbyMusic) + ", Basilisk Encounter=" + Nm(ms.basiliskEncounterMusic) + ", Post Basilisk=" + Nm(ms.postBasiliskMusic)
                      + ", Corridor And Abyss=" + Nm(ms.corridorAndAbyssMusic) + ", Treasure=" + Nm(ms.treasureMusic) + ", Success=" + Nm(ms.successMusic) + ", Failure=" + Nm(ms.failureMusic) + ".");
        }
        var amb = UnityEngine.Object.FindFirstObjectByType<SalazarAmbience>(FindObjectsInactive.Include);
        if (amb == null) { Debug.LogError("[Salazar] VERIFY AUDIO: SalazarAmbience (kept empty since V6) is not in the scene."); problems++; }
        string[] files = Directory.Exists(MixerFolder) ? Directory.GetFiles(MixerFolder) : new string[0];
        int real = 0;
        foreach (var f in files) { string e = Path.GetExtension(f).ToLowerInvariant(); if (e == ".wav" || e == ".mp3" || e == ".ogg") real++; }
        Debug.Log("[Salazar] VERIFY AUDIO: real recordings in Resources/SalazarAudio: " + real + " (sound effects are synthesized unless a recording with the same name is there; the MUSIC is only what you choose in the music settings).");
        if (problems == before) Debug.Log("[Salazar] VERIFY AUDIO: OK.");
    }
}
