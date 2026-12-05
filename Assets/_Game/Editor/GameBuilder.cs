using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Construye las escenas del juego (menú y pueblo) con primitivas de Unity.
// Menú: Navidad Robada > Construir escenas. Se ejecuta solo la primera vez que se abre el proyecto.
[InitializeOnLoad]
public static class GameBuilder
{
    const string Root = "Assets/_Game";
    const string MatDir = Root + "/Materials";
    const string TexDir = Root + "/Textures";
    const string SceneDir = Root + "/Scenes";
    public const string MenuScene = SceneDir + "/MainMenu.unity";
    public const string VillaScene = SceneDir + "/Villa.unity";

    static readonly Color Night = new Color(0.04f, 0.06f, 0.14f);
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static System.Random rng;
    const string MeshPath = Root + "/Meshes/Cajas.asset";
    static readonly Dictionary<string, Mesh> boxMeshes = new Dictionary<string, Mesh>();
    static bool meshAssetCreated;
    static TextureGen.Maps texSiding, texPlanks, texShingles, texBrick, texStone, texSnow, texCobble, texFur, texKnit;

    static GameBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(VillaScene)) BuildAll();
        };
    }

    [MenuItem("Navidad Robada/Construir escenas")]
    public static void BuildAll()
    {
        mats.Clear();
        rng = new System.Random(1225);
        foreach (var dir in new[] { MatDir, TexDir, SceneDir, Root + "/Meshes", Root + "/Settings" }) Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        AssetDatabase.DeleteAsset(MeshPath);
        boxMeshes.Clear();
        meshAssetCreated = false;

        // Texturas generadas por código (color + relieve).
        texSiding = TextureGen.Siding();
        texPlanks = TextureGen.Planks();
        texShingles = TextureGen.Shingles();
        texBrick = TextureGen.Brick();
        texStone = TextureGen.Stone();
        texSnow = TextureGen.Snow();
        texCobble = TextureGen.Cobble();
        texFur = TextureGen.Fur();
        texKnit = TextureGen.Knit();

        MT("Nieve", Color.white, texSnow, 1f, 0.35f, 0.6f);
        MT("NieveSuelo", Color.white, texSnow, 35f, 0.35f, 0.6f);
        MT("Monte", new Color(0.85f, 0.9f, 1f), texSnow, 20f, 0.2f, 1f);
        MT("Calle", Color.white, texCobble, 1f, 0.45f, 1f);
        MT("Sendero", new Color(1.1f, 1.1f, 1.15f), texCobble, 1f, 0.35f, 0.8f);
        MT("PisoMadera", Color.white, texPlanks, 1f, 0.45f, 0.8f);
        MT("Ladrillo", Color.white, texBrick, 1f, 0.1f, 1f);
        MT("Piedra", Color.white, texStone, 1f, 0.15f, 1f);
        MT("Gru_Pelaje", new Color(0.42f, 0.72f, 0.26f), texFur, 2f, 0.05f, 1.2f);
        MT("Gru_Panza", new Color(0.78f, 0.9f, 0.48f), texFur, 2f, 0.05f, 0.8f);
        MT("Gru_Bufanda", new Color(0.55f, 0.2f, 0.65f), texKnit, 3f, 0.05f, 0.8f);
        MT("Saco", new Color(0.75f, 0.58f, 0.38f), texKnit, 2f, 0.05f, 1f);

        // Materiales compartidos: se crean primero con su color real,
        // porque después se piden solo por nombre.
        M("Madera", new Color(0.4f, 0.25f, 0.12f));
        M("Nieve", new Color(0.86f, 0.9f, 1f), 0.3f);
        M("Sabana", new Color(0.95f, 0.95f, 0.95f));
        M("Pupila", new Color(0.05f, 0.05f, 0.05f), 0.8f);
        M("Oro", new Color(1f, 0.8f, 0.3f), 0.8f, 0.8f);
        M("CalcetinRojo", new Color(0.8f, 0.1f, 0.12f));
        M("CalcetinVerde", new Color(0.1f, 0.5f, 0.2f));
        M("Metal", new Color(0.12f, 0.12f, 0.15f), 0.6f);
        M("Marco", new Color(0.95f, 0.95f, 0.95f), 0.4f);
        M("LuzFarol", new Color(1f, 0.85f, 0.55f), 0.2f, 2.5f);
        M("VentanaLuz", new Color(1f, 0.8f, 0.4f), 0.2f, 1.6f);
        M("Ojo", new Color(0.98f, 0.97f, 0.92f), 0.7f);

        var particle = ParticleMaterial();
        var vision = SpriteMaterial("FX_Vision", null);

        BuildMenu(particle);
        BuildVilla(particle, vision);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(VillaScene, true)
        };
        PlayerSettings.productName = GameText.GameTitle;
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(MenuScene);
        Debug.Log("[Navidad Robada] Escenas construidas: " + MenuScene + " y " + VillaScene);
    }

    // =================================================================
    // Escena: menú principal
    // =================================================================
    static void BuildMenu(Material particle)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Lighting();
        var cam = MakeCamera(new Vector3(0, 4, -11), new Vector3(15, 0, 0));
        cam.gameObject.name = "Main Camera";

        var world = new GameObject("Diorama").transform;
        var ground = P(PrimitiveType.Plane, "Nieve", world, Vector3.zero, new Vector3(6, 1, 6), M("NieveSuelo", Color.white), true);
        ground.isStatic = true;

        BuildHouse(world, 0, "Casa", new Vector3(0, 0, 6), new Color(0.55f, 0.75f, 0.95f), new Color(0.7f, 0.12f, 0.12f), false, decorate: true);
        BuildTree(world, new Vector3(-7, 0, 0), 1.4f, true, true);
        BuildTree(world, new Vector3(8, 0, 2), 1.1f, false, true);
        BuildTree(world, new Vector3(-10, 0, 8), 1.6f, false, true);
        BuildSnowman(world, new Vector3(5, 0, -3));
        BuildLamp(world, new Vector3(-3, 0, -2));
        var hero = BuildGrunon(world, new Vector3(-2, 0, -4));
        hero.transform.rotation = Quaternion.Euler(0, 160, 0);
        BuildGift(world, new Vector3(-1.2f, 0, -4.4f), new Vector3(0.5f, 0.45f, 0.5f), 0);
        BuildGift(world, new Vector3(-1.1f, 0, -3.6f), new Vector3(0.4f, 0.35f, 0.4f), 2);
        Snow(particle, new Vector3(0, 18, 0), new Vector3(60, 60, 1), 250);

        var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
        menu.particleMaterial = particle;
        var center = new GameObject("CentroOrbita").transform;
        center.position = new Vector3(0, 0, 1);
        menu.orbitCenter = center;

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), MenuScene);
    }

    // =================================================================
    // Escena: Villa Copito
    // =================================================================
    static void BuildVilla(Material particle, Material vision)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Lighting();

        var world = new GameObject("Mundo").transform;
        var env = new GameObject("Entorno").transform;
        env.SetParent(world);

        // Piso, calle y límites
        P(PrimitiveType.Plane, "Nieve", env, new Vector3(0, 0, -4), new Vector3(14, 1, 12), M("NieveSuelo", Color.white), true);
        B("Calle", env, new Vector3(0, 0.02f, 0), new Vector3(110, 0.04f, 8), M("Calle", Color.white), true, default, 3f);
        B("Sendero", env, new Vector3(0, 0.02f, -24), new Vector3(3, 0.04f, 40), M("Sendero", Color.white), true, default, 3f);
        var bounds = new GameObject("Limites").transform;
        bounds.SetParent(env);
        Invisible(bounds, new Vector3(-62, 3, -4), new Vector3(2, 8, 130));
        Invisible(bounds, new Vector3(62, 3, -4), new Vector3(2, 8, 130));
        Invisible(bounds, new Vector3(0, 3, 32), new Vector3(130, 8, 2));
        Invisible(bounds, new Vector3(0, 3, -48), new Vector3(130, 8, 2));

        // Monte Escarcha con la cueva de Gruñón
        P(PrimitiveType.Sphere, "MonteEscarcha", env, new Vector3(0, -15, -64), new Vector3(110, 55, 40), M("Monte", Color.white), false);
        P(PrimitiveType.Sphere, "Cueva", env, new Vector3(0, 0.5f, -45.6f), new Vector3(5, 6, 1.5f), M("Cueva", new Color(0.02f, 0.02f, 0.03f)), false);
        Label3D("Monte Escarcha", env, new Vector3(0, 4.2f, -44.5f), 0.12f, new Color(0.8f, 0.9f, 1f));

        // Letrero de bienvenida
        var sign = new GameObject("Letrero").transform;
        sign.SetParent(env);
        sign.position = new Vector3(3.5f, 0, -12);
        P(PrimitiveType.Cylinder, "Poste", sign, new Vector3(0, 1, 0), new Vector3(0.15f, 1, 0.15f), M("Madera", new Color(0.4f, 0.25f, 0.12f)), true);
        P(PrimitiveType.Cube, "Tabla", sign, new Vector3(0, 2.1f, 0), new Vector3(3.4f, 0.9f, 0.12f), M("Madera", Color.white));
        Label3D("Bienvenidos a\n" + GameText.Town, sign, new Vector3(0, 2.1f, -0.08f), 0.07f, Color.white);

        // Decoración del pueblo
        BuildTree(env, new Vector3(-8, 0, -10), 2.0f, true, true).name = "ArbolDelPueblo";
        AddPointLight(env, new Vector3(-8, 3, -10), new Color(1f, 0.75f, 0.4f), 3f, 10f);
        foreach (var x in new[] { -48f, -24f, 0f, 24f, 48f }) BuildLamp(env, new Vector3(x, 0, -5));
        BuildSnowman(env, new Vector3(-22, 0, -12));
        BuildSnowman(env, new Vector3(26, 0, -14));
        for (int i = 0; i < 40; i++)
        {
            float x = Range(-58, 58);
            float z = Range(-44, 30);
            if (z > -9 && z < 24 && Mathf.Abs(x) < 50) continue;    // no tapar casas ni calle
            if (Mathf.Abs(x) < 6 && z < -9) continue;               // ni el sendero
            BuildTree(env, new Vector3(x, 0, z), Range(1.2f, 2.2f), false, true);
        }

        // Las casas
        var housesRoot = new GameObject("Casas").transform;
        housesRoot.SetParent(world);
        var h1 = BuildHouse(housesRoot, 1, "Los Escarcha", new Vector3(-36, 0, 14), new Color(0.6f, 0.78f, 0.95f), new Color(0.65f, 0.12f, 0.12f), false, true);
        var h2 = BuildHouse(housesRoot, 2, "Los Piñón", new Vector3(-12, 0, 14), new Color(0.95f, 0.88f, 0.7f), new Color(0.12f, 0.35f, 0.2f), false, true);
        var h3 = BuildHouse(housesRoot, 3, "Los Cascabel", new Vector3(12, 0, 14), new Color(0.7f, 0.92f, 0.78f), new Color(0.4f, 0.22f, 0.12f), false, true);
        var h4 = BuildHouse(housesRoot, 4, "Casa de Lulú", new Vector3(36, 0, 14), new Color(0.98f, 0.75f, 0.8f), new Color(0.35f, 0.15f, 0.45f), true, true);

        FillHouse1(h1, vision);
        FillHouse2(h2, vision);
        FillHouse3(h3, vision);
        FillFinalHouse(h4);

        // Gruñón, cámara y sistemas
        var player = BuildPlayer(new Vector3(0, 0, -40));
        var cam = MakeCamera(new Vector3(0, 4, -46), new Vector3(20, 0, 0));
        var tpc = cam.gameObject.AddComponent<ThirdPersonCamera>();
        tpc.target = player.transform;
        player.GetComponent<PlayerController>().cameraTransform = cam.transform;

        var gmGo = new GameObject("GameManager");
        gmGo.AddComponent<UIManager>();
        var gm = gmGo.AddComponent<GameManager>();
        gm.particleMaterial = particle;

        Snow(particle, new Vector3(0, 22, -6), new Vector3(130, 90, 1), 700);

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), VillaScene);
    }

    // ----------------- Contenido de cada casa -----------------
    // Coordenadas locales: la puerta está en z = -6, la pared del fondo en z = +6.
    // A la izquierda (x < -1.5) está la recámara; a la derecha, la sala con la chimenea y el árbol.

    static void FillHouse1(House h, Material vision)
    {
        var t = h.transform;
        LivingRoom(t, 1);
        Bed(t, new Vector3(-5, 0, 4), new Color(0.3f, 0.45f, 0.8f));
        AddVillager(t, "VecinoDormido", new Vector3(-5, 0.62f, 3.1f), Villager.Mode.Sleeping, null, new Color(0.3f, 0.5f, 0.9f), vision);
        Trap(t, new Vector3(0.3f, 0, -3.5f));
        StealableTree(t, new Vector3(5.2f, 0, 4.2f));
        Gift(t, new Vector3(4.0f, 0, 3.2f), 0);
        Gift(t, new Vector3(6.1f, 0, 2.9f), 1);
        Gift(t, new Vector3(3.6f, 0, 4.6f), 2);
        Stockings(t, 2);
        Cookies(t, new Vector3(5.5f, 0, -3.5f));
    }

    static void FillHouse2(House h, Material vision)
    {
        var t = h.transform;
        LivingRoom(t, 2);
        Bed(t, new Vector3(-5, 0, 4), new Color(0.7f, 0.3f, 0.3f));
        AddVillager(t, "VecinoDormido", new Vector3(-5, 0.62f, 3.1f), Villager.Mode.Sleeping, null, new Color(0.8f, 0.4f, 0.4f), vision);
        AddVillager(t, "Sonambulo", new Vector3(-4.5f, 0, -4.3f), Villager.Mode.Sleepwalking,
            new[] { new Vector3(-4.5f, 0, -4.3f), new Vector3(0.5f, 0, -4.3f), new Vector3(0.5f, 0, 0.8f), new Vector3(4.2f, 0, 0.8f) },
            new Color(0.95f, 0.85f, 0.3f), vision);
        Trap(t, new Vector3(2.5f, 0, 1.2f));
        Trap(t, new Vector3(-4.2f, 0, 0.5f));
        StealableTree(t, new Vector3(5.2f, 0, 4.2f));
        Gift(t, new Vector3(4.0f, 0, 3.2f), 3);
        Gift(t, new Vector3(6.1f, 0, 2.9f), 0);
        Gift(t, new Vector3(3.6f, 0, 4.7f), 1);
        Gift(t, new Vector3(-6.2f, 0, 5.2f), 2);   // uno escondido en la recámara
        Stockings(t, 3);
        Wreath(t, new Vector3(3.5f, 1.9f, -5.75f));
    }

    static void FillHouse3(House h, Material vision)
    {
        var t = h.transform;
        LivingRoom(t, 3);
        Bed(t, new Vector3(-5.2f, 0, 4), new Color(0.3f, 0.6f, 0.4f));
        AddVillager(t, "VecinoDormido", new Vector3(-5.2f, 0.62f, 3.1f), Villager.Mode.Sleeping, null, new Color(0.4f, 0.7f, 0.5f), vision);
        AddVillager(t, "SonambuloRecamara", new Vector3(-3.4f, 0, -4.3f), Villager.Mode.Sleepwalking,
            new[] { new Vector3(-3.4f, 0, -4.3f), new Vector3(-3.4f, 0, 2.2f) }, new Color(0.6f, 0.4f, 0.9f), vision);
        AddVillager(t, "SonambuloSala", new Vector3(6f, 0, -4.6f), Villager.Mode.Sleepwalking,
            new[] { new Vector3(6f, 0, -4.6f), new Vector3(0.3f, 0, -4.4f), new Vector3(0.3f, 0, 1.3f), new Vector3(3.8f, 0, 1.0f) },
            new Color(0.95f, 0.6f, 0.2f), vision);
        Trap(t, new Vector3(0.8f, 0, -2.5f));
        Trap(t, new Vector3(5f, 0, -1f));
        Trap(t, new Vector3(-3f, 0, -1f));
        StealableTree(t, new Vector3(5.2f, 0, 4.2f));
        Gift(t, new Vector3(4.0f, 0, 3.2f), 2);
        Gift(t, new Vector3(6.1f, 0, 2.9f), 3);
        Gift(t, new Vector3(3.6f, 0, 4.7f), 0);
        Gift(t, new Vector3(6.2f, 0, 5.3f), 1);
        Gift(t, new Vector3(-6.2f, 0, 5.2f), 2);
        Stockings(t, 2);
        Cookies(t, new Vector3(5.5f, 0, -3.5f));
        Wreath(t, new Vector3(3.5f, 1.9f, -5.75f));
    }

    static void FillFinalHouse(House h)
    {
        var t = h.transform;
        LivingRoom(t, 4);
        Bed(t, new Vector3(-5.3f, 0, 4), new Color(0.6f, 0.3f, 0.6f));
        Bed(t, new Vector3(-3.4f, 0, 4), new Color(0.6f, 0.3f, 0.6f));
        AddVillager(t, "Mama", new Vector3(-5.3f, 0.62f, 3.1f), Villager.Mode.Sleeping, null, new Color(0.9f, 0.5f, 0.7f), null);
        AddVillager(t, "Papa", new Vector3(-3.4f, 0.62f, 3.1f), Villager.Mode.Sleeping, null, new Color(0.4f, 0.5f, 0.9f), null);

        // El árbol de esta casa no se puede robar: aquí está Lulú.
        BuildTree(t, new Vector3(5.2f, 0, 4.2f), 0.95f, true, false).name = "ArbolDeLulu";
        Gift(t, new Vector3(4.0f, 0, 3.2f), 1, required: false);
        Gift(t, new Vector3(6.1f, 0, 2.9f), 2, required: false);
        Stockings(t, 3, required: false);

        var lulu = BuildPerson(t, "Lulu", new Vector3(3.2f, 0, 2.2f), 180f, new Color(0.55f, 0.25f, 0.75f), new Color(0.95f, 0.45f, 0.6f), 0.62f, false, true);
        lulu.AddComponent<FinalEncounter>();
    }

    // ----------------- Piezas de las casas -----------------

    static House BuildHouse(Transform parent, int index, string name, Vector3 center, Color wallColor, Color roofColor, bool isFinal, bool decorate)
    {
        const float W = 14f, D = 12f, H = 3.2f, T = 0.3f;
        var root = new GameObject($"Casa{index}_{name}");
        root.transform.SetParent(parent);
        root.transform.position = center;
        var house = root.AddComponent<House>();
        house.index = index;
        house.houseName = name;
        house.isFinalHouse = isFinal;
        house.size = new Vector3(W, 4f, D);
        var t = root.transform;

        var wall = MT($"Pared_{index}", wallColor, texSiding, 1f, 0.2f, 1f);
        var trim = M("Marco", new Color(0.95f, 0.95f, 0.95f));
        B("Piso", t, new Vector3(0, 0.05f, 0), new Vector3(W, 0.1f, D), M("PisoMadera", Color.white), true, default, 2f);
        B("ParedFondo", t, new Vector3(0, H / 2, D / 2), new Vector3(W, H, T), wall, true, default, 1.5f);
        B("ParedIzq", t, new Vector3(-W / 2, H / 2, 0), new Vector3(T, H, D), wall, true, default, 1.5f);
        B("ParedDer", t, new Vector3(W / 2, H / 2, 0), new Vector3(T, H, D), wall, true, default, 1.5f);
        B("FrenteIzq", t, new Vector3(-4.05f, H / 2, -D / 2), new Vector3(5.9f, H, T), wall, true, default, 1.5f);
        B("FrenteDer", t, new Vector3(4.05f, H / 2, -D / 2), new Vector3(5.9f, H, T), wall, true, default, 1.5f);
        B("Dintel", t, new Vector3(0, H - 0.4f, -D / 2), new Vector3(2.2f, 0.8f, T), wall, true, default, 1.5f);
        B("MuroInterior", t, new Vector3(-1.5f, H / 2, 2.5f), new Vector3(T, H, 7f), wall, true, default, 1.5f);
        P(PrimitiveType.Cube, "MarcoPuerta", t, new Vector3(0, 2.45f, -D / 2 - 0.17f), new Vector3(2.5f, 0.15f, 0.05f), trim);

        // Ventanas iluminadas
        var window = M("VentanaLuz", new Color(1f, 0.8f, 0.4f), 0.2f, 1.6f);
        foreach (var x in new[] { -4.2f, 4.2f })
        {
            P(PrimitiveType.Cube, "Ventana", t, new Vector3(x, 1.7f, -D / 2 - 0.16f), new Vector3(1.3f, 1f, 0.04f), window);
            P(PrimitiveType.Cube, "MarcoV", t, new Vector3(x, 1.7f, -D / 2 - 0.17f), new Vector3(0.08f, 1f, 0.05f), trim);
        }

        // Techo (se oculta cuando Gruñón entra)
        var roof = new GameObject("Techo").transform;
        roof.SetParent(t, false);
        var roofMat = MT($"Techo_{index}", roofColor, texShingles, 1f, 0.25f, 1.2f);
        var snow = M("Nieve", Color.white);
        float slope = 25f, half = D / 2f + 0.5f;
        float len = half / Mathf.Cos(slope * Mathf.Deg2Rad);
        float rise = half * Mathf.Tan(slope * Mathf.Deg2Rad);
        B("TechoFrente", roof, new Vector3(0, H + rise / 2, -half / 2), new Vector3(W + 1f, 0.25f, len), roofMat, false, new Vector3(-slope, 0, 0), 1.6f);
        B("TechoFondo", roof, new Vector3(0, H + rise / 2, half / 2), new Vector3(W + 1f, 0.25f, len), roofMat, false, new Vector3(slope, 0, 0), 1.6f);
        B("NieveFrente", roof, new Vector3(0, H + rise / 2 + 0.16f, -half / 2), new Vector3(W + 0.8f, 0.1f, len * 0.9f), snow, false, new Vector3(-slope, 0, 0), 4f);
        B("NieveFondo", roof, new Vector3(0, H + rise / 2 + 0.16f, half / 2), new Vector3(W + 0.8f, 0.1f, len * 0.9f), snow, false, new Vector3(slope, 0, 0), 4f);
        // Tapas laterales del techo (triángulos aproximados con cubos escalonados)
        for (int i = 0; i < 6; i++)
        {
            float k = i / 6f;
            float y = H + rise * k + rise / 12f;
            float depth = D * (1f - k) + 0.1f;
            B("TapaIzq", roof, new Vector3(-W / 2, y, 0), new Vector3(T, rise / 6f, depth), wall, false, default, 1.5f);
            B("TapaDer", roof, new Vector3(W / 2, y, 0), new Vector3(T, rise / 6f, depth), wall, false, default, 1.5f);
        }
        B("Chimenea", roof, new Vector3(3f, H + rise, 3f), new Vector3(0.9f, 2f, 0.9f), M("Ladrillo", Color.white), false, default, 1f);
        B("ChimeneaBorde", roof, new Vector3(3f, H + rise + 1.05f, 3f), new Vector3(1.1f, 0.15f, 1.1f), M("Piedra", Color.white), false, default, 2f);
        house.roof = roof.gameObject;

        // Luces de colores en el alero
        if (decorate)
        {
            Color[] colors = { new Color(1, 0.2f, 0.2f), new Color(0.2f, 1, 0.3f), new Color(0.3f, 0.5f, 1), new Color(1, 0.85f, 0.2f) };
            for (int i = 0; i <= 14; i++)
            {
                float x = -W / 2 + i * (W / 14f);
                var c = colors[i % colors.Length];
                P(PrimitiveType.Sphere, "Foco", t, new Vector3(x, H - 0.1f, -D / 2 - 0.25f), Vector3.one * 0.16f, M($"Foco_{i % colors.Length}", c, 0.5f, 2.5f));
            }
            Wreath(t, new Vector3(0, 2.9f, -D / 2 - 0.25f), decorative: true);
        }

        Label3D(name, t, new Vector3(0, H + 0.45f, -D / 2 - 0.35f), 0.06f, Color.white);
        B("Camino", t, new Vector3(0, 0.03f, -D / 2 - 2f), new Vector3(2.2f, 0.06f, 3f), M("Sendero", Color.white), true, default, 3f);

        AddPointLight(t, new Vector3(3f, 2.8f, 0f), new Color(1f, 0.8f, 0.55f), 1.6f, 11f);
        AddPointLight(t, new Vector3(-4.5f, 2.6f, 2f), new Color(0.6f, 0.7f, 1f), 0.8f, 7f);

        house.door = BuildDoor(t, new Vector3(0, 0, -D / 2), roofColor, isFinal);
        Exterior(t, W, D, roofColor);
        return house;
    }


    // Puerta con bisagra a la izquierda; se abre hacia adentro (Door.cs).
    static Door BuildDoor(Transform house, Vector3 localPos, Color color, bool locked)
    {
        var root = new GameObject(locked ? "PuertaConCandado" : "Puerta");
        root.transform.SetParent(house, false);
        root.transform.localPosition = localPos;
        var hinge = new GameObject("Bisagra").transform;
        hinge.SetParent(root.transform, false);
        hinge.localPosition = new Vector3(-1.05f, 0, 0);

        var paint = M("Puerta_" + ColorUtility.ToHtmlStringRGB(color), color * 0.75f + new Color(0.05f, 0.03f, 0.02f), 0.45f);
        var dark = M("PuertaTablero_" + ColorUtility.ToHtmlStringRGB(color), color * 0.5f, 0.45f);
        var gold = M("Oro", Color.white);
        B("Hoja", hinge, new Vector3(1.05f, 1.2f, 0), new Vector3(2.1f, 2.4f, 0.1f), paint, true);
        foreach (float side in new[] { -1f, 1f })
        {
            float z = side * 0.06f;
            B("TableroArriba", hinge, new Vector3(1.05f, 1.75f, z), new Vector3(1.5f, 0.75f, 0.03f), dark);
            B("TableroAbajo", hinge, new Vector3(1.05f, 0.65f, z), new Vector3(1.5f, 0.85f, 0.03f), dark);
            P(PrimitiveType.Sphere, "Perilla", hinge, new Vector3(1.85f, 1.15f, side * 0.1f), Vector3.one * 0.1f, gold);
        }
        P(PrimitiveType.Cube, "Ventanita", hinge, new Vector3(1.05f, 1.95f, -0.08f), new Vector3(0.5f, 0.3f, 0.02f), M("VentanaLuz", Color.white));

        // Marco
        var trim = M("Marco", Color.white);
        B("MarcoIzq", root.transform, new Vector3(-1.17f, 1.25f, -0.17f), new Vector3(0.14f, 2.5f, 0.06f), trim);
        B("MarcoDer", root.transform, new Vector3(1.17f, 1.25f, -0.17f), new Vector3(0.14f, 2.5f, 0.06f), trim);

        var door = root.AddComponent<Door>();
        door.hinge = hinge;
        door.locked = locked;
        if (locked)
        {
            var padlock = new GameObject("Candado");
            padlock.transform.SetParent(root.transform, false);
            padlock.transform.localPosition = new Vector3(0, 1.15f, -0.2f);
            P(PrimitiveType.Cube, "Cuerpo", padlock.transform, Vector3.zero, new Vector3(0.3f, 0.26f, 0.1f), gold);
            P(PrimitiveType.Capsule, "Arco", padlock.transform, new Vector3(0, 0.2f, 0), new Vector3(0.16f, 0.12f, 0.04f), M("Metal", Color.white));
            B("Cadena", padlock.transform, new Vector3(0, 0, 0.02f), new Vector3(2.3f, 0.06f, 0.04f), M("Metal", Color.white));
            door.padlock = padlock;
        }
        return door;
    }

    // Detalles de fachada: escalón, contraventanas, repisas con nieve, montículos y farolito.
    static void Exterior(Transform t, float W, float D, Color accent)
    {
        var shutter = M("Contraventana_" + ColorUtility.ToHtmlStringRGB(accent), accent * 0.9f, 0.3f);
        var snow = M("Nieve", Color.white);
        var trim = M("Marco", Color.white);
        B("Escalon", t, new Vector3(0, 0.1f, -D / 2 - 0.55f), new Vector3(2.8f, 0.2f, 0.9f), M("Piedra", Color.white), true, default, 2f);
        foreach (var x in new[] { -4.2f, 4.2f })
        {
            B("ContraventanaI", t, new Vector3(x - 0.9f, 1.7f, -D / 2 - 0.18f), new Vector3(0.45f, 1.15f, 0.05f), shutter);
            B("ContraventanaD", t, new Vector3(x + 0.9f, 1.7f, -D / 2 - 0.18f), new Vector3(0.45f, 1.15f, 0.05f), shutter);
            B("Repisa", t, new Vector3(x, 1.12f, -D / 2 - 0.25f), new Vector3(1.6f, 0.08f, 0.22f), trim);
            B("NieveRepisa", t, new Vector3(x, 1.18f, -D / 2 - 0.25f), new Vector3(1.5f, 0.06f, 0.2f), snow, false, default, 4f);
            B("MarcoH", t, new Vector3(x, 1.7f, -D / 2 - 0.17f), new Vector3(1.3f, 0.06f, 0.05f), trim);
        }
        foreach (var p in new[] { new Vector3(-W / 2 - 0.4f, 0, -D / 2 - 0.3f), new Vector3(W / 2 + 0.4f, 0, -D / 2 - 0.2f), new Vector3(W / 2 + 0.6f, 0, D / 2), new Vector3(-W / 2 - 0.5f, 0, 1f) })
            P(PrimitiveType.Sphere, "MonticuloNieve", t, p, new Vector3(Range(1.5f, 2.6f), Range(0.5f, 0.9f), Range(1.4f, 2.2f)), snow);
        P(PrimitiveType.Cylinder, "FarolitoPoste", t, new Vector3(1.6f, 0.9f, -D / 2 - 0.5f), new Vector3(0.06f, 0.9f, 0.06f), M("Metal", Color.white));
        P(PrimitiveType.Sphere, "Farolito", t, new Vector3(1.6f, 1.9f, -D / 2 - 0.5f), Vector3.one * 0.25f, M("LuzFarol", Color.white));
    }

    // Cubo cuya malla tiene el tamaño real y UVs en metros, para que las texturas no se estiren.
    static GameObject B(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool collider = false, Vector3 euler = default, float tile = 1f)
    {
        var go = P(PrimitiveType.Cube, name, parent, pos, Vector3.one, mat, collider, euler);
        go.GetComponent<MeshFilter>().sharedMesh = BoxMesh(size, tile);
        if (collider) go.GetComponent<BoxCollider>().size = size;
        return go;
    }

    static Mesh BoxMesh(Vector3 size, float tile)
    {
        string key = $"{size.x:0.###}x{size.y:0.###}x{size.z:0.###}@{tile:0.##}";
        if (boxMeshes.TryGetValue(key, out var cached)) return cached;

        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var src = tmp.GetComponent<MeshFilter>().sharedMesh;
        var mesh = Object.Instantiate(src);
        Object.DestroyImmediate(tmp);
        mesh.name = "Caja_" + key;

        var verts = src.vertices;
        var normals = src.normals;
        var newVerts = new Vector3[verts.Length];
        var uv = new Vector2[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            var p = Vector3.Scale(verts[i], size);
            var n = normals[i];
            newVerts[i] = p;
            Vector2 q = Mathf.Abs(n.x) > 0.5f ? new Vector2(p.z, p.y)
                      : Mathf.Abs(n.y) > 0.5f ? new Vector2(p.x, p.z)
                      : new Vector2(p.x, p.y);
            uv[i] = q / tile;
        }
        mesh.vertices = newVerts;
        mesh.uv = uv;
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();

        if (!meshAssetCreated)
        {
            AssetDatabase.CreateAsset(mesh, MeshPath);
            meshAssetCreated = true;
        }
        else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
        boxMeshes[key] = mesh;
        return mesh;
    }

    // Material URP/Lit con textura de color y de relieve.
    static Material MT(string name, Color color, TextureGen.Maps maps, float tiling = 1f, float smoothness = 0.15f, float bump = 1f)
    {
        var m = M(name, color, smoothness);
        m.SetTexture("_BaseMap", maps.albedo);
        m.SetTexture("_BumpMap", maps.normal);
        m.SetFloat("_BumpScale", bump);
        m.EnableKeyword("_NORMALMAP");
        m.SetTextureScale("_BaseMap", Vector2.one * tiling);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Knit(string name, Color color) => MT(name, color, texKnit, 3f, 0.05f, 0.7f);

    // Bloom (brillo de las luces), viñeta y ajuste de color.
    static void PostProcessing()
    {
        string path = Root + "/Settings/PostProcesado.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.1f);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.72f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.45f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.25f);
            color.contrast.Override(10f);
            color.saturation.Override(12f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }
        var go = new GameObject("PostProcesado");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    static void LivingRoom(Transform t, int index)
    {
        // Chimenea con fuego
        var fire = new GameObject("Chimenea").transform;
        fire.SetParent(t, false);
        fire.localPosition = new Vector3(1.8f, 0, 5.55f);
        B("Piedra", fire, new Vector3(0, 0.7f, 0), new Vector3(2.4f, 1.4f, 0.7f), M("Piedra", Color.white), true, default, 2f);
        P(PrimitiveType.Cube, "Repisa", fire, new Vector3(0, 1.45f, -0.05f), new Vector3(2.7f, 0.12f, 0.85f), M("Madera", new Color(0.4f, 0.25f, 0.12f)));
        P(PrimitiveType.Cube, "Hueco", fire, new Vector3(0, 0.5f, -0.3f), new Vector3(1.3f, 0.8f, 0.15f), M("Cueva", new Color(0.02f, 0.02f, 0.03f)));
        P(PrimitiveType.Sphere, "Fuego", fire, new Vector3(0, 0.35f, -0.36f), new Vector3(0.8f, 0.45f, 0.1f), M("Fuego", new Color(1f, 0.45f, 0.1f), 0f, 3f));
        AddPointLight(fire, new Vector3(0, 0.6f, -0.9f), new Color(1f, 0.5f, 0.2f), 1.5f, 5f);

        // Sala
        var sofaMat = M($"Sofa_{index}", index % 2 == 0 ? new Color(0.25f, 0.4f, 0.3f) : new Color(0.55f, 0.18f, 0.2f));
        var sofa = new GameObject("Sofa").transform;
        sofa.SetParent(t, false);
        sofa.localPosition = new Vector3(1.8f, 0, -1.5f);
        P(PrimitiveType.Cube, "Asiento", sofa, new Vector3(0, 0.25f, 0), new Vector3(2.4f, 0.5f, 0.9f), sofaMat, true);
        P(PrimitiveType.Cube, "Respaldo", sofa, new Vector3(0, 0.65f, -0.35f), new Vector3(2.4f, 0.8f, 0.2f), sofaMat, true);
        P(PrimitiveType.Cube, "Tapete", t, new Vector3(2.2f, 0.11f, 2f), new Vector3(3.6f, 0.02f, 2.4f), M("Tapete", new Color(0.6f, 0.12f, 0.15f)));

        // Guirnalda de foquitos dentro de la sala
        Color[] colors = { new Color(1, 0.2f, 0.2f), new Color(0.2f, 1, 0.3f), new Color(0.3f, 0.5f, 1), new Color(1, 0.85f, 0.2f) };
        for (int i = 0; i < 12; i++)
            P(PrimitiveType.Sphere, "Foquito", t, new Vector3(-1.2f + i * 0.7f, 2.8f + Mathf.Sin(i * 0.9f) * 0.1f, 5.8f), Vector3.one * 0.12f, M($"Foco_{i % 4}", colors[i % 4], 0.5f, 2.5f));
    }

    static void Bed(Transform t, Vector3 pos, Color blanket)
    {
        var bed = new GameObject("Cama").transform;
        bed.SetParent(t, false);
        bed.localPosition = pos;
        P(PrimitiveType.Cube, "Base", bed, new Vector3(0, 0.25f, 0), new Vector3(1.4f, 0.5f, 2.1f), M("Madera", new Color(0.4f, 0.25f, 0.12f)), true);
        P(PrimitiveType.Cube, "Colchon", bed, new Vector3(0, 0.55f, 0), new Vector3(1.3f, 0.15f, 2f), M("Sabana", new Color(0.95f, 0.95f, 0.95f)));
        P(PrimitiveType.Cube, "Almohada", bed, new Vector3(0, 0.7f, 0.75f), new Vector3(0.9f, 0.15f, 0.4f), M("Sabana", Color.white));
        P(PrimitiveType.Cube, "Cobija", bed, new Vector3(0, 0.72f, -0.35f), new Vector3(1.35f, 0.18f, 1.3f), M("Cobija_" + ColorUtility.ToHtmlStringRGB(blanket), blanket));
        P(PrimitiveType.Cube, "Cabecera", bed, new Vector3(0, 0.8f, 1.05f), new Vector3(1.4f, 1.2f, 0.1f), M("Madera", Color.white), true);
    }

    static void Trap(Transform t, Vector3 pos)
    {
        var toy = new GameObject("JugueteRuidoso");
        toy.transform.SetParent(t, false);
        toy.transform.localPosition = pos;
        toy.AddComponent<NoiseTrap>();
        P(PrimitiveType.Cube, "Carrito", toy.transform, new Vector3(0, 0.2f, 0), new Vector3(0.4f, 0.18f, 0.25f), M("Juguete", new Color(0.9f, 0.4f, 0.1f)), false, new Vector3(0, 30, 0));
        P(PrimitiveType.Sphere, "Cascabel", toy.transform, new Vector3(0.35f, 0.18f, 0.2f), Vector3.one * 0.15f, M("Oro", Color.white));
        P(PrimitiveType.Sphere, "Cascabel", toy.transform, new Vector3(-0.3f, 0.18f, -0.25f), Vector3.one * 0.15f, M("Oro", Color.white));
    }

    static void StealableTree(Transform t, Vector3 pos)
    {
        var tree = BuildTree(t, pos, 0.95f, true, false);
        tree.name = "ArbolDeNavidad";
        var box = tree.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 1.4f, 0);
        box.size = new Vector3(1.4f, 2.8f, 1.4f);
        var s = tree.AddComponent<Stealable>();
        s.displayName = "Árbol de Navidad";
        s.points = 30;
        s.holdTime = 2.5f;
        s.interactRadius = 1.1f;
        s.noiseWhileStealing = 3.5f;
        s.fxColor = new Color(0.3f, 0.9f, 0.3f);
    }

    static void Gift(Transform t, Vector3 pos, int palette, bool required = true)
    {
        float size = Range(0.45f, 0.75f);
        var gift = BuildGift(t, pos, new Vector3(size, size * Range(0.7f, 1.1f), size), palette);
        var s = gift.AddComponent<Stealable>();
        s.displayName = "Regalo";
        s.points = 10;
        s.holdTime = 0.5f;
        s.interactRadius = 0.35f;
        s.required = required;
        s.fxColor = new Color(1f, 0.4f, 0.4f);
    }

    static void Stockings(Transform t, int count, bool required = false)
    {
        Color[] colors = { new Color(0.8f, 0.1f, 0.12f), new Color(0.1f, 0.5f, 0.2f), new Color(0.8f, 0.1f, 0.12f) };
        for (int i = 0; i < count; i++)
        {
            var sock = new GameObject("Calcetin");
            sock.transform.SetParent(t, false);
            sock.transform.localPosition = new Vector3(1.8f + (i - (count - 1) / 2f) * 0.7f, 1.35f, 5.05f);
            var mat = M(i % 2 == 0 ? "CalcetinRojo" : "CalcetinVerde", colors[i % 2]);
            P(PrimitiveType.Cube, "Cana", sock.transform, new Vector3(0, -0.25f, 0), new Vector3(0.22f, 0.45f, 0.12f), mat);
            P(PrimitiveType.Cube, "Pie", sock.transform, new Vector3(0.1f, -0.45f, 0), new Vector3(0.38f, 0.16f, 0.12f), mat);
            P(PrimitiveType.Cube, "Borde", sock.transform, new Vector3(0, 0, 0), new Vector3(0.26f, 0.1f, 0.14f), M("Sabana", Color.white));
            var s = sock.AddComponent<Stealable>();
            s.displayName = "Calcetín navideño";
            s.points = 5;
            s.holdTime = 0.3f;
            s.interactRadius = 0.6f;   // cuelga de la chimenea: se alcanza desde el frente
            s.required = required;
            s.fxColor = new Color(1f, 0.9f, 0.9f);
        }
    }

    static void Cookies(Transform t, Vector3 pos)
    {
        var table = new GameObject("MesaGalletas");
        table.transform.SetParent(t, false);
        table.transform.localPosition = pos;
        P(PrimitiveType.Cylinder, "Mesa", table.transform, new Vector3(0, 0.35f, 0), new Vector3(0.9f, 0.35f, 0.9f), M("Madera", Color.white), true);
        var plate = new GameObject("GalletasYLeche");
        plate.transform.SetParent(table.transform, false);
        plate.transform.localPosition = new Vector3(0, 0.72f, 0);
        P(PrimitiveType.Cylinder, "Plato", plate.transform, Vector3.zero, new Vector3(0.45f, 0.01f, 0.45f), M("Sabana", Color.white));
        for (int i = 0; i < 3; i++)
            P(PrimitiveType.Cylinder, "Galleta", plate.transform, new Vector3(-0.1f + i * 0.1f, 0.03f + i * 0.02f, 0.02f * i), new Vector3(0.14f, 0.015f, 0.14f), M("Galleta", new Color(0.7f, 0.45f, 0.2f)));
        P(PrimitiveType.Cylinder, "Leche", plate.transform, new Vector3(0.15f, 0.1f, -0.1f), new Vector3(0.09f, 0.1f, 0.09f), M("Sabana", Color.white));
        var s = plate.AddComponent<Stealable>();
        s.displayName = "Galletas y leche";
        s.points = 5;
        s.holdTime = 0.4f;
        s.interactRadius = 0.5f;
        s.required = false;
        s.fxColor = new Color(1f, 0.85f, 0.6f);
    }

    static void Wreath(Transform t, Vector3 pos, bool decorative = false)
    {
        var wreath = new GameObject(decorative ? "CoronaPuerta" : "CoronaNavidena");
        wreath.transform.SetParent(t, false);
        wreath.transform.localPosition = pos;
        var green = M("Hoja", new Color(0.1f, 0.4f, 0.15f));
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            P(PrimitiveType.Sphere, "Hoja", wreath.transform, new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.3f, 0), Vector3.one * 0.2f, green);
        }
        P(PrimitiveType.Sphere, "Mono", wreath.transform, new Vector3(0, -0.32f, -0.05f), new Vector3(0.22f, 0.14f, 0.08f), M("CalcetinRojo", Color.white));
        if (decorative) return;
        var s = wreath.AddComponent<Stealable>();
        s.displayName = "Corona navideña";
        s.points = 8;
        s.holdTime = 0.6f;
        s.interactRadius = 0.6f;
        s.required = false;
        s.fxColor = new Color(0.4f, 1f, 0.5f);
    }

    // ----------------- Personajes -----------------

    static GameObject BuildPlayer(Vector3 pos)
    {
        var root = BuildGrunon(null, pos);
        var cc = root.AddComponent<CharacterController>();
        cc.center = new Vector3(0, 0.95f, 0);
        cc.height = 1.9f;
        cc.radius = 0.4f;
        var pc = root.AddComponent<PlayerController>();
        pc.visual = root.transform.Find("Visual");
        pc.sack = root.transform.Find("Visual/Saco");
        root.AddComponent<Interactor>();
        return root;
    }

    // Gruñón: criatura peluda, chaparra y redonda con bufanda morada (diseño original).
    static GameObject BuildGrunon(Transform parent, Vector3 pos)
    {
        var root = new GameObject(GameText.Hero);
        if (parent != null) root.transform.SetParent(parent);
        root.transform.position = pos;
        var v = new GameObject("Visual").transform;
        v.SetParent(root.transform, false);

        var fur = M("Gru_Pelaje", Color.white);
        var belly = M("Gru_Panza", Color.white);
        var dark = M("Gru_Oscuro", new Color(0.1f, 0.17f, 0.06f), 0.1f);
        var inner = M("Gru_OrejaInt", new Color(0.92f, 0.58f, 0.62f), 0.2f);
        var eye = M("Ojo", new Color(0.98f, 0.97f, 0.92f), 0.7f);
        var iris = M("Gru_Iris", new Color(0.6f, 0.38f, 0.12f), 0.7f);
        var pupil = M("Pupila", Color.black);
        var nose = M("Gru_Nariz", new Color(0.08f, 0.1f, 0.05f), 0.8f);
        var scarf = M("Gru_Bufanda", Color.white);
        var patch = M("Gru_Parche", new Color(0.5f, 0.33f, 0.18f));
        var sackMat = M("Saco", Color.white);
        var rope = M("Cuerda", new Color(0.78f, 0.64f, 0.42f));

        // Cuerpo y panza
        P(PrimitiveType.Capsule, "Cuerpo", v, new Vector3(0, 0.88f, 0), new Vector3(0.92f, 0.72f, 0.82f), fur);
        P(PrimitiveType.Sphere, "Panza", v, new Vector3(0, 0.8f, 0.22f), new Vector3(0.68f, 0.74f, 0.5f), belly);
        // Pelo esponjado: parches planos semi-hundidos en el cuerpo (no sobresalen como picos).
        for (int row = 0; row < 3; row++)
        {
            float y = 0.62f + row * 0.23f;
            for (int i = 0; i < 10; i++)
            {
                float a = (i + row * 0.5f) * Mathf.PI * 2f / 10f;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                if (dir.z > 0.55f) continue;   // la panza queda lisa
                var rot = Quaternion.LookRotation(dir).eulerAngles;
                P(PrimitiveType.Sphere, "Pelo", v, dir * 0.37f + Vector3.up * y, new Vector3(0.24f, 0.2f, 0.13f), fur, false, rot);
            }
        }
        // Cabeza
        P(PrimitiveType.Sphere, "Cabeza", v, new Vector3(0, 1.68f, 0.04f), new Vector3(0.76f, 0.66f, 0.7f), fur);
        // Copete corto encima de la cabeza
        for (int i = 0; i < 5; i++)
        {
            float a = (i - 2) * 0.35f;
            P(PrimitiveType.Sphere, "Copete", v, new Vector3(Mathf.Sin(a) * 0.17f, 1.96f, -0.02f + Mathf.Cos(a) * 0.04f),
                new Vector3(0.15f, 0.1f, 0.13f), fur);
        }
        P(PrimitiveType.Sphere, "Hocico", v, new Vector3(0, 1.6f, 0.3f), new Vector3(0.46f, 0.27f, 0.27f), belly);
        P(PrimitiveType.Sphere, "Nariz", v, new Vector3(0, 1.67f, 0.43f), new Vector3(0.14f, 0.1f, 0.1f), nose);
        P(PrimitiveType.Cube, "BocaI", v, new Vector3(-0.065f, 1.53f, 0.42f), new Vector3(0.12f, 0.025f, 0.03f), dark, false, new Vector3(0, 0, 18));
        P(PrimitiveType.Cube, "BocaD", v, new Vector3(0.065f, 1.53f, 0.42f), new Vector3(0.12f, 0.025f, 0.03f), dark, false, new Vector3(0, 0, -18));
        foreach (float s in new[] { -1f, 1f })
        {
            // Ojos con párpados caídos (cara de fastidio)
            P(PrimitiveType.Sphere, "Ojo", v, new Vector3(s * 0.15f, 1.79f, 0.32f), new Vector3(0.17f, 0.15f, 0.08f), eye);
            P(PrimitiveType.Sphere, "Iris", v, new Vector3(s * 0.145f, 1.78f, 0.355f), new Vector3(0.085f, 0.085f, 0.03f), iris);
            P(PrimitiveType.Sphere, "Pupila", v, new Vector3(s * 0.145f, 1.78f, 0.366f), new Vector3(0.045f, 0.045f, 0.02f), pupil);
            P(PrimitiveType.Sphere, "Parpado", v, new Vector3(s * 0.15f, 1.83f, 0.335f), new Vector3(0.19f, 0.085f, 0.1f), fur, false, new Vector3(0, 0, -s * 12));
            // Cejas tupidas, más bajas hacia el centro
            for (int k = 0; k < 3; k++)
                P(PrimitiveType.Sphere, "Ceja", v, new Vector3(s * (0.07f + k * 0.07f), 1.885f + k * 0.022f, 0.34f - k * 0.02f), new Vector3(0.09f, 0.05f, 0.06f), dark);
            // Orejas
            P(PrimitiveType.Capsule, "Oreja", v, new Vector3(s * 0.37f, 1.86f, 0), new Vector3(0.15f, 0.16f, 0.08f), fur, false, new Vector3(0, 0, -s * 55));
            P(PrimitiveType.Capsule, "OrejaInt", v, new Vector3(s * 0.38f, 1.86f, 0.035f), new Vector3(0.08f, 0.11f, 0.03f), inner, false, new Vector3(0, 0, -s * 55));
            // Brazos, codos peludos y manos de tres dedos
            P(PrimitiveType.Capsule, "Brazo", v, new Vector3(s * 0.52f, 1.02f, 0.05f), new Vector3(0.2f, 0.36f, 0.2f), fur, false, new Vector3(0, 0, -s * 25));
            P(PrimitiveType.Sphere, "PeloCodo", v, new Vector3(s * 0.6f, 0.92f, -0.04f), new Vector3(0.13f, 0.1f, 0.11f), fur);
            P(PrimitiveType.Sphere, "Mano", v, new Vector3(s * 0.66f, 0.7f, 0.1f), new Vector3(0.2f, 0.18f, 0.2f), fur);
            for (int f = 0; f < 3; f++)
                P(PrimitiveType.Capsule, "Dedo", v, new Vector3(s * 0.67f + (f - 1) * 0.055f, 0.6f, 0.16f), new Vector3(0.06f, 0.07f, 0.06f), fur);
            // Piernas cortas y pies grandes
            P(PrimitiveType.Capsule, "Pierna", v, new Vector3(s * 0.22f, 0.25f, 0.02f), new Vector3(0.27f, 0.22f, 0.27f), fur);
            P(PrimitiveType.Sphere, "Pie", v, new Vector3(s * 0.24f, 0.07f, 0.12f), new Vector3(0.3f, 0.15f, 0.44f), dark);
            for (int f = 0; f < 3; f++)
                P(PrimitiveType.Sphere, "DedoPie", v, new Vector3(s * 0.24f + (f - 1) * 0.08f, 0.06f, 0.33f), new Vector3(0.09f, 0.08f, 0.1f), dark);
        }

        // Bufanda tejida con parche
        P(PrimitiveType.Cylinder, "Bufanda", v, new Vector3(0, 1.42f, 0.02f), new Vector3(0.72f, 0.08f, 0.68f), scarf);
        P(PrimitiveType.Cylinder, "Bufanda2", v, new Vector3(0, 1.34f, 0.03f), new Vector3(0.76f, 0.06f, 0.72f), scarf, false, new Vector3(4, 0, 0));
        P(PrimitiveType.Cube, "PuntaBufanda", v, new Vector3(0.22f, 1.12f, 0.37f), new Vector3(0.16f, 0.5f, 0.05f), scarf, false, new Vector3(8, 0, 10));
        P(PrimitiveType.Cube, "Parche", v, new Vector3(0.21f, 1.15f, 0.4f), new Vector3(0.09f, 0.09f, 0.012f), patch, false, new Vector3(8, 0, 10));
        for (int f = 0; f < 4; f++)
            P(PrimitiveType.Cube, "Fleco", v, new Vector3(0.18f + f * 0.035f + 0.04f, 0.84f + f * 0.006f, 0.41f), new Vector3(0.02f, 0.08f, 0.02f), scarf, false, new Vector3(8, 0, 10));

        // Saco de botín (PlayerController cambia su escala según lo robado)
        var sack = new GameObject("Saco").transform;
        sack.SetParent(v, false);
        sack.localPosition = new Vector3(0, 1.15f, -0.6f);
        P(PrimitiveType.Sphere, "Bolsa", sack, Vector3.zero, new Vector3(0.72f, 0.82f, 0.62f), sackMat);
        P(PrimitiveType.Sphere, "Cuello", sack, new Vector3(0, 0.43f, 0), new Vector3(0.3f, 0.2f, 0.3f), sackMat);
        P(PrimitiveType.Cylinder, "Cuerda", sack, new Vector3(0, 0.37f, 0), new Vector3(0.31f, 0.03f, 0.31f), rope);
        P(PrimitiveType.Cube, "RegaloAsoma", sack, new Vector3(0.06f, 0.55f, 0.02f), new Vector3(0.18f, 0.16f, 0.18f), M("Regalo_0", new Color(0.8f, 0.1f, 0.15f), 0.4f), false, new Vector3(0, 20, 12));
        P(PrimitiveType.Cube, "Correa", v, new Vector3(0.05f, 1.1f, 0.36f), new Vector3(0.07f, 0.8f, 0.03f), rope, false, new Vector3(0, 0, 35));
        return root;
    }

    static readonly Color[] HairColors =
    {
        new Color(0.45f, 0.25f, 0.12f), new Color(0.2f, 0.12f, 0.08f), new Color(0.75f, 0.55f, 0.3f), new Color(0.6f, 0.6f, 0.62f), new Color(0.55f, 0.2f, 0.1f)
    };

    // Persona del pueblo (vecinos en pijama o Lulú con ropa de invierno). Diseños originales.
    static GameObject BuildPerson(Transform parent, string name, Vector3 localPos, float yaw, Color body, Color hat, float scale, bool lying, bool isGirl = false, bool eyesClosed = false)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        root.transform.localRotation = Quaternion.Euler(0, lying ? 180f : yaw, 0);
        var v = new GameObject("Visual").transform;
        v.SetParent(root.transform, false);
        v.localScale = Vector3.one * scale;
        if (lying) v.localRotation = Quaternion.Euler(-90, 0, 0);

        int variant = Mathf.Abs(name.Length * 7 + name[0]) % HairColors.Length;
        bool mustache = !isGirl && variant % 2 == 0;
        var skin = M("Piel", new Color(1f, 0.8f, 0.66f), 0.35f);
        var clothes = Knit("Ropa_" + ColorUtility.ToHtmlStringRGB(body), body);
        var hatMat = Knit("Gorro_" + ColorUtility.ToHtmlStringRGB(hat), hat);
        var hair = M("Cabello_" + variant, isGirl ? HairColors[0] : HairColors[variant], 0.3f);
        var dark = M("Pupila", Color.black);
        var white = M("Sabana", Color.white);
        var cheek = M("Mejillas", new Color(1f, 0.55f, 0.55f), 0.3f);
        var shoe = isGirl ? M("Botas", new Color(0.35f, 0.2f, 0.12f), 0.4f) : Knit("Pantufla", new Color(0.85f, 0.78f, 0.68f));

        // Piernas y zapatos
        foreach (float s in new[] { -1f, 1f })
        {
            P(PrimitiveType.Capsule, "Pierna", v, new Vector3(s * 0.13f, 0.42f, 0), new Vector3(0.2f, 0.42f, 0.2f), isGirl ? Knit("Medias", new Color(0.9f, 0.85f, 0.95f)) : clothes);
            P(PrimitiveType.Sphere, "Zapato", v, new Vector3(s * 0.13f, 0.07f, 0.06f), new Vector3(0.21f, 0.14f, 0.33f), shoe);
        }

        // Torso
        P(PrimitiveType.Capsule, "Torso", v, new Vector3(0, 1.05f, 0), new Vector3(0.54f, 0.43f, 0.44f), clothes);
        if (isGirl)
        {
            P(PrimitiveType.Cylinder, "FaldonAbrigo", v, new Vector3(0, 0.8f, 0), new Vector3(0.62f, 0.16f, 0.56f), clothes);
            for (int k = 0; k < 3; k++)
                P(PrimitiveType.Sphere, "Boton", v, new Vector3(0, 1.22f - k * 0.14f, 0.22f), Vector3.one * 0.06f, M("Madera", Color.white));
            var scarf = Knit("BufandaLulu", new Color(0.95f, 0.5f, 0.65f));
            P(PrimitiveType.Cylinder, "Bufanda", v, new Vector3(0, 1.38f, 0), new Vector3(0.38f, 0.06f, 0.36f), scarf);
            P(PrimitiveType.Cube, "PuntaBufanda", v, new Vector3(-0.1f, 1.18f, 0.2f), new Vector3(0.1f, 0.35f, 0.04f), scarf, false, new Vector3(5, 0, -8));
        }
        else
        {
            for (int k = 0; k < 3; k++)
                P(PrimitiveType.Sphere, "Boton", v, new Vector3(0, 1.22f - k * 0.13f, 0.215f), Vector3.one * 0.05f, white);
            P(PrimitiveType.Cylinder, "Cuello", v, new Vector3(0, 1.36f, 0), new Vector3(0.36f, 0.04f, 0.34f), white);
        }

        // Brazos: los sonámbulos los llevan estirados al frente
        if (!lying)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                if (isGirl)
                {
                    P(PrimitiveType.Capsule, "Brazo", v, new Vector3(s * 0.32f, 1.08f, 0.02f), new Vector3(0.14f, 0.28f, 0.14f), clothes, false, new Vector3(0, 0, s * 14));
                    P(PrimitiveType.Sphere, "Mitón", v, new Vector3(s * 0.38f, 0.8f, 0.04f), new Vector3(0.13f, 0.14f, 0.12f), white);
                }
                else
                {
                    P(PrimitiveType.Capsule, "Brazo", v, new Vector3(s * 0.3f, 1.3f, 0.25f), new Vector3(0.13f, 0.3f, 0.13f), clothes, false, new Vector3(80, 0, 0));
                    P(PrimitiveType.Sphere, "Mano", v, new Vector3(s * 0.3f, 1.33f, 0.58f), Vector3.one * 0.11f, skin);
                }
            }
        }

        // Cabeza y cara
        var head = P(PrimitiveType.Sphere, "Cabeza", v, new Vector3(0, 1.62f, 0), new Vector3(0.46f, 0.46f, 0.44f), skin);
        P(PrimitiveType.Sphere, "Nariz", v, new Vector3(0, 1.6f, 0.225f), new Vector3(0.09f, 0.08f, 0.08f), mustache ? M("NarizRoja", new Color(0.95f, 0.5f, 0.45f), 0.4f) : skin);
        P(PrimitiveType.Cube, "Boca", v, new Vector3(0, 1.5f, 0.205f), new Vector3(0.08f, 0.015f, 0.02f), M("Boca", new Color(0.55f, 0.2f, 0.2f)));
        foreach (float s in new[] { -1f, 1f })
        {
            P(PrimitiveType.Sphere, "Oreja", v, new Vector3(s * 0.23f, 1.62f, 0), new Vector3(0.07f, 0.11f, 0.06f), skin);
            P(PrimitiveType.Sphere, "Mejilla", v, new Vector3(s * 0.13f, 1.56f, 0.185f), new Vector3(0.08f, 0.05f, 0.03f), cheek);
            if (eyesClosed)
                P(PrimitiveType.Cube, "OjoCerrado", v, new Vector3(s * 0.09f, 1.66f, 0.205f), new Vector3(0.08f, 0.015f, 0.02f), dark, false, new Vector3(0, 0, s * 8));
            else
            {
                P(PrimitiveType.Sphere, "Ojo", v, new Vector3(s * 0.09f, 1.665f, 0.19f), new Vector3(0.09f, 0.1f, 0.05f), M("Ojo", Color.white));
                P(PrimitiveType.Sphere, "Pupila", v, new Vector3(s * 0.09f, 1.66f, 0.214f), new Vector3(0.05f, 0.06f, 0.025f), dark);
            }
            if (mustache)
                P(PrimitiveType.Capsule, "Bigote", v, new Vector3(s * 0.065f, 1.545f, 0.225f), new Vector3(0.05f, 0.08f, 0.05f), hair, false, new Vector3(0, 0, s * 70));
        }
        P(PrimitiveType.Sphere, "Pelo", v, new Vector3(0, 1.7f, -0.04f), new Vector3(0.48f, 0.36f, 0.46f), hair);

        if (isGirl)
        {
            P(PrimitiveType.Sphere, "Fleco", v, new Vector3(0, 1.77f, 0.1f), new Vector3(0.38f, 0.12f, 0.25f), hair);
            foreach (float s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Capsule, "Trenza", v, new Vector3(s * 0.25f, 1.4f, -0.04f), new Vector3(0.09f, 0.2f, 0.09f), hair, false, new Vector3(0, 0, s * 8));
                P(PrimitiveType.Sphere, "Liga", v, new Vector3(s * 0.26f, 1.2f, -0.04f), new Vector3(0.08f, 0.05f, 0.08f), hatMat);
            }
            P(PrimitiveType.Sphere, "Gorro", v, new Vector3(0, 1.79f, -0.02f), new Vector3(0.5f, 0.34f, 0.48f), hatMat);
            P(PrimitiveType.Cylinder, "BordeGorro", v, new Vector3(0, 1.71f, -0.02f), new Vector3(0.5f, 0.04f, 0.48f), hatMat);
            P(PrimitiveType.Sphere, "Pompon", v, new Vector3(0, 1.98f, -0.02f), Vector3.one * 0.15f, white);
        }
        else
        {
            // Gorro de dormir largo y caído
            P(PrimitiveType.Capsule, "Gorro", v, new Vector3(0, 1.82f, -0.08f), new Vector3(0.44f, 0.22f, 0.44f), hatMat, false, new Vector3(-15, 0, 0));
            P(PrimitiveType.Capsule, "PuntaGorro", v, new Vector3(0, 1.96f, -0.32f), new Vector3(0.16f, 0.25f, 0.16f), hatMat, false, new Vector3(-70, 0, 0));
            P(PrimitiveType.Sphere, "Pompon", v, new Vector3(0, 1.93f, -0.56f), Vector3.one * 0.13f, white);
        }

        head.name = "Cabeza";   // La usa Villager como "ojos" y para colocar el indicador.
        return root;
    }

    static void AddVillager(Transform house, string name, Vector3 localPos, Villager.Mode mode, Vector3[] patrol, Color pajamas, Material vision)
    {
        bool lying = mode == Villager.Mode.Sleeping;
        var go = BuildPerson(house, name, localPos, 0f, pajamas, pajamas * 0.7f + new Color(0, 0, 0, 0.3f), 1f, lying, false, true);
        var v = go.AddComponent<Villager>();
        v.mode = mode;
        v.visionMaterial = vision;
        v.eyes = go.transform.Find("Visual/Cabeza");
        if (lying)
        {
            v.hearRate = 0.35f;
            v.hearingMultiplier = 0.9f;
        }
        else
        {
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.height = 1.8f;
            col.radius = 0.35f;
            v.patrolPoints = patrol.Select(p => house.TransformPoint(p)).ToArray();
            if (patrol.Length > 1) go.transform.rotation = Quaternion.LookRotation(house.TransformPoint(patrol[1]) - house.TransformPoint(patrol[0]));
        }
    }

    // ----------------- Decoración -----------------

    static GameObject BuildTree(Transform parent, Vector3 localPos, float s, bool decorated, bool snowy)
    {
        var root = new GameObject(decorated ? "ArbolDecorado" : "Pino");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        var t = root.transform;
        var leaf = M(decorated ? "PinoNavidad" : "Pino", decorated ? new Color(0.1f, 0.45f, 0.2f) : new Color(0.08f, 0.3f, 0.18f));
        var snow = M("Nieve", Color.white);
        P(PrimitiveType.Cylinder, "Tronco", t, new Vector3(0, 0.35f, 0) * s, new Vector3(0.25f, 0.35f, 0.25f) * s, M("Madera", Color.white));
        float[] ys = { 1.0f, 1.65f, 2.25f, 2.75f };
        float[] ws = { 1.9f, 1.5f, 1.05f, 0.55f };
        float[] hs = { 1.0f, 0.9f, 0.8f, 0.65f };
        for (int i = 0; i < ys.Length; i++)
        {
            P(PrimitiveType.Sphere, "Copa", t, new Vector3(0, ys[i], 0) * s, new Vector3(ws[i], hs[i], ws[i]) * s, leaf);
            if (snowy) P(PrimitiveType.Sphere, "NieveCopa", t, new Vector3(0, ys[i] + hs[i] * 0.3f, 0) * s, new Vector3(ws[i] * 0.7f, hs[i] * 0.35f, ws[i] * 0.7f) * s, snow);
        }
        if (decorated)
        {
            P(PrimitiveType.Cube, "Estrella", t, new Vector3(0, 3.15f, 0) * s, Vector3.one * 0.28f * s, M("Estrella", new Color(1f, 0.85f, 0.2f), 0.6f, 3f), false, new Vector3(0, 0, 45));
            Color[] colors = { new Color(1, 0.15f, 0.15f), new Color(0.3f, 0.5f, 1), new Color(1, 0.85f, 0.2f), new Color(0.9f, 0.3f, 0.9f) };
            for (int i = 0; i < 14; i++)
            {
                int tier = i % 3;
                float a = i * 2.4f;
                float r = ws[tier] * 0.47f;
                var pos = new Vector3(Mathf.Cos(a) * r, ys[tier] + (float)(rng.NextDouble() - 0.5) * 0.3f, Mathf.Sin(a) * r) * s;
                P(PrimitiveType.Sphere, "Esfera", t, pos, Vector3.one * 0.16f * s, M($"Esfera_{i % 4}", colors[i % 4], 0.8f, 1.5f));
            }
        }
        return root;
    }

    static GameObject BuildGift(Transform parent, Vector3 localPos, Vector3 size, int palette)
    {
        Color[] boxes = { new Color(0.8f, 0.1f, 0.15f), new Color(0.15f, 0.45f, 0.85f), new Color(0.15f, 0.6f, 0.3f), new Color(0.85f, 0.6f, 0.1f) };
        Color[] ribbons = { new Color(1f, 0.85f, 0.3f), Color.white, new Color(0.9f, 0.15f, 0.15f), new Color(0.6f, 0.2f, 0.7f) };
        int p = Mathf.Abs(palette) % boxes.Length;
        var root = new GameObject("Regalo");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        root.transform.localRotation = Quaternion.Euler(0, Range(-25, 25), 0);
        var t = root.transform;
        var boxMat = M($"Regalo_{p}", boxes[p], 0.4f);
        var ribbon = M($"Liston_{p}", ribbons[p], 0.6f);
        P(PrimitiveType.Cube, "Caja", t, new Vector3(0, size.y / 2, 0), size, boxMat);
        P(PrimitiveType.Cube, "ListonA", t, new Vector3(0, size.y / 2, 0), new Vector3(size.x + 0.02f, size.y + 0.02f, size.z * 0.18f), ribbon);
        P(PrimitiveType.Cube, "ListonB", t, new Vector3(0, size.y / 2, 0), new Vector3(size.x * 0.18f, size.y + 0.02f, size.z + 0.02f), ribbon);
        P(PrimitiveType.Sphere, "Mono", t, new Vector3(0, size.y + 0.05f, 0), new Vector3(0.2f, 0.1f, 0.2f), ribbon);
        return root;
    }

    static void BuildSnowman(Transform parent, Vector3 pos)
    {
        var root = new GameObject("MunecoDeNieve").transform;
        root.SetParent(parent, false);
        root.localPosition = pos;
        var snow = M("Nieve", Color.white);
        P(PrimitiveType.Sphere, "Base", root, new Vector3(0, 0.6f, 0), Vector3.one * 1.2f, snow, true);
        P(PrimitiveType.Sphere, "Medio", root, new Vector3(0, 1.45f, 0), Vector3.one * 0.85f, snow);
        P(PrimitiveType.Sphere, "Cabeza", root, new Vector3(0, 2.1f, 0), Vector3.one * 0.55f, snow);
        P(PrimitiveType.Capsule, "Nariz", root, new Vector3(0, 2.1f, -0.32f), new Vector3(0.07f, 0.15f, 0.07f), M("Zanahoria", new Color(1f, 0.5f, 0.1f)), false, new Vector3(90, 0, 0));
        P(PrimitiveType.Cylinder, "Sombrero", root, new Vector3(0, 2.5f, 0), new Vector3(0.4f, 0.2f, 0.4f), M("Pupila", Color.black));
        P(PrimitiveType.Cylinder, "Ala", root, new Vector3(0, 2.32f, 0), new Vector3(0.6f, 0.02f, 0.6f), M("Pupila", Color.black));
        P(PrimitiveType.Cylinder, "Bufanda", root, new Vector3(0, 1.8f, 0), new Vector3(0.62f, 0.06f, 0.62f), M("CalcetinRojo", Color.white));
    }

    static void BuildLamp(Transform parent, Vector3 pos)
    {
        var root = new GameObject("Farol").transform;
        root.SetParent(parent, false);
        root.localPosition = pos;
        P(PrimitiveType.Cylinder, "Poste", root, new Vector3(0, 1.6f, 0), new Vector3(0.12f, 1.6f, 0.12f), M("Metal", new Color(0.12f, 0.12f, 0.15f), 0.6f), true);
        P(PrimitiveType.Sphere, "Lampara", root, new Vector3(0, 3.3f, 0), Vector3.one * 0.45f, M("LuzFarol", new Color(1f, 0.85f, 0.55f), 0.2f, 2.5f));
        AddPointLight(root, new Vector3(0, 3.1f, 0), new Color(1f, 0.8f, 0.5f), 2.2f, 11f);
    }

    // ----------------- Ayudantes -----------------

    static void Lighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.25f, 0.4f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Night;
        RenderSettings.fogDensity = 0.014f;

        var moon = new GameObject("Luna").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.6f, 0.7f, 1f);
        moon.intensity = 0.8f;
        moon.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(45, -35, 0);
        PostProcessing();
    }

    static Camera MakeCamera(Vector3 pos, Vector3 euler)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = pos;
        go.transform.eulerAngles = euler;
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Night;
        cam.farClipPlane = 250f;
        go.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static void AddPointLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    static void Snow(Material particle, Vector3 pos, Vector3 boxSize, float rate)
    {
        var go = new GameObject("Nevada");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 10f;
        main.startLifetime = 16f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.maxParticles = 8000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(1f, 1f, 1f, 0.9f);
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;
        shape.rotation = new Vector3(90, 0, 0);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 0.3f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particle;
    }

    static void Invisible(Transform parent, Vector3 pos, Vector3 size)
    {
        var go = new GameObject("Muro");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
    }

    static void Label3D(string text, Transform parent, Vector3 localPos, float charSize, Color color)
    {
        var go = new GameObject("Texto3D");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.fontSize = 64;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
    }

    static GameObject P(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool collider = false, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // Material URP/Lit guardado como asset. Si ya existe con ese nombre se reutiliza (el color nuevo se ignora).
    static Material M(string name, Color color, float smoothness = 0.15f, float emission = 0f)
    {
        if (mats.TryGetValue(name, out var cached)) return cached;
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (isNew) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static Material SpriteMaterial(string name, Texture2D tex)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.mainTexture = tex;
        EditorUtility.SetDirty(m);
        return m;
    }

    // Textura de punto suave para la nieve y las nubecitas.
    static Material ParticleMaterial()
    {
        string texPath = TexDir + "/PuntoSuave.png";
        if (!File.Exists(texPath))
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f - 0.5f, size / 2f - 0.5f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return SpriteMaterial("FX_Particula", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
    }

    static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
}
