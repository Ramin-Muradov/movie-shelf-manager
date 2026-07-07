using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Co-op qurulumu (bir defe ishe salinir):
//  - NetworkPlayer prefabini yaradir (kamera + idareetme + sinxron + gorunen govde)
//  - Sehneye NetworkManager + GameManagers (HUD, bootstrap) qoyur
//  - Kohne tek-oyunchulu scene Player-ini silir
public static class NetworkSetup
{
    [MenuItem("VHS Store/Setup Co-op (Network)")]
    public static void Setup()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        var prefab = BuildPlayerPrefab();

        // Kohne scene Player / Main Camera silinir (artiq prefab spawn olunur)
        var oldPlayer = GameObject.Find("Player");
        if (oldPlayer != null) Object.DestroyImmediate(oldPlayer);
        var oldCam = GameObject.Find("Main Camera");
        if (oldCam != null) Object.DestroyImmediate(oldCam);

        // HUD ve bootstrap ucun scene obyekti
        var managers = GameObject.Find("GameManagers");
        if (managers == null) managers = new GameObject("GameManagers");
        if (managers.GetComponent<HUDController>() == null) managers.AddComponent<HUDController>();
        if (managers.GetComponent<NetworkBootstrap>() == null) managers.AddComponent<NetworkBootstrap>();

        // NetworkManager + transport
        var nmGo = GameObject.Find("NetworkManager");
        if (nmGo != null) Object.DestroyImmediate(nmGo);
        nmGo = new GameObject("NetworkManager");
        var nm = nmGo.AddComponent<NetworkManager>();
        nmGo.AddComponent<UnityTransport>();
        nm.NetworkConfig = new NetworkConfig
        {
            PlayerPrefab = prefab,
            NetworkTransport = nmGo.GetComponent<UnityTransport>()
        };

        // Kaset sinxronu ucun scene network obyekti
        var syncGo = GameObject.Find("GameSync");
        if (syncGo != null) Object.DestroyImmediate(syncGo);
        syncGo = new GameObject("GameSync");
        syncGo.AddComponent<NetworkObject>();
        syncGo.AddComponent<GameSync>();

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("VHS Store Co-op",
            "Network qurulumu hazirdir!\n\n" +
            "- NetworkPlayer prefabi yaradildi\n" +
            "- NetworkManager sehneye elave olundu\n" +
            "- GameSync (kaset sinxronu) sehneye elave olundu\n\n" +
            "Play basanda menyuda Host Co-op / Join Co-op gorunecek.", "OK");
    }

    static GameObject BuildPlayerPrefab()
    {
        var root = new GameObject("NetworkPlayer");
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);

        // Owner olmayan kopyalarda sondurulur (PlayerNetwork idare edir)
        var fpc = root.AddComponent<FirstPersonController>();
        fpc.enabled = false;
        var pi = root.AddComponent<PlayerInteraction>();
        pi.enabled = false;

        root.AddComponent<NetworkObject>();
        root.AddComponent<ClientNetworkTransform>();
        root.AddComponent<PlayerNetwork>();

        // Kamera (yalniz owner-de aktivlesir)
        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(root.transform, false);
        camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
        camGo.tag = "MainCamera";
        camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        camGo.SetActive(false);

        // Bashqalarina gorunen govde
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0, 0.9f, 0);
        body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        var mat = new Material(Shader.Find("Standard")) { color = new Color(0.25f, 0.4f, 0.65f) };
        AssetDatabase.CreateAsset(mat, "Assets/Prefabs/PlayerBody.mat");
        body.GetComponent<Renderer>().sharedMaterial = mat;

        // Bash ustunde ad etiketi
        var tagGo = new GameObject("NameTag");
        tagGo.transform.SetParent(root.transform, false);
        tagGo.transform.localPosition = new Vector3(0, 2.15f, 0);
        var tm = tagGo.AddComponent<TextMesh>();
        tm.text = "P?";
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.fontSize = 64;
        tm.characterSize = 0.08f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = Color.white;
        tagGo.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/NetworkPlayer.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }
}
