using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Tools > Basilisk > Salazar:
///   1) Install the puzzle  - builds "The Legacy of Salazar" - the treasure room beyond the corridor's end door, with the puzzle in it - into Assets/Scenes/SnakeRoom.unity.
///                            Safe to run again: it deletes its own earlier objects (the root "SalazarLegacy") and its own generated files
///                            (Assets/SnakeRoom/Salazar/Generated) and builds them again. It touches nothing else in the scene.
///   2) Test: jump to the puzzle - Play mode, the puzzle is started at once and the player stands next to the stone (editor, no headset).
///   3) Verify the installation - read-only report in the Console.
/// What the installer also does: it gives the XR Interaction Toolkit one new, named Interaction Layer ("SalazarKey") by writing a name into
/// the existing InteractionLayerSettings asset. It changes no XR, URP or project setting.
/// </summary>
public static partial class SalazarInstaller
{
    const string ScenePath = "Assets/Scenes/SnakeRoom.unity";
    const string Gen = "Assets/SnakeRoom/Salazar/Generated";
    const string RootName = "SalazarLegacy";
    const string LayerName = "SalazarKey";
    const string LayerAsset = "Assets/XRI/Settings/Resources/InteractionLayerSettings.asset";
    const float WheelX = 32.3f, WheelZ = 1.9f;
    const string Tag = "[FINAL POLISH INSTALL V10]";
    const string CorMat = "Assets/SnakeRoom/Materials/Stage16/";   // the corridor's own materials

    static readonly Color Green = new Color(0.36f, 0.82f, 0.52f, 1f);     // soft Slytherin green (not neon)

    // ---------------------------------------------------------------- menu

    [MenuItem("Tools/Basilisk/Final Polish/Install All (safe to run again)")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError(Tag + " Stop Play mode first.");
            return;
        }
        if (!File.Exists(ScenePath))
        {
            Debug.LogError(Tag + " The scene " + ScenePath + " was not found.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Debug.Log(Tag + " Rebuilding the Opening and Intro scenes (V9)...");
        RebuildFlowScenes();                      // generated scenes: rebuilt from scratch, so no duplicates. Afterwards the Basilisk scene is opened below.
        Debug.Log(Tag + " Building the Salazar puzzle...");
        int layer = EnsureLayer();
        if (layer < 1) return;
        int keyMask = (1 << 0) | (1 << layer);          // hands (Default) + the socket's layer
        int socketMask = 1 << layer;                    // the socket accepts ONLY this layer
        int handMask = 1 << 0;

        GameFlowKit.EnsureFolder(Gen);
        GameFlowKit.EnsureFolder(Gen + "/Materials");
        GameFlowKit.EnsureFolder(Gen + "/Animation");

        // ---- materials (copies of the room's own materials, tinted)
        // The corridor's OWN materials (the same stone, dark stone and iron the walls use, so the puzzle is lit exactly like the corridor, with or without Lumos).
        var stoneMat = MakeMat("Salazar_Stone", CorMat + "CorStone.mat", new Color(0.78f, 0.78f, 0.80f), Color.black);
        var darkMat = MakeMat("Salazar_DarkStone", CorMat + "CorStoneDark.mat", new Color(0.62f, 0.62f, 0.63f), Color.black);
        var crystalMat = MakeSolid("Salazar_Emerald", new Color(0.06f, 0.42f, 0.22f));           // dark emerald green (plain colour, no texture)
        var brassMat = MakeSolid("Salazar_BronzeSolid", new Color(0.62f, 0.38f, 0.16f));           // old bronze (plain colour)
        var goldMat = MakeSolid("Salazar_GoldSolid", new Color(0.96f, 0.75f, 0.28f));              // old gold (plain colour)
        var woodMat = MakeMat("Salazar_Wood", CorMat + "CorOak.mat", new Color(0.85f, 0.62f, 0.45f), Color.black);
        var carpetMat = MakeMat("Salazar_Carpet", CorMat + "CorCarpet.mat", Color.white, Color.black);
        var snakeMat = crystalMat;
        var gemMat = MakeSolid("Salazar_Gem", new Color(0.12f, 0.80f, 0.42f));
        var clothMat = MakeSolid("Salazar_Cloth", new Color(0.05f, 0.27f, 0.15f));
        var darkBronzeMat = MakeSolid("Salazar_DarkBronze", new Color(0.30f, 0.21f, 0.12f));
        var iceMat = MakeMat("Salazar_Ice", CorMat + "IceSheet.mat", new Color(0.72f, 0.92f, 1f, 0.6f), Color.black);
        // big surfaces: the same materials, with the picture repeated so it keeps its size (a 7 m wall must not stretch one picture)
        var wallXMat = MakeMat("Salazar_WallX", CorMat + "CorStone.mat", new Color(0.72f, 0.72f, 0.75f), Color.black, new Vector2(3.9f, 1.8f));
        var wallZMat = MakeMat("Salazar_WallZ", CorMat + "CorStone.mat", new Color(0.72f, 0.72f, 0.75f), Color.black, new Vector2(4.3f, 1.8f));
        var floorMat = MakeMat("Salazar_Floor", CorMat + "CorStoneDark.mat", new Color(0.66f, 0.66f, 0.66f), Color.black, new Vector2(4.4f, 4.3f));
        var ceilMat = MakeMat("Salazar_Ceiling", CorMat + "CorCeiling.mat", Color.white, Color.black, new Vector2(4.4f, 4.3f));
        var flameMat = AssetDatabase.LoadAssetAtPath<Material>(CorMat + "CorFlame.mat");
        var glowMat = MakeGlowMat("Salazar_Glow", "Assets/SnakeRoom/Materials/Stage6b_SerpentEye.mat");

        // ---- the Animator: two real clips + a controller
        var openClip = MakeClip("Salazar_ChamberOpen", true);
        var closeClip = MakeClip("Salazar_ChamberClose", false);
        var controller = MakeController("Salazar_Chamber", openClip, closeClip);
        if (openClip == null || closeClip == null || controller == null)
        {
            Debug.LogError(Tag + " The animation files could not be built. Nothing was changed in the scene.");
            return;
        }

        // ---- the scene
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        // The Basilisk room (with its corridor) stands 100 m BELOW the world's zero. So the puzzle is built as a child of the corridor object
        // "MagicCorridor", in the corridor's own coordinates (floor = 0). Then it always sits inside the corridor, wherever the room is.
        var corridor = FindCorridor(scene);
        if (corridor == null)
        {
            Debug.LogError(Tag + " The corridor object \"MagicCorridor\" (with WaterChannel inside) was not found in " + ScenePath + ". Nothing was changed.");
            return;
        }
        RemoveOld(scene);

        var root = new GameObject(RootName);
        root.transform.SetParent(corridor, false);
        root.transform.localPosition = new Vector3(AbyssShift, 0f, 0f);       // the treasure room starts AFTER the collapsed segment
        root.transform.localRotation = Quaternion.identity;
        var rt = root.transform;
        Debug.Log(Tag + " Corridor \"" + corridor.name + "\" found at world " + corridor.position.ToString("0.00") + ". The puzzle is built inside it.");

        // All numbers below are LOCAL to the corridor (x = along the corridor, floor top = 0). The treasure room continues the corridor beyond its end door:
        // interior x 28.5..35.5 (7 m), z 0..8 (8 m), height 3.6 m. The player is about 1.5 m tall: eyes ~1.4 m, hands ~0.8-1.2 m.
        BuildRoom(rt, stoneMat, darkMat, crystalMat, brassMat, goldMat, woodMat, carpetMat, wallXMat, wallZMat, floorMat, ceilMat, flameMat, glowMat, clothMat, snakeMat, gemMat, out var exitDoor);

        // ---- 1. the treasure chest (Animator), on the south side of the room. It opens by itself when the puzzle starts and then stays open.
        //         Low: plinth top 0.55 m, rim 0.73 m, so a 1.5 m player looks straight down into it. The ancient key lies inside, frozen in magic ice.
        const float cx = 32.0f, cz = 6.8f;
        Prim(PrimitiveType.Cube, "ChamberPedestal", rt, new Vector3(cx, 0.275f, cz), new Vector3(0.74f, 0.55f, 0.74f), darkMat, true, null);
        Prim(PrimitiveType.Cube, "ChamberPedestalTrim", rt, new Vector3(cx, 0.53f, cz), new Vector3(0.8f, 0.03f, 0.8f), brassMat, false, null);
        var chamberGo = new GameObject("SalazarChamber");
        chamberGo.transform.SetParent(rt, false);
        chamberGo.transform.localPosition = new Vector3(cx, 0.55f, cz);
        var ct = chamberGo.transform;
        Prim(PrimitiveType.Cube, "Floor", ct, new Vector3(0f, 0.02f, 0f), new Vector3(0.62f, 0.04f, 0.42f), woodMat, true, null);
        Prim(PrimitiveType.Cube, "WallFront", ct, new Vector3(-0.29f, 0.13f, 0f), new Vector3(0.04f, 0.18f, 0.42f), woodMat, true, null);
        Prim(PrimitiveType.Cube, "WallBack", ct, new Vector3(0.29f, 0.13f, 0f), new Vector3(0.04f, 0.18f, 0.42f), woodMat, true, null);
        Prim(PrimitiveType.Cube, "WallLeft", ct, new Vector3(0f, 0.13f, -0.19f), new Vector3(0.62f, 0.18f, 0.04f), woodMat, true, null);
        Prim(PrimitiveType.Cube, "WallRight", ct, new Vector3(0f, 0.13f, 0.19f), new Vector3(0.62f, 0.18f, 0.04f), woodMat, true, null);
        Prim(PrimitiveType.Cube, "RimBronze", ct, new Vector3(0f, 0.225f, 0f), new Vector3(0.66f, 0.012f, 0.46f), brassMat, false, null);
        for (int i = 0; i < 2; i++)                                        // bronze straps round the body, a gold lock plate on the front
        {
            float zz = i == 0 ? -0.12f : 0.12f;
            Prim(PrimitiveType.Cube, "StrapF" + i, ct, new Vector3(-0.307f, 0.13f, zz), new Vector3(0.012f, 0.19f, 0.045f), brassMat, false, null);
            Prim(PrimitiveType.Cube, "StrapB" + i, ct, new Vector3(0.307f, 0.13f, zz), new Vector3(0.012f, 0.19f, 0.045f), brassMat, false, null);
        }
        Prim(PrimitiveType.Cube, "LockPlate", ct, new Vector3(-0.312f, 0.17f, 0f), new Vector3(0.012f, 0.07f, 0.06f), goldMat, false, null);
        var rnd = new System.Random(7);
        for (int i = 0; i < 9; i++)                                         // a little treasure: gold coins on the floor
        {
            float px = (float)(rnd.NextDouble() * 0.44 - 0.22), pz = (float)(rnd.NextDouble() * 0.26 - 0.13);
            Prim(PrimitiveType.Cylinder, "Coin" + i, ct, new Vector3(px, 0.047f + 0.008f * (i % 3), pz), new Vector3(0.05f, 0.004f, 0.05f), goldMat, false, new Vector3((float)(rnd.NextDouble() * 20 - 10), 0f, (float)(rnd.NextDouble() * 20 - 10)));
        }
        var lid = new GameObject("Lid");                                  // the Animator turns this (hinge at the back edge)
        lid.transform.SetParent(ct, false);
        lid.transform.localPosition = new Vector3(0.31f, 0.235f, 0f);
        Prim(PrimitiveType.Cube, "LidMesh", lid.transform, new Vector3(-0.31f, 0.03f, 0f), new Vector3(0.64f, 0.06f, 0.44f), woodMat, false, null);
        Prim(PrimitiveType.Cube, "LidStrap0", lid.transform, new Vector3(-0.2f, 0.066f, 0f), new Vector3(0.045f, 0.014f, 0.46f), brassMat, false, null);
        Prim(PrimitiveType.Cube, "LidStrap1", lid.transform, new Vector3(-0.42f, 0.066f, 0f), new Vector3(0.045f, 0.014f, 0.46f), brassMat, false, null);
        Prim(PrimitiveType.Cube, "LidTrim", lid.transform, new Vector3(-0.31f, 0.07f, 0f), new Vector3(0.12f, 0.012f, 0.12f), goldMat, false, null);
        var inner = new GameObject("InnerGlow");                          // the Animator also grows this
        inner.transform.SetParent(ct, false);
        inner.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        var innerGlow = AddGlow(inner.transform, "Glow", Vector3.zero, 0.5f, false, true, glowMat, new Color(1f, 0.82f, 0.45f, 1f), 1.2f, 4f);
        var animator = chamberGo.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.applyRootMotion = false;
        var chest = chamberGo.AddComponent<SalazarChest>();
        chest.animator = animator;
        chest.innerGlow = innerGlow;

        // the key (gold, lies on the chest's floor)
        var keyGo = new GameObject("SalazarKey");
        keyGo.transform.SetParent(rt, false);
        keyGo.transform.localPosition = new Vector3(cx, 0.66f, cz);
        keyGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        keyGo.transform.localScale = Vector3.one * 1.3f;                   // a clear, chunky key
        var keyRb = keyGo.AddComponent<Rigidbody>();
        keyRb.mass = 0.15f;
        keyRb.interpolation = RigidbodyInterpolation.Interpolate;
        var keyCol = keyGo.AddComponent<BoxCollider>();
        keyCol.size = new Vector3(0.26f, 0.09f, 0.09f);
        Prim(PrimitiveType.Cylinder, "Shaft", keyGo.transform, new Vector3(0.02f, 0f, 0f), new Vector3(0.022f, 0.09f, 0.022f), goldMat, false, new Vector3(0f, 0f, 90f));
        Prim(PrimitiveType.Cylinder, "Bow", keyGo.transform, new Vector3(-0.09f, 0f, 0f), new Vector3(0.1f, 0.01f, 0.1f), goldMat, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "BowHole", keyGo.transform, new Vector3(-0.09f, 0f, 0f), new Vector3(0.046f, 0.012f, 0.046f), darkBronzeMat, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cube, "Tooth1", keyGo.transform, new Vector3(0.1f, -0.025f, 0f), new Vector3(0.014f, 0.04f, 0.02f), goldMat, false, null);
        Prim(PrimitiveType.Cube, "Tooth2", keyGo.transform, new Vector3(0.072f, -0.02f, 0f), new Vector3(0.014f, 0.03f, 0.02f), goldMat, false, null);
        var keyGrab = AddGrab(keyGo, keyMask, true);
        var keyGlow = AddGlow(keyGo.transform, "Glow", Vector3.zero, 0.5f, false, true, glowMat, new Color(1f, 0.82f, 0.4f, 1f), 0f, 0f);
        var key = keyGo.AddComponent<SalazarKey>();
        key.grab = keyGrab;
        key.glow = keyGlow;
        chest.key = key;

        // the magic ice round the key: a flattened block (the corridor's own ice material). The wand's Incendio melts it (SalazarIce is a spell target).
        var iceGo = new GameObject("SalazarIce");
        iceGo.transform.SetParent(rt, false);
        iceGo.transform.localPosition = new Vector3(cx, 0.69f, cz);
        var iceShell = Prim(PrimitiveType.Sphere, "IceShell", iceGo.transform, Vector3.zero, new Vector3(0.52f, 0.3f, 0.36f), iceMat, false, null);
        Prim(PrimitiveType.Cube, "IceChunkA", iceShell.transform, new Vector3(0.2f, 0.32f, 0.1f), new Vector3(0.18f, 0.3f, 0.18f), iceMat, false, new Vector3(20f, 30f, 25f)).transform.SetParent(iceShell.transform, false);
        var iceCol = iceGo.AddComponent<BoxCollider>();
        iceCol.size = new Vector3(0.52f, 0.3f, 0.36f);
        var iceGlow = AddGlow(iceGo.transform, "Glow", Vector3.zero, 0.7f, false, true, glowMat, new Color(0.6f, 0.85f, 1f, 1f), 0f, 0f);
        iceGlow.startLevel = 0.18f;
        var ice = iceGo.AddComponent<SalazarIce>();
        ice.shell = iceShell.transform;
        ice.shellCollider = iceCol;
        ice.glow = iceGlow;

        // ---- 2. the altar with the socket, next to the exit door (south of it). Waist height.
        const float ax = 33.95f, az = 2.6f;       // V6: the altar with the key slot moved to the RIGHT side of the room (the ice chest stays on the left)
        Prim(PrimitiveType.Cube, "Altar", rt, new Vector3(ax, 0.42f, az), new Vector3(0.42f, 0.84f, 0.42f), darkMat, true, null);            // a slim stone pedestal (not a table)
        Prim(PrimitiveType.Cube, "AltarCap", rt, new Vector3(ax, 0.865f, az), new Vector3(0.52f, 0.05f, 0.52f), stoneMat, false, null);
        Prim(PrimitiveType.Cube, "AltarTrim", rt, new Vector3(ax, 0.80f, az), new Vector3(0.46f, 0.03f, 0.46f), brassMat, false, null);
        // the key slot: a bronze lock housing with a gold face plate and a dark key slot; the key's tip goes in from the south (+z side) towards the north
        Prim(PrimitiveType.Cube, "SlotHousing", rt, new Vector3(ax, 0.98f, az - 0.16f), new Vector3(0.22f, 0.19f, 0.16f), brassMat, false, null);
        Prim(PrimitiveType.Cube, "SlotPlate", rt, new Vector3(ax, 0.98f, az - 0.077f), new Vector3(0.18f, 0.15f, 0.012f), goldMat, false, null);
        Prim(PrimitiveType.Cube, "SlotHole", rt, new Vector3(ax, 0.965f, az - 0.0705f), new Vector3(0.12f, 0.022f, 0.006f), darkBronzeMat, false, null);
        Prim(PrimitiveType.Cylinder, "SlotHoleRound", rt, new Vector3(ax - 0.062f, 0.965f, az - 0.0705f), new Vector3(0.036f, 0.004f, 0.036f), darkBronzeMat, false, new Vector3(90f, 0f, 0f));
        var socketGo = new GameObject("KeySocket");
        socketGo.transform.SetParent(rt, false);
        socketGo.transform.localPosition = new Vector3(ax, 0.965f, az + 0.02f);
        socketGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var sc = socketGo.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.13f;
        var socket = socketGo.AddComponent<XRSocketInteractor>();
        socket.interactionLayers = socketMask;
        socket.showInteractableHoverMeshes = false;
        var socketGlowGo = new GameObject("SocketGlow");
        socketGlowGo.transform.SetParent(rt, false);
        socketGlowGo.transform.localPosition = new Vector3(ax, 0.895f, az + 0.12f);
        var socketGlow = AddGlow(socketGlowGo.transform, "Glow", Vector3.zero, 0.5f, true, false, glowMat, Green, 1.3f, 4f);
        socketGlowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // ---- 3. the great snake wheel on the east wall, next to the exit door. Built on a "mount" turned to face into the room (its +z points to -x).
        //         A real Rigidbody on a real HingeJoint; the grab never moves it by itself (the hinge and a small torque do). Centre 1.35 m high, 1.1 m wide.
        const float wy = 1.35f;
        var mount = new GameObject("WheelMount");
        mount.transform.SetParent(rt, false);
        mount.transform.localPosition = new Vector3(WheelX, 0f, WheelZ);       // V7: a FLOATING magic wheel in the free middle-right of the room (pillars at x 30.4 / 34.2, carpet edge at z 3.17)
        mount.transform.localRotation = Quaternion.identity;                    // the front (+z) looks to the middle of the room, where the player comes from
        var mt = mount.transform;
        Prim(PrimitiveType.Cylinder, "BackPlate", mt, new Vector3(0f, wy, -0.06f), new Vector3(1.5f, 0.015f, 1.5f), darkBronzeMat, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "BackRing", mt, new Vector3(0f, wy, -0.05f), new Vector3(1.4f, 0.012f, 1.4f), goldMat, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "BackInner", mt, new Vector3(0f, wy, -0.045f), new Vector3(1.32f, 0.012f, 1.32f), darkBronzeMat, false, new Vector3(90f, 0f, 0f));
        var gems = new SalazarGlow[8];
        for (int i = 0; i < 8; i++)                                         // eight emeralds round the plate: they light up one after the other as the wheel turns
        {
            float th = (i * 45f + 22.5f) * Mathf.Deg2Rad;
            var gp = new Vector3(0.69f * Mathf.Cos(th), wy + 0.69f * Mathf.Sin(th), -0.035f);
            Prim(PrimitiveType.Cube, "Emerald" + i, mt, gp, new Vector3(0.085f, 0.085f, 0.085f), gemMat, false, new Vector3(45f, 45f, 0f));
            gems[i] = AddGlow(mt, "EmeraldGlow" + i, gp + new Vector3(0f, 0f, 0.03f), 0.3f, false, false, glowMat, new Color(0.3f, 1f, 0.6f, 1f), 0f, 0f);
        }
        // two gears above the wheel, linked to it (they turn with it, in opposite directions)
        var gearA = MakeGear(mt, "GearA", new Vector3(-0.55f, wy + 0.95f, -0.03f), 0.26f, 10, darkBronzeMat, goldMat);
        var gearB = MakeGear(mt, "GearB", new Vector3(0.05f, wy + 1.02f, -0.03f), 0.2f, 8, darkBronzeMat, goldMat);
        // V9: CONTRAST. A near-black metal frame round the wheel and the gears, so the gold / bronze / green of the wheel stands out from the wall behind it.
        //     (children of the mount, not of the wheel: they never turn, have no colliders and do not touch the wheel's physics.)
        var blackMetal = MakeSolid("Wheel_BlackMetal", new Color(0.04f, 0.04f, 0.05f));
        Prim(PrimitiveType.Cylinder, "WheelDarkBacking", mt, new Vector3(0f, wy, -0.10f), new Vector3(1.86f, 0.012f, 1.86f), blackMetal, false, new Vector3(90f, 0f, 0f));
        const int frameSeg = 32;
        for (int i = 0; i < frameSeg; i++)
        {
            float fa = i * 360f / frameSeg;
            float fr = fa * Mathf.Deg2Rad;
            Vector3 fp = new Vector3(0.83f * Mathf.Cos(fr), wy + 0.83f * Mathf.Sin(fr), -0.055f);
            Prim(PrimitiveType.Cube, "WheelFrame" + i, mt, fp, new Vector3(2f * Mathf.PI * 0.83f / frameSeg * 1.12f, 0.075f, 0.085f), blackMetal, false, new Vector3(0f, 0f, fa + 90f));
        }
        Prim(PrimitiveType.Cylinder, "GearBackA", mt, new Vector3(-0.55f, wy + 0.95f, -0.07f), new Vector3(0.26f * 2f * 1.4f, 0.012f, 0.26f * 2f * 1.4f), blackMetal, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "GearBackB", mt, new Vector3(0.05f, wy + 1.02f, -0.07f), new Vector3(0.2f * 2f * 1.45f, 0.012f, 0.2f * 2f * 1.45f), blackMetal, false, new Vector3(90f, 0f, 0f));
        // V7 had a big soft halo here ("WheelAura", a 2.3 m glow disc that always turned towards the player's eyes, 10 cm behind the wheel). V8 ROOT CAUSE of the green body seen from the side:
        // a camera-facing disc is never parallel to the wheel, so seen from the side it cut straight THROUGH the wheel's body and (additive) painted a green band over it.
        // It is gone. The light now comes only from the eight emerald glows (small flat discs that lie in the wheel's own plane, in front of each gem: edge-on and invisible from the side)
        // and from the sparkles the wheel throws when the key goes in. A dim golden ring on the floor under the wheel (the "spell" that holds it in the air) stays.
        // Nothing here moves: the wheel's axis is a real HingeJoint fixed in the world (see below).
        var floorRing = AddGlow(rt, "WheelFloorRing", new Vector3(WheelX, 0.03f, WheelZ + 0.05f), 1.9f, true, false, glowMat, new Color(1f, 0.82f, 0.4f, 1f), 0f, 0f);
        floorRing.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        floorRing.startLevel = 0.4f;
        floorRing.pulse = 0.15f;

        var wheelGo = new GameObject("SalazarWheel");
        wheelGo.transform.SetParent(mt, false);
        wheelGo.transform.localPosition = new Vector3(0f, wy, 0f);
        var wheelRb = wheelGo.AddComponent<Rigidbody>();
        wheelRb.mass = 3f;
        wheelRb.useGravity = false;
        wheelRb.constraints = RigidbodyConstraints.FreezePosition | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
        var wh = wheelGo.transform;
        Prim(PrimitiveType.Cylinder, "RimOuter", wh, Vector3.zero, new Vector3(1.1f, 0.025f, 1.1f), brassMat, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "RimInner", wh, new Vector3(0f, 0f, 0.006f), new Vector3(0.94f, 0.025f, 0.94f), darkBronzeMat, false, new Vector3(90f, 0f, 0f));
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, "Spoke" + i, wh, new Vector3(0f, 0f, 0.012f), new Vector3(0.94f, 0.04f, 0.03f), brassMat, false, new Vector3(0f, 0f, 45f * i));
        Prim(PrimitiveType.Sphere, "Hub", wh, new Vector3(0f, 0f, 0.03f), new Vector3(0.2f, 0.2f, 0.1f), goldMat, false, null);
        Prim(PrimitiveType.Cube, "HubGem", wh, new Vector3(0f, 0f, 0.08f), new Vector3(0.08f, 0.08f, 0.08f), gemMat, false, new Vector3(45f, 45f, 0f));
        // two coiled snakes round the rim, heads facing each other near the top
        MakeSnake(wh, "SnakeA", 200f, 350f, 0.55f, snakeMat, goldMat, 1f);
        MakeSnake(wh, "SnakeB", 340f - 180f, 10f, 0.55f, snakeMat, goldMat, 1f);
        // four gold grip bars on the spokes (a hand can hold any of them) - these are the wheel's only colliders. Each one has a soft green glow while the wheel is free.
        var handleGlows = new SalazarGlow[4];
        for (int i = 0; i < 4; i++)
        {
            float deg = 45f + 90f * i;
            float th = deg * Mathf.Deg2Rad;
            var hp = new Vector3(0.40f * Mathf.Cos(th), 0.40f * Mathf.Sin(th), 0.11f);
            Prim(PrimitiveType.Cylinder, "HandleStemA" + i, wh, new Vector3(hp.x, hp.y, 0.06f) - new Vector3(-Mathf.Sin(th), Mathf.Cos(th), 0f) * 0.06f, new Vector3(0.026f, 0.03f, 0.026f), brassMat, false, new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Cylinder, "HandleStemB" + i, wh, new Vector3(hp.x, hp.y, 0.06f) + new Vector3(-Mathf.Sin(th), Mathf.Cos(th), 0f) * 0.06f, new Vector3(0.026f, 0.03f, 0.026f), brassMat, false, new Vector3(90f, 0f, 0f));
            // the bar lies along the rim (tangent): a cylinder's axis is Y, so it is turned to point along the tangent
            Prim(PrimitiveType.Cylinder, "HandleSeat" + i, wh, new Vector3(hp.x, hp.y, 0.045f), new Vector3(0.16f, 0.01f, 0.16f), blackMetal, false, new Vector3(90f, 0f, 0f));     // V9: a dark seat under each grip bar, so the gold bar stands out
            var bar = Prim(PrimitiveType.Cylinder, "Handle" + i, wh, hp, new Vector3(0.055f, 0.1f, 0.055f), goldMat, true, new Vector3(0f, 0f, deg));
            var cap = bar.GetComponent<CapsuleCollider>();
            if (cap != null) { cap.radius = 1.1f; cap.height = 2.4f; }   // a forgiving grab area (in the bar's own scale)
            handleGlows[i] = AddGlow(wh, "HandleGlow" + i, hp + new Vector3(0f, 0f, 0.02f), 0.2f, false, true, glowMat, new Color(0.35f, 1f, 0.6f, 1f), 0f, 0f);
        }
        var hinge = wheelGo.AddComponent<HingeJoint>();
        hinge.axis = Vector3.forward;                      // the wheel turns in the plane of the wall
        hinge.anchor = Vector3.zero;
        hinge.autoConfigureConnectedAnchor = true;         // connected to the world: the wall
        hinge.enableCollision = false;
        hinge.useLimits = true;
        hinge.limits = new JointLimits { min = -0.5f, max = 0.5f };
        var wheelGrab = AddGrab(wheelGo, handMask, false);
        wheelGrab.trackPosition = false;                   // the wheel is turned by the hinge (and our small torque), never carried away
        wheelGrab.trackRotation = false;
        wheelGrab.useDynamicAttach = false;
        var wheel = wheelGo.AddComponent<SalazarWheel>();
        wheel.grab = wheelGrab;
        wheel.gems = gems;
        wheel.gears = new[] { gearA, gearB };
        wheel.gearRatio = new[] { -1.6f, 2.0f };
        wheel.door = exitDoor;
        wheel.handleGlows = handleGlows;
        wheel.aura = null;                                  // V8: no big halo plane (see above)

        // ---- the conductor
        var spot = new GameObject("TestSpot");
        spot.transform.SetParent(rt, false);
        spot.transform.localPosition = new Vector3(29.2f, 0f, 3.8f);
        var puzzle = root.AddComponent<SalazarPuzzle>();
        puzzle.ice = ice;
        puzzle.chest = chest;
        puzzle.key = key;
        puzzle.socket = socket;
        puzzle.wheel = wheel;
        puzzle.socketGlow = socketGlow;
        puzzle.testSpot = spot.transform;
        puzzle.exitDoor = exitDoor;
        puzzle.farSideX = 28.9f + AbyssShift;
        puzzle.alcoveX = 35.9f + AbyssShift;
        foreach (var item in root.GetComponentsInChildren<SalazarItem>(true)) item.areaMax = new Vector3(37.2f + AbyssShift, item.areaMax.y, item.areaMax.z);

        BuildWindow(rt, goldMat, darkBronzeMat);
        BuildAudio(rt);
        FixCorridorJoin(corridor);
        BuildAbyss(corridor, floorMat, wallXMat, ceilMat, darkMat, brassMat, flameMat, glowMat);
        BuildCage(scene, glowMat);
        BuildShield(scene);
        MoveBlockingPillar(scene);
        try { SnakeRoomV10.ApplyAll(scene); } catch (System.Exception ex) { Debug.LogError(Tag + " V10 visual upgrade failed (everything else is installed): " + ex); }
        try { SnakeRoomV11.ApplyAll(scene); } catch (System.Exception ex) { Debug.LogError(Tag + " V11 architecture upgrade failed (everything else is installed): " + ex); }
        try { SnakeRoomV11Replace.ApplyAll(scene); } catch (System.Exception ex) { Debug.LogError(Tag + " V11 mesh replacement failed (everything else is installed): " + ex); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(Tag + " Done. The puzzle was built into " + ScenePath + " (root \"" + RootName + "\"). Interaction layer \"" + LayerName + "\" = index " + layer
                  + ". Now run Tools > Basilisk > Salazar > 3) Verify the installation.");
        InstallSummary();
        Verify();
    }

    /// <summary>One clear line per component: what is really in the saved scene right now.</summary>
    static void InstallSummary()
    {
        Debug.Log(Tag + " ===== SUMMARY (what the scene contains now) =====");
        Debug.Log(Tag + " 1 treasure room (SalazarPuzzle):  " + (Object.FindFirstObjectByType<SalazarPuzzle>(FindObjectsInactive.Include) != null ? "INSTALLED" : "MISSING"));
        Debug.Log(Tag + " 2 book cage (SalazarCage):         " + (Object.FindFirstObjectByType<SalazarCage>(FindObjectsInactive.Include) != null ? "INSTALLED" : "MISSING"));
        Debug.Log(Tag + " 3 shield socket (SalazarShieldGrab): " + (Object.FindFirstObjectByType<SalazarShieldGrab>(FindObjectsInactive.Include) != null ? "INSTALLED" : "MISSING"));
        Debug.Log(Tag + " 4 abyss + teleport (SalazarAbyss):  " + (Object.FindFirstObjectByType<SalazarAbyss>(FindObjectsInactive.Include) != null ? "INSTALLED" : "MISSING"));
        Debug.Log(Tag + " 5 audio (SalazarAmbience + mixer):  " + (Object.FindFirstObjectByType<SalazarAmbience>(FindObjectsInactive.Include) != null ? "INSTALLED" : "MISSING")
                  + " / mixer " + (AssetDatabase.LoadAssetAtPath<Object>(MixerPath) != null ? "present" : "NOT created (see warning above)"));
        Debug.Log(Tag + " 6 living window (SalazarLivingWindow): " + (Object.FindFirstObjectByType<SalazarLivingWindow>(FindObjectsInactive.Include) != null ? "INSTALLED" : "MISSING"));
    }

    [MenuItem("Tools/Basilisk/Final Polish/Show installer version")]
    public static void ShowVersion() { Debug.Log(Tag + " This is the V10 installer (cage around the real book, shield by hand with a visible grip bar, abyss, key slot, wheel with a black metal frame, snakes, window, audio, music by progress, silent opening with soft fire, new camera-animated intro)."); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/1) Jump to the treasure room (Play mode)")]
    public static void TestJump() { RunTest("jump"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/2) Treasure room: melt the key's ice (Incendio)")]
    public static void TestMelt() { RunTest("melt"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/3) Treasure room: key into the socket")]
    public static void TestSocket() { RunTest("socket"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/4) Treasure room: whole chain (wheel, door, room complete)")]
    public static void TestAll() { RunTest("all"); }

    static void RunTest(string cmd)
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[Salazar] Stop Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorPrefs.SetString("Salazar_AutoCmd", cmd);
        Debug.Log("[Salazar] Starting Play mode (test \"" + cmd + "\"). About 2.5 s after the start the water is frozen (without its task or messages) and the player is placed inside the treasure room. "
                  + "Keys while playing: Y jump, N next step, U melt the ice, O key to the socket, P turn the wheel, T state. A keyboard test does NOT prove that the VR hands work.");
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/Basilisk/Final Polish/Verify All (read-only)")]
    public static void Verify()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[Salazar] Stop Play mode first."); return; }
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            active = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Debug.Log("[FINAL POLISH VERIFY V10] checking: treasure room, cage, shield, abyss, audio, window");
        int problems = 0;
        GameObject root = FindRootObject(active);
        if (root == null) { Debug.LogError("[Salazar] VERIFY: the root \"" + RootName + "\" is not in the scene. Run the installer."); return; }

        if (root.transform.parent == null || root.transform.parent.name != "MagicCorridor")
        { Debug.LogError("[Salazar] VERIFY: the puzzle is NOT inside the corridor object \"MagicCorridor\". Run the installer again."); problems++; }
        else Debug.Log("[Salazar] VERIFY: the puzzle is inside \"MagicCorridor\" (world position of the corridor: " + root.transform.parent.position.ToString("0.00") + ", the floor is at world y=" + root.transform.parent.position.y.ToString("0.0") + ").");
        foreach (var old in new[] { "SalazarStone", "SalazarTarget", "SalazarLever" })
            if (FindDeep(root.transform, old) != null) { Debug.LogError("[Salazar] VERIFY: the old object \"" + old + "\" is still in the room. Run Install All again."); problems++; }
        int grabs = root.GetComponentsInChildren<XRGrabInteractable>(true).Length;
        var sockets = root.GetComponentsInChildren<XRSocketInteractor>(true);
        int hinges = root.GetComponentsInChildren<HingeJoint>(true).Length;
        // the treasure room's own animators only (the living window has its own Animator, checked separately by VerifyWindow)
        var animList = new System.Collections.Generic.List<Animator>();
        foreach (var an in root.GetComponentsInChildren<Animator>(true))
            if (an.GetComponentInParent<SalazarLivingWindow>() == null) animList.Add(an);
        var animators = animList.ToArray();
        var puzzle = root.GetComponent<SalazarPuzzle>();
        Debug.Log("[Salazar] VERIFY: XRGrabInteractable=" + grabs + " (expected 2: key, wheel), XRSocketInteractor=" + sockets.Length + " (1), HingeJoint=" + hinges + " (1), Animator=" + animators.Length + " (1)");
        if (grabs != 2 || sockets.Length != 1 || hinges != 1 || animators.Length != 1) problems++;

        string layerNames = "";
        int layer = LayerIndex();
        if (layer < 1) { Debug.LogError("[Salazar] VERIFY: the interaction layer \"" + LayerName + "\" does not exist."); problems++; }
        else
        {
            layerNames = "index " + layer;
            if (sockets.Length == 1 && (int)sockets[0].interactionLayers != (1 << layer)) { Debug.LogError("[Salazar] VERIFY: the socket's layer mask is not only \"" + LayerName + "\"."); problems++; }
            var key = root.GetComponentInChildren<SalazarKey>(true);
            var wheelC = root.GetComponentInChildren<SalazarWheel>(true);
            if (key != null && key.grab != null && ((int)key.grab.interactionLayers & (1 << layer)) == 0) { Debug.LogError("[Salazar] VERIFY: the key is not on the socket's layer."); problems++; }
            if (wheelC != null && wheelC.grab != null && ((int)wheelC.grab.interactionLayers & (1 << layer)) != 0) { Debug.LogError("[Salazar] VERIFY: the WHEEL is on the socket's layer (it must not be)."); problems++; }
        }
        Debug.Log("[Salazar] VERIFY: interaction layer \"" + LayerName + "\" = " + layerNames + "; the socket accepts only this layer; the key has it; the stone does not.");

        if (animators.Length == 1 && animators[0].runtimeAnimatorController is AnimatorController ac)
        {
            string report = "";
            foreach (var clip in ac.animationClips)
            {
                int curves = AnimationUtility.GetCurveBindings(clip).Length;
                report += clip.name + ": " + curves + " curves, " + clip.length.ToString("0.00") + " s;  ";
                if (curves == 0) { Debug.LogError("[Salazar] VERIFY: the clip " + clip.name + " is EMPTY."); problems++; }
            }
            Debug.Log("[Salazar] VERIFY: controller \"" + ac.name + "\" clips -> " + report);
            if (ac.animationClips.Length < 2) { Debug.LogError("[Salazar] VERIFY: fewer than 2 clips in the controller."); problems++; }
        }
        else { Debug.LogError("[Salazar] VERIFY: the chamber has no AnimatorController."); problems++; }

        if (puzzle == null || puzzle.ice == null || puzzle.chest == null || puzzle.key == null || puzzle.socket == null || puzzle.wheel == null || puzzle.exitDoor == null)
        { Debug.LogError("[Salazar] VERIFY: a part of SalazarPuzzle is not assigned."); problems++; }
        else
        {
            var wcols = puzzle.wheel.GetComponentsInChildren<Collider>(true).Length;
            var wrb = puzzle.wheel.GetComponent<Rigidbody>();
            var whj = puzzle.wheel.GetComponent<HingeJoint>();
            Debug.Log("[Salazar] VERIFY: wheel: Rigidbody=" + (wrb != null) + ", HingeJoint=" + (whj != null) + ", handle colliders=" + wcols + ", emeralds=" + (puzzle.wheel.gems != null ? puzzle.wheel.gems.Length : 0));
            if (wrb == null || whj == null || wcols < 2) { Debug.LogError("[Salazar] VERIFY: the wheel needs a Rigidbody, a HingeJoint and at least 2 handle colliders."); problems++; }
            if (puzzle.exitDoor.leafLeft == null || puzzle.exitDoor.leafRight == null) { Debug.LogError("[Salazar] VERIFY: the exit door has no leaves."); problems++; }
            if (puzzle.ice.shell == null || puzzle.ice.shellCollider == null) { Debug.LogError("[Salazar] VERIFY: the ice has no shell or collider."); problems++; }
            if (puzzle.wheel.door != puzzle.exitDoor) { Debug.LogError("[Salazar] VERIFY: the wheel is not linked to the exit door."); problems++; }
        }
        int roots = 0;
        foreach (var go in active.GetRootGameObjects()) roots += CountNamed(go.transform, RootName);
        if (roots != 1) { Debug.LogError("[Salazar] VERIFY: there are " + roots + " objects named \"" + RootName + "\" (expected 1)."); problems++; }
        bool inBuild = false;
        foreach (var bs in EditorBuildSettings.scenes) if (bs.enabled && bs.path == ScenePath) inBuild = true;
        if (!inBuild) Debug.LogWarning("[Salazar] VERIFY (warning): the scene " + ScenePath + " is not in the Build Settings.");
        // V4 checks: leftovers removed, real snake meshes, wheel grip glows, key slot
        foreach (var leftover in new[] { "StandA", "StandB", "GobletBowl", "OldBook", "Crate", "Coins" })
            if (FindDeep(root.transform, leftover) != null) { Debug.LogError("[Salazar] VERIFY: the decoration \"" + leftover + "\" (useless stand) is still in the room. Run Install All again."); problems++; }
        int snakeMeshes = 0;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            if ((mf.name == "SnakeA" || mf.name == "SnakeB" || mf.name.StartsWith("ReliefSnake")) && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 200) snakeMeshes++;
        Debug.Log("[Salazar] VERIFY: snake bodies built as one continuous mesh each: " + snakeMeshes + " (expected 4: 2 on the wheel, 2 reliefs)");
        if (snakeMeshes != 4) { Debug.LogError("[Salazar] VERIFY: the snakes are not the new continuous meshes."); problems++; }
        if (puzzle != null && puzzle.wheel != null && (puzzle.wheel.handleGlows == null || puzzle.wheel.handleGlows.Length != 4)) { Debug.LogError("[Salazar] VERIFY: the wheel's 4 grip glows are missing."); problems++; }
        if (FindDeep(root.transform, "SlotHousing") == null) { Debug.LogError("[Salazar] VERIFY: the key slot housing is missing."); problems++; }
        VerifyAbyss(ref problems);
        // V5 checks: the teleport gate, the crystal's unlit materials, the corridor join
        // (V5.1: the abyss and the cage are their OWN roots under MagicCorridor / the scene, not children of the treasure room root, so they are searched in the whole scene)
        var gateC = Object.FindFirstObjectByType<SalazarGate>(FindObjectsInactive.Include);
        if (gateC == null) { Debug.LogError("[Salazar] VERIFY: the gate at the entrance of the teleport corridor is missing. Run Install All again."); problems++; }
        else if (gateC.leafL == null || gateC.leafR == null || gateC.GetComponentsInChildren<Collider>(true).Length < 2) { Debug.LogError("[Salazar] VERIFY: the gate has no leaves or no colliders."); problems++; }
        var crystalObj = Object.FindFirstObjectByType<SalazarCrystal>(FindObjectsInactive.Include);
        if (crystalObj == null || crystalObj.idleMat == null || crystalObj.chargedMat == null) { Debug.LogError("[Salazar] VERIFY: the green crystal has no idle/charged materials."); problems++; }
        var abyssC = Object.FindFirstObjectByType<SalazarAbyss>(FindObjectsInactive.Include);
        if (abyssC == null || abyssC.gate == null || abyssC.gate != gateC) { Debug.LogError("[Salazar] VERIFY: the abyss is not linked to its gate."); problems++; }
        else if (abyssC.ringGlows == null || abyssC.ringGlows.Length != 4) { Debug.LogError("[Salazar] VERIFY: the abyss rings are not linked."); problems++; }
        // V6 checks: the wheel and the key slot are on the RIGHT side (z < 4), the ice chest on the left; handle on the shield's side; crystal on its stand
        var wheelV = Object.FindFirstObjectByType<SalazarWheel>(FindObjectsInactive.Include);
        if (wheelV == null || (root.transform.parent != null ? root.transform.parent.InverseTransformPoint(wheelV.transform.position) : wheelV.transform.position).z > 4f) { Debug.LogError("[Salazar] VERIFY: the wheel is not on the right side of the room. Run Install All again."); problems++; }
        if (wheelV != null)
        {
            var hingeV = wheelV.GetComponent<HingeJoint>();
            var rbV = wheelV.GetComponent<Rigidbody>();
            var lp = root.transform.InverseTransformPoint(wheelV.transform.position);       // V7.1: relative to the treasure room's own root (WheelX/WheelZ are in that frame; the room itself is shifted by AbyssShift)
            if (hingeV == null || rbV == null) { Debug.LogError("[Salazar] VERIFY: the wheel has no Rigidbody / HingeJoint."); problems++; }
            else
            {
                bool fixedAxis = hingeV.connectedBody == null && (rbV.constraints & RigidbodyConstraints.FreezePosition) == RigidbodyConstraints.FreezePosition && !rbV.isKinematic && Mathf.Abs(hingeV.axis.z) > 0.99f;
                if (!fixedAxis) { Debug.LogError("[Salazar] VERIFY: the wheel's axis is not fixed in the world (HingeJoint connected to the world, FreezePosition, hinge axis = the wheel's z)."); problems++; }
                if (Mathf.Abs(lp.x - WheelX) > 0.3f || Mathf.Abs(lp.z - WheelZ) > 0.3f) { Debug.LogError("[Salazar] VERIFY: the wheel is not at its V7 place (x " + WheelX + ", z " + WheelZ + ") but at " + lp.ToString("0.00") + ". Run Install All again."); problems++; }
                else Debug.Log("[Salazar] VERIFY: floating wheel at " + lp.ToString("0.00") + ", HingeJoint, position frozen: OK (at run time its hinge is connected to a kinematic axle that moves with the room; see SalazarWheel.EnsureAxle).");
                if (FindDeep(root.transform, "WheelFrame0") == null || FindDeep(root.transform, "WheelDarkBacking") == null) { Debug.LogError("[Salazar] VERIFY (V9): the near-black metal frame round the wheel is missing. Run Install All again."); problems++; }
                else Debug.Log("[Salazar] VERIFY (V9): near-black metal frame round the wheel and the gears: present.");
                if (FindDeep(root.transform, "BannerCloth") != null) { Debug.LogError("[Salazar] VERIFY (V9): the green banners behind the wheel are still there. Run Install All again."); problems++; }
            }
            if (FindDeep(root.transform, "WheelAura") != null) { Debug.LogError("[Salazar] VERIFY: the old big halo plane \"WheelAura\" is still in the room (it painted the wheel's body green from the side). Run Install All again."); problems++; }
            else Debug.Log("[Salazar] VERIFY: no big halo plane behind the wheel (V8); " + (wheelV.gems != null ? wheelV.gems.Length : 0) + " emerald glows light the stones only.");
        }
        var altarV = FindDeep(root.transform, "Altar");
        if (altarV == null || (root.transform.parent != null ? root.transform.parent.InverseTransformPoint(altarV.position) : altarV.position).z > 4f) { Debug.LogError("[Salazar] VERIFY: the key altar is not on the right side of the room."); problems++; }
        Debug.Log("[Salazar] VERIFY: background music = script " + typeof(SalazarMusicPlayer).Name + " (created by itself at game start, one copy, survives scene changes; it is not a scene object).");
        VerifyAudio(ref problems);
        VerifyWindow(ref problems);
        VerifyCage(ref problems);
        VerifyShield(ref problems);
        VerifyPillar(ref problems);
        try { SnakeRoomV11.Verify(ref problems); } catch (System.Exception ex) { Debug.LogError("[V11] VERIFY failed: " + ex); problems++; }
        try { SnakeRoomV11Replace.Verify(ref problems); } catch (System.Exception ex) { Debug.LogError("[V11-Replace] VERIFY failed: " + ex); problems++; }
        try { SnakeRoomV10.Verify(ref problems); } catch (System.Exception ex) { Debug.LogError("[V10] VERIFY failed: " + ex); problems++; }
        VerifyWindowCandles(root.transform, ref problems);
        VerifyV8Misc(ref problems);
        VerifyFlowV8(ref problems);

        // nothing that moves may be static
        int statics = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0) statics++;
        if (statics > 0) { Debug.LogError("[Salazar] VERIFY: " + statics + " objects of the puzzle are marked Static."); problems++; }

        if (problems == 0) Debug.Log("[Salazar] VERIFY: everything is in place. (This checks the files and the scene; the real behaviour must be tested in Play mode / on the headset.)");
        else Debug.LogError("[Salazar] VERIFY: " + problems + " problem(s) found (see above).");
    }


    [MenuItem("Tools/Basilisk/Final Polish/Show the treasure room in the Scene View + position report")]
    public static void ShowInSceneView()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[Salazar] Stop Play mode first."); return; }
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            active = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        GameObject root = FindRootObject(active);
        if (root == null) { Debug.LogError("[Salazar] The root \"" + RootName + "\" is not in the scene. Run the installer first."); return; }

        // the corridor behind the ice, measured from the room's own geometry (world metres)
        const float cx0 = 28.5f, cx1 = 35.5f, cz0 = 0f, cz1 = 8f;      // the treasure room, in the corridor's coordinates
        var bounds = new Bounds(root.transform.position, Vector3.zero);
        bool first = true;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
        }
        Debug.Log("[Salazar] REPORT: SalazarLegacy root at " + root.transform.position.ToString("0.00") + " (scale " + root.transform.lossyScale.ToString("0.00") + "); all parts together span x "
                  + bounds.min.x.ToString("0.0") + ".." + bounds.max.x.ToString("0.0") + ", z " + bounds.min.z.ToString("0.0") + ".." + bounds.max.z.ToString("0.0") + ", y " + bounds.min.y.ToString("0.0") + ".." + bounds.max.y.ToString("0.0")
                  + ". The treasure room is, in the corridor's coordinates, x " + cx0 + ".." + cx1 + ", z " + cz0 + ".." + cz1 + ", floor y=0 (its world floor is at y=" + (root.transform.parent != null ? root.transform.parent.position.y.ToString("0.0") : "0") + ").");
        string[] names = { "SalazarIce", "SalazarChamber", "SalazarKey", "KeySocket", "SalazarWheel", "ChamberPedestal", "Altar", "ExitDoor" };
        foreach (var n in names)
        {
            var t = FindDeep(root.transform, n);
            if (t == null) { Debug.LogWarning("[Salazar] REPORT: " + n + " not found."); continue; }
            Vector3 p = t.position;
            Vector3 lp = root.transform.parent != null ? root.transform.parent.InverseTransformPoint(p) : p;
            bool inside = lp.x >= cx0 && lp.x <= cx1 && lp.z >= cz0 && lp.z <= cz1 && lp.y >= 0f;
            RaycastHit hit;
            string floor = Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out hit, 3f) ? ("floor/support below: " + hit.collider.name + " at y=" + hit.point.y.ToString("0.00")) : "NOTHING below";
            Debug.Log("[Salazar] REPORT: " + n.PadRight(16) + " world " + p.ToString("0.00") + " (in the corridor: " + lp.ToString("0.00") + ")  inside the corridor: " + inside + "  active: " + t.gameObject.activeInHierarchy + "  " + floor);
        }
        Selection.activeGameObject = root;
        var sv = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView : EditorWindow.GetWindow<SceneView>();
        sv.Show();
        sv.Frame(bounds, false);
        sv.Repaint();
    }

    /// <summary>The corridor object: "MagicCorridor", the one that has "WaterChannel" inside.</summary>
    static Transform FindCorridor(Scene scene)
    {
        foreach (var go in scene.GetRootGameObjects())
        {
            var c = FindDeep(go.transform, "MagicCorridor");
            if (c != null && FindDeep(c, "WaterChannel") != null) return c;
        }
        return null;
    }

    static int CountNamed(Transform t, string name)
    {
        int n = t.name == name ? 1 : 0;
        for (int i = 0; i < t.childCount; i++) n += CountNamed(t.GetChild(i), name);
        return n;
    }

    static GameObject FindRootObject(Scene scene)
    {
        foreach (var go in scene.GetRootGameObjects())
        {
            var t = FindDeep(go.transform, RootName);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    /// <summary>Deletes the earlier puzzle (a scene root from the first version, or a child of the corridor from this one).</summary>
    static void RemoveOld(Scene scene)
    {
        GameObject g;
        while ((g = FindRootObject(scene)) != null) Object.DestroyImmediate(g);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var f = FindDeep(t.GetChild(i), name);
            if (f != null) return f;
        }
        return null;
    }

    // ---------------------------------------------------------------- the treasure room

    static void BuildRoom(Transform rt, Material stone, Material dark, Material green, Material bronze, Material gold, Material wood, Material carpet,
                          Material wallX, Material wallZ, Material floor, Material ceil, Material flame, Material glow, Material cloth, Material snake, Material gem, out SalazarExitDoor exitDoor)
    {
        var room = new GameObject("TreasureRoom").transform;
        room.SetParent(rt, false);

        // shell: floor (flush with the corridor's floor, top = 0), ceiling 3.6 m, four walls with the doorway to the corridor (west) and the exit door (east)
        Prim(PrimitiveType.Cube, "Floor", room, new Vector3(32.7f, -0.1f, 4f), new Vector3(9f, 0.2f, 8.6f), floor, true, null);
        Prim(PrimitiveType.Cube, "Ceiling", room, new Vector3(32.7f, 3.7f, 4f), new Vector3(9f, 0.2f, 8.6f), ceil, true, null);
        Prim(PrimitiveType.Cube, "WallNorth", room, new Vector3(32.7f, 1.8f, -0.15f), new Vector3(9f, 3.6f, 0.3f), wallX, true, null);
        Prim(PrimitiveType.Cube, "WallSouth", room, new Vector3(32.7f, 1.8f, 8.15f), new Vector3(9f, 3.6f, 0.3f), wallX, true, null);
        Prim(PrimitiveType.Cube, "WallWestA", room, new Vector3(28.35f, 1.8f, 1.1f), new Vector3(0.3f, 3.6f, 2.8f), wallZ, true, null);
        Prim(PrimitiveType.Cube, "WallWestB", room, new Vector3(28.35f, 1.8f, 6.9f), new Vector3(0.3f, 3.6f, 2.8f), wallZ, true, null);
        Prim(PrimitiveType.Cube, "WallWestTop", room, new Vector3(28.35f, 3.4f, 4f), new Vector3(0.3f, 0.4f, 3f), wallZ, false, null);
        Prim(PrimitiveType.Cube, "WallEastA", room, new Vector3(35.65f, 1.8f, 1.45f), new Vector3(0.3f, 3.6f, 3.5f), wallZ, true, null);
        Prim(PrimitiveType.Cube, "WallEastB", room, new Vector3(35.65f, 1.8f, 6.55f), new Vector3(0.3f, 3.6f, 3.5f), wallZ, true, null);
        Prim(PrimitiveType.Cube, "WallEastLintel", room, new Vector3(35.65f, 3.05f, 4f), new Vector3(0.3f, 1.1f, 1.6f), wallZ, true, null);
        // the little sealed alcove behind the exit door (nothing beyond it: nobody can fall out of the world)
        Prim(PrimitiveType.Cube, "AlcoveNorth", room, new Vector3(36.5f, 1.8f, 3.05f), new Vector3(1.4f, 3.6f, 0.3f), dark, true, null);
        Prim(PrimitiveType.Cube, "AlcoveSouth", room, new Vector3(36.5f, 1.8f, 4.95f), new Vector3(1.4f, 3.6f, 0.3f), dark, true, null);
        Prim(PrimitiveType.Cube, "AlcoveEnd", room, new Vector3(37.05f, 1.8f, 4f), new Vector3(0.3f, 3.6f, 2.3f), dark, true, null);
        // door frame (bronze with a gold stripe) on the room side
        Prim(PrimitiveType.Cube, "FrameL", room, new Vector3(35.46f, 1.25f, 3.13f), new Vector3(0.06f, 2.5f, 0.14f), bronze, false, null);
        Prim(PrimitiveType.Cube, "FrameR", room, new Vector3(35.46f, 1.25f, 4.87f), new Vector3(0.06f, 2.5f, 0.14f), bronze, false, null);
        Prim(PrimitiveType.Cube, "FrameTop", room, new Vector3(35.46f, 2.55f, 4f), new Vector3(0.06f, 0.14f, 1.95f), bronze, false, null);
        Prim(PrimitiveType.Cube, "FrameGold", room, new Vector3(35.44f, 2.55f, 4f), new Vector3(0.03f, 0.04f, 1.7f), gold, false, null);

        // the exit door: two oak leaves with bronze straps; they swing open into the alcove when the lever is pulled
        var doorGo = new GameObject("ExitDoor");
        doorGo.transform.SetParent(room, false);
        doorGo.transform.localPosition = new Vector3(35.6f, 0f, 4f);
        exitDoor = doorGo.AddComponent<SalazarExitDoor>();
        for (int side = 0; side < 2; side++)
        {
            float dir = side == 0 ? 1f : -1f;                     // the left leaf reaches towards +z, the right one towards -z
            var pivot = new GameObject(side == 0 ? "LeafLeft" : "LeafRight").transform;
            pivot.SetParent(doorGo.transform, false);
            pivot.localPosition = new Vector3(0f, 0f, -0.8f * dir);
            Prim(PrimitiveType.Cube, "Leaf", pivot, new Vector3(0f, 1.2f, 0.4f * dir), new Vector3(0.1f, 2.4f, 0.8f), wood, true, null);
            Prim(PrimitiveType.Cube, "StrapLow", pivot, new Vector3(-0.055f, 0.6f, 0.4f * dir), new Vector3(0.012f, 0.1f, 0.78f), bronze, false, null);
            Prim(PrimitiveType.Cube, "StrapHigh", pivot, new Vector3(-0.055f, 1.8f, 0.4f * dir), new Vector3(0.012f, 0.1f, 0.78f), bronze, false, null);
            Prim(PrimitiveType.Cube, "Handle", pivot, new Vector3(-0.065f, 1.1f, 0.72f * dir), new Vector3(0.02f, 0.14f, 0.03f), gold, false, null);
            for (int st = 0; st < 5; st++)
                Prim(PrimitiveType.Sphere, "Stud" + st, pivot, new Vector3(-0.06f, 0.35f + 0.42f * st, 0.4f * dir), Vector3.one * 0.05f, gold, false, null);
            if (side == 0) exitDoor.leafLeft = pivot; else exitDoor.leafRight = pivot;
        }

        // a runner carpet from the entrance to the exit door
        // (the carpet runs from the room's doorway to the exit door; the corridor's own runners end before the collapsed segment)
        Prim(PrimitiveType.Cube, "Carpet", room, new Vector3(32.0f, 0.013f, 4.0f), new Vector3(7.0f, 0.02f, 1.6f), carpet, false, null);          // starts at x 28.5: it never overlaps the threshold
        Prim(PrimitiveType.Cube, "CarpetTrimN", room, new Vector3(32.0f, 0.016f, 3.17f), new Vector3(7.0f, 0.012f, 0.03f), gold, false, null);
        Prim(PrimitiveType.Cube, "CarpetTrimS", room, new Vector3(32.0f, 0.016f, 4.83f), new Vector3(7.0f, 0.012f, 0.03f), gold, false, null);
        Prim(PrimitiveType.Cube, "Threshold", room, new Vector3(28.35f, 0.011f, 4.0f), new Vector3(0.3f, 0.02f, 1.6f), gold, false, null);

        // four stone pillars (bronze rings, a plain capital) and two oak ceiling beams
        float[] px = { 30.4f, 34.2f };
        float[] pz = { 1.0f, 7.0f };
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                var pt = new GameObject("Pillar" + i + j).transform;
                pt.SetParent(room, false);
                pt.localPosition = new Vector3(px[i], 0f, pz[j]);
                Prim(PrimitiveType.Cube, "Base", pt, new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.3f, 0.7f), dark, true, null);
                Prim(PrimitiveType.Cylinder, "Shaft", pt, new Vector3(0f, 1.8f, 0f), new Vector3(0.5f, 1.5f, 0.5f), stone, true, null);
                Prim(PrimitiveType.Cylinder, "RingLow", pt, new Vector3(0f, 0.38f, 0f), new Vector3(0.58f, 0.04f, 0.58f), bronze, false, null);
                Prim(PrimitiveType.Cylinder, "RingHigh", pt, new Vector3(0f, 3.15f, 0f), new Vector3(0.58f, 0.04f, 0.58f), bronze, false, null);
                Prim(PrimitiveType.Cube, "Capital", pt, new Vector3(0f, 3.45f, 0f), new Vector3(0.7f, 0.3f, 0.7f), dark, false, null);
            }
        Prim(PrimitiveType.Cube, "Beam0", room, new Vector3(30.4f, 3.475f, 4f), new Vector3(0.3f, 0.25f, 8f), wood, false, null);
        Prim(PrimitiveType.Cube, "Beam1", room, new Vector3(34.2f, 3.475f, 4f), new Vector3(0.3f, 0.25f, 8f), wood, false, null);

        // torches on the walls: a bronze bowl on a bracket, a small flame (four crossed quads, the corridor's own flame material) and a warm halo
        Sconce(room, new Vector3(29.6f, 2.0f, 0.3f), new Vector3(0, 0, 1), bronze, flame, glow);
        Sconce(room, new Vector3(34.0f, 2.0f, 0.3f), new Vector3(0, 0, 1), bronze, flame, glow);
        // V8: the two south candles stand SYMMETRICALLY on both sides of the picture frame (frame centre x 32.3, half width 0.89 m): same height (2.0), same distance 1.3 m from the
        // centre line (0.41 m from the frame's edge), and neither flame nor holder is in front of the picture (the old extra one at x 31.6 hid its left part).
        Sconce(room, new Vector3(WindowCx - WindowSconceDx, 2.0f, 7.7f), new Vector3(0, 0, -1), bronze, flame, glow, 1.3f);      // a small halo: it never veils the picture
        Sconce(room, new Vector3(WindowCx + WindowSconceDx, 2.0f, 7.7f), new Vector3(0, 0, -1), bronze, flame, glow, 1.3f);
        Sconce(room, new Vector3(35.2f, 2.0f, 1.5f), new Vector3(-1, 0, 0), bronze, flame, glow);
        Sconce(room, new Vector3(31.6f, 2.0f, 0.3f), new Vector3(0, 0, 1), bronze, flame, glow);
        Sconce(room, new Vector3(28.8f, 2.0f, 1.2f), new Vector3(1, 0, 0), bronze, flame, glow);
        Sconce(room, new Vector3(28.8f, 2.0f, 6.8f), new Vector3(1, 0, 0), bronze, flame, glow);

        // V9: the two dark-green banners that hung on the north wall right behind the floating wheel are removed: the green cloth made the wheel and its gears melt into the background.

        // snake reliefs on the east wall either side of the door (a stylised coil of green scales with a gold-eyed head)
        foreach (float zr in new[] { 2.55f, 5.45f })
        {
            var rl = new GameObject("SnakeRelief").transform;
            rl.SetParent(room, false);
            rl.localPosition = new Vector3(35.46f, 2.2f, zr);
            rl.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Prim(PrimitiveType.Cube, "ReliefPlate", rl, new Vector3(0f, 0f, 0.005f), new Vector3(0.7f, 1.7f, 0.02f), dark, false, null);
            float mirror = zr < 4f ? -1f : 1f;          // V5: the two reliefs are mirror images: both heads turn towards the middle of the door
            System.Func<float, Vector3> rp = u => new Vector3(mirror * 0.19f * Mathf.Sin(u * 9.5f) * (0.35f + 0.65f * u), -0.74f + 1.46f * u, 0.05f);
            AddSnake(rl, "ReliefSnake" + (zr < 4f ? "A" : "B"), rp, 0.045f, snake, gold, 90);
        }

        // (V4: the decorative goblet stand and the old-book stand near the entrance were removed: they had no function and looked like levers)

        // (V7: the decorative oak crates and the heaps of coins on the floor were removed: they did nothing and could be taken for clues or interactive items)
    }

    static Transform MakeGear(Transform parent, string name, Vector3 pos, float radius, int teeth, Material body, Material rim)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        g.localPosition = pos;
        Prim(PrimitiveType.Cylinder, "Disc", g, Vector3.zero, new Vector3(radius * 2f, 0.012f, radius * 2f), body, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "Hub", g, new Vector3(0f, 0f, 0.008f), new Vector3(radius * 0.7f, 0.012f, radius * 0.7f), rim, false, new Vector3(90f, 0f, 0f));
        for (int i = 0; i < teeth; i++)
        {
            float th = 360f / teeth * i;
            float r = radius + 0.02f;
            Prim(PrimitiveType.Cube, "Tooth" + i, g, new Vector3(r * Mathf.Cos(th * Mathf.Deg2Rad), r * Mathf.Sin(th * Mathf.Deg2Rad), 0f), new Vector3(0.07f, 0.06f, 0.03f), rim, false, new Vector3(0f, 0f, th));      // V9: gold teeth (emphasised against the black backing)
        }
        return g;
    }

    /// <summary>A real snake coiled round the rim (V4): one continuous curved body that is thin at the tail, thick in the middle, with a neck and a wide flat head with two gold eyes.</summary>
    static void MakeSnake(Transform parent, string name, float fromDeg, float toDeg, float radius, Material skin, Material eyes, float dir)
    {
        System.Func<float, Vector3> path = u =>
        {
            float th = Mathf.Lerp(fromDeg, toDeg, u) * Mathf.Deg2Rad;
            float r = radius + 0.022f * Mathf.Sin(u * Mathf.PI * 5f) * (1f - u * 0.6f);         // gentle S-waves, calmer near the head
            return new Vector3(r * Mathf.Cos(th), r * Mathf.Sin(th), 0.05f);
        };
        AddSnake(parent, name, path, 0.034f, skin, eyes, 80);
    }

    static void Sconce(Transform parent, Vector3 flamePos, Vector3 intoRoom, Material bronze, Material flame, Material glow, float haloSize = 3.4f)
    {
        var t = new GameObject("Sconce").transform;
        t.SetParent(parent, false);
        t.localPosition = flamePos;
        Vector3 n = intoRoom;
        Prim(PrimitiveType.Cube, "Bracket", t, -n * 0.15f + Vector3.down * 0.2f, new Vector3(0.06f + 0.24f * Mathf.Abs(n.x), 0.06f, 0.06f + 0.24f * Mathf.Abs(n.z)), bronze, false, null);
        Prim(PrimitiveType.Cylinder, "Bowl", t, Vector3.down * 0.2f, new Vector3(0.22f, 0.035f, 0.22f), bronze, false, null);
        var f = new GameObject("Flame").transform;
        f.SetParent(t, false);
        f.localPosition = Vector3.up * 0.04f;
        for (int i = 0; i < 4; i++)
        {
            var q = Prim(PrimitiveType.Quad, "Q" + i, f, Vector3.zero, new Vector3(0.18f, 0.36f, 1f), flame != null ? flame : bronze, false, new Vector3(0f, 90f * i, 0f));
            q.transform.localPosition = Vector3.zero;
        }
        f.gameObject.AddComponent<SalazarFlicker>();
        var halo = AddGlow(t, "Halo", Vector3.zero, haloSize, false, true, glow, new Color(1f, 0.7f, 0.36f, 1f), 0f, 0f);
        halo.startLevel = 0.6f;
        halo.pulse = 0.15f;
    }

    // ---------------------------------------------------------------- the interaction layer

    static int LayerIndex()
    {
        var asset = AssetDatabase.LoadAssetAtPath<Object>(LayerAsset);
        if (asset == null) return -1;
        var names = new SerializedObject(asset).FindProperty("m_LayerNames");
        if (names == null) return -1;
        for (int i = 0; i < names.arraySize; i++)
            if (names.GetArrayElementAtIndex(i).stringValue == LayerName) return i;
        return -1;
    }

    static int EnsureLayer()
    {
        var asset = AssetDatabase.LoadAssetAtPath<Object>(LayerAsset);
        if (asset == null)
        {
            Debug.LogError(Tag + " The file " + LayerAsset + " was not found (the XR Interaction Toolkit's layer names). Open Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit once, then run the installer again.");
            return -1;
        }
        var so = new SerializedObject(asset);
        var names = so.FindProperty("m_LayerNames");
        if (names == null || !names.isArray)
        {
            Debug.LogError(Tag + " The layer-names list was not found in " + LayerAsset + ".");
            return -1;
        }
        int free = -1;
        for (int i = 0; i < names.arraySize; i++)
        {
            string n = names.GetArrayElementAtIndex(i).stringValue;
            if (n == LayerName) return i;
            if (free < 0 && i >= 1 && i < 31 && string.IsNullOrEmpty(n)) free = i;
        }
        if (free < 0)
        {
            Debug.LogError(Tag + " No free interaction layer slot.");
            return -1;
        }
        names.GetArrayElementAtIndex(free).stringValue = LayerName;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + " Added the interaction layer \"" + LayerName + "\" at index " + free + ".");
        return free;
    }

    // ---------------------------------------------------------------- scene helpers

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool collider, Vector3? euler)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        var c = go.GetComponent<Collider>();
        if (!collider && c != null) Object.DestroyImmediate(c);
        var r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return go;
    }

    static XRGrabInteractable AddGrab(GameObject go, int layers, bool throwable)
    {
        var g = go.AddComponent<XRGrabInteractable>();
        g.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        g.interactionLayers = layers;
        g.throwOnDetach = throwable;
        g.throwSmoothingDuration = 0.25f;
        g.throwVelocityScale = 1.3f;
        g.throwAngularVelocityScale = 0.5f;
        g.trackPosition = true;
        g.trackRotation = true;
        g.useDynamicAttach = true;
        return g;
    }

    static SalazarGlow AddGlow(Transform parent, string name, Vector3 localPos, float size, bool ring, bool billboard, Material template, Color color, float fireIntensity, float fireRange)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var g = go.AddComponent<SalazarGlow>();
        g.template = template;
        g.color = color;
        g.size = size;
        g.ring = ring;
        g.billboard = billboard;
        if (fireIntensity > 0f)
        {
            var f = go.AddComponent<SnakeRoomFireSource>();
            f.color = color;
            f.intensity = fireIntensity;
            f.range = fireRange;
            f.flicker = 0.1f;
            f.enabled = false;
            g.fire = f;
        }
        return g;
    }

    // ---------------------------------------------------------------- generated assets

    static Material MakeMat(string name, string sourcePath, Color baseColor, Color selfLight, Vector2? tiling = null)
    {
        string path = Gen + "/Materials/" + name + ".mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        if (src == null)
        {
            Debug.LogWarning(Tag + " " + sourcePath + " was not found; using the URP Lit shader for " + name + ".");
            src = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }
        AssetDatabase.DeleteAsset(path);
        var m = new Material(src) { name = name };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
        if (m.HasProperty("_SelfLight")) m.SetColor("_SelfLight", selfLight);
        if (tiling.HasValue)
        {
            // only the property that really exists (SnakeRoom/Baked has _BaseMap, no _MainTex)
            if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", tiling.Value);
            else if (m.HasProperty("_MainTex")) m.SetTextureScale("_MainTex", tiling.Value);
        }
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    /// <summary>A plain-coloured copy of the corridor's stone material (same shader, so it is lit exactly like the corridor), without its picture - no bricks.</summary>
    static Material MakeSolid(string name, Color color)
    {
        string path = Gen + "/Materials/" + name + ".mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>(CorMat + "CorStone.mat");
        if (src == null) src = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        AssetDatabase.DeleteAsset(path);
        var m = new Material(src) { name = name };
        foreach (var prop in m.GetTexturePropertyNames()) m.SetTexture(prop, null);
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", Vector2.one);
        else if (m.HasProperty("_MainTex")) m.SetTextureScale("_MainTex", Vector2.one);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_SelfLight")) m.SetColor("_SelfLight", Color.black);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Material MakeGlowMat(string name, string sourcePath)
    {
        string path = Gen + "/Materials/" + name + ".mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        Material m;
        if (src != null) m = new Material(src) { name = name };
        else
        {
            var sh = Shader.Find("EscapeRoom/Glow");
            if (sh == null) { Debug.LogError(Tag + " The shader EscapeRoom/Glow was not found."); return null; }
            m = new Material(sh) { name = name };
        }
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    /// <summary>Builds the clip in memory, with its curves, BEFORE it is written (curves added after CreateAsset were lost in the intro clip once).</summary>
    static AnimationClip MakeClip(string name, bool open)
    {
        string path = Gen + "/Animation/" + name + ".anim";
        var clip = new AnimationClip { name = name, frameRate = 60f };
        clip.legacy = false;

        AnimationCurve lid, glowScale;
        if (open)
        {
            lid = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.55f, -110f), new Keyframe(0.8f, -103f), new Keyframe(1.0f, -105f));
            glowScale = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.6f, 1f), new Keyframe(1.0f, 1f));
        }
        else
        {
            lid = new AnimationCurve(new Keyframe(0f, -105f), new Keyframe(0.7f, 0f), new Keyframe(0.85f, -4f), new Keyframe(1.0f, 0f));
            glowScale = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 0f), new Keyframe(1.0f, 0f));
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Lid", typeof(Transform), "localEulerAnglesRaw.z"), lid);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("InnerGlow", typeof(Transform), "m_LocalScale.x"), glowScale);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("InnerGlow", typeof(Transform), "m_LocalScale.y"), glowScale);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("InnerGlow", typeof(Transform), "m_LocalScale.z"), glowScale);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        int curves = saved != null ? AnimationUtility.GetCurveBindings(saved).Length : 0;
        Debug.Log(Tag + " Clip " + name + ": " + curves + " curves, " + (saved != null ? saved.length.ToString("0.00") : "?") + " s.");
        if (saved == null || curves == 0)
        {
            Debug.LogError(Tag + " The clip " + name + " came out EMPTY.");
            return null;
        }
        return saved;
    }

    static AnimatorController MakeController(string name, AnimationClip openClip, AnimationClip closeClip)
    {
        if (openClip == null || closeClip == null) return null;
        string path = Gen + "/Animation/" + name + ".controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Open", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Close", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle");
        var sOpen = sm.AddState("Open");
        sOpen.motion = openClip;
        var sClose = sm.AddState("Close");
        sClose.motion = closeClip;
        sm.defaultState = idle;
        AddTrigger(idle, sOpen, "Open");
        AddTrigger(sClose, sOpen, "Open");
        AddTrigger(sOpen, sClose, "Close");
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + " Controller " + name + ": states Idle / Open / Close, triggers Open and Close.");
        return ctrl;
    }

    static void AddTrigger(AnimatorState from, AnimatorState to, string trigger)
    {
        var t = from.AddTransition(to);
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        t.hasExitTime = false;
        t.duration = 0f;
    }
}
