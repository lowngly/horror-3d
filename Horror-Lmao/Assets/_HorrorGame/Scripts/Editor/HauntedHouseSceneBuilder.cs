using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.Editor
{
    public static class HauntedHouseSceneBuilder
    {
        private const string RootFolder = "Assets/_HorrorGame";
        private const string ScenesFolder = RootFolder + "/Scenes";
        private const string MaterialsFolder = RootFolder + "/Materials";
        private const string SettingsFolder = RootFolder + "/Settings";
        private const string ModelsCC0Folder = RootFolder + "/Models/CC0";
        private const string ItchPSXFolder = RootFolder + "/Models/ItchPSX";
        private const string TexturesFolder = RootFolder + "/Textures/PSX";
        private const string PsychoTexFolder = TexturesFolder + "/Psycho";
        private const string AnimationsFolder = RootFolder + "/Animations";
        private const string ScenePath = ScenesFolder + "/HauntedHouse.unity";

        // Spacious Psychopath Mansion (30m x 26m x 4.4m high ceiling, wide 2.2m doorways)
        private const float HalfW = 15.0f;
        private const float HalfD = 13.0f;
        private const float CorridorHalfW = 3.0f;
        private const float WallHeight = 4.4f;
        private const float WallThickness = 0.28f;
        private const float DoorWidth = 2.2f;
        private const float DoorHeight = 2.85f;

        private static Dictionary<string, Material> matCache;
        private static Dictionary<string, Material> psxMatByTexCache;

        [MenuItem("HorrorGame/Build Haunted House MVP")]
        public static void BuildScene()
        {
            EnsureFolders();
            EnforcePSXTextureImportSettings();
            EnforceUISpriteImportSettings();
            EnforceSFXAudioImportSettings();

            matCache = new Dictionary<string, Material>();
            psxMatByTexCache = new Dictionary<string, Material>();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Real gritty photo-textured PSX textures (Point-filtered, seamless World-Space UV!)
            Texture2D texWall = LoadPSXTexture("tex_wall_wallpaper.png");
            Texture2D texCeil = LoadPSXTexture("tex_ceiling_tile.png");
            Texture2D texRug = LoadPSXTexture("tex_rug_vintage.png");
            Texture2D texBlood = LoadPSXTexture("tex_blood_floor.png");
            Texture2D texWoodFloor = LoadPsychoTexture("Wood_01.jpg") ?? LoadPSXTexture("tex_floor_wood.png");
            Texture2D texWoodDark = LoadPsychoTexture("Wood_02.jpg") ?? LoadPSXTexture("tex_door_wood.png");
            Texture2D texKitchenTile = LoadPsychoTexture("Tiles.jpg") ?? LoadPSXTexture("tex_kitchen_tile.png");
            Texture2D texDoorHouse = LoadPSXTexture("tex_house_door_wood.png") ?? LoadPSXTexture("tex_door_wood.png");
            Texture2D texExitHouse = LoadPSXTexture("tex_house_exit_door.png") ?? texDoorHouse;
            Texture2D texDoorMetal = LoadPsychoTexture("Door.jpg") ?? LoadPsychoTexture("door_metal.jpg") ?? LoadPsychoTexture("Metal.jpg");
            Texture2D texConcreteWall = LoadPsychoTexture("concrete_dirty.jpg") ?? LoadPsychoTexture("concrete_dirty_2.jpg");
            Texture2D texConcreteFloor = LoadPsychoTexture("concrete_bare_01.jpg") ?? texConcreteWall;
            Texture2D texBrick = LoadPsychoTexture("bricks.jpg") ?? LoadPSXTexture("tex_fireplace_brick.png");
            Texture2D texMetalRust = LoadPsychoTexture("Metal.jpg");
            Texture2D texMattress = LoadPsychoTexture("Mattress.jpg");
            Texture2D texPipes = LoadPsychoTexture("Pipes.png");
            Texture2D texGravePsx = LoadPSXTexture("tex_graveyard_psx_colormap.png");

            // Architectural materials: _WorldUVScale > 0 AND VertexSnap = 0 (rock-solid ZERO Z-fighting/blinking!)
            Material matFloor = CreatePS1Mat("M_PS1_WoodFloor", new Color(0.68f, 0.65f, 0.62f), texWoodFloor, null, null, 0f, 0f, 0f, 0f, 0.42f);
            Material matCeiling = CreatePS1Mat("M_PS1_Ceiling", new Color(0.55f, 0.58f, 0.55f), texCeil, null, null, 0f, 0f, 0f, 0f, 0.35f);
            Material matWall = CreatePS1Mat("M_PS1_WallPaper", new Color(0.78f, 0.76f, 0.70f), texWall, null, null, 0f, 0f, 0f, 0f, 0.45f);
            Material matConcreteWall = CreatePS1Mat("M_PS1_PrisonConcrete", new Color(0.72f, 0.74f, 0.70f), texConcreteWall, null, null, 0f, 0f, 0f, 0f, 0.36f);
            Material matConcreteFloor = CreatePS1Mat("M_PS1_PrisonFloor", new Color(0.64f, 0.66f, 0.64f), texConcreteFloor, null, null, 0f, 0f, 0f, 0f, 0.40f);
            Material matKitchenFloor = CreatePS1Mat("M_PS1_KitchenTile", new Color(0.68f, 0.70f, 0.66f), texKitchenTile, null, null, 0f, 0f, 0f, 0f, 0.52f);
            Material matBrick = CreatePS1Mat("M_PS1_FireplaceBrick", new Color(0.78f, 0.76f, 0.74f), texBrick, null, null, 0f, 0f, 0f, 0f, 0.55f);

            // Structural & Trim Materials (VertexSnap = 0 on flat surfaces -> zero edge blinking!)
            Material matWallTrim = CreatePS1Mat("M_PS1_DarkWood", new Color(0.45f, 0.40f, 0.35f), texWoodDark, null, null, 0f, 0f, 0f, 0f, 0.45f);
            Material matWardrobe = CreatePS1Mat("M_PS1_LockerWood", new Color(0.62f, 0.58f, 0.52f), texWoodDark, Vector2.one, null, 0f, 0f, 0f);
            Material matDoor = CreatePS1Mat("M_PS1_DoorWood", new Color(0.88f, 0.84f, 0.80f), texDoorHouse, Vector2.one, null, 0f, 0f, 0f);
            Material matMetalDoor = CreatePS1Mat("M_PS1_MetalDoor", new Color(0.75f, 0.76f, 0.74f), texDoorMetal, Vector2.one, null, 0f, 0f, 0f);
            Material matExitDoor = CreatePS1Mat("M_PS1_ExitDoor", new Color(0.88f, 0.82f, 0.78f), texExitHouse, Vector2.one, null, 0f, 0f, 0f);
            Material matMetalRust = CreatePS1Mat("M_PS1_MetalRust", new Color(0.62f, 0.60f, 0.58f), texMetalRust, null, null, 0f, 0f, 0f, 0f, 0.65f);
            Material matPipes = CreatePS1Mat("M_PS1_Pipes", new Color(0.44f, 0.42f, 0.40f), texMetalRust, null, null, 0f, 0f, 0f, 0f, 0.95f);
            Material matMattress = CreatePS1Mat("M_PS1_DirtyMattress", new Color(0.78f, 0.76f, 0.70f), texMattress, Vector2.one, null, 240f, 180f, 0.08f);
            Material matRugCorridor = CreatePS1Mat("M_PS1_RugCorridor", new Color(0.74f, 0.68f, 0.64f), texRug, new Vector2(1f, 9f), null, 0f, 0f, 0f);
            Material matBlood = CreatePS1Mat("M_PS1_BloodDecal", new Color(0.88f, 0.88f, 0.88f), texBlood, Vector2.one, null, 0f, 0f, 0f, 0.4f);
            Material matEmbers = CreatePS1Mat("M_PS1_FireEmbers", new Color(1f, 0.45f, 0.12f), null, null, new Color(1f, 0.42f, 0.08f) * 2.4f, 0f, 0f, 0f);
            Material matBrass = CreatePS1Mat("M_PS1_Brass", new Color(0.72f, 0.56f, 0.22f), null, null, null, 0f, 0f, 0f);
            Material matExitSign = CreatePS1Mat("M_PS1_ExitGlow", new Color(0.95f, 0.14f, 0.10f), null, null, new Color(1f, 0.12f, 0.08f) * 2.5f, 0f, 0f, 0f);
            Material matMoonPane = CreatePS1Mat("M_PS1_MoonWindow", new Color(0.24f, 0.38f, 0.60f), null, null, new Color(0.24f, 0.40f, 0.66f) * 1.15f, 0f, 0f, 0f);
            Material matGravePsx = CreatePS1Mat("M_PS1_GraveyardCC0", new Color(0.82f, 0.82f, 0.78f), texGravePsx, Vector2.one, null, 240f, 180f, 0.08f);
            Material matExteriorGround = CreatePS1Mat("M_PS1_ExteriorDirt", new Color(0.24f, 0.26f, 0.24f), texConcreteFloor, null, null, 0f, 0f, 0f, 0f, 0.35f);

            // RetroHorrorKit (3Dexter3D, CC0) materials — NO neon glow on keys (must search with flashlight!)
            Material matHKFlashlight = CreatePS1Mat("M_PS1_HK_Flashlight", new Color(0.85f, 0.85f, 0.82f), LoadAssetTex($"{ItchPSXFolder}/RetroHorrorKit/Flashlight-V2.0_256.png"), Vector2.one, null, 240f, 180f, 0.08f);
            Material matHKKey = CreatePS1Mat("M_PS1_HK_Key", new Color(0.84f, 0.72f, 0.48f), LoadAssetTex($"{ItchPSXFolder}/RetroHorrorKit/KeyBake-V2.0_256.png"), Vector2.one, null, 240f, 180f, 0.10f);
            Material matCellLockpick = CreatePS1Mat("M_PS1_CellLockpick", new Color(0.68f, 0.64f, 0.58f), texMetalRust, Vector2.one, null, 240f, 180f, 0.08f);
            Material matHKKnife = CreatePS1Mat("M_PS1_HK_Knife", new Color(0.88f, 0.85f, 0.85f), LoadAssetTex($"{ItchPSXFolder}/RetroHorrorKit/Knife-V2.0_256.png"), Vector2.one, null, 240f, 180f, 0.10f);
            Material matHKLock = CreatePS1Mat("M_PS1_HK_Padlock", new Color(0.88f, 0.84f, 0.78f), LoadAssetTex($"{ItchPSXFolder}/RetroHorrorKit/LockBake-V2.0_256.png"), Vector2.one, null, 240f, 180f, 0.10f);
            Material matHKRadio = CreatePS1Mat("M_PS1_HK_Radio", new Color(0.82f, 0.80f, 0.76f), LoadAssetTex($"{ItchPSXFolder}/RetroHorrorKit/RadioBake-V2.0_256.png"), Vector2.one, null, 240f, 180f, 0.10f);

            // Sackhead Killer (ArediusPSX)
            Material matSackhead = CreatePS1Mat("M_PS1_SackheadKiller", new Color(0.94f, 0.92f, 0.90f), LoadAssetTex($"{ItchPSXFolder}/SackheadKiller/PSX_BagMan_TEXTURES.png"), Vector2.one, null, 200f, 150f, 0.20f);

            // 1. Balanced Dark PS1/VHS Atmosphere
            SetupAtmosphereAndVolume();

            // 2. Audio Manager (100% Original Web-Tool + SoundCraft Mastered SFX!)
            GameObject audioObj = new GameObject("HorrorAudioManager");
            HorrorAudioManager audioManager = audioObj.AddComponent<HorrorAudioManager>();
            AudioSource ambienceSrc = CreateChildAudioSource(audioObj.transform, "AmbienceSource", true);
            AudioSource heartbeatSrc = CreateChildAudioSource(audioObj.transform, "HeartbeatSource", true);
            AudioSource footstepSrc = CreateChildAudioSource(audioObj.transform, "FootstepSource", false);
            AudioSource sfxSrc = CreateChildAudioSource(audioObj.transform, "SFXSource", false);
            SetField(audioManager, "ambienceSource", ambienceSrc);
            SetField(audioManager, "heartbeatSource", heartbeatSrc);
            SetField(audioManager, "footstepSource", footstepSrc);
            SetField(audioManager, "sfxSource", sfxSrc);

            WireHorrorSFXClips(audioManager);

            // 3. Static Spacious Psychopath Mansion Architecture (30m x 26m x 4.4m high!)
            GameObject envRoot = new GameObject("Environment");
            GameObject navStaticRoot = new GameObject("HouseNavStatic");
            navStaticRoot.transform.SetParent(envRoot.transform);

            // 7 Non-Overlapping Floor Slabs (all flush at Y = 0.000 — ZERO Z-fighting floor flicker!)
            CreateBox("Floor_Corridor", navStaticRoot.transform, new Vector3(0f, -0.1f, 0f), new Vector3(6.0f, 0.2f, 26.2f), matFloor);
            CreateBox("Floor_PrisonCellZone", navStaticRoot.transform, new Vector3(-9.0f, -0.1f, -8.65f), new Vector3(12.0f, 0.2f, 8.7f), matConcreteFloor);
            CreateBox("Floor_Bedroom", navStaticRoot.transform, new Vector3(-9.0f, -0.1f, 0f), new Vector3(12.0f, 0.2f, 8.6f), matFloor);
            CreateBox("Floor_Study", navStaticRoot.transform, new Vector3(-9.0f, -0.1f, 8.65f), new Vector3(12.0f, 0.2f, 8.7f), matFloor);
            CreateBox("Floor_Dining", navStaticRoot.transform, new Vector3(9.0f, -0.1f, -8.65f), new Vector3(12.0f, 0.2f, 8.7f), matFloor);
            CreateBox("Floor_KitchenTile", navStaticRoot.transform, new Vector3(9.0f, -0.1f, 0f), new Vector3(12.0f, 0.2f, 8.6f), matKitchenFloor);
            CreateBox("Floor_StorageConcrete", navStaticRoot.transform, new Vector3(9.0f, -0.1f, 8.65f), new Vector3(12.0f, 0.2f, 8.7f), matConcreteFloor);

            CreateBox("Ceiling_Main", navStaticRoot.transform, new Vector3(0f, WallHeight + 0.1f, 0f), new Vector3(30.6f, 0.2f, 26.6f), matCeiling);

            // Heavy Dark Exposed Wooden Ceiling Beams across entire mansion
            for (float z = -10.5f; z <= 10.6f; z += 3.5f)
            {
                CreateBox($"Beam_Full_{z:F1}", navStaticRoot.transform, new Vector3(0f, WallHeight - 0.16f, z), new Vector3(29.6f, 0.30f, 0.28f), matWallTrim, false);
            }

            // Rusty Ceiling Pipes running through Psychopath's Holding Cell, Butcher Kitchen, and Torture Storage!
            CreatePipe("Pipe_PrisonCell", navStaticRoot.transform, new Vector3(-11.5f, WallHeight - 0.45f, -8.6f), new Vector3(6.8f, 0.16f, 0.16f), matPipes);
            CreatePipe("Pipe_Kitchen", navStaticRoot.transform, new Vector3(11.5f, WallHeight - 0.45f, 0f), new Vector3(0.16f, 0.16f, 8.2f), matPipes);
            CreatePipe("Pipe_Storage", navStaticRoot.transform, new Vector3(9.5f, WallHeight - 0.45f, 9.0f), new Vector3(11.0f, 0.16f, 0.16f), matPipes);

            // Outer Walls (strictly non-overlapping coplanar joints -> ZERO wall corner Z-fighting!)
            CreateBox("Wall_Outer_West_Prison", navStaticRoot.transform, new Vector3(-HalfW, WallHeight * 0.5f, -8.65f), new Vector3(WallThickness, WallHeight, 8.70f), matConcreteWall);
            CreateBox("Wall_Outer_West_North", navStaticRoot.transform, new Vector3(-HalfW, WallHeight * 0.5f, 4.35f), new Vector3(WallThickness, WallHeight, 17.30f), matWall);
            CreateBox("Wall_Outer_East", navStaticRoot.transform, new Vector3(HalfW, WallHeight * 0.5f, 0f), new Vector3(WallThickness, WallHeight, HalfD * 2f), matWall);

            // South Wall (exact non-overlapping seam at X = -3.0!)
            CreateBox("Wall_Outer_South_Prison", navStaticRoot.transform, new Vector3(-9.0f, WallHeight * 0.5f, -HalfD), new Vector3(12.0f, WallHeight, WallThickness), matConcreteWall);
            BuildWallAlongX("Wall_Outer_South_CenterEast", navStaticRoot.transform, -HalfD, -CorridorHalfW, HalfW, new[] { 0f }, matWall, matWallTrim);

            // North Wall (Z = +13) with barred bay window looking out to foggy graveyard trees
            CreateBox("Wall_Outer_North_L", navStaticRoot.transform, new Vector3(-8.5f, WallHeight * 0.5f, HalfD), new Vector3(13.0f, WallHeight, WallThickness), matWall);
            CreateBox("Wall_Outer_North_R", navStaticRoot.transform, new Vector3(8.5f, WallHeight * 0.5f, HalfD), new Vector3(13.0f, WallHeight, WallThickness), matWall);
            CreateBox("Wall_Outer_North_Bottom", navStaticRoot.transform, new Vector3(0f, 0.65f, HalfD), new Vector3(4.0f, 1.3f, WallThickness), matWall);
            CreateBox("Wall_Outer_North_Top", navStaticRoot.transform, new Vector3(0f, 3.85f, HalfD), new Vector3(4.0f, 1.1f, WallThickness), matWall);
            for (float bx = -1.4f; bx <= 1.41f; bx += 0.7f)
            {
                CreateBox($"Window_Bar_{bx:F1}", navStaticRoot.transform, new Vector3(bx, 2.3f, HalfD - 0.04f), new Vector3(0.08f, 2.05f, 0.08f), matMetalRust, false);
            }
            CreateBox("Window_Crossbar", navStaticRoot.transform, new Vector3(0f, 2.3f, HalfD - 0.04f), new Vector3(4.0f, 0.08f, 0.08f), matMetalRust, false);
            CreateBox("Window_MoonBackdrop", envRoot.transform, new Vector3(0f, 3.2f, 24.5f), new Vector3(22f, 10f, 0.2f), matMoonPane, false);

            // Exterior Foggy Graveyard Vista outside North Window
            BuildExteriorGraveyardBackdrop(envRoot.transform, matExteriorGround, matGravePsx);

            // Playable Midnight Escape Forest outside South Front Exit Door (Z = -13 down to -62!)
            BuildSouthEscapeForest(envRoot.transform, matExteriorGround, matFloor, matWallTrim, matMetalRust, matGravePsx);

            // Grand Corridor Walls & Room Dividers inset cleanly by half WallThickness so NO walls share coplanar faces!
            float halfT = WallThickness * 0.5f;
            BuildWallAlongZ("Wall_Corridor_West", navStaticRoot.transform, -CorridorHalfW, -HalfD + halfT, HalfD - halfT, new[] { -8.6f, 0f, 8.6f }, matWall, matWallTrim);
            BuildWallAlongZ("Wall_Corridor_East", navStaticRoot.transform, CorridorHalfW, -HalfD + halfT, HalfD - halfT, new[] { -8.6f, 0f, 8.6f }, matWall, matWallTrim);
            BuildWallAlongX("Wall_Div_Left_South", navStaticRoot.transform, -4.3f, -HalfW + halfT, -CorridorHalfW - halfT, new[] { -7.2f }, matConcreteWall, matWallTrim);
            BuildWallAlongX("Wall_Div_Left_North", navStaticRoot.transform, 4.3f, -HalfW + halfT, -CorridorHalfW - halfT, new[] { -9.0f }, matWall, matWallTrim);
            BuildWallAlongX("Wall_Div_Right_South", navStaticRoot.transform, -4.3f, CorridorHalfW + halfT, HalfW - halfT, new[] { 9.0f }, matWall, matWallTrim);
            BuildWallAlongX("Wall_Div_Right_North", navStaticRoot.transform, 4.3f, CorridorHalfW + halfT, HalfW - halfT, new[] { 9.0f }, matWall, matWallTrim);

            // Corridor Rug cleanly elevated 1.8cm above Floor_Corridor (zero Z-fighting!)
            CreateBox("Rug_Corridor", navStaticRoot.transform, new Vector3(0f, 0.018f, 0f), new Vector3(2.4f, 0.016f, 22.8f), matRugCorridor, false);

            // Bloodstains cleanly elevated above floor/rug with zero Z-fighting!
            CreateFloorDecal("Blood_PrisonCell", navStaticRoot.transform, new Vector3(-11.8f, 0.032f, -9.2f), 1.8f, 15f, matBlood);
            CreateFloorDecal("Blood_Corridor", navStaticRoot.transform, new Vector3(0.4f, 0.042f, -2.0f), 2.1f, 24f, matBlood);
            CreateFloorDecal("Blood_Dining", navStaticRoot.transform, new Vector3(9.0f, 0.032f, -8.5f), 2.5f, 110f, matBlood);
            CreateFloorDecal("Blood_Kitchen", navStaticRoot.transform, new Vector3(11.2f, 0.032f, 0.6f), 2.2f, -55f, matBlood);
            CreateFloorDecal("Blood_Storage", navStaticRoot.transform, new Vector3(10.5f, 0.032f, 7.6f), 2.0f, -35f, matBlood);

            // =====================================================================
            // NEW: LOCKED PSYCHOPATH PRISON CELL BARS (SW Corner: X -15..-9.6, Z -13..-7.2)
            // =====================================================================
            BuildPrisonCellCage(navStaticRoot.transform, matMetalRust, matConcreteWall);

            // 4. 100% Cohesive Gritty PSX Psychopath House Props + 4 Hiding Wardrobes + 3 Hideable Tables!
            BuildPsychopathMansionProps(navStaticRoot.transform, matMetalRust, matExitSign, matBrick, matEmbers, matWallTrim, matWardrobe, matMetalDoor, matMattress, matHKRadio, matHKKnife, matGravePsx);

            // 5. Dramatic Pools of Practical Horror Lighting
            GameObject lightsRoot = new GameObject("HorrorLights");
            lightsRoot.transform.SetParent(envRoot.transform);
            CreatePracticalLight("Light_PrisonCellBulb", lightsRoot.transform, new Vector3(-12.2f, 3.35f, -10.2f), new Color(0.84f, 0.94f, 0.76f), 12.5f, 13.5f, true);
            CreatePracticalLight("Light_HoldingRoomLamp", lightsRoot.transform, new Vector3(-6.8f, 2.85f, -10.4f), new Color(1f, 0.72f, 0.38f), 9.5f, 12.5f, true);
            CreatePracticalLight("Light_CorridorSouth", lightsRoot.transform, new Vector3(0f, 3.8f, -6.5f), new Color(0.95f, 0.80f, 0.56f), 7.0f, 13.5f, true);
            CreatePracticalLight("Light_CorridorNorth", lightsRoot.transform, new Vector3(0f, 3.8f, 4.5f), new Color(0.85f, 0.78f, 0.62f), 6.0f, 13.0f, true);
            CreatePracticalLight("Light_ExitRedGlow", lightsRoot.transform, new Vector3(0f, 3.1f, -12.3f), new Color(1f, 0.14f, 0.10f), 8.5f, 10.0f, false);
            CreatePracticalLight("Light_MoonNorth", lightsRoot.transform, new Vector3(0f, 2.8f, 12.2f), new Color(0.38f, 0.58f, 0.96f), 12.0f, 16.0f, false);
            CreatePracticalLight("Light_DiningFireplace", lightsRoot.transform, new Vector3(13.6f, 1.05f, -8.6f), new Color(1f, 0.54f, 0.20f), 11.0f, 14.5f, true);
            CreatePracticalLight("Light_DiningCandle", lightsRoot.transform, new Vector3(9.2f, 1.35f, -7.8f), new Color(1f, 0.64f, 0.26f), 7.5f, 11.0f, true);
            CreatePracticalLight("Light_KitchenOverhead", lightsRoot.transform, new Vector3(9.5f, 3.85f, 0.2f), new Color(0.76f, 0.90f, 0.80f), 8.5f, 13.5f, true);
            CreatePracticalLight("Light_BedroomLamp", lightsRoot.transform, new Vector3(-13.4f, 1.35f, -1.7f), new Color(1f, 0.70f, 0.38f), 8.0f, 12.0f, false);
            CreatePracticalLight("Light_StudyPCGlow", lightsRoot.transform, new Vector3(-11.4f, 1.45f, 10.2f), new Color(0.50f, 0.88f, 0.76f), 8.5f, 13.0f, false);
            CreatePracticalLight("Light_StorageLantern", lightsRoot.transform, new Vector3(7.4f, 1.35f, 11.5f), new Color(1f, 0.68f, 0.30f), 8.0f, 12.0f, true);

            // 6. Bake NavMesh cleanly before adding dynamic doors
            NavMeshSurface navSurface = navStaticRoot.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navSurface.BuildNavMesh();

            // 6b. GPU/CPU Optimization: Static Batching + Occlusion flags + trim unnecessary shadow casters!
            OptimizeStaticEnvironment(envRoot);

            // 7. Interactive Doors: Locked Prison Cell Gate (with rusty padlock!) + 6 Cohesive Wooden House Doors + Heavy Wooden Front Exit!
            GameObject doorsRoot = new GameObject("InteractiveDoors");
            CreatePrisonCellGate("Door_PrisonCell", doorsRoot.transform, new Vector3(-9.6f, 0f, -9.2f), matMetalRust, matHKLock, audioManager);
            CreateHingedDoor("Door_HoldingRoom", doorsRoot.transform, new Vector3(-CorridorHalfW, 0f, -8.6f), true, false, "Pintu Ruang Tahanan", matDoor, matBrass, audioManager);
            CreateHingedDoor("Door_Bedroom", doorsRoot.transform, new Vector3(-CorridorHalfW, 0f, 0f), true, false, "Pintu Kamar Psikopat", matDoor, matBrass, audioManager);
            CreateHingedDoor("Door_Study", doorsRoot.transform, new Vector3(-CorridorHalfW, 0f, 8.6f), true, false, "Pintu Ruang Kerja", matDoor, matBrass, audioManager);
            CreateHingedDoor("Door_DiningRoom", doorsRoot.transform, new Vector3(CorridorHalfW, 0f, -8.6f), false, false, "Pintu Ruang Makan", matDoor, matBrass, audioManager);
            CreateHingedDoor("Door_Kitchen", doorsRoot.transform, new Vector3(CorridorHalfW, 0f, 0f), false, false, "Pintu Dapur Jagal", matDoor, matBrass, audioManager);
            CreateHingedDoor("Door_Storage", doorsRoot.transform, new Vector3(CorridorHalfW, 0f, 8.6f), false, false, "Pintu Gudang", matDoor, matBrass, audioManager);
            CreateExitDoor("Door_FrontExit", doorsRoot.transform, new Vector3(0f, 0f, -HalfD), matExitDoor, matMetalRust, matHKLock, audioManager);

            // 8. Hidden Collectibles: Rusty Lockpick (NO key inside prison cell!) + 5 Randomized Hard-to-Find Keys (NO glowing beacons!)
            GameObject keysRoot = new GameObject("CollectibleKeys");
            CreateCellLockpickPickup("Item_00_CellLockpick", keysRoot.transform, "Kawat Pembobol Gembok", matCellLockpick,
                new[]
                {
                    new Vector3(-13.18f, 0.04f, -10.95f), // Tucked along edge of dirty prison cot
                    new Vector3(-14.08f, 0.04f, -8.08f),  // Tucked beside the corner skull
                    new Vector3(-10.85f, 0.04f, -7.52f)   // Tucked behind the wooden barrel near bars
                });

            CreateHiddenPSXKey("Key_01_Dining", keysRoot.transform, "Kunci Tua", matHKKey,
                new[]
                {
                    new Vector3(13.72f, 0.05f, -7.65f),   // Dark fireplace hearth corner
                    new Vector3(7.35f, 0.05f, -9.85f),    // Floor beneath knocked-over dining chair
                    new Vector3(13.35f, 0.05f, -5.25f)    // Dark corner behind red armchair
                });

            CreateHiddenPSXKey("Key_02_Kitchen", keysRoot.transform, "Kunci Tua", matHKKey,
                new[]
                {
                    new Vector3(11.65f, 0.05f, 3.65f),    // Wedged behind barrel & crate in dark corner
                    new Vector3(14.10f, 1.08f, 2.48f),    // Far shadowed end of butcher counter behind skull
                    new Vector3(13.25f, 0.05f, -3.45f)    // Cold floor beside meat freezer
                });

            CreateHiddenPSXKey("Key_03_Bedroom", keysRoot.transform, "Kunci Tua", matHKKey,
                new[]
                {
                    new Vector3(-13.35f, 0.05f, 1.62f),   // Tucked low beside rusty psychopath bed
                    new Vector3(-14.15f, 0.05f, 3.25f),   // Behind stacked books in dark NW corner
                    new Vector3(-7.25f, 0.05f, -3.65f)    // Shadowed floor beside worn couch
                });

            CreateHiddenPSXKey("Key_04_Study", keysRoot.transform, "Kunci Tua", matHKKey,
                new[]
                {
                    new Vector3(-11.45f, 0.05f, 11.45f),  // Floor behind weathered study desk legs
                    new Vector3(-5.35f, 0.05f, 12.25f),   // Beside open file cabinet in dark corner
                    new Vector3(-14.05f, 0.05f, 6.15f)    // Shadowed floor beside tall bookcase
                });

            CreateHiddenPSXKey("Key_05_Storage", keysRoot.transform, "Kunci Tua", matHKKey,
                new[]
                {
                    new Vector3(13.60f, 0.62f, 8.35f),    // Lying quietly on top of dark old coffin
                    new Vector3(13.85f, 0.05f, 5.15f),    // Behind crates & barrel in SE dark corner
                    new Vector3(4.15f, 0.05f, 12.35f)     // Behind rusted shovel in dark NW corner
                });

            // Collectible Flashlight resting right OUTSIDE the prison bars on the Holding Room guard table!
            CreateFlashlightPickup("Item_FlashlightPickup", keysRoot.transform, new Vector3(-6.62f, 0.84f, -11.32f), matHKFlashlight);

            // 9. PS1/VHS Screen Canvas + Retro HUD Canvas
            RawImage ps1ScreenImg = BuildPS1DisplayCanvas();
            HorrorHUD hud = BuildHorrorUI();

            // 10. Player spawned INSIDE the Locked Prison Cell!
            GameObject playerObj = BuildPlayer(audioManager, hud, matHKFlashlight, ps1ScreenImg, out FirstPersonController fpsController, out FlashlightController flashlightController, out PS1RetroDisplay ps1Display);

            // 11. Patrol Waypoints & SACKHEAD KILLER (with Fair Lose-Trail & Hiding Stealth!)
            Transform[] waypoints = BuildPatrolWaypoints();
            GhostAI ghostAI = BuildSackheadEnemy(playerObj.transform, waypoints, audioManager, matSackhead);

            // 11b. Main Menu Live Haunted Corridor Camera Anchor
            GameObject menuCamAnchor = new GameObject("MenuCameraAnchor");
            menuCamAnchor.transform.position = new Vector3(0f, 1.80f, -6.2f);
            menuCamAnchor.transform.LookAt(new Vector3(0f, 1.65f, 11.0f));

            // 12. Game Manager
            GameObject gmObj = new GameObject("HorrorGameManager");
            HorrorGameManager gm = gmObj.AddComponent<HorrorGameManager>();
            SetField(gm, "totalKeysRequired", 5);
            SetField(gm, "playerController", fpsController);
            SetField(gm, "flashlightController", flashlightController);
            SetField(gm, "ps1Display", ps1Display);
            SetField(gm, "menuCameraAnchor", menuCamAnchor.transform);
            SetField(gm, "ghostAI", ghostAI);
            SetField(gm, "hud", hud);
            SetField(gm, "audioManager", audioManager);

            // 13. Save Scene & Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[HauntedHouseSceneBuilder] Built Psychopath House + Locked Prison Cell + Hiding Spots + Seamless World-UV: {ScenePath}");
        }

        private static void EnsureFolders()
        {
            string[] folders = { RootFolder, ScenesFolder, MaterialsFolder, SettingsFolder, AnimationsFolder };
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            }
            AssetDatabase.Refresh();
        }

        private static void EnforcePSXTextureImportSettings()
        {
            string[] searchDirs = { TexturesFolder, $"{ItchPSXFolder}/LimesPSXHorror" };
            foreach (string dir in searchDirs)
            {
                if (!Directory.Exists(dir)) continue;
                string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { dir });
                foreach (string g in texGuids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    TextureImporter imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (imp != null && (imp.filterMode != FilterMode.Point || !imp.mipmapEnabled || imp.maxTextureSize > 256))
                    {
                        imp.filterMode = FilterMode.Point;
                        imp.maxTextureSize = 256;
                        // Enable mipmaps with Point filtering so textures stay chunky PS1 up close WITHOUT shimmering/blinking when walking!
                        imp.mipmapEnabled = true;
                        imp.textureCompression = TextureImporterCompression.Uncompressed;
                        imp.wrapMode = p.Contains("blood") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                        imp.SaveAndReimport();
                    }
                }
            }
        }

        private static Texture2D LoadPSXTexture(string fileName) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{fileName}");
        private static Texture2D LoadPsychoTexture(string fileName) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{PsychoTexFolder}/{fileName}");
        private static Texture2D LoadAssetTex(string assetPath) => AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);

        private static Material CreatePS1Mat(string name, Color baseColor, Texture2D mainTex = null, Vector2? tiling = null, Color? emission = null,
            float snapX = 240f, float snapY = 180f, float affine = 0.0f, float cutoff = 0f, float worldUVScale = 0f)
        {
            if (matCache.TryGetValue(name, out Material cached) && cached != null) return cached;

            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("HorrorGame/PS1Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;
            mat.enableInstancing = true;
            mat.SetFloat("_VertexSnapX", snapX);
            mat.SetFloat("_VertexSnapY", snapY);
            mat.SetFloat("_AffineIntensity", affine);
            mat.SetFloat("_WorldUVScale", worldUVScale);
            mat.SetFloat("_AmbientBoost", 0.095f);
            mat.SetFloat("_LightGain", 1.35f);
            mat.SetFloat("_Cutoff", cutoff);

            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
                mat.mainTexture = mainTex;
                Vector2 t = tiling ?? Vector2.one;
                mat.SetTextureScale("_BaseMap", t);
                mat.mainTextureScale = t;
            }
            else
            {
                mat.SetTexture("_BaseMap", null);
                mat.mainTexture = null;
            }

            if (emission.HasValue)
            {
                mat.SetColor("_EmissionColor", emission.Value);
                if (mainTex != null) mat.SetTexture("_EmissionMap", mainTex);
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
                mat.SetTexture("_EmissionMap", null);
            }

            EditorUtility.SetDirty(mat);
            matCache[name] = mat;
            return mat;
        }

        private static Material GetOrConvertToPS1PhotoMat(Material sourceMat, Color tint)
        {
            if (sourceMat == null) return matCache["M_PS1_DarkWood"];

            Texture2D tex = sourceMat.mainTexture as Texture2D;
            if (tex == null && sourceMat.HasProperty("_BaseMap"))
            {
                tex = sourceMat.GetTexture("_BaseMap") as Texture2D;
            }

            if (tex != null)
            {
                string key = "M_PS1_Photo_" + tex.name;
                if (psxMatByTexCache.TryGetValue(key, out Material cached) && cached != null) return cached;
                Material m = CreatePS1Mat(key, tint, tex, Vector2.one, null, 240f, 180f, 0.10f);
                psxMatByTexCache[key] = m;
                return m;
            }

            return matCache["M_PS1_DarkWood"];
        }

        private static void SetupAtmosphereAndVolume()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.105f, 0.115f, 0.130f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.022f, 0.026f, 0.034f);
            RenderSettings.fogDensity = 0.045f;

            GameObject moonObj = new GameObject("Directional_Moonlight");
            Light moonLight = moonObj.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.45f, 0.58f, 0.80f);
            moonLight.intensity = 0.08f;
            moonLight.shadows = LightShadows.None;
            moonObj.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            string profilePath = $"{SettingsFolder}/HorrorVolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.components.Clear();

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.32f);
            bloom.scatter.Override(0.5f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.16f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(-18f);
            colorAdj.colorFilter.Override(new Color(0.95f, 0.97f, 0.95f));

            EditorUtility.SetDirty(profile);

            GameObject volObj = new GameObject("Global_HorrorVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        private static void BuildPrisonCellCage(Transform parent, Material rustMat, Material concreteMat)
        {
            Transform cage = new GameObject("PrisonCell_Cage").transform;
            cage.SetParent(parent, false);

            // North side of cell (Z = -7.2, X from -14.85 to -9.6): iron bars + top & bottom steel rails!
            CreateBox("Cell_NorthRail_Bot", cage, new Vector3(-12.22f, 0.12f, -7.2f), new Vector3(5.3f, 0.24f, 0.18f), rustMat);
            CreateBox("Cell_NorthRail_Mid", cage, new Vector3(-12.22f, 1.55f, -7.2f), new Vector3(5.3f, 0.10f, 0.14f), rustMat, false);
            CreateBox("Cell_NorthRail_Top", cage, new Vector3(-12.22f, 3.05f, -7.2f), new Vector3(5.3f, 0.18f, 0.18f), rustMat);
            CreateBox("Cell_NorthHeader", cage, new Vector3(-12.22f, 3.72f, -7.2f), new Vector3(5.3f, 1.35f, 0.22f), concreteMat);
            // Solid invisible collider blocking walking through the North bars
            GameObject northCol = new GameObject("Cell_NorthBarsCollider");
            northCol.transform.SetParent(cage, false);
            northCol.transform.position = new Vector3(-12.22f, 1.5f, -7.2f);
            BoxCollider nbc = northCol.AddComponent<BoxCollider>();
            nbc.size = new Vector3(5.3f, 3.0f, 0.16f);

            for (float x = -14.55f; x <= -9.85f; x += 0.34f)
            {
                CreateBox($"Cell_NBar_{x:F1}", cage, new Vector3(x, 1.55f, -7.2f), new Vector3(0.06f, 2.95f, 0.06f), rustMat, false);
            }

            // East side of cell (X = -9.6, Z from -12.85 to -7.2), with 1.5m wide gate opening centered at Z = -9.2 (from -9.95 to -8.45)!
            // South bar segment: Z from -12.85 to -9.95 (len 2.9m)
            CreateBox("Cell_EastSegS_RailBot", cage, new Vector3(-9.6f, 0.12f, -11.4f), new Vector3(0.18f, 0.24f, 2.9f), rustMat);
            CreateBox("Cell_EastSegS_RailMid", cage, new Vector3(-9.6f, 1.55f, -11.4f), new Vector3(0.14f, 0.10f, 2.9f), rustMat, false);
            CreateBox("Cell_EastSegS_RailTop", cage, new Vector3(-9.6f, 3.05f, -11.4f), new Vector3(0.18f, 0.18f, 2.9f), rustMat);
            GameObject eastSCol = new GameObject("Cell_EastSBarsCollider");
            eastSCol.transform.SetParent(cage, false);
            eastSCol.transform.position = new Vector3(-9.6f, 1.5f, -11.4f);
            BoxCollider esbc = eastSCol.AddComponent<BoxCollider>();
            esbc.size = new Vector3(0.16f, 3.0f, 2.9f);
            for (float z = -12.65f; z <= -10.05f; z += 0.34f)
            {
                CreateBox($"Cell_ESBar_{z:F1}", cage, new Vector3(-9.6f, 1.55f, z), new Vector3(0.06f, 2.95f, 0.06f), rustMat, false);
            }

            // North bar segment: Z from -8.45 to -7.2 (len 1.25m)
            CreateBox("Cell_EastSegN_RailBot", cage, new Vector3(-9.6f, 0.12f, -7.82f), new Vector3(0.18f, 0.24f, 1.25f), rustMat);
            CreateBox("Cell_EastSegN_RailTop", cage, new Vector3(-9.6f, 3.05f, -7.82f), new Vector3(0.18f, 0.18f, 1.25f), rustMat);
            GameObject eastNCol = new GameObject("Cell_EastNBarsCollider");
            eastNCol.transform.SetParent(cage, false);
            eastNCol.transform.position = new Vector3(-9.6f, 1.5f, -7.82f);
            BoxCollider enbc = eastNCol.AddComponent<BoxCollider>();
            enbc.size = new Vector3(0.16f, 3.0f, 1.25f);
            for (float z = -8.35f; z <= -7.35f; z += 0.34f)
            {
                CreateBox($"Cell_ENBar_{z:F1}", cage, new Vector3(-9.6f, 1.55f, z), new Vector3(0.06f, 2.95f, 0.06f), rustMat, false);
            }

            // Header above East cell wall & gate
            CreateBox("Cell_EastHeader", cage, new Vector3(-9.6f, 3.72f, -10.0f), new Vector3(0.22f, 1.35f, 5.8f), concreteMat);
            // Corner Steel Pillar
            CreateBox("Cell_CornerPost", cage, new Vector3(-9.6f, 1.55f, -7.2f), new Vector3(0.22f, 3.1f, 0.22f), rustMat);
        }

        private static void CreatePrisonCellGate(string name, Transform parent, Vector3 gateCenter, Material rustMat, Material padlockMat, HorrorAudioManager audioManager)
        {
            float gateW = 1.46f;
            float gateH = 2.86f;

            GameObject pivotObj = new GameObject(name);
            pivotObj.transform.SetParent(parent, false);
            pivotObj.transform.position = new Vector3(gateCenter.x, 0f, gateCenter.z - gateW * 0.5f);

            // Collider leaf for player interaction + blocking passage while locked
            GameObject leafRoot = new GameObject("CellGate_Frame");
            leafRoot.transform.SetParent(pivotObj.transform, false);
            leafRoot.transform.localPosition = new Vector3(0f, gateH * 0.5f, gateW * 0.5f);
            BoxCollider col = leafRoot.AddComponent<BoxCollider>();
            col.size = new Vector3(0.12f, gateH, gateW);

            // Visual rusty iron frame + vertical bars on gate!
            CreateBox("Gate_Top", leafRoot.transform, new Vector3(0f, gateH * 0.5f - 0.06f, 0f), new Vector3(0.10f, 0.12f, gateW), rustMat, false);
            CreateBox("Gate_Mid", leafRoot.transform, new Vector3(0f, 0f, 0f), new Vector3(0.10f, 0.10f, gateW), rustMat, false);
            CreateBox("Gate_Bot", leafRoot.transform, new Vector3(0f, -gateH * 0.5f + 0.06f, 0f), new Vector3(0.10f, 0.12f, gateW), rustMat, false);
            CreateBox("Gate_Left", leafRoot.transform, new Vector3(0f, 0f, -gateW * 0.5f + 0.05f), new Vector3(0.10f, gateH, 0.10f), rustMat, false);
            CreateBox("Gate_Right", leafRoot.transform, new Vector3(0f, 0f, gateW * 0.5f - 0.05f), new Vector3(0.10f, gateH, 0.10f), rustMat, false);
            for (float z = -0.48f; z <= 0.49f; z += 0.24f)
            {
                CreateBox($"Gate_Bar_{z:F2}", leafRoot.transform, new Vector3(0f, 0f, z), new Vector3(0.055f, gateH - 0.12f, 0.055f), rustMat, false);
            }

            // Visible rusted padlock on the cell gate latch! Disappears when picked with Kawat Pembobol!
            GameObject padlock = ExtractHorrorKitItem("Lock_", "PSX_CellPadlock", leafRoot.transform, Vector3.zero, 0.26f, Vector3.zero, padlockMat);
            if (padlock != null)
            {
                padlock.transform.localPosition = new Vector3(-0.08f, -0.05f, gateW * 0.5f - 0.12f);
                padlock.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            }

            DoorInteractable door = pivotObj.AddComponent<DoorInteractable>();
            SetField(door, "doorName", "Pintu Sel Penjara");
            SetField(door, "doorPivot", pivotObj.transform);
            SetField(door, "openAngle", 98f);
            SetField(door, "openSpeed", 4.2f);
            SetField(door, "isExitDoor", false);
            SetField(door, "isCellDoor", true);
            SetField(door, "lockpickDuration", 2.6f);
            SetField(door, "padlockVisual", padlock);
            SetField(door, "audioManager", audioManager);
        }

        /// <summary>
        /// Builds a gritty low-poly PSX rusty iron bed with photo-textured stained mattress (100% cohesive PSX look!).
        /// </summary>
        private static void BuildPSXPsychopathBed(string name, Transform parent, Vector3 pos, float yawDeg, bool singleCot, Material rustMat, Material mattressMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            float w = singleCot ? 1.05f : 1.75f;
            float l = 2.15f;

            // Rusty metal legs & frame
            CreateBox("Bed_Frame", root.transform, new Vector3(0f, 0.34f, 0f), new Vector3(w, 0.10f, l), rustMat, false);
            CreateBox("Bed_Headboard", root.transform, new Vector3(0f, 0.65f, -l * 0.5f + 0.04f), new Vector3(w, 1.15f, 0.07f), rustMat, false);
            CreateBox("Bed_Footboard", root.transform, new Vector3(0f, 0.45f, l * 0.5f - 0.04f), new Vector3(w, 0.78f, 0.07f), rustMat, false);
            // Dirty stained PSX photo-textured mattress + tilted pillow
            CreateBox("Bed_Mattress", root.transform, new Vector3(0f, 0.52f, 0f), new Vector3(w - 0.06f, 0.26f, l - 0.12f), mattressMat, false);
            GameObject pillow = CreateBox("Bed_Pillow", root.transform, new Vector3(0f, 0.69f, -l * 0.5f + 0.34f), new Vector3(w * 0.65f, 0.12f, 0.40f), mattressMat, false);
            pillow.transform.localRotation = Quaternion.Euler(10f, 6f, 0f);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.50f, 0f);
            col.size = new Vector3(w, 1.0f, l);
        }

        /// <summary>
        /// Builds an interactive wooden slatted Hiding Wardrobe (Lemari Sembunyi) that players can hide inside with [E]
        /// and peek out through the slats while Sackhead Killer walks past!
        /// </summary>
        private static void BuildHidingWardrobe(string name, Transform parent, Vector3 pos, float yawDeg, Material woodMat, Material trimMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            float w = 1.25f;
            float h = 2.35f;
            float d = 0.95f;

            // Back, sides, top, bottom
            CreateBox("Locker_Back", root.transform, new Vector3(0f, h * 0.5f, -d * 0.5f + 0.04f), new Vector3(w, h, 0.08f), woodMat, false);
            CreateBox("Locker_Left", root.transform, new Vector3(-w * 0.5f + 0.04f, h * 0.5f, 0f), new Vector3(0.08f, h, d), woodMat, false);
            CreateBox("Locker_Right", root.transform, new Vector3(w * 0.5f - 0.04f, h * 0.5f, 0f), new Vector3(0.08f, h, d), woodMat, false);
            CreateBox("Locker_Top", root.transform, new Vector3(0f, h - 0.05f, 0f), new Vector3(w + 0.06f, 0.10f, d + 0.06f), trimMat, false);
            CreateBox("Locker_Bot", root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(w, 0.10f, d), trimMat, false);

            // Front louvered/slatted doors with eye-level peek gaps (Y = 1.35 to 1.85)!
            CreateBox("Door_Lower", root.transform, new Vector3(0f, 0.68f, d * 0.5f - 0.03f), new Vector3(w - 0.12f, 1.22f, 0.05f), woodMat, false);
            CreateBox("Door_Upper", root.transform, new Vector3(0f, 2.08f, d * 0.5f - 0.03f), new Vector3(w - 0.12f, 0.42f, 0.05f), woodMat, false);
            CreateBox("Door_CenterPost", root.transform, new Vector3(0f, 1.56f, d * 0.5f - 0.03f), new Vector3(0.08f, 0.65f, 0.06f), trimMat, false);
            // Thin horizontal peek slats so player can see Sackhead walking right past the locker!
            for (float sy = 1.36f; sy <= 1.80f; sy += 0.14f)
            {
                CreateBox($"Door_Slat_{sy:F2}", root.transform, new Vector3(0f, sy, d * 0.5f - 0.03f), new Vector3(w - 0.14f, 0.045f, 0.04f), trimMat, false);
            }

            // Solid collider for NavMesh + Player raycast interaction
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, h * 0.5f, 0f);
            col.size = new Vector3(w, h, d);

            // Camera point inside looking out (+Z) through peek slats
            GameObject hideCam = new GameObject("HideCameraPoint");
            hideCam.transform.SetParent(root.transform, false);
            hideCam.transform.localPosition = new Vector3(0f, 1.58f, 0.12f);
            hideCam.transform.localRotation = Quaternion.identity;

            // Safe exit point cleanly in front of the wardrobe (+Z)
            GameObject exitPt = new GameObject("ExitPoint");
            exitPt.transform.SetParent(root.transform, false);
            exitPt.transform.localPosition = new Vector3(0f, 0.05f, d * 0.5f + 0.72f);
            exitPt.transform.localRotation = Quaternion.identity;

            HidingSpot spot = root.AddComponent<HidingSpot>();
            SetField(spot, "spotName", "Lemari");
            SetField(spot, "hideCameraPoint", hideCam.transform);
            SetField(spot, "exitPoint", exitPt.transform);
            SetField(spot, "peekYawLimit", 42f);
            SetField(spot, "playDoorSfx", true);
        }

        /// <summary>
        /// Attaches an interactive Under-Table HidingSpot ("Bawah Meja") beneath a large PSX table/desk!
        /// </summary>
        private static void AttachUnderTableHidingSpot(GameObject tableObj, string label, Vector3 localHideCamPos, Vector3 localExitPos, float peekYawDeg)
        {
            if (tableObj == null) return;
            GameObject hideCam = new GameObject("UnderTable_HideCam");
            hideCam.transform.SetParent(tableObj.transform, false);
            hideCam.transform.localPosition = localHideCamPos;
            hideCam.transform.localRotation = Quaternion.Euler(0f, peekYawDeg, 0f);

            GameObject exitPt = new GameObject("UnderTable_ExitPt");
            exitPt.transform.SetParent(tableObj.transform, false);
            exitPt.transform.localPosition = localExitPos;
            exitPt.transform.localRotation = Quaternion.Euler(0f, peekYawDeg, 0f);

            HidingSpot spot = tableObj.AddComponent<HidingSpot>();
            SetField(spot, "spotName", label);
            SetField(spot, "hideCameraPoint", hideCam.transform);
            SetField(spot, "exitPoint", exitPt.transform);
            SetField(spot, "peekYawLimit", 55f);
            SetField(spot, "playDoorSfx", false);
        }

        private static void BuildExteriorGraveyardBackdrop(Transform parent, Material dirtMat, Material graveMat)
        {
            Transform ext = new GameObject("Exterior_GraveyardVista").transform;
            ext.SetParent(parent, false);
            string grv = $"{ModelsCC0Folder}/HorrorProps";

            CreateBox("Exterior_Ground", ext, new Vector3(0f, -0.15f, 19.5f), new Vector3(24f, 0.2f, 13f), dirtMat, false);
            PlacePSXModel($"{grv}/pine-crooked.fbx", "Ext_Pine1", ext, new Vector3(-3.2f, 0f, 17.5f), 5.6f, 20f, false, 0f, graveMat);
            PlacePSXModel($"{grv}/pine-crooked.fbx", "Ext_Pine2", ext, new Vector3(3.4f, 0f, 18.2f), 6.2f, -45f, false, 0f, graveMat);
            PlacePSXModel($"{grv}/pine-crooked.fbx", "Ext_Pine3", ext, new Vector3(0.4f, 0f, 21.0f), 6.8f, 110f, false, 0f, graveMat);
            PlacePSXModel($"{grv}/iron-fence.fbx", "Ext_Fence1", ext, new Vector3(-1.4f, 0f, 15.6f), 1.8f, 0f, false, 0f, graveMat);
            PlacePSXModel($"{grv}/iron-fence.fbx", "Ext_Fence2", ext, new Vector3(1.4f, 0f, 15.6f), 1.8f, 0f, false, 0f, graveMat);
            PlacePSXModel($"{grv}/gravestone-cross.fbx", "Ext_Grave1", ext, new Vector3(-1.2f, 0f, 17.2f), 1.5f, 12f, false, 0f, graveMat);
            PlacePSXModel($"{grv}/gravestone-round.fbx", "Ext_Grave2", ext, new Vector3(1.6f, 0f, 16.8f), 1.2f, -15f, false, 0f, graveMat);
        }

        /// <summary>
        /// Builds the playable Midnight Escape Forest directly outside the South Front Exit Door (Z = -13..-62),
        /// with a creaky wooden porch, muddy winding trail, lantern posts, 58 GPU-instanced low-poly pine trees,
        /// and a ForestEscapeTrigger deep in the woods!
        /// </summary>
        private static void BuildSouthEscapeForest(Transform parent, Material dirtMat, Material woodFloorMat, Material woodTrimMat, Material rustMat, Material graveMat)
        {
            Transform forest = new GameObject("Exterior_EscapeForest").transform;
            forest.SetParent(parent, false);
            string grv = $"{ModelsCC0Folder}/HorrorProps";

            // 1. Wide Dark Muddy Forest Floor (walkable collider!) + Trail cleanly elevated above ground (zero Z-fighting!)
            CreateBox("Forest_Ground", forest, new Vector3(0f, -0.15f, -38.5f), new Vector3(72f, 0.2f, 52f), dirtMat, true);
            CreateBox("Forest_MudTrail", forest, new Vector3(0f, -0.025f, -34.0f), new Vector3(4.2f, 0.02f, 36f), woodTrimMat, false);

            // 2. Front Wooden Porch & Steps right outside Front Exit Door (Z = -13.15..-16.15)
            CreateBox("Porch_Deck", forest, new Vector3(0f, -0.02f, -14.65f), new Vector3(5.6f, 0.14f, 3.0f), woodFloorMat, true);
            CreateBox("Porch_Awning", forest, new Vector3(0f, 3.45f, -14.4f), new Vector3(6.0f, 0.16f, 3.2f), woodTrimMat, false);
            CreateBox("Porch_PillarL", forest, new Vector3(-2.55f, 1.72f, -15.8f), new Vector3(0.18f, 3.45f, 0.18f), woodTrimMat, true);
            CreateBox("Porch_PillarR", forest, new Vector3(2.55f, 1.72f, -15.8f), new Vector3(0.18f, 3.45f, 0.18f), woodTrimMat, true);
            CreateBox("Porch_RailL", forest, new Vector3(-2.55f, 0.95f, -14.4f), new Vector3(0.12f, 0.10f, 2.8f), woodTrimMat, true);
            CreateBox("Porch_RailR", forest, new Vector3(2.55f, 0.95f, -14.4f), new Vector3(0.12f, 0.10f, 2.8f), woodTrimMat, true);

            // Dark Weathered Exterior Cabin Siding covering the outside of the South house wall!
            CreateBox("Ext_SouthSiding_L", forest, new Vector3(-8.05f, WallHeight * 0.5f, -13.18f), new Vector3(14.0f, WallHeight, 0.08f), woodTrimMat, false);
            CreateBox("Ext_SouthSiding_R", forest, new Vector3(8.05f, WallHeight * 0.5f, -13.18f), new Vector3(14.0f, WallHeight, 0.08f), woodTrimMat, false);
            CreateBox("Ext_SouthSiding_Top", forest, new Vector3(0f, DoorHeight + (WallHeight - DoorHeight) * 0.5f, -13.18f), new Vector3(DoorWidth + 0.1f, WallHeight - DoorHeight, 0.08f), woodTrimMat, false);

            // Eerie Pale Full Moon hanging high above the distant dark pine treetops!
            Material moonMat = CreatePS1Mat("M_PS1_ForestMoon", new Color(0.85f, 0.90f, 1f), null, null, new Color(0.75f, 0.84f, 1f) * 1.6f, 240f, 180f, 0f);
            GameObject moonDisc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moonDisc.name = "Ext_FullMoon";
            moonDisc.transform.SetParent(forest, false);
            moonDisc.transform.position = new Vector3(-6.5f, 20.5f, -54.0f);
            moonDisc.transform.localScale = new Vector3(3.4f, 3.4f, 0.4f);
            moonDisc.GetComponent<Renderer>().sharedMaterial = moonMat;
            Object.DestroyImmediate(moonDisc.GetComponent<Collider>());

            // Flickering Porch Light + Atmospheric Midnight Forest Guide Lanterns (LightShadows.None = ultra fast!)
            CreatePracticalLight("Light_PorchLantern", forest, new Vector3(0f, 3.05f, -14.8f), new Color(1f, 0.72f, 0.36f), 9.5f, 14f, true);
            CreatePracticalLight("Light_ForestMoonFill", forest, new Vector3(0f, 8.5f, -32f), new Color(0.32f, 0.48f, 0.85f), 16f, 38f, false);

            // 3. Rusty Yard Iron Fence flanking the trail mouth & spooky forest roadside props
            for (float fx = -13.5f; fx <= -3.5f; fx += 2.6f)
            {
                PlacePSXModel($"{grv}/iron-fence.fbx", $"Forest_FenceL_{fx:F0}", forest, new Vector3(fx, -0.05f, -16.8f), 1.85f, 0f, true, 0f, graveMat);
            }
            for (float fx = 3.5f; fx <= 13.5f; fx += 2.6f)
            {
                PlacePSXModel($"{grv}/iron-fence.fbx", $"Forest_FenceR_{fx:F0}", forest, new Vector3(fx, -0.05f, -16.8f), 1.85f, 0f, true, 0f, graveMat);
            }

            PlacePSXModel($"{grv}/bench-damaged.fbx", "Forest_OldBench", forest, new Vector3(-3.6f, -0.05f, -21.5f), 0.95f, 75f, true, 0f, graveMat);
            PlacePSXModel($"{grv}/debris-wood.fbx", "Forest_Debris1", forest, new Vector3(3.4f, -0.05f, -24.0f), 0.55f, 32f, false, 0f, graveMat);
            PlacePSXModel($"{grv}/debris-wood.fbx", "Forest_Debris2", forest, new Vector3(-3.2f, -0.05f, -34.5f), 0.60f, -40f, false, 0f, graveMat);

            // Eerie Wooden Lantern Posts guiding player down the foggy midnight trail
            Vector3[] lanternCoords =
            {
                new Vector3(2.85f, -0.05f, -22.5f),
                new Vector3(-2.95f, -0.05f, -31.5f),
                new Vector3(2.85f, -0.05f, -40.5f)
            };
            for (int i = 0; i < lanternCoords.Length; i++)
            {
                Vector3 lp = lanternCoords[i];
                CreateBox($"TrailPost_{i}", forest, new Vector3(lp.x, 1.15f, lp.z), new Vector3(0.14f, 2.4f, 0.14f), woodTrimMat, true);
                PlacePSXModel($"{grv}/lantern-glass.fbx", $"TrailLantern_{i}", forest, new Vector3(lp.x, 2.35f, lp.z), 0.42f, i * 40f, false, 0f, graveMat);
                CreatePracticalLight($"Light_TrailLantern_{i}", forest, new Vector3(lp.x, 2.55f, lp.z), new Color(1f, 0.66f, 0.28f), 7.5f, 11.5f, true);
            }

            // 4. Dense Surrounding Midnight Pine Forest (58 GPU-Instanced Low-Poly PSX Pines — ultra fast!)
            System.Random rng = new System.Random(1998);
            int treeIdx = 0;
            // Left & right dense woods flanking the escape trail (Z = -18 down to -56)
            for (float z = -18.5f; z >= -55.0f; z -= 3.8f)
            {
                // Left side trees (3 depth layers)
                float[] leftXs = { -4.4f - (float)rng.NextDouble() * 1.8f, -8.5f - (float)rng.NextDouble() * 3.0f, -14.5f - (float)rng.NextDouble() * 5.0f };
                foreach (float lx in leftXs)
                {
                    float h = 6.2f + (float)rng.NextDouble() * 4.4f;
                    float yaw = (float)rng.NextDouble() * 360f;
                    float tilt = ((float)rng.NextDouble() - 0.5f) * 6f;
                    bool keepCol = lx > -7.0f;
                    PlacePSXModel($"{grv}/pine-crooked.fbx", $"Forest_PineL_{treeIdx++}", forest, new Vector3(lx, -0.08f, z + ((float)rng.NextDouble() - 0.5f) * 2.2f), h, yaw, keepCol, tilt, graveMat);
                }
                // Right side trees (3 depth layers)
                float[] rightXs = { 4.4f + (float)rng.NextDouble() * 1.8f, 8.5f + (float)rng.NextDouble() * 3.0f, 14.5f + (float)rng.NextDouble() * 5.0f };
                foreach (float rx in rightXs)
                {
                    float h = 6.2f + (float)rng.NextDouble() * 4.4f;
                    float yaw = (float)rng.NextDouble() * 360f;
                    float tilt = ((float)rng.NextDouble() - 0.5f) * 6f;
                    bool keepCol = rx < 7.0f;
                    PlacePSXModel($"{grv}/pine-crooked.fbx", $"Forest_PineR_{treeIdx++}", forest, new Vector3(rx, -0.08f, z + ((float)rng.NextDouble() - 0.5f) * 2.2f), h, yaw, keepCol, tilt, graveMat);
                }
            }
            // Deep forest backdrop trees straight ahead so trail disappears into thick woods!
            for (float bx = -12f; bx <= 12.1f; bx += 3.0f)
            {
                float h = 7.5f + (float)rng.NextDouble() * 3.8f;
                PlacePSXModel($"{grv}/pine-crooked.fbx", $"Forest_PineBack_{treeIdx++}", forest, new Vector3(bx, -0.08f, -55.5f - (float)rng.NextDouble() * 4.5f), h, (float)rng.NextDouble() * 360f, false, 0f, graveMat);
            }

            // 5. Invisible Forest Trail Side Bounds so player stays on the forest path
            CreateInvisibleWall("Forest_BoundL", forest, new Vector3(-11.5f, 2.5f, -36f), new Vector3(1f, 6f, 44f));
            CreateInvisibleWall("Forest_BoundR", forest, new Vector3(11.5f, 2.5f, -36f), new Vector3(1f, 6f, 44f));
            CreateInvisibleWall("Forest_BoundFar", forest, new Vector3(0f, 2.5f, -50f), new Vector3(26f, 6f, 1f));

            // 6. Escape Victory Trigger deep down the dark forest trail (Z = -40)!
            GameObject triggerObj = new GameObject("ForestEscapeTrigger");
            triggerObj.transform.SetParent(forest, false);
            triggerObj.transform.position = new Vector3(0f, 2.0f, -40.5f);
            BoxCollider trigCol = triggerObj.AddComponent<BoxCollider>();
            trigCol.size = new Vector3(22f, 5.0f, 4.0f);
            trigCol.isTrigger = true;
            triggerObj.AddComponent<ForestEscapeTrigger>();
        }

        private static void CreateInvisibleWall(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            BoxCollider col = wall.AddComponent<BoxCollider>();
            col.size = size;
        }

        /// <summary>
        /// Marks static architecture & exterior forest as BatchingStatic/OccluderStatic/OccludeeStatic
        /// and turns off expensive shadow casting on distant pines, ceiling beams, and decals.
        /// </summary>
        private static void OptimizeStaticEnvironment(GameObject envRoot)
        {
            if (envRoot == null) return;
            StaticEditorFlags staticFlags = StaticEditorFlags.BatchingStatic;

            foreach (Transform t in envRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<HidingSpot>() != null || t.GetComponent<ForestEscapeTrigger>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, staticFlags);

                Renderer r = t.GetComponent<Renderer>();
                if (r != null)
                {
                    string n = t.name;
                    // Disable shadow casting on floors, ceilings, rugs, decals, beams, trims, and forest pines -> ZERO floor shadow-acne blinking!
                    if (n.StartsWith("Floor_") || n.StartsWith("Ceiling_") || n.StartsWith("Forest_Ground") || n.StartsWith("Forest_MudTrail") ||
                        n.StartsWith("Porch_Deck") || n.StartsWith("Forest_Pine") || n.StartsWith("Ext_") || n.StartsWith("Blood_") ||
                        n.StartsWith("Beam_") || n.StartsWith("Rug_") || n.Contains("Trim") || n.StartsWith("Window_Moon"))
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
            }
        }

        private static GameObject PlacePSXModel(string fullAssetPath, string instanceName, Transform parent, Vector3 targetBottomCenter, float targetHeight, float yawDeg, bool addCollider = true, float tiltZ = 0f, Material overrideAllMat = null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fullAssetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[HauntedHouseSceneBuilder] Missing model: {fullAssetPath}");
                return null;
            }

            GameObject holder = new GameObject(instanceName);
            holder.transform.SetParent(parent, false);
            holder.transform.position = Vector3.zero;
            holder.transform.rotation = Quaternion.identity;

            GameObject scalePivot = new GameObject("ScalePivot");
            scalePivot.transform.SetParent(holder.transform, false);
            scalePivot.transform.localPosition = Vector3.zero;
            scalePivot.transform.localRotation = Quaternion.identity;
            scalePivot.transform.localScale = Vector3.one;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scalePivot.transform);
            model.name = "Mesh";
            model.transform.localPosition = Vector3.zero;

            Renderer[] rends = model.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds raw = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) raw.Encapsulate(rends[i].bounds);

                float scaleFactor = raw.size.y > 0.001f ? (targetHeight / raw.size.y) : 1f;
                scalePivot.transform.localScale = Vector3.one * scaleFactor;

                Bounds scaled = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) scaled.Encapsulate(rends[i].bounds);

                scalePivot.transform.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

                Color photoTint = new Color(0.84f, 0.85f, 0.82f);
                foreach (Renderer r in rends)
                {
                    Material[] mats = r.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        mats[m] = overrideAllMat != null ? overrideAllMat : GetOrConvertToPS1PhotoMat(mats[m], photoTint);
                    }
                    r.sharedMaterials = mats;
                }

                if (addCollider)
                {
                    BoxCollider col = holder.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, scaled.size.y * 0.5f, 0f);
                    col.size = new Vector3(
                        Mathf.Max(0.15f, scaled.size.x * 0.88f),
                        Mathf.Max(0.15f, scaled.size.y),
                        Mathf.Max(0.15f, scaled.size.z * 0.88f)
                    );
                }

                holder.transform.position = targetBottomCenter;
                holder.transform.rotation = Quaternion.Euler(0f, yawDeg, tiltZ);
            }

            return holder;
        }

        private static GameObject ExtractHorrorKitItem(string itemNamePrefix, string instanceName, Transform parent, Vector3 targetPos, float targetMaxDim, Vector3 eulerRot, Material mat)
        {
            string hkPath = $"{ItchPSXFolder}/RetroHorrorKit/PSXHorrorKit-V2.0.fbx";
            GameObject hkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(hkPath);
            if (hkPrefab == null) return null;

            GameObject holder = new GameObject(instanceName);
            holder.transform.SetParent(parent, false);
            holder.transform.position = Vector3.zero;
            holder.transform.rotation = Quaternion.identity;

            GameObject tempRoot = (GameObject)PrefabUtility.InstantiatePrefab(hkPrefab);
            var matched = new List<Transform>();
            for (int i = 0; i < tempRoot.transform.childCount; i++)
            {
                Transform ch = tempRoot.transform.GetChild(i);
                if (ch.name.StartsWith(itemNamePrefix, System.StringComparison.OrdinalIgnoreCase)) matched.Add(ch);
            }

            GameObject subRoot = new GameObject("MeshGroup");
            subRoot.transform.SetParent(holder.transform, false);

            foreach (Transform ch in matched)
            {
                MeshFilter mf = ch.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                GameObject part = new GameObject(ch.name);
                part.transform.SetParent(subRoot.transform, false);
                part.transform.localPosition = ch.localPosition;
                part.transform.localRotation = ch.localRotation;
                part.transform.localScale = ch.localScale;

                MeshFilter pmf = part.AddComponent<MeshFilter>();
                pmf.sharedMesh = mf.sharedMesh;
                MeshRenderer pmr = part.AddComponent<MeshRenderer>();
                pmr.sharedMaterial = mat;
            }
            Object.DestroyImmediate(tempRoot);

            Renderer[] rends = subRoot.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float s = maxDim > 0.001f ? (targetMaxDim / maxDim) : 1f;
                subRoot.transform.localScale = Vector3.one * s;

                Bounds sb = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) sb.Encapsulate(rends[i].bounds);
                subRoot.transform.localPosition = -sb.center;
            }

            holder.transform.position = targetPos;
            holder.transform.rotation = Quaternion.Euler(eulerRot);
            return holder;
        }

        private static void CreateFloorDecal(string name, Transform parent, Vector3 pos, float size, float yawDeg, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(90f, yawDeg, 0f);
            q.transform.localScale = new Vector3(size, size, 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(q.GetComponent<Collider>());
        }

        private static void CreatePipe(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            CreateBox(name, parent, pos, scale, mat, false);
        }

        private static void BuildPsychopathMansionProps(Transform parent, Material rustMat, Material exitSignMat, Material brickMat, Material embersMat, Material woodTrim, Material wardrobeMat, Material metalDoorMat, Material mattressMat, Material hkRadioMat, Material hkKnifeMat, Material graveMat)
        {
            Transform props = new GameObject("RoomFurniture_ItchPSX").transform;
            props.SetParent(parent, false);

            string off = $"{ItchPSXFolder}/PSXOffice";
            string lim = $"{ItchPSXFolder}/LimesPSXHorror";
            string grv = $"{ModelsCC0Folder}/HorrorProps";

            // Exit Sign above South Front Exit Door (Z = -13)
            CreateBox("ExitSign_Frame", props, new Vector3(0f, 3.22f, -HalfD + 0.18f), new Vector3(1.1f, 0.34f, 0.08f), rustMat, false);
            CreateBox("ExitSign_Glow", props, new Vector3(0f, 3.22f, -HalfD + 0.23f), new Vector3(0.95f, 0.20f, 0.03f), exitSignMat, false);

            // Grand Corridor: Antique Wall Clocks, Framed Portraits (Limes730 PSX!), Oil Lamps, Water Cooler
            PlacePSXModel($"{lim}/PSXH_Clock_Wall.fbx", "Corridor_AntiqueClock", props, new Vector3(-CorridorHalfW + 0.18f, 2.15f, -4.3f), 0.72f, 90f, false);
            PlacePSXModel($"{lim}/PSXH_Frame_Portrait_A.fbx", "Corridor_Portrait1", props, new Vector3(CorridorHalfW - 0.18f, 1.95f, -4.3f), 1.05f, -90f, false);
            PlacePSXModel($"{lim}/PSXH_Frame_Portrait_A.fbx", "Corridor_Portrait2", props, new Vector3(-CorridorHalfW + 0.18f, 1.95f, 4.3f), 1.05f, 90f, false);
            PlacePSXModel($"{off}/water_cooler_bottle_attached.fbx", "Corridor_WaterCooler", props, new Vector3(CorridorHalfW - 0.55f, 0f, 4.3f), 1.42f, -90f, true);

            // =========================================================================
            // 1. RUANG PENJARA & TAHANAN PSIKOPAT (SW: X -15..-3, Z -13..-4.3) — Spawn!
            // =========================================================================
            // Inside the Locked Cell (X -15..-9.6, Z -13..-7.2):
            BuildPSXPsychopathBed("Prison_DirtyCot", props, new Vector3(-13.8f, 0f, -11.4f), 0f, true, rustMat, mattressMat);
            PlacePSXModel($"{lim}/PSXH_Crate.fbx", "Prison_KeyCrate", props, new Vector3(-11.2f, 0f, -11.8f), 0.65f, 15f, true);
            PlacePSXModel($"{lim}/PSXH_Skull.fbx", "Prison_CornerSkull", props, new Vector3(-14.2f, 0f, -7.8f), 0.24f, 42f, false);
            PlacePSXModel($"{lim}/PSXH_Barrel.fbx", "Prison_CellBarrel", props, new Vector3(-10.5f, 0f, -7.9f), 0.85f, 0f, true);

            // Outside the Cell in the Holding Room (X -9.6..-3):
            BuildHidingWardrobe("HidingLocker_HoldingRoom", props, new Vector3(-4.6f, 0f, -12.2f), 0f, wardrobeMat, woodTrim);
            PlacePSXModel($"{lim}/PSXH_Table_Round.fbx", "Holding_Table", props, new Vector3(-7.0f, 0f, -11.6f), 0.78f, 0f, true);
            ExtractHorrorKitItem("Radio", "Holding_HorrorRadio", props, new Vector3(-7.0f, 0.90f, -11.6f), 0.34f, new Vector3(0f, 25f, 0f), hkRadioMat);
            PlacePSXModel($"{lim}/PSXH_OilLamp.fbx", "Holding_OilLamp", props, new Vector3(-7.3f, 0.78f, -11.3f), 0.40f, 0f, false);
            PlacePSXModel($"{lim}/PSXH_Chair.fbx", "Holding_Chair", props, new Vector3(-6.1f, 0f, -10.8f), 0.96f, -135f, true);
            PlacePSXModel($"{lim}/PSXH_Barrel.fbx", "Holding_Barrel", props, new Vector3(-13.8f, 0f, -5.2f), 0.92f, 12f, true);
            PlacePSXModel($"{lim}/PSXH_Crate.fbx", "Holding_Crate", props, new Vector3(-12.6f, 0f, -5.3f), 0.65f, -18f, true);

            // =========================================================================
            // 2. KAMAR PSIKOPAT (Mid-West: X -15..-3, Z -4.3..+4.3) — Key #3 + Locker
            // =========================================================================
            // 100% Cohesive Gritty PSX Rusty Metal Bed + Stained Mattress (replaces smooth Kenney bed!)
            BuildPSXPsychopathBed("Bedroom_PsychoBed", props, new Vector3(-13.2f, 0f, 0.6f), 90f, false, rustMat, mattressMat);
            PlacePSXModel($"{lim}/PSXH_Nightstand.fbx", "Bedroom_PSXNightstand", props, new Vector3(-13.7f, 0f, -1.7f), 0.72f, 90f, true);
            PlacePSXModel($"{lim}/PSXH_Doll_Porcelain.fbx", "Bedroom_CreepyDoll", props, new Vector3(-13.75f, 0.72f, -1.90f), 0.40f, 110f, false);
            PlacePSXModel($"{lim}/PSXH_OilLamp.fbx", "Bedroom_OilLamp", props, new Vector3(-13.68f, 0.72f, -1.48f), 0.36f, 0f, false);
            PlacePSXModel($"{lim}/PSXH_Books_Stack.fbx", "Bedroom_Books", props, new Vector3(-13.6f, 0f, 2.85f), 0.38f, 22f, false);
            PlacePSXModel($"{lim}/PSXH_Chair.fbx", "Bedroom_Chair", props, new Vector3(-10.8f, 0f, 2.8f), 0.96f, 165f, true);
            PlacePSXModel($"{lim}/PSXH_Frame_Portrait_A.fbx", "Bedroom_Portrait", props, new Vector3(-14.80f, 2.15f, -1.7f), 1.05f, 90f, false);
            PlacePSXModel($"{off}/couch_large_pattern.fbx", "Bedroom_WornCouch", props, new Vector3(-5.8f, 0f, -3.4f), 0.92f, 0f, true);
            // Interactive Hiding Wardrobe in Bedroom!
            BuildHidingWardrobe("HidingLocker_Bedroom", props, new Vector3(-5.2f, 0f, 3.55f), 180f, wardrobeMat, woodTrim);

            // =========================================================================
            // 3. RUANG KERJA / OBSESI PSIKOPAT (NW: X -15..-3, Z +4.3..+13) — Key #4 + Hide Under Desk!
            // =========================================================================
            GameObject studyDesk = PlacePSXModel($"{off}/desk1_weathered.fbx", "Study_PSXDesk", props, new Vector3(-11.6f, 0f, 10.6f), 0.80f, 180f, true);
            AttachUnderTableHidingSpot(studyDesk, "Bawah Meja Kerja", new Vector3(0f, 0.58f, 0f), new Vector3(0f, 0.05f, 1.35f), 0f);
            PlacePSXModel($"{off}/office_chair_fancy.fbx", "Study_PSXChair", props, new Vector3(-10.1f, 0f, 9.2f), 1.02f, -45f, true);
            PlacePSXModel($"{off}/computer_monitor.fbx", "Study_PSXMonitor", props, new Vector3(-12.0f, 0.80f, 10.8f), 0.46f, 170f, false);
            PlacePSXModel($"{off}/computer_tower.fbx", "Study_PSXPCTower", props, new Vector3(-12.6f, 0.80f, 10.75f), 0.44f, 180f, false);
            PlacePSXModel($"{off}/computer_keyboard.fbx", "Study_PSXKeyboard", props, new Vector3(-11.95f, 0.80f, 10.35f), 0.04f, 180f, false);
            PlacePSXModel($"{off}/desk_phone_with_cable.fbx", "Study_PSXPhone", props, new Vector3(-10.8f, 0.80f, 10.75f), 0.15f, 155f, false);
            PlacePSXModel($"{off}/paper_stack_large.fbx", "Study_Papers", props, new Vector3(-11.0f, 0.80f, 10.30f), 0.12f, 15f, false);
            PlacePSXModel($"{off}/book_case_with_back.fbx", "Study_PSXBookcase", props, new Vector3(-14.4f, 0f, 7.6f), 2.40f, 90f, true);
            PlacePSXModel($"{lim}/PSXH_Skull.fbx", "Study_DeskSkull", props, new Vector3(-12.4f, 0.80f, 10.35f), 0.24f, 165f, false);
            PlacePSXModel($"{off}/file_cabinet_larger_open.fbx", "Study_OpenCabinet", props, new Vector3(-6.2f, 0f, 12.2f), 1.45f, 180f, true);
            PlacePSXModel($"{off}/whiteboard.fbx", "Study_Whiteboard", props, new Vector3(-5.2f, 0f, 6.2f), 2.10f, -90f, true);

            // =========================================================================
            // 4. RUANG MAKAN & PERAPIAN (SE: X +3..+15, Z -13..-4.3) — Key #1 + Locker + Hide Under Table!
            // =========================================================================
            // Stone Brick Fireplace against East Wall + Haunted Portrait!
            CreateBox("Dining_FireplaceBody", props, new Vector3(14.4f, 1.05f, -8.6f), new Vector3(0.95f, 2.1f, 2.8f), brickMat);
            CreateBox("Dining_FireplaceChimney", props, new Vector3(14.55f, 3.25f, -8.6f), new Vector3(0.75f, 2.3f, 1.6f), brickMat);
            CreateBox("Dining_FireplaceMantle", props, new Vector3(14.25f, 2.15f, -8.6f), new Vector3(1.15f, 0.16f, 3.05f), woodTrim, false);
            CreateBox("Dining_FireplaceEmbers", props, new Vector3(13.92f, 0.35f, -8.6f), new Vector3(0.28f, 0.42f, 1.15f), embersMat, false);
            PlacePSXModel($"{lim}/PSXH_Frame_Portrait_A.fbx", "Dining_FirePortrait", props, new Vector3(14.12f, 2.45f, -8.6f), 1.15f, -90f, false);
            PlacePSXModel($"{lim}/PSXH_Skull.fbx", "Dining_MantleSkull", props, new Vector3(14.15f, 2.23f, -7.6f), 0.25f, -90f, false);

            GameObject diningTable = PlacePSXModel($"{off}/conference_desk.fbx", "Dining_PSXTable", props, new Vector3(9.2f, 0f, -8.6f), 0.82f, 90f, true);
            AttachUnderTableHidingSpot(diningTable, "Bawah Meja Makan", new Vector3(0f, 0.56f, 0f), new Vector3(0f, 0.05f, -1.55f), 180f);
            PlacePSXModel($"{lim}/PSXH_Chair.fbx", "Dining_Chair1", props, new Vector3(7.6f, 0f, -7.6f), 0.96f, 90f, true);
            PlacePSXModel($"{lim}/PSXH_Chair.fbx", "Dining_Chair2", props, new Vector3(10.8f, 0f, -9.2f), 0.96f, -90f, true);
            PlacePSXModel($"{lim}/PSXH_Chair.fbx", "Dining_ChairKnocked", props, new Vector3(7.3f, 0.25f, -9.9f), 0.96f, 35f, true, 82f);
            PlacePSXModel($"{lim}/PSXH_Candlestick.fbx", "Dining_Candles", props, new Vector3(9.2f, 0.82f, -7.8f), 0.42f, 15f, false);
            PlacePSXModel($"{lim}/PSXH_Bottle_Wine.fbx", "Dining_Wine", props, new Vector3(8.7f, 0.82f, -9.4f), 0.34f, 0f, false);
            PlacePSXModel($"{off}/armchair_red.fbx", "Dining_Armchair", props, new Vector3(12.2f, 0f, -5.8f), 0.92f, -140f, true);
            BuildHidingWardrobe("HidingLocker_Dining", props, new Vector3(5.2f, 0f, -12.2f), 0f, wardrobeMat, woodTrim);

            // =========================================================================
            // 5. DAPUR JAGAL / BUTCHER KITCHEN (Mid-East: X +3..+15, Z -4.3..+4.3) — Key #2 + Bloody Knife
            // =========================================================================
            // Heavy rusted steel butcher counters & steel freezer cabinet (replaces smooth Kenney kitchen!)
            CreateBox("Kitchen_SteelFreezer", props, new Vector3(14.1f, 1.15f, -2.5f), new Vector3(1.1f, 2.3f, 1.3f), metalDoorMat);
            CreateBox("Kitchen_ButcherCounter", props, new Vector3(14.1f, 0.50f, 0.6f), new Vector3(1.15f, 1.0f, 4.4f), rustMat);
            CreateBox("Kitchen_CounterTop", props, new Vector3(14.1f, 1.02f, 0.6f), new Vector3(1.20f, 0.06f, 4.45f), metalDoorMat, false);
            PlacePSXModel($"{off}/coffee_machine.fbx", "Kitchen_Coffee", props, new Vector3(14.0f, 1.05f, -0.9f), 0.44f, -90f, false);
            PlacePSXModel($"{lim}/PSXH_Skull.fbx", "Kitchen_ButcherSkull", props, new Vector3(14.0f, 1.05f, 2.1f), 0.25f, -75f, false);
            PlacePSXModel($"{lim}/PSXH_Table_Round.fbx", "Kitchen_ButcherTable", props, new Vector3(8.6f, 0f, 0.5f), 0.80f, 0f, true);
            ExtractHorrorKitItem("Knife", "Kitchen_BloodyKnife", props, new Vector3(8.65f, 0.84f, 0.45f), 0.40f, new Vector3(90f, 38f, 0f), hkKnifeMat);
            PlacePSXModel($"{lim}/PSXH_Barrel.fbx", "Kitchen_Barrel1", props, new Vector3(12.2f, 0f, 3.3f), 0.92f, 0f, true);
            PlacePSXModel($"{lim}/PSXH_Crate.fbx", "Kitchen_Crate1", props, new Vector3(10.8f, 0f, 3.4f), 0.68f, 22f, true);
            PlacePSXModel($"{lim}/PSXH_OilLamp.fbx", "Kitchen_Lamp", props, new Vector3(8.25f, 0.80f, 0.72f), 0.38f, 0f, false);

            // =========================================================================
            // 6. GUDANG PENYIKSAAN & KURUNGAN (NE: X +3..+15, Z +4.3..+13) — Key #5 + Locker + Hide Under Desk!
            // =========================================================================
            PlacePSXModel($"{lim}/PSXH_Crate.fbx", "Storage_KeyCrate", props, new Vector3(12.6f, 0f, 10.6f), 0.92f, 12f, true);
            PlacePSXModel($"{lim}/PSXH_Barrel.fbx", "Storage_Barrel1", props, new Vector3(13.4f, 0f, 6.0f), 0.95f, -18f, true);
            PlacePSXModel($"{lim}/PSXH_Crate.fbx", "Storage_Crate2", props, new Vector3(12.2f, 0f, 5.8f), 0.72f, 25f, true);
            GameObject storageDesk = PlacePSXModel($"{off}/desk2_weathered.fbx", "Storage_OldDesk", props, new Vector3(7.4f, 0f, 11.9f), 0.80f, 180f, true);
            AttachUnderTableHidingSpot(storageDesk, "Bawah Meja Gudang", new Vector3(0f, 0.56f, 0f), new Vector3(0f, 0.05f, 1.35f), 0f);
            PlacePSXModel($"{lim}/PSXH_Lantern.fbx", "Storage_Lantern", props, new Vector3(7.0f, 0.80f, 11.75f), 0.42f, 0f, false);
            PlacePSXModel($"{lim}/PSXH_Doll_Porcelain.fbx", "Storage_CreepyDoll", props, new Vector3(7.9f, 0.80f, 11.85f), 0.42f, 170f, false);
            PlacePSXModel($"{grv}/coffin-old.fbx", "Storage_OldCoffin", props, new Vector3(13.6f, 0f, 8.2f), 0.58f, 6f, true, 0f, graveMat);
            PlacePSXModel($"{grv}/shovel.fbx", "Storage_Shovel", props, new Vector3(4.5f, 0f, 12.2f), 1.35f, 35f, false, 12f, graveMat);
            BuildHidingWardrobe("HidingLocker_Storage", props, new Vector3(4.6f, 0f, 5.1f), 0f, wardrobeMat, woodTrim);
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static void BuildWallAlongZ(string baseName, Transform parent, float xPos, float zStart, float zEnd, float[] doorCentersZ, Material wallMat, Material trimMat)
        {
            System.Array.Sort(doorCentersZ);
            float cursor = zStart;
            int idx = 0;

            foreach (float doorZ in doorCentersZ)
            {
                float dStart = doorZ - DoorWidth * 0.5f;
                float dEnd = doorZ + DoorWidth * 0.5f;

                if (dStart > cursor + 0.01f)
                {
                    float len = dStart - cursor;
                    CreateBox($"{baseName}_Seg{idx}", parent, new Vector3(xPos, WallHeight * 0.5f, cursor + len * 0.5f), new Vector3(WallThickness, WallHeight, len), wallMat);
                    // Clean physical baseboard trim along the floor (never floats mid-wall!)
                    CreateBox($"{baseName}_Trim{idx}", parent, new Vector3(xPos, 0.08f, cursor + len * 0.5f), new Vector3(WallThickness + 0.04f, 0.16f, len), trimMat, false);
                }

                float headerH = WallHeight - DoorHeight;
                CreateBox($"{baseName}_Header{idx}", parent, new Vector3(xPos, DoorHeight + headerH * 0.5f, doorZ), new Vector3(WallThickness, headerH, DoorWidth), wallMat);

                CreateBox($"{baseName}_FrameA{idx}", parent, new Vector3(xPos, DoorHeight * 0.5f, dStart + 0.04f), new Vector3(WallThickness + 0.05f, DoorHeight, 0.09f), trimMat, false);
                CreateBox($"{baseName}_FrameB{idx}", parent, new Vector3(xPos, DoorHeight * 0.5f, dEnd - 0.04f), new Vector3(WallThickness + 0.05f, DoorHeight, 0.09f), trimMat, false);
                CreateBox($"{baseName}_FrameTop{idx}", parent, new Vector3(xPos, DoorHeight - 0.04f, doorZ), new Vector3(WallThickness + 0.05f, 0.09f, DoorWidth), trimMat, false);

                cursor = dEnd;
                idx++;
            }

            if (zEnd > cursor + 0.01f)
            {
                float len = zEnd - cursor;
                CreateBox($"{baseName}_SegEnd", parent, new Vector3(xPos, WallHeight * 0.5f, cursor + len * 0.5f), new Vector3(WallThickness, WallHeight, len), wallMat);
                CreateBox($"{baseName}_TrimEnd", parent, new Vector3(xPos, 0.08f, cursor + len * 0.5f), new Vector3(WallThickness + 0.04f, 0.16f, len), trimMat, false);
            }
        }

        private static void BuildWallAlongX(string baseName, Transform parent, float zPos, float xStart, float xEnd, float[] doorCentersX, Material wallMat, Material trimMat)
        {
            System.Array.Sort(doorCentersX);
            float cursor = xStart;
            int idx = 0;

            foreach (float doorX in doorCentersX)
            {
                float dStart = doorX - DoorWidth * 0.5f;
                float dEnd = doorX + DoorWidth * 0.5f;

                if (dStart > cursor + 0.01f)
                {
                    float len = dStart - cursor;
                    CreateBox($"{baseName}_Seg{idx}", parent, new Vector3(cursor + len * 0.5f, WallHeight * 0.5f, zPos), new Vector3(len, WallHeight, WallThickness), wallMat);
                    CreateBox($"{baseName}_Trim{idx}", parent, new Vector3(cursor + len * 0.5f, 0.08f, zPos), new Vector3(len, 0.16f, WallThickness + 0.04f), trimMat, false);
                }

                float headerH = WallHeight - DoorHeight;
                CreateBox($"{baseName}_Header{idx}", parent, new Vector3(doorX, DoorHeight + headerH * 0.5f, zPos), new Vector3(DoorWidth, headerH, WallThickness), wallMat);

                CreateBox($"{baseName}_FrameA{idx}", parent, new Vector3(dStart + 0.04f, DoorHeight * 0.5f, zPos), new Vector3(0.09f, DoorHeight, WallThickness + 0.05f), trimMat, false);
                CreateBox($"{baseName}_FrameB{idx}", parent, new Vector3(dEnd - 0.04f, DoorHeight * 0.5f, zPos), new Vector3(0.09f, DoorHeight, WallThickness + 0.05f), trimMat, false);
                CreateBox($"{baseName}_FrameTop{idx}", parent, new Vector3(doorX, DoorHeight - 0.04f, zPos), new Vector3(DoorWidth, 0.09f, WallThickness + 0.05f), trimMat, false);

                cursor = dEnd;
                idx++;
            }

            if (xEnd > cursor + 0.01f)
            {
                float len = xEnd - cursor;
                CreateBox($"{baseName}_SegEnd", parent, new Vector3(cursor + len * 0.5f, WallHeight * 0.5f, zPos), new Vector3(len, WallHeight, WallThickness), wallMat);
                CreateBox($"{baseName}_TrimEnd", parent, new Vector3(cursor + len * 0.5f, 0.08f, zPos), new Vector3(len, 0.16f, WallThickness + 0.04f), trimMat, false);
            }
        }

        private static void CreatePracticalLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range, bool flicker)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = pos;

            Light light = obj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            // CRITICAL OPTIMIZATION: No realtime 6-face cubemap shadows on decorative point lights!
            // Eliminates 72+ shadow render passes per frame for massive 1080p FPS boost!
            light.shadows = LightShadows.None;

            if (flicker)
            {
                FlickeringLight fl = obj.AddComponent<FlickeringLight>();
                SetField(fl, "targetLight", light);
                SetField(fl, "baseIntensity", intensity);
                SetField(fl, "minMultiplier", 0.78f);
                SetField(fl, "flickerSpeed", 3.0f);
            }
        }

        private static void CreateHingedDoor(string name, Transform parent, Vector3 doorwayCenter, bool onWestCorridorWall, bool isExit, string displayName, Material doorMat, Material knobMat, HorrorAudioManager audioManager)
        {
            float leafW = DoorWidth - 0.10f;
            float leafH = DoorHeight - 0.06f;

            GameObject pivotObj = new GameObject(name);
            pivotObj.transform.SetParent(parent, false);
            pivotObj.transform.position = new Vector3(doorwayCenter.x, 0f, doorwayCenter.z - leafW * 0.5f);

            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "DoorLeaf";
            leaf.transform.SetParent(pivotObj.transform, false);
            leaf.transform.localPosition = new Vector3(0f, leafH * 0.5f, leafW * 0.5f);
            leaf.transform.localScale = new Vector3(0.09f, leafH, leafW);
            leaf.GetComponent<Renderer>().sharedMaterial = doorMat;

            GameObject knob1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob1.name = "Knob_A";
            knob1.transform.SetParent(leaf.transform, false);
            knob1.transform.localPosition = new Vector3(0.95f, -0.08f, 0.38f);
            knob1.transform.localScale = new Vector3(1.1f, 0.045f, 0.06f);
            knob1.GetComponent<Renderer>().sharedMaterial = knobMat;
            Object.DestroyImmediate(knob1.GetComponent<Collider>());

            GameObject knob2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob2.name = "Knob_B";
            knob2.transform.SetParent(leaf.transform, false);
            knob2.transform.localPosition = new Vector3(-0.95f, -0.08f, 0.38f);
            knob2.transform.localScale = new Vector3(1.1f, 0.045f, 0.06f);
            knob2.GetComponent<Renderer>().sharedMaterial = knobMat;
            Object.DestroyImmediate(knob2.GetComponent<Collider>());

            DoorInteractable door = pivotObj.AddComponent<DoorInteractable>();
            SetField(door, "doorName", displayName);
            SetField(door, "doorPivot", pivotObj.transform);
            SetField(door, "openAngle", onWestCorridorWall ? -92f : 92f);
            SetField(door, "openSpeed", 5.2f);
            SetField(door, "isExitDoor", isExit);
            SetField(door, "isCellDoor", false);
            SetField(door, "audioManager", audioManager);
        }

        private static void CreateExitDoor(string name, Transform parent, Vector3 doorwayCenter, Material doorMat, Material metalMat, Material padlockMat, HorrorAudioManager audioManager)
        {
            float leafW = DoorWidth - 0.10f;
            float leafH = DoorHeight - 0.06f;

            GameObject pivotObj = new GameObject(name);
            pivotObj.transform.SetParent(parent, false);
            pivotObj.transform.position = new Vector3(doorwayCenter.x - leafW * 0.5f, 0f, doorwayCenter.z);

            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "ExitDoorLeaf";
            leaf.transform.SetParent(pivotObj.transform, false);
            leaf.transform.localPosition = new Vector3(leafW * 0.5f, leafH * 0.5f, 0f);
            leaf.transform.localScale = new Vector3(leafW, leafH, 0.14f);
            leaf.GetComponent<Renderer>().sharedMaterial = doorMat;

            GameObject barTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barTop.name = "LockBar_Top";
            barTop.transform.SetParent(leaf.transform, false);
            barTop.transform.localPosition = new Vector3(0f, 0.15f, 0.65f);
            barTop.transform.localScale = new Vector3(0.92f, 0.055f, 0.35f);
            barTop.GetComponent<Renderer>().sharedMaterial = metalMat;
            Object.DestroyImmediate(barTop.GetComponent<Collider>());

            GameObject barBot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barBot.name = "LockBar_Bot";
            barBot.transform.SetParent(leaf.transform, false);
            barBot.transform.localPosition = new Vector3(0f, -0.15f, 0.65f);
            barBot.transform.localScale = new Vector3(0.92f, 0.055f, 0.35f);
            barBot.GetComponent<Renderer>().sharedMaterial = metalMat;
            Object.DestroyImmediate(barBot.GetComponent<Collider>());

            GameObject exitPadlock = ExtractHorrorKitItem("Lock_", "PSX_ExitPadlock", pivotObj.transform, new Vector3(doorwayCenter.x, 1.38f, doorwayCenter.z + 0.15f), 0.38f, new Vector3(0f, 90f, 0f), padlockMat);

            DoorInteractable door = pivotObj.AddComponent<DoorInteractable>();
            SetField(door, "doorName", "Pintu Keluar");
            SetField(door, "doorPivot", pivotObj.transform);
            SetField(door, "openAngle", 105f);
            SetField(door, "openSpeed", 3.8f);
            SetField(door, "isExitDoor", true);
            SetField(door, "isCellDoor", false);
            SetField(door, "padlockVisual", exitPadlock);
            SetField(door, "audioManager", audioManager);
        }

        private static void CreateCellLockpickPickup(string name, Transform parent, string label, Material wireMat, Vector3[] spawnSpots)
        {
            Vector3 defaultPos = spawnSpots != null && spawnSpots.Length > 0 ? spawnSpots[0] : new Vector3(-13.18f, 0.04f, -10.95f);
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = defaultPos;

            SphereCollider col = obj.AddComponent<SphereCollider>();
            col.radius = 0.30f;
            col.isTrigger = true;

            // Realistic bent rusty iron wire / lockpick resting flat on the floor (NO glowing beacon!)
            CreateBox("Wire_Shaft", obj.transform, new Vector3(0f, 0f, 0f), new Vector3(0.24f, 0.016f, 0.018f), wireMat, false);
            GameObject hook = CreateBox("Wire_Hook", obj.transform, new Vector3(0.11f, 0f, 0.035f), new Vector3(0.07f, 0.016f, 0.018f), wireMat, false);
            hook.transform.localRotation = Quaternion.Euler(0f, 52f, 0f);
            GameObject grip = CreateBox("Wire_Loop", obj.transform, new Vector3(-0.11f, 0f, -0.025f), new Vector3(0.055f, 0.018f, 0.042f), wireMat, false);
            grip.transform.localRotation = Quaternion.Euler(0f, -24f, 0f);

            KeyPickup pickup = obj.AddComponent<KeyPickup>();
            SetField(pickup, "keyLabel", label);
            SetField(pickup, "isCellKey", true);
            SetField(pickup, "rotateSpeed", 0f);
            SetField(pickup, "bobAmplitude", 0f);
            SetField(pickup, "alternatePositions", spawnSpots);
            SetField(pickup, "alternateEulers", new[] { new Vector3(0f, 28f, 0f), new Vector3(0f, -65f, 0f), new Vector3(0f, 118f, 0f) });
        }

        private static void CreateHiddenPSXKey(string name, Transform parent, string keyLabel, Material keyMat, Vector3[] spawnSpots)
        {
            Vector3 defaultPos = spawnSpots != null && spawnSpots.Length > 0 ? spawnSpots[0] : Vector3.zero;
            GameObject keyObj = new GameObject(name);
            keyObj.transform.SetParent(parent, false);
            keyObj.transform.position = defaultPos;

            SphereCollider col = keyObj.AddComponent<SphereCollider>();
            col.radius = 0.28f;
            col.isTrigger = true;

            // Realistic small key lying flat (NO glowing PointLight beacon, NO neon emission, NO spinning!)
            ExtractHorrorKitItem("Key-", "PSX_KeyMesh", keyObj.transform, defaultPos, 0.23f, new Vector3(0f, 35f, 90f), keyMat);

            KeyPickup pickup = keyObj.AddComponent<KeyPickup>();
            SetField(pickup, "keyLabel", keyLabel);
            SetField(pickup, "isCellKey", false);
            SetField(pickup, "rotateSpeed", 0f);
            SetField(pickup, "bobAmplitude", 0f);
            SetField(pickup, "alternatePositions", spawnSpots);
            SetField(pickup, "alternateEulers", new[] { new Vector3(0f, 25f, 0f), new Vector3(0f, 135f, 0f), new Vector3(0f, -70f, 0f) });
        }

        private static void CreateFlashlightPickup(string name, Transform parent, Vector3 pos, Material flashlightMat)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = pos;

            SphereCollider col = obj.AddComponent<SphereCollider>();
            col.radius = 0.34f;
            col.isTrigger = true;

            ExtractHorrorKitItem("Flashlight", "PSX_TableFlashlight", obj.transform, pos, 0.34f, new Vector3(0f, 38f, 0f), flashlightMat);
            obj.AddComponent<FlashlightPickup>();
        }

        private static GameObject BuildPlayer(HorrorAudioManager audioManager, HorrorHUD hud, Material hkFlashlightMat, RawImage ps1ScreenImg, out FirstPersonController fps, out FlashlightController flashlight, out PS1RetroDisplay ps1Display)
        {
            // Zero-cost Display 1 clear camera so Unity NEVER shows "Display 1 No Cameras Rendering" while Main Camera renders to PS1_LowRes_RT!
            GameObject clearCamObj = new GameObject("Display1_ClearCamera");
            Camera clearCam = clearCamObj.AddComponent<Camera>();
            clearCam.depth = -100;
            clearCam.cullingMask = 0;
            clearCam.clearFlags = CameraClearFlags.SolidColor;
            clearCam.backgroundColor = new Color(0.02f, 0.02f, 0.04f);
            clearCam.targetTexture = null;
            var clearUrp = clearCamObj.AddComponent<UniversalAdditionalCameraData>();
            clearUrp.renderPostProcessing = false;

            GameObject player = new GameObject("Player");
            player.tag = "Player";
            // Spawn player INSIDE the locked Psychopath's Prison Cell looking toward the Cell Key & Iron Bars!
            player.transform.position = new Vector3(-12.4f, 0.05f, -9.8f);
            player.transform.rotation = Quaternion.Euler(0f, 128f, 0f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(player.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.58f, 0f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 34f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.020f, 0.024f, 0.032f);

            UniversalAdditionalCameraData urpCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;

            camObj.AddComponent<AudioListener>();

            GameObject flashObj = new GameObject("Flashlight_Spot");
            flashObj.transform.SetParent(camObj.transform, false);
            flashObj.transform.localPosition = new Vector3(0.26f, -0.22f, 0.52f);
            flashObj.transform.localRotation = Quaternion.identity;

            Light spot = flashObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.96f, 0.88f);
            spot.intensity = 125f;
            spot.range = 32f;
            spot.spotAngle = 68f;
            spot.innerSpotAngle = 32f;
            // Crisp retro PS1 hard shadow on the player's flashlight ONLY (1 shadow map total, clean anti-acne bias!)
            spot.shadows = LightShadows.Hard;
            spot.shadowBias = 0.08f;
            spot.shadowNormalBias = 0.40f;
            spot.shadowNearPlane = 0.35f;

            GameObject flashMesh = ExtractHorrorKitItem("Flashlight", "PSX_HandFlashlight", camObj.transform, camObj.transform.position, 0.30f, Vector3.zero, hkFlashlightMat);
            if (flashMesh != null)
            {
                flashMesh.transform.localPosition = new Vector3(0.28f, -0.26f, 0.34f);
                flashMesh.transform.localRotation = Quaternion.Euler(4f, 92f, 0f);
                foreach (Renderer r in flashMesh.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            ps1Display = player.AddComponent<PS1RetroDisplay>();
            SetField(ps1Display, "targetCamera", cam);
            SetField(ps1Display, "displayImage", ps1ScreenImg);
            SetField(ps1Display, "renderWidth", 480);
            SetField(ps1Display, "renderHeight", 270);
            SetField(ps1Display, "ps1ModeEnabled", true);

            fps = player.AddComponent<FirstPersonController>();
            SetField(fps, "cameraPivot", camObj.transform);
            SetField(fps, "audioManager", audioManager);
            SetField(fps, "hud", hud);

            flashlight = player.AddComponent<FlashlightController>();
            SetField(flashlight, "spotLight", spot);
            SetField(flashlight, "handFlashlightMesh", flashMesh);
            SetField(flashlight, "startOwned", false);
            SetField(flashlight, "startEnabled", false);
            SetField(flashlight, "baseIntensity", 125f);
            SetField(flashlight, "audioManager", audioManager);
            SetField(flashlight, "hud", hud);

            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            SetField(interactor, "playerCamera", cam);
            SetField(interactor, "interactDistance", 3.5f);
            SetField(interactor, "hud", hud);

            return player;
        }

        private static Transform[] BuildPatrolWaypoints()
        {
            GameObject wpRoot = new GameObject("GhostPatrolWaypoints");
            Vector3[] coords =
            {
                new Vector3(0f, 0.1f, 9.5f),      // Grand Corridor North
                new Vector3(8.5f, 0.1f, 8.6f),    // Storage
                new Vector3(6.2f, 0.1f, 0.0f),    // Butcher Kitchen
                new Vector3(5.6f, 0.1f, -8.4f),   // Dining Hall
                new Vector3(0f, 0.1f, -8.6f),     // Grand Corridor South
                new Vector3(-6.2f, 0.1f, -8.4f),  // Holding Room (outside cell!)
                new Vector3(-7.6f, 0.1f, 0.0f),   // Psychopath Bedroom
                new Vector3(-8.4f, 0.1f, 8.4f)    // Study
            };

            Transform[] result = new Transform[coords.Length];
            for (int i = 0; i < coords.Length; i++)
            {
                GameObject wp = new GameObject($"WP_{i:00}");
                wp.transform.SetParent(wpRoot.transform, false);
                wp.transform.position = coords[i];
                result[i] = wp.transform;
            }
            return result;
        }

        private static AnimatorController BuildSackheadAnimatorController()
        {
            string baseDir = $"{ItchPSXFolder}/SackheadKiller";
            string idlePath = $"{baseDir}/BagMan_Idle.fbx";
            string walkPath = $"{baseDir}/BagMan_Walk.fbx";
            string runPath = $"{baseDir}/BagMan_Run.fbx";
            string attackPath = $"{baseDir}/BagMan_Attack.fbx";

            AnimationClip idleClip = ExtractAndRemapSackClip(idlePath, "Sackhead_Idle", true);
            AnimationClip walkClip = ExtractAndRemapSackClip(walkPath, "Sackhead_Walk", true);
            AnimationClip runClip = ExtractAndRemapSackClip(runPath, "Sackhead_Run", true);
            AnimationClip attackClip = ExtractAndRemapSackClip(attackPath, "Sackhead_Attack", true);

            string ctrlPath = $"{AnimationsFolder}/SackheadAnimator.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Jumpscare", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState stIdle = sm.AddState("Idle");
            stIdle.motion = idleClip;
            sm.defaultState = stIdle;

            AnimatorState stWalk = sm.AddState("Walk");
            stWalk.motion = walkClip;
            stWalk.speed = 1.15f;

            AnimatorState stRun = sm.AddState("Run");
            stRun.motion = runClip;
            stRun.speed = 1.2f;

            AnimatorState stAttack = sm.AddState("JumpscareAttack");
            stAttack.motion = attackClip != null ? attackClip : runClip;
            stAttack.speed = 1.25f;

            var tIdleWalk = stIdle.AddTransition(stWalk);
            tIdleWalk.hasExitTime = false;
            tIdleWalk.duration = 0.15f;
            tIdleWalk.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");

            var tWalkIdle = stWalk.AddTransition(stIdle);
            tWalkIdle.hasExitTime = false;
            tWalkIdle.duration = 0.18f;
            tWalkIdle.AddCondition(AnimatorConditionMode.Less, 0.18f, "Speed");

            var tWalkRun = stWalk.AddTransition(stRun);
            tWalkRun.hasExitTime = false;
            tWalkRun.duration = 0.15f;
            tWalkRun.AddCondition(AnimatorConditionMode.Greater, 3.3f, "Speed");

            var tRunWalk = stRun.AddTransition(stWalk);
            tRunWalk.hasExitTime = false;
            tRunWalk.duration = 0.2f;
            tRunWalk.AddCondition(AnimatorConditionMode.Less, 3.1f, "Speed");

            var tAnyJumpscare = sm.AddAnyStateTransition(stAttack);
            tAnyJumpscare.hasExitTime = false;
            tAnyJumpscare.duration = 0.06f;
            tAnyJumpscare.AddCondition(AnimatorConditionMode.If, 0f, "Jumpscare");

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static AnimationClip ExtractAndRemapSackClip(string fbxPath, string outputName, bool loop)
        {
            AnimationClip srcClip = null;
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (sub is AnimationClip c && !c.name.StartsWith("__preview__")) { srcClip = c; break; }
            }
            if (srcClip == null) return null;

            string animPath = $"{AnimationsFolder}/{outputName}.anim";
            if (File.Exists(animPath)) AssetDatabase.DeleteAsset(animPath);

            AnimationClip remapped = new AnimationClip
            {
                name = outputName,
                frameRate = srcClip.frameRate,
                wrapMode = loop ? WrapMode.Loop : WrapMode.Once
            };

            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(srcClip))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(srcClip, b);
                EditorCurveBinding nb = b;
                if (!string.IsNullOrEmpty(nb.path) && !nb.path.StartsWith("Armature/", System.StringComparison.Ordinal) && nb.path != "Armature")
                {
                    nb.path = "Armature/" + nb.path;
                }
                AnimationUtility.SetEditorCurve(remapped, nb, curve);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(remapped);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(remapped, settings);

            AssetDatabase.CreateAsset(remapped, animPath);
            EditorUtility.SetDirty(remapped);
            return remapped;
        }

        private static GhostAI BuildSackheadEnemy(Transform player, Transform[] waypoints, HorrorAudioManager audioManager, Material sackheadMat)
        {
            GameObject ghost = new GameObject("Ghost_Enemy");
            ghost.transform.position = new Vector3(0f, 0f, 11.0f);
            ghost.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            NavMeshAgent agent = ghost.AddComponent<NavMeshAgent>();
            agent.radius = 0.40f;
            agent.height = 2.05f;
            agent.speed = 2.45f;
            agent.angularSpeed = 380f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.45f;

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(ghost.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            string tposePath = $"{ItchPSXFolder}/SackheadKiller/BagMan_Mesh_Tpose.fbx";
            AnimatorController animCtrl = BuildSackheadAnimatorController();
            GameObject sackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(tposePath);

            Animator anim = null;
            if (sackPrefab != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(sackPrefab, visualRoot.transform);
                model.name = "SackheadKiller_Aredius";
                model.transform.localScale = Vector3.one * 0.92f;
                model.transform.localPosition = new Vector3(0f, 0.10f, 0f);
                model.transform.localRotation = Quaternion.identity;

                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                {
                    Material[] ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = sackheadMat;
                    r.sharedMaterials = ms;
                }

                anim = model.GetComponent<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.avatar = null;
                anim.runtimeAnimatorController = animCtrl;
                anim.applyRootMotion = false;
            }

            GameObject auraObj = new GameObject("Sackhead_RimLight");
            auraObj.transform.SetParent(visualRoot.transform, false);
            auraObj.transform.localPosition = new Vector3(0f, 1.65f, 0.55f);
            Light aura = auraObj.AddComponent<Light>();
            aura.type = LightType.Point;
            aura.color = new Color(0.90f, 0.18f, 0.14f);
            aura.intensity = 1.6f;
            aura.range = 3.8f;
            aura.shadows = LightShadows.None;

            GameObject faceAnchor = new GameObject("FaceAnchor");
            faceAnchor.transform.SetParent(visualRoot.transform, false);
            faceAnchor.transform.localPosition = new Vector3(0f, 1.56f, 0.14f);

            GhostAI ai = ghost.AddComponent<GhostAI>();
            SetField(ai, "player", player);
            SetField(ai, "patrolPoints", waypoints);
            SetField(ai, "visualRoot", visualRoot.transform);
            SetField(ai, "faceAnchor", faceAnchor.transform);
            SetField(ai, "animator", anim);
            SetField(ai, "audioManager", audioManager);
            SetField(ai, "patrolSpeed", 2.45f);
            SetField(ai, "investigateSpeed", 3.15f);
            SetField(ai, "chaseSpeed", 4.45f);
            SetField(ai, "speedEscalationPerKey", 0.08f);
            SetField(ai, "sightRangeDark", 11.0f);
            SetField(ai, "sightRangeFlashlight", 16.0f);
            SetField(ai, "closeProximityRange", 2.8f);
            SetField(ai, "fieldOfViewAngle", 115f);
            SetField(ai, "loseSightGraceTime", 1.35f);
            SetField(ai, "doorBreakDelay", 1.65f);
            SetField(ai, "searchDuration", 4.0f);
            SetField(ai, "waypointWaitTime", 1.35f);
            SetField(ai, "catchDistance", 1.55f);

            return ai;
        }

        private static RawImage BuildPS1DisplayCanvas()
        {
            GameObject canvasObj = new GameObject("PS1ScreenCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            GameObject rawObj = new GameObject("PS1_LowResScreen");
            rawObj.transform.SetParent(canvasObj.transform, false);
            RawImage raw = rawObj.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;

            RectTransform rt = raw.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            string postMatPath = $"{MaterialsFolder}/M_PS1_ScreenPostProcess.mat";
            Material postMat = AssetDatabase.LoadAssetAtPath<Material>(postMatPath);
            Shader postShader = Shader.Find("HorrorGame/PS1PostProcess");
            if (postMat == null && postShader != null)
            {
                postMat = new Material(postShader);
                AssetDatabase.CreateAsset(postMat, postMatPath);
            }
            if (postMat != null)
            {
                if (postShader != null) postMat.shader = postShader;
                postMat.SetFloat("_ColorLevels", 32f);
                postMat.SetFloat("_DitherStrength", 0.35f);
                postMat.SetFloat("_ScanlineIntensity", 0.08f);
                postMat.SetFloat("_VignetteStrength", 0.20f);
                postMat.SetFloat("_VhsBleed", 0.0014f);
                postMat.SetFloat("_VhsNoise", 0.018f);
                postMat.SetFloat("_VhsTracking", 0.08f);
                postMat.SetFloat("_TerrorIntensity", 0f);
                postMat.SetFloat("_BrightnessBoost", 1.12f);
                postMat.SetVector("_PixelRes", new Vector4(480f, 270f, 0f, 0f));
                EditorUtility.SetDirty(postMat);
                raw.material = postMat;
            }

            rawObj.SetActive(false);
            return raw;
        }

        private static HorrorHUD BuildHorrorUI()
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = new GameObject("HorrorCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Retro horror fonts and pixel UI setup
            Font fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font vhsFont = AssetDatabase.LoadAssetAtPath<Font>($"{RootFolder}/Fonts/VT323-Regular.ttf") ?? fallbackFont;
            Font horrorFont = AssetDatabase.LoadAssetAtPath<Font>($"{RootFolder}/Fonts/SpecialElite-Regular.ttf") ?? vhsFont;

            Sprite sprLogoKEYs      = AssetDatabase.LoadAssetAtPath<Sprite>($"{RootFolder}/Textures/UI/Logo_KEYs.png");
            Sprite sprControlsIntro = AssetDatabase.LoadAssetAtPath<Sprite>($"{RootFolder}/Textures/UI/ControlsIntro_UI.png");
            Sprite sprStaminaFrame  = AssetDatabase.LoadAssetAtPath<Sprite>($"{RootFolder}/Textures/UI/StaminaBar_Frame.png");
            Sprite sprStaminaFill   = AssetDatabase.LoadAssetAtPath<Sprite>($"{RootFolder}/Textures/UI/StaminaBar_Fill.png");

            Image dangerImg = CreateOverlayImage("DangerOverlay", canvasObj.transform, new Color(0.55f, 0f, 0f, 0f));
            Image jumpscareImg = CreateOverlayImage("JumpscareFlash", canvasObj.transform, new Color(0.9f, 0.04f, 0.04f, 0f));

            // Gameplay HUD container (hidden cleanly during Main Menu & Intro Controls!)
            GameObject gameplayHudRoot = new GameObject("GameplayHUDRoot");
            gameplayHudRoot.transform.SetParent(canvasObj.transform, false);
            RectTransform ghRt = gameplayHudRoot.AddComponent<RectTransform>();
            ghRt.anchorMin = Vector2.zero;
            ghRt.anchorMax = Vector2.one;
            ghRt.offsetMin = Vector2.zero;
            ghRt.offsetMax = Vector2.zero;

            GameObject crossObj = new GameObject("Crosshair");
            crossObj.transform.SetParent(gameplayHudRoot.transform, false);
            Image crosshair = crossObj.AddComponent<Image>();
            crosshair.color = new Color(1f, 1f, 1f, 0.65f);
            crosshair.raycastTarget = false;
            RectTransform crossRt = crosshair.rectTransform;
            crossRt.anchorMin = new Vector2(0.5f, 0.5f);
            crossRt.anchorMax = new Vector2(0.5f, 0.5f);
            crossRt.sizeDelta = new Vector2(6f, 6f);

            // Top-Left ONLY: compact key counter (clean, zero top clutter!)
            Text keyText = CreateUIText("KeyCounterText", gameplayHudRoot.transform, vhsFont, "KUNCI  0/5", 38, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(300f, 48f), new Color(0.96f, 0.86f, 0.50f));

            // Bottom-Left: Minimalist [F] Senter + Aseprite Pixel-Art Stamina Box!
            Text flashText = CreateUIText("FlashlightText", gameplayHudRoot.transform, vhsFont, "[F] Senter", 28, TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(38f, 84f), new Vector2(220f, 34f), new Color(0.96f, 0.92f, 0.72f, 0.95f));

            GameObject staminaRoot = new GameObject("StaminaBar_Box");
            staminaRoot.transform.SetParent(gameplayHudRoot.transform, false);
            RectTransform sRootRt = staminaRoot.AddComponent<RectTransform>();
            sRootRt.anchorMin = new Vector2(0f, 0f);
            sRootRt.anchorMax = new Vector2(0f, 0f);
            sRootRt.pivot = new Vector2(0f, 0f);
            sRootRt.anchoredPosition = new Vector2(34f, 30f);
            sRootRt.sizeDelta = new Vector2(280f, 50f);

            Image staminaFrameImg = staminaRoot.AddComponent<Image>();
            staminaFrameImg.sprite = sprStaminaFrame;
            staminaFrameImg.color = Color.white;
            staminaFrameImg.raycastTarget = false;

            GameObject staminaFillObj = new GameObject("StaminaBar_Fill");
            staminaFillObj.transform.SetParent(staminaRoot.transform, false);
            Image staminaFillImg = staminaFillObj.AddComponent<Image>();
            staminaFillImg.sprite = sprStaminaFill;
            staminaFillImg.type = Image.Type.Filled;
            staminaFillImg.fillMethod = Image.FillMethod.Horizontal;
            staminaFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            staminaFillImg.fillAmount = 1f;
            staminaFillImg.color = new Color(0.90f, 0.82f, 0.54f);
            staminaFillImg.raycastTarget = false;
            RectTransform sFillRt = staminaFillImg.rectTransform;
            sFillRt.anchorMin = Vector2.zero;
            sFillRt.anchorMax = Vector2.one;
            sFillRt.offsetMin = Vector2.zero;
            sFillRt.offsetMax = Vector2.zero;

            // Bottom-Right: compact VHS REC timestamp
            Text vhsText = CreateUIText("VHSTimestampText", gameplayHudRoot.transform, vhsFont, "● REC  02:14:00", 32, TextAnchor.LowerRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 28f), new Vector2(360f, 40f), new Color(0.92f, 0.94f, 0.90f, 0.85f));

            // Center: clean interact prompt right below crosshair
            Text promptText = CreateUIText("InteractPromptText", gameplayHudRoot.transform, horrorFont, "", 26, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), new Vector2(880f, 48f), Color.white);

            // Bottom-Center: cinematic horror subtitles (comfortable height well above bottom edge!)
            Text msgText = CreateUIText("StatusMessageText", gameplayHudRoot.transform, horrorFont, "", 26, TextAnchor.LowerCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(1100f, 52f), new Color(0.95f, 0.92f, 0.84f, 0.95f));

            HorrorHUD hud = canvasObj.AddComponent<HorrorHUD>();

            // Main menu panel with live corridor background and KEYs logo
            GameObject mainMenuPanel = new GameObject("MainMenuPanel");
            mainMenuPanel.transform.SetParent(canvasObj.transform, false);
            Image menuDim = mainMenuPanel.AddComponent<Image>();
            menuDim.color = new Color(0.02f, 0.02f, 0.045f, 0.58f);
            RectTransform mmRt = menuDim.rectTransform;
            mmRt.anchorMin = Vector2.zero;
            mmRt.anchorMax = Vector2.one;
            mmRt.offsetMin = Vector2.zero;
            mmRt.offsetMax = Vector2.zero;

            // Clicking anywhere on the simple menu backdrop also triggers Tap To Play!
            Button fullTapBtn = mainMenuPanel.AddComponent<Button>();
            fullTapBtn.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(fullTapBtn.onClick, hud.OnTapToPlayClicked);

            GameObject logoObj = new GameObject("Logo_KEYs");
            logoObj.transform.SetParent(mainMenuPanel.transform, false);
            Image logoImg = logoObj.AddComponent<Image>();
            logoImg.sprite = sprLogoKEYs;
            logoImg.preserveAspect = true;
            logoImg.color = Color.white;
            logoImg.raycastTarget = false;
            Shadow logoShadow = logoObj.AddComponent<Shadow>();
            logoShadow.effectColor = new Color(0.04f, 0.03f, 0.08f, 0.90f);
            logoShadow.effectDistance = new Vector2(5f, -5f);
            RectTransform logoRt = logoImg.rectTransform;
            logoRt.anchorMin = new Vector2(0.5f, 0.5f);
            logoRt.anchorMax = new Vector2(0.5f, 0.5f);
            logoRt.anchoredPosition = new Vector2(0f, 115f);
            logoRt.sizeDelta = new Vector2(768f, 306f);

            GameObject tapBtnObj = new GameObject("TapToPlayButton");
            tapBtnObj.transform.SetParent(mainMenuPanel.transform, false);
            Image tapBtnImg = tapBtnObj.AddComponent<Image>();
            tapBtnImg.color = new Color(0.06f, 0.06f, 0.12f, 0.52f);
            RectTransform tbRt = tapBtnImg.rectTransform;
            tbRt.anchorMin = new Vector2(0.5f, 0.5f);
            tbRt.anchorMax = new Vector2(0.5f, 0.5f);
            tbRt.anchoredPosition = new Vector2(0f, -155f);
            tbRt.sizeDelta = new Vector2(420f, 76f);

            Button tapBtn = tapBtnObj.AddComponent<Button>();
            tapBtn.targetGraphic = tapBtnImg;
            var cb = tapBtn.colors;
            cb.normalColor = new Color(0.06f, 0.06f, 0.12f, 0.45f);
            cb.highlightedColor = new Color(0.18f, 0.18f, 0.30f, 0.78f);
            cb.pressedColor = new Color(0.28f, 0.28f, 0.44f, 0.90f);
            tapBtn.colors = cb;
            UnityEventTools.AddPersistentListener(tapBtn.onClick, hud.OnTapToPlayClicked);
            tapBtnObj.AddComponent<UIButtonSFX>();

            Text tapToPlayText = CreateUIText("TapToPlayText", tapBtnObj.transform, vhsFont, "TAP TO PLAY", 46, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 68f), new Color(0.86f, 0.86f, 0.96f));

            // Intro controls screen with custom pixel art layout
            GameObject introPanel = new GameObject("IntroControlsPanel");
            introPanel.transform.SetParent(canvasObj.transform, false);
            Image introBg = introPanel.AddComponent<Image>();
            introBg.color = new Color(0.031f, 0.031f, 0.055f, 1f);
            RectTransform ipRt = introBg.rectTransform;
            ipRt.anchorMin = Vector2.zero;
            ipRt.anchorMax = Vector2.one;
            ipRt.offsetMin = Vector2.zero;
            ipRt.offsetMax = Vector2.zero;

            GameObject introCard = new GameObject("ControlsIntro_Art");
            introCard.transform.SetParent(introPanel.transform, false);
            Image introCardImg = introCard.AddComponent<Image>();
            introCardImg.sprite = sprControlsIntro;
            introCardImg.preserveAspect = true;
            introCardImg.color = Color.white;
            introCardImg.raycastTarget = false;
            RectTransform icRt = introCardImg.rectTransform;
            icRt.anchorMin = new Vector2(0.5f, 0.5f);
            icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.anchoredPosition = new Vector2(0f, 34f);
            icRt.sizeDelta = new Vector2(1260f, 784f);

            Text introContinueText = CreateUIText("IntroContinueText", introPanel.transform, vhsFont,
                "[ TEKAN SPASI / KLIK UNTUK MULAI ]", 34, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(780f, 48f), new Color(0.88f, 0.90f, 0.95f));
            introPanel.SetActive(false);

            GameObject gameOverPanel = CreateEndPanel("GameOverPanel", canvasObj.transform, horrorFont,
                "TERTANGKAP!", new Color(0.88f, 0.14f, 0.14f), "Coba Lagi [R]", hud, out Text gameOverDetail);
            gameOverPanel.SetActive(false);

            GameObject victoryPanel = CreateEndPanel("VictoryPanel", canvasObj.transform, horrorFont,
                "BERHASIL KABUR!", new Color(0.38f, 0.95f, 0.52f), "Main Lagi [R]", hud, out Text victoryDetail);
            victoryPanel.SetActive(false);

            gameplayHudRoot.SetActive(false);

            SetField(hud, "gameplayHudRoot", gameplayHudRoot);
            SetField(hud, "keyCounterText", keyText);
            SetField(hud, "flashlightText", flashText);
            SetField(hud, "staminaFillImage", staminaFillImg);
            SetField(hud, "vhsTimestampText", vhsText);
            SetField(hud, "interactPromptText", promptText);
            SetField(hud, "statusMessageText", msgText);
            SetField(hud, "crosshairImage", crosshair);
            SetField(hud, "dangerOverlayImage", dangerImg);
            SetField(hud, "jumpscareFlashImage", jumpscareImg);
            SetField(hud, "mainMenuPanel", mainMenuPanel);
            SetField(hud, "mainMenuLogoRect", logoRt);
            SetField(hud, "tapToPlayText", tapToPlayText);
            SetField(hud, "introControlsPanel", introPanel);
            SetField(hud, "introContinueText", introContinueText);
            SetField(hud, "gameOverPanel", gameOverPanel);
            SetField(hud, "gameOverDetailText", gameOverDetail);
            SetField(hud, "victoryPanel", victoryPanel);
            SetField(hud, "victoryDetailText", victoryDetail);

            return hud;
        }

        private static void EnforceUISpriteImportSettings()
        {
            string uiDir = $"{RootFolder}/Textures/UI";
            if (!Directory.Exists(uiDir)) return;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { uiDir });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool dirty = imp.textureType != TextureImporterType.Sprite ||
                             imp.filterMode != FilterMode.Point ||
                             imp.mipmapEnabled ||
                             imp.textureCompression != TextureImporterCompression.Uncompressed;
                if (dirty)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.filterMode = FilterMode.Point;
                    imp.mipmapEnabled = false;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                }
            }
        }

        private static Image CreateOverlayImage(string name, Transform parent, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        private static Text CreateUIText(string name, Transform parent, Font font, string content, int fontSize, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);

            RectTransform rt = txt.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return txt;
        }

        private static GameObject CreateEndPanel(string name, Transform parent, Font font, string title, Color titleColor, string buttonLabel, HorrorHUD hud, out Text detailText)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image bg = panel.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.03f, 0.86f);
            RectTransform prt = bg.rectTransform;
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            CreateUIText("Title", panel.transform, font, title, 72, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(900f, 96f), titleColor);

            detailText = CreateUIText("Detail", panel.transform, font, "", 28, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(900f, 90f), new Color(0.9f, 0.9f, 0.92f));

            GameObject btnObj = new GameObject("RestartButton");
            btnObj.transform.SetParent(panel.transform, false);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.18f, 0.19f, 0.22f, 1f);
            RectTransform brt = btnImg.rectTransform;
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0f, -110f);
            brt.sizeDelta = new Vector2(300f, 64f);

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            UnityEventTools.AddPersistentListener(btn.onClick, hud.OnRestartButtonClicked);
            btnObj.AddComponent<UIButtonSFX>();

            CreateUIText("Label", btnObj.transform, font, buttonLabel, 26, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 54f), Color.white);

            return panel;
        }

        private static void EnforceSFXAudioImportSettings()
        {
            string sfxDir = $"{RootFolder}/Audio/SFX";
            if (!Directory.Exists(sfxDir)) return;
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { sfxDir });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                AudioImporter imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;

                var settings = imp.defaultSampleSettings;
                bool needsSave = settings.compressionFormat != AudioCompressionFormat.PCM ||
                                 settings.loadType != AudioClipLoadType.DecompressOnLoad ||
                                 !settings.preloadAudioData;
                if (needsSave)
                {
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.preloadAudioData = true;
                    imp.defaultSampleSettings = settings;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void WireHorrorSFXClips(HorrorAudioManager audioManager)
        {
            string sfxDir = $"{RootFolder}/Audio/SFX";
            AudioClip LoadClip(string fileName) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{sfxDir}/{fileName}");

            SetField(audioManager, "ambienceLoopClip", LoadClip("ambience_horror_loop.wav"));
            SetField(audioManager, "heartbeatLoopClip", LoadClip("heartbeat_loop.wav"));
            SetField(audioManager, "footstepClips", new[]
            {
                LoadClip("footstep_wood_1.wav"),
                LoadClip("footstep_wood_2.wav"),
                LoadClip("footstep_wood_3.wav"),
                LoadClip("footstep_wood_4.wav"),
                LoadClip("footstep_wood_5.wav")
            });
            SetField(audioManager, "flashlightClickClip", LoadClip("flashlight_click.wav"));
            SetField(audioManager, "doorOpenClip", LoadClip("door_open.wav"));
            SetField(audioManager, "doorCloseClip", LoadClip("door_close.wav"));
            SetField(audioManager, "doorLockedClip", LoadClip("door_locked.wav"));
            SetField(audioManager, "keyPickupClip", LoadClip("key_pickup.wav"));
            SetField(audioManager, "chaseStingClip", LoadClip("chase_sting.wav"));
            SetField(audioManager, "jumpscareClip", LoadClip("jumpscare_scream.wav"));
            SetField(audioManager, "victoryClip", LoadClip("victory_escape.wav"));
            SetField(audioManager, "uiHoverClip", LoadClip("ui_hover.wav"));
            SetField(audioManager, "uiClickClip", LoadClip("ui_click.wav"));
        }

        private static AudioSource CreateChildAudioSource(Transform parent, string name, bool loop)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            AudioSource src = obj.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        private static void RegisterSceneInBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(target, value);
            }
            else
            {
                Debug.LogWarning($"[HauntedHouseSceneBuilder] Field '{fieldName}' not found on {target.GetType().Name}");
            }
        }
    }
}
