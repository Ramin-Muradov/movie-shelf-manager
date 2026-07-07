using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Store Map sheet-ine uygun realistik market interyerini avtomatik qurur.
// Unity menyusu: VHS Store -> Build Store
public static class StoreGreyboxBuilder
{
    // Olculer (metr)
    const float StoreW = 38f, StoreD = 30f;      // magaza eni (x) ve derinliyi (z)
    const float WallH = 3.5f, WallT = 0.3f;
    const float UnitW = 1.05f;                    // bir ref vahidinin tutdugu yer
    const float GenreGap = 1.0f;                  // janr bolmeleri arasi bosluq

    class Genre
    {
        public string id, name; public int shelves;
        public Genre(string id, string name, int shelves) { this.id = id; this.name = name; this.shelves = shelves; }
    }

    // Store Map sheet-indeki zonalar (janr, ref sayi)
    static readonly Genre[] BackWall = { new("B", "Sci-Fi", 8), new("G", "Fantasy", 8), new("I", "Adventure", 7), new("E", "Action", 8) };
    static readonly Genre[] LeftWall = { new("C", "Horror", 7), new("D", "Thriller", 8), new("H", "Mystery", 6) };
    static readonly Genre[] RightWall = { new("J", "Crime", 8), new("N", "War", 7), new("M", "Western", 8) };
    static readonly Genre[] Island1 = { new("A", "Comedy", 7), new("F", "Romance", 7) };
    static readonly Genre[] Island2 = { new("K", "Drama", 7), new("O", "Documentary", 7), new("L", "Animation", 7) };

    static Material matFloor, matWall, matWainscot, matCeiling, matFixture,
                    matFrame, matBoard, matShelfBack, matCounter, matCounterTop,
                    matDark, matPaper, matWindow, matMatDark, matSignRed,
                    matText, matCassette, matCassetteLabel;
    static readonly Dictionary<string, Material> genreSignMats = new();
    static readonly Color[] posterColors = {
        new(0.55f, 0.16f, 0.14f), new(0.16f, 0.42f, 0.42f), new(0.16f, 0.22f, 0.42f),
        new(0.65f, 0.52f, 0.18f), new(0.36f, 0.22f, 0.45f), new(0.20f, 0.40f, 0.22f)
    };
    static Font labelFont;
    static int shelfCount, slotCount, cassetteCount;

    [MenuItem("VHS Store/Build Store")]
    public static void Build()
    {
        var old = GameObject.Find("VHS_Store");
        if (old != null) Object.DestroyImmediate(old);

        shelfCount = 0; slotCount = 0; cassetteCount = 0;
        genreSignMats.Clear();
        labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateMaterials();

        var root = new GameObject("VHS_Store").transform;

        BuildShell(root);
        BuildFrontArea(root);

        float halfD = StoreD / 2f, halfW = StoreW / 2f;
        float wallShelfZ = halfD - WallT / 2f - 0.175f;   // divara soykenmis ref merkezi
        float wallShelfX = halfW - WallT / 2f - 0.175f;

        // Arxa divar: soldan saga, uzu magazaya (-z)
        BuildWallRow(root, "BackWall", BackWall,
            start: new Vector3(-SpanLength(BackWall) / 2f, 0, wallShelfZ),
            dir: Vector3.right, rot: Quaternion.identity);

        // Sol divar: yuxaridan asagi, uzu +x
        BuildWallRow(root, "LeftWall", LeftWall,
            start: new Vector3(-wallShelfX, 0, 13.5f),
            dir: Vector3.back, rot: Quaternion.Euler(0, -90, 0));

        // Sag divar: yuxaridan asagi, uzu -x
        BuildWallRow(root, "RightWall", RightWall,
            start: new Vector3(wallShelfX, 0, 13.5f),
            dir: Vector3.back, rot: Quaternion.Euler(0, 90, 0));

        // Merkez adalar (iki uzlu refler)
        BuildIsland(root, "CenterIsland1", Island1, x: -6f);
        BuildIsland(root, "CenterIsland2", Island2, x: 6f);

        BuildDecor(root);
        BuildCassettes(root);
        BuildLighting(root);
        BuildPlayer(root);

        QualitySettings.pixelLightCount = 8;

        SaveScene();
        Debug.Log($"VHS Store quruldu: {shelfCount} ref, {slotCount} slot, {cassetteCount} kaset.");
        EditorUtility.DisplayDialog("VHS Store",
            $"Market quruldu!\n\nRef sayi: {shelfCount} (plan: 110)\nSlot sayi: {slotCount} (plan: 1100)\nKaset sayi: {cassetteCount} (plan: 1045)\n\n" +
            "Play bas: [E] gotur/qoy, [Q] refden gotur, [F] at, [RMB] inspect, scroll = zoom/cycle.", "OK");
    }

    // ---------- Bina (doseme, divarlar, tavan) ----------

    static void BuildShell(Transform root)
    {
        Box(root, "Floor", new Vector3(0, -0.05f, 0), new Vector3(StoreW, 0.1f, StoreD), matFloor);
        Box(root, "Ceiling", new Vector3(0, WallH + 0.05f, 0), new Vector3(StoreW, 0.1f, StoreD), matCeiling);

        float halfW = StoreW / 2f, halfD = StoreD / 2f, y = WallH / 2f;
        Box(root, "Wall_Back", new Vector3(0, y, halfD), new Vector3(StoreW, WallH, WallT), matWall);
        Box(root, "Wall_Left", new Vector3(-halfW, y, 0), new Vector3(WallT, WallH, StoreD), matWall);
        Box(root, "Wall_Right", new Vector3(halfW, y, 0), new Vector3(WallT, WallH, StoreD), matWall);

        // On divar — giris ucun x=-8..-4 arasi acilis + qapi cercivesi
        Box(root, "Wall_Front_L", new Vector3(-13.5f, y, -halfD), new Vector3(11f, WallH, WallT), matWall);
        Box(root, "Wall_Front_R", new Vector3(7.5f, y, -halfD), new Vector3(23f, WallH, WallT), matWall);
        Box(root, "Door_Lintel", new Vector3(-6f, 3.05f, -halfD), new Vector3(4f, 0.9f, WallT), matWall);
        Box(root, "Door_PostL", new Vector3(-8.05f, 1.3f, -halfD), new Vector3(0.22f, 2.6f, WallT + 0.04f), matDark);
        Box(root, "Door_PostR", new Vector3(-3.95f, 1.3f, -halfD), new Vector3(0.22f, 2.6f, WallT + 0.04f), matDark);

        // Divar diblerinde plinth zolagi (real marketlerdeki kimi)
        float pH = 0.35f, pY = pH / 2f, inset = WallT / 2f + 0.02f;
        Box(root, "Skirt_Back", new Vector3(0, pY, halfD - inset), new Vector3(StoreW - 0.5f, pH, 0.05f), matWainscot);
        Box(root, "Skirt_Left", new Vector3(-halfW + inset, pY, 0), new Vector3(0.05f, pH, StoreD - 0.5f), matWainscot);
        Box(root, "Skirt_Right", new Vector3(halfW - inset, pY, 0), new Vector3(0.05f, pH, StoreD - 0.5f), matWainscot);
    }

    // ---------- On zona: kassa, giris, vitrin, xerite ----------

    static void BuildFrontArea(Transform root)
    {
        float frontZ = -StoreD / 2f;

        // Kassa
        Box(root, "Counter_Base", new Vector3(0, 0.5f, -12.3f), new Vector3(2.4f, 1.0f, 0.9f), matCounter);
        Box(root, "Counter_Top", new Vector3(0, 1.03f, -12.3f), new Vector3(2.6f, 0.06f, 1.05f), matCounterTop);
        Box(root, "Register", new Vector3(0.7f, 1.21f, -12.3f), new Vector3(0.35f, 0.3f, 0.35f), matDark);

        // Tavandan asilan CHECKOUT lovhesi
        var sign = SignBoard(root, "Sign_Checkout", new Vector3(0, 2.85f, -12.3f), Quaternion.identity,
            new Vector3(2.2f, 0.5f, 0.08f), matDark);
        TextOn(sign, "CHECKOUT", new Vector3(0, 0, -0.05f), Quaternion.identity, 0.05f);
        TextOn(sign, "CHECKOUT", new Vector3(0, 0, 0.05f), Quaternion.Euler(0, 180, 0), 0.05f);
        Box(root, "SignRod_L", new Vector3(-0.9f, 3.3f, -12.3f), new Vector3(0.04f, 0.4f, 0.04f), matDark);
        Box(root, "SignRod_R", new Vector3(0.9f, 3.3f, -12.3f), new Vector3(0.04f, 0.4f, 0.04f), matDark);

        // Giris lovhesi + ayaqalti
        var ent = SignBoard(root, "Sign_Entrance", new Vector3(-6f, 2.9f, frontZ + 0.25f), Quaternion.identity,
            new Vector3(3f, 0.5f, 0.08f), matSignRed);
        TextOn(ent, "ENTRANCE", new Vector3(0, 0, 0.05f), Quaternion.Euler(0, 180, 0), 0.055f);
        Box(root, "Door_Mat", new Vector3(-6f, 0.015f, -13.6f), new Vector3(3.6f, 0.03f, 1.8f), matMatDark);

        // Divar xeritesi (Store Map — cercive + kagiz)
        Box(root, "WallMap_Frame", new Vector3(8f, 1.9f, frontZ + WallT / 2f + 0.03f), new Vector3(2.5f, 1.7f, 0.06f), matDark);
        Box(root, "WallMap_Paper", new Vector3(8f, 1.9f, frontZ + WallT / 2f + 0.045f), new Vector3(2.3f, 1.5f, 0.05f), matPaper);
        Label(root, "STORE MAP", new Vector3(8f, 2.5f, frontZ + WallT / 2f + 0.09f), Quaternion.Euler(0, 180, 0), 0.045f, Color.black);

        // Vitrin pencereleri (on divar)
        Box(root, "Window_1", new Vector3(2.5f, 1.9f, frontZ + WallT / 2f + 0.02f), new Vector3(2.6f, 1.5f, 0.06f), matWindow);
        Box(root, "Window_2", new Vector3(13.5f, 1.9f, frontZ + WallT / 2f + 0.02f), new Vector3(2.6f, 1.5f, 0.06f), matWindow);

        // Qaytarilan kasetler ucun quti + sebetler
        var ret = SignBoard(root, "ReturnsBox", new Vector3(2.2f, 0.45f, -13.8f), Quaternion.identity,
            new Vector3(0.55f, 0.9f, 0.55f), matSignRed);
        TextOn(ret, "RETURNS", new Vector3(0, 0.15f, -0.29f), Quaternion.identity, 0.028f);
        Box(root, "Basket_1", new Vector3(-9.6f, 0.18f, -13.5f), new Vector3(0.5f, 0.36f, 0.4f), matSignRed);
        Box(root, "Basket_2", new Vector3(-9.6f, 0.54f, -13.5f), new Vector3(0.5f, 0.36f, 0.4f), matSignRed);
    }

    // ---------- Ref duzumu ----------

    static float SpanLength(Genre[] genres)
    {
        float len = 0;
        foreach (var g in genres) len += g.shelves * UnitW;
        return len + (genres.Length - 1) * GenreGap;
    }

    static void BuildWallRow(Transform root, string zoneName, Genre[] genres, Vector3 start, Vector3 dir, Quaternion rot)
    {
        var zone = new GameObject(zoneName).transform;
        zone.SetParent(root, false);
        Vector3 frontDir = rot * Vector3.back;   // reflerin acildigi istiqamet

        float cursor = 0;
        foreach (var g in genres)
        {
            float span = g.shelves * UnitW;

            // Janr header lovhesi — reflerin ustunde, refe montaj olunmus kimi
            var center = start + dir * (cursor + span / 2f);
            var header = SignBoard(zone, $"Header_{g.id}", center + Vector3.up * 1.78f + frontDir * 0.12f, rot,
                new Vector3(span - 0.15f, 0.4f, 0.1f), genreSignMats[g.id]);
            TextOn(header, $"{g.name}  [{g.id}]", new Vector3(0, 0, -0.06f), Quaternion.identity, 0.05f);

            for (int i = 0; i < g.shelves; i++)
            {
                var pos = start + dir * (cursor + i * UnitW + UnitW / 2f);
                BuildShelfUnit(zone, g, i + 1, pos, rot);
            }
            cursor += span + GenreGap;
        }
    }

    // Ada: refler her iki uzde KESINTISIZ duzulur (bosh yer, achiq arxa panel yoxdur).
    // Terefler beraberleshmese, artiq qalan 1 ref adanin cenub ucuna END-CAP
    // (cerge sonu refi) kimi qoyulur — real marketlerdeki kimi.
    static void BuildIsland(Transform root, string zoneName, Genre[] genres, float x)
    {
        var zone = new GameObject(zoneName).transform;
        zone.SetParent(root, false);

        int n = genres.Length;
        int[] aCnt = new int[n], bCnt = new int[n];
        int sumA = 0, sumB = 0;
        for (int i = 0; i < n; i++)
        {
            int c = genres[i].shelves;
            int ceil = (c + 1) / 2;
            if (i % 2 == 0) { aCnt[i] = ceil; bCnt[i] = c - ceil; }
            else { bCnt[i] = ceil; aCnt[i] = c - ceil; }
            sumA += aCnt[i]; sumB += bCnt[i];
        }

        Genre capGenre = null;
        if (sumA > sumB) { aCnt[n - 1]--; sumA--; capGenre = genres[n - 1]; }
        else if (sumB > sumA) { bCnt[n - 1]--; sumB--; capGenre = genres[n - 1]; }

        float zTop = sumA * UnitW / 2f;   // ada merkezde olsun
        var numbers = new Dictionary<string, int>();
        BuildIslandSide(zone, genres, aCnt, x, -1f, zTop, numbers);
        BuildIslandSide(zone, genres, bCnt, x, 1f, zTop, numbers);

        if (capGenre != null)
        {
            int num = (numbers.TryGetValue(capGenre.id, out var v) ? v : 0) + 1;
            numbers[capGenre.id] = num;
            BuildShelfUnit(zone, capGenre, num, new Vector3(x, 0, -zTop - 0.175f), Quaternion.identity);

            var capHeader = SignBoard(zone, $"Header_{capGenre.id}_cap", new Vector3(x, 1.78f, -zTop - 0.29f),
                Quaternion.identity, new Vector3(1.0f, 0.4f, 0.12f), genreSignMats[capGenre.id]);
            TextOn(capHeader, $"{capGenre.name}  [{capGenre.id}]", new Vector3(0, 0, -0.07f), Quaternion.identity, 0.02f);
        }
    }

    // Adanin bir uzu: janr bolmeleri dalbadal, aralarinda boshluq YOXDUR.
    // Her bolmenin oz header lovhesi hemin uzun ustunde durur.
    static void BuildIslandSide(Transform zone, Genre[] genres, int[] counts, float x, float sideSign, float zTop, Dictionary<string, int> numbers)
    {
        var rot = Quaternion.Euler(0, sideSign < 0 ? 90 : -90, 0);
        float zCursor = zTop;
        for (int i = 0; i < genres.Length; i++)
        {
            int cnt = counts[i];
            if (cnt == 0) continue;
            var g = genres[i];
            float span = cnt * UnitW;

            var header = SignBoard(zone, $"Header_{g.id}", new Vector3(x + sideSign * 0.30f, 1.78f, zCursor - span / 2f),
                rot, new Vector3(span - 0.1f, 0.4f, 0.12f), genreSignMats[g.id]);
            TextOn(header, $"{g.name}  [{g.id}]", new Vector3(0, 0, -0.07f), Quaternion.identity, 0.05f);

            for (int u = 0; u < cnt; u++)
            {
                int num = (numbers.TryGetValue(g.id, out var v) ? v : 0) + 1;
                numbers[g.id] = num;
                BuildShelfUnit(zone, g, num, new Vector3(x + sideSign * 0.18f, 0, zCursor - (u * UnitW + UnitW / 2f)), rot);
            }
            zCursor -= span;
        }
    }

    // Bir ref vahidi: cercive + 2 taxta + 10 slot (uzu local -z istiqametine acilir)
    static void BuildShelfUnit(Transform parent, Genre g, int number, Vector3 pos, Quaternion rot)
    {
        shelfCount++;
        var unit = new GameObject($"Shelf_{g.id}{number:00}").transform;
        unit.SetParent(parent, false);
        unit.SetPositionAndRotation(pos, rot);

        var shelfComp = unit.gameObject.AddComponent<Shelf>();
        shelfComp.shelfId = g.id;
        shelfComp.genre = g.name;

        // 2 kaset mertebesi = 10 slot; artiq bosh dekorativ bolme yoxdur.
        // Mertebe 1: kasetler BASE-in ustunde durur; Mertebe 2: orta taxtanin ustunde.
        LocalBox(unit, "Back", new Vector3(0, 0.78f, 0.15f), new Vector3(1f, 1.56f, 0.05f), matShelfBack);
        LocalBox(unit, "SideL", new Vector3(-0.475f, 0.78f, 0), new Vector3(0.05f, 1.56f, 0.35f), matFrame);
        LocalBox(unit, "SideR", new Vector3(0.475f, 0.78f, 0), new Vector3(0.05f, 1.56f, 0.35f), matFrame);
        LocalBox(unit, "Base", new Vector3(0, 0.06f, 0), new Vector3(1f, 0.12f, 0.35f), matFrame);
        LocalBox(unit, "Board", new Vector3(0, 0.80f, 0.02f), new Vector3(0.9f, 0.04f, 0.31f), matBoard);
        LocalBox(unit, "Top", new Vector3(0, 1.54f, 0), new Vector3(1f, 0.04f, 0.35f), matFrame);

        // Refin ID lovheciyi (meselen "A07") — XP Log-dakı adlarla tutushdurmaq ucun
        var idGo = new GameObject("IdLabel");
        idGo.transform.SetParent(unit, false);
        idGo.transform.localPosition = new Vector3(0, 1.54f, -0.18f);
        var idTm = idGo.AddComponent<TextMesh>();
        idTm.text = $"{g.id}{number:00}";
        idTm.font = labelFont;
        idTm.fontSize = 64;
        idTm.characterSize = 0.006f;
        idTm.anchor = TextAnchor.MiddleCenter;
        idTm.color = new Color(1f, 1f, 1f, 0.85f);
        idGo.GetComponent<MeshRenderer>().sharedMaterial = matText;

        // Slot seviyeleri: 0.245 = BASE ustu, 0.945 = orta taxtanin ustu
        float[] slotY = { 0.245f, 0.945f };
        int slot = 1;
        foreach (float sy in slotY)
        {
            for (int i = 0; i < 5; i++)
            {
                // Gorunmez slot noqtesi — kaset burada dayanacaq
                float sx = -0.34f + i * 0.17f;
                var slotGo = new GameObject($"Slot_{slot:00}");
                slotGo.transform.SetParent(unit, false);
                slotGo.transform.localPosition = new Vector3(sx, sy, -0.03f);
                var s = slotGo.AddComponent<ShelfSlot>();
                s.shelfId = g.id; s.genre = g.name; s.slotIndex = slot;
                slot++; slotCount++;
            }
        }
    }

    // ---------- Dekor: branding, posterler ----------

    static void BuildDecor(Transform root)
    {
        // Arxa divarda boyuk magaza lovhesi
        var brand = SignBoard(root, "Sign_Brand", new Vector3(0, 2.95f, StoreD / 2f - WallT / 2f - 0.06f),
            Quaternion.identity, new Vector3(7f, 0.9f, 0.1f), matSignRed);
        TextOn(brand, "VHS VIDEO STORE", new Vector3(0, 0, -0.06f), Quaternion.identity, 0.09f);

        // Divarlarda retro film posterleri
        int p = 0;
        foreach (float z in new[] { 8f, 0f, -8f })
        {
            Poster(root, new Vector3(-StoreW / 2f + WallT / 2f + 0.05f, 2.7f, z), Quaternion.Euler(0, 90, 0), p++);
            Poster(root, new Vector3(StoreW / 2f - WallT / 2f - 0.05f, 2.7f, z), Quaternion.Euler(0, -90, 0), p++);
        }
    }

    static void Poster(Transform root, Vector3 pos, Quaternion rot, int index)
    {
        var frame = SignBoard(root, $"Poster_{index}", pos, rot, new Vector3(1.15f, 1.55f, 0.05f), matDark);
        LocalBox(frame, "Art", new Vector3(0, 0, -0.006f), new Vector3(1.0f, 1.4f, 0.05f),
            Mat(posterColors[index % posterColors.Length]));
    }

    // ---------- Isiqlandirma ----------

    static void BuildLighting(Transform root)
    {
        // Bagli interyer: gunes yox, tavan lampalari + ambient
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) Object.DestroyImmediate(l.gameObject);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.50f, 0.49f, 0.46f);

        var ceiling = new GameObject("CeilingLights").transform;
        ceiling.SetParent(root, false);

        // Fluorescent fixture gorunusu (emissive zolaqlar)
        foreach (float x in new[] { -13.5f, -4.5f, 4.5f, 13.5f })
            foreach (float z in new[] { -10.5f, -3.5f, 3.5f, 10.5f })
                Box(ceiling, "Fixture", new Vector3(x, WallH - 0.04f, z), new Vector3(2.6f, 0.07f, 0.35f), matFixture);

        // Real isiq menbeleri
        foreach (float x in new[] { -11f, 0f, 11f })
            foreach (float z in new[] { -8f, 0f, 8f })
            {
                var lp = new GameObject("PointLight").AddComponent<Light>();
                lp.transform.SetParent(ceiling, false);
                lp.transform.position = new Vector3(x, WallH - 0.4f, z);
                lp.type = LightType.Point;
                lp.range = 13f;
                lp.intensity = 1.05f;
                lp.color = new Color(1f, 0.96f, 0.88f);   // ilıq flüoresan
                lp.shadows = LightShadows.None;
            }
    }

    // ---------- Oyuncu, sehne ----------

    static void BuildPlayer(Transform root)
    {
        // Co-op qurulubsa oyuncu prefabdan spawn olunur — scene Player yaradilmir
        if (Object.FindFirstObjectByType<Unity.Netcode.NetworkManager>() != null) return;

        var oldCam = GameObject.Find("Main Camera");
        if (oldCam != null) Object.DestroyImmediate(oldCam);
        var oldPlayer = GameObject.Find("Player");
        if (oldPlayer != null) Object.DestroyImmediate(oldPlayer);

        var player = new GameObject("Player");
        player.transform.position = new Vector3(-2, 0.1f, -10);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
        player.AddComponent<FirstPersonController>();
        player.AddComponent<PlayerInteraction>();
        player.AddComponent<HUDController>();

        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
        camGo.tag = "MainCamera";
        camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
    }

    static void SaveScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string path = string.IsNullOrEmpty(scene.path) ? "Assets/Scenes/Store.unity" : scene.path;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.SaveAssets();
    }

    // ---------- Materiallar ve teksturalar ----------

    static void CreateMaterials()
    {
        // Kafel doseme ve tavan panelleri (prosedural tekstura)
        var floorTex = MakeTileTexture("floor_tiles", new Color(0.78f, 0.77f, 0.74f), new Color(0.55f, 0.54f, 0.52f), 0.10f);
        matFloor = Mat(Color.white);
        matFloor.mainTexture = floorTex;
        matFloor.mainTextureScale = new Vector2(StoreW / 4.8f, StoreD / 4.8f);   // 1.2m kafel

        var ceilTex = MakeTileTexture("ceiling_tiles", new Color(0.92f, 0.92f, 0.90f), new Color(0.72f, 0.72f, 0.70f), 0.03f);
        matCeiling = Mat(Color.white);
        matCeiling.mainTexture = ceilTex;
        matCeiling.mainTextureScale = new Vector2(StoreW / 2.4f, StoreD / 2.4f); // 0.6m panel

        matWall = Mat(new Color(0.82f, 0.79f, 0.72f));       // krem divar
        matWainscot = Mat(new Color(0.35f, 0.32f, 0.30f));   // plinth
        matFrame = Mat(new Color(0.33f, 0.24f, 0.16f));      // tund taxta cercive
        matBoard = Mat(new Color(0.55f, 0.42f, 0.30f));      // taxta reflerin ozu
        matShelfBack = Mat(new Color(0.24f, 0.18f, 0.13f));  // ref arxaligi
        matCounter = Mat(new Color(0.42f, 0.33f, 0.26f));
        matCounterTop = Mat(new Color(0.75f, 0.72f, 0.68f));
        matDark = Mat(new Color(0.15f, 0.15f, 0.16f));
        matPaper = Mat(new Color(0.90f, 0.87f, 0.78f));
        matWindow = Mat(new Color(0.70f, 0.78f, 0.84f));
        matMatDark = Mat(new Color(0.22f, 0.22f, 0.22f));
        matSignRed = Mat(new Color(0.60f, 0.14f, 0.13f));    // retro qirmizi

        // Emissive lampa materiali
        matFixture = Mat(Color.white);
        matFixture.EnableKeyword("_EMISSION");
        matFixture.SetColor("_EmissionColor", new Color(1.4f, 1.38f, 1.30f));

        // Kaset materiallari
        matCassette = Mat(new Color(0.09f, 0.09f, 0.10f));       // qara plastik
        matCassetteLabel = Mat(new Color(0.92f, 0.90f, 0.84f));  // kagiz etiket

        // Hover/flash highlight-lari ucun emission kanalini ac (bazada qara = tesirsiz)
        foreach (var m in new[] { matBoard, matFrame, matShelfBack, matCassette, matCassetteLabel })
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }

        // 3D yazilar ucun material: arxa uzden gorunmur, divar arxasindan kecmir
        var textShader = Shader.Find("VHS/Text3D");
        matText = new Material(textShader != null ? textShader : labelFont.material.shader);
        matText.mainTexture = labelFont.material.mainTexture;

        // Janr header lovheleri — tutqun, real magaza signage rengleri
        var all = new List<Genre>();
        all.AddRange(BackWall); all.AddRange(LeftWall); all.AddRange(RightWall);
        all.AddRange(Island1); all.AddRange(Island2);
        for (int i = 0; i < all.Count; i++)
            genreSignMats[all[i].id] = Mat(Color.HSVToRGB(i / (float)all.Count, 0.55f, 0.45f));
    }

    // Kafel/panel teksturasi: 4x4 kafel, aralarinda tikish, her kafelde yungul ton ferqi
    static Texture2D MakeTileTexture(string name, Color baseCol, Color grout, float variation)
    {
        const int size = 512, tile = 128, groutW = 3;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int tx = x / tile, ty = y / tile;
                bool isGrout = x % tile < groutW || y % tile < groutW;
                if (isGrout) { px[y * size + x] = grout; continue; }
                int hash = (tx * 73856093) ^ (ty * 19349663);
                float shade = 1f + (((hash & 0xFF) / 255f) - 0.5f) * variation;
                px[y * size + x] = new Color(baseCol.r * shade, baseCol.g * shade, baseCol.b * shade);
            }
        tex.SetPixels(px);
        tex.Apply();

        if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
        string path = $"Assets/Textures/{name}.png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Mat(Color c)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        return new Material(shader) { color = c };
    }

    // ---------- Komekci ----------

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Transform LocalBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        return Box(parent, name, localPos, scale, mat).transform;
    }

    // Lovhe: verilen movqede/donmede quti (uzerine TextOn ile yazi vurulur)
    static Transform SignBoard(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        var holder = new GameObject(name).transform;
        holder.SetParent(parent, false);
        holder.SetPositionAndRotation(pos, rot);
        var body = LocalBox(holder, "Body", Vector3.zero, scale, mat);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        return holder;
    }

    static void TextOn(Transform sign, string text, Vector3 localPos, Quaternion localRot, float size)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(sign, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = labelFont;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = Color.white;
        go.GetComponent<MeshRenderer>().sharedMaterial = matText;
    }

    static void Label(Transform parent, string text, Vector3 pos, Quaternion rot, float size, Color color)
    {
        var go = new GameObject($"Label_{text}");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, rot);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = labelFont;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = matText;
    }

    // ---------- Kasetler: movies.csv -> yere sepelenmis 1045 kaset ----------

    static void BuildCassettes(Transform root)
    {
        string csvPath = "Assets/StreamingAssets/movies.csv";
        if (!System.IO.File.Exists(csvPath))
        {
            Debug.LogError($"movies.csv tapilmadi: {csvPath}");
            return;
        }

        var container = new GameObject("Cassettes").transform;
        container.SetParent(root, false);

        Physics.SyncTransforms();   // collider-ler yerlesdirme yoxlamasi ucun hazir olsun
        var rng = new System.Random(20260705);
        var placed = new List<Vector3>();

        var lines = System.IO.File.ReadAllLines(csvPath);
        for (int i = 1; i < lines.Length; i++)   // 0 = header
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var f = ParseCsvLine(lines[i]);
            if (f.Length < 3) continue;

            cassetteCount++;
            var pos = FindFloorSpot(rng, placed);
            placed.Add(pos);
            float yaw = (float)(rng.NextDouble() * 360.0);

            var c = CreateCassette(container, f[0], f[1], f[2]);
            c.transform.SetPositionAndRotation(new Vector3(pos.x, 0.022f, pos.z), Quaternion.Euler(90f, yaw, 0f));
        }

        Debug.Log($"{cassetteCount} kaset sepelendi.");
    }

    // Bosh doseme yeri tapir: ref/kassa/divarla (physics) ve evvelki kasetlerle (mesafe) toqqusmasin
    static Vector3 FindFloorSpot(System.Random rng, List<Vector3> placed)
    {
        Vector3 pos = Vector3.zero;
        for (int t = 0; t < 60; t++)
        {
            float x = Mathf.Lerp(-17f, 17f, (float)rng.NextDouble());
            float z = Mathf.Lerp(-13f, 13.5f, (float)rng.NextDouble());
            pos = new Vector3(x, 0.13f, z);
            if (Physics.CheckSphere(pos, 0.12f)) continue;

            bool clear = true;
            for (int j = placed.Count - 1; j >= 0; j--)
            {
                float dx = placed[j].x - x, dz = placed[j].z - z;
                if (dx * dx + dz * dz < 0.08f) { clear = false; break; }   // ~0.28m minimum ara
            }
            if (clear) return pos;
        }
        return pos;
    }

    // Realistik VHS kaseti: bosh root (duz olcude collider) + qara govde +
    // kagiz etiket + janr rengli zolaq + uzerinde filmin adi.
    // Root MIQYASSIZDIR ki, uzerindeki yazi deformasiya olmasin.
    static Cassette CreateCassette(Transform container, string movieName, string genre, string shelfId)
    {
        const float W = 0.14f, H = 0.25f, D = 0.033f;   // real VHS-den bir az boyuk

        var root = new GameObject($"Cassette_{cassetteCount:0000}");
        root.transform.SetParent(container, false);
        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(W, H, D);

        var shell = LocalBox(root.transform, "Shell", Vector3.zero, new Vector3(W, H, D), matCassette);
        Object.DestroyImmediate(shell.GetComponent<Collider>());

        var label = LocalBox(root.transform, "Label", new Vector3(0, -0.01f, -D / 2f - 0.002f), new Vector3(0.115f, 0.16f, 0.004f), matCassetteLabel);
        Object.DestroyImmediate(label.GetComponent<Collider>());

        // Janr rengli zolaq (etiketin ustunde) — signage rengi ile eynidir
        var stripe = LocalBox(root.transform, "Stripe", new Vector3(0, 0.095f, -D / 2f - 0.002f), new Vector3(0.115f, 0.035f, 0.004f), genreSignMats[shelfId]);
        Object.DestroyImmediate(stripe.GetComponent<Collider>());

        // Filmin adi (uzun adlar 2 setire bolunur)
        string[] lines = SplitName(movieName);
        int maxLen = 0;
        foreach (var l in lines) maxLen = Mathf.Max(maxLen, l.Length);
        float charSize = Mathf.Min(0.004f, 0.0365f / maxLen);

        var tgo = new GameObject("Name");
        tgo.transform.SetParent(root.transform, false);
        tgo.transform.localPosition = new Vector3(0, -0.01f, -D / 2f - 0.0055f);
        var tm = tgo.AddComponent<TextMesh>();
        tm.text = string.Join("\n", lines);
        tm.font = labelFont;
        tm.fontSize = 48;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(0.12f, 0.10f, 0.08f);
        tgo.GetComponent<MeshRenderer>().sharedMaterial = matText;

        var c = root.AddComponent<Cassette>();
        c.movieName = movieName;
        c.genre = genre;
        c.shelfId = shelfId;
        return c;
    }

    // Uzun adi ortaya en yaxin boshluqdan iki setire bolur
    static string[] SplitName(string name)
    {
        if (name.Length <= 13) return new[] { name };
        int mid = name.Length / 2, best = -1;
        for (int i = 0; i < name.Length; i++)
            if (name[i] == ' ' && (best < 0 || Mathf.Abs(i - mid) < Mathf.Abs(best - mid)))
                best = i;
        if (best < 0) return new[] { name };
        return new[] { name.Substring(0, best), name.Substring(best + 1) };
    }

    static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var sb = new System.Text.StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < line.Length; i++)
        {
            char ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else inQuotes = !inQuotes;
            }
            else if (ch == ',' && !inQuotes) { fields.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        fields.Add(sb.ToString());
        return fields.ToArray();
    }
}
