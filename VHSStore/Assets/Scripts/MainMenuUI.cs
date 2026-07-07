using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

// Main Menu: Continue/New Game (solo), Host Co-op (join kodu ile), Join Co-op.
// GDD Game Modes: 1 nefer = Single Player; 2-8 nefer = co-op (shared world).
public class MainMenuUI : MonoBehaviour
{
    Canvas canvas;
    Text status;
    string hostedCode = "";

    void Awake()
    {
        GameState.uiOpen = true;   // FirstPersonController kursoru kilidlemesin
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BuildMenu(Screen.Main);
    }

    enum Screen { Main, ConfirmOverwrite, Join }

    void BuildMenu(Screen screen)
    {
        if (canvas != null) Destroy(canvas.gameObject);
        canvas = UIFactory.MakeCanvas("MainMenuCanvas", 100);
        UIFactory.MakePanel(canvas.transform, new Color(0.03f, 0.03f, 0.05f, 0.97f));

        UIFactory.MakeText(canvas.transform, "VHS VIDEO STORE", 84, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1400, 100), new Color(1f, 0.35f, 0.3f));
        UIFactory.MakeText(canvas.transform, "Movie Shelf Manager", 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(800, 40), new Color(1f, 1f, 1f, 0.6f));
        status = UIFactory.MakeText(canvas.transform, "", 26, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, -290), new Vector2(1200, 40), new Color(1f, 0.8f, 0.4f));

        switch (screen)
        {
            case Screen.ConfirmOverwrite: BuildConfirm(); break;
            case Screen.Join: BuildJoin(); break;
            default: BuildMain(); break;
        }
    }

    void BuildMain()
    {
        float y = 60;
        if (SaveSystem.Exists())
        {
            UIFactory.MakeButton(canvas.transform, "Continue (Solo)",
                new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(320, 58),
                () => StartCoroutine(HostFlow(relay: false, loadSave: true)), new Color(0.15f, 0.4f, 0.2f));
            y -= 74;
        }
        UIFactory.MakeButton(canvas.transform, "New Game (Solo)",
            new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(320, 58),
            () => { if (SaveSystem.Exists()) BuildMenu(Screen.ConfirmOverwrite); else StartCoroutine(HostFlow(false, false)); },
            new Color(0.2f, 0.3f, 0.5f));
        y -= 74;
        UIFactory.MakeButton(canvas.transform, "Host Co-op",
            new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(320, 58),
            () => StartCoroutine(HostFlow(relay: true, loadSave: SaveSystem.Exists())), new Color(0.45f, 0.3f, 0.12f));
        y -= 74;
        UIFactory.MakeButton(canvas.transform, "Join Co-op",
            new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(320, 58),
            () => BuildMenu(Screen.Join), new Color(0.35f, 0.2f, 0.4f));
        y -= 74;
        UIFactory.MakeButton(canvas.transform, "Quit",
            new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(320, 58),
            Application.Quit, new Color(0.25f, 0.25f, 0.28f));
    }

    void BuildConfirm()
    {
        UIFactory.MakeText(canvas.transform, "Starting a new game will OVERWRITE your save.\nAre you sure?",
            30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 40),
            new Vector2(1000, 90), new Color(1f, 0.8f, 0.4f));
        UIFactory.MakeButton(canvas.transform, "Yes, start new",
            new Vector2(0.5f, 0.5f), new Vector2(-130, -60), new Vector2(230, 56),
            () => { SaveSystem.Delete(); StartCoroutine(HostFlow(false, false)); }, new Color(0.5f, 0.15f, 0.12f));
        UIFactory.MakeButton(canvas.transform, "Cancel",
            new Vector2(0.5f, 0.5f), new Vector2(130, -60), new Vector2(230, 56),
            () => BuildMenu(Screen.Main), new Color(0.2f, 0.2f, 0.24f));
    }

    InputField joinInput;

    void BuildJoin()
    {
        UIFactory.MakeText(canvas.transform, "Enter the 6-letter join code from the host:",
            28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 70),
            new Vector2(900, 40), Color.white);
        joinInput = UIFactory.MakeInput(canvas.transform, "e.g.  KX7R2P",
            new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(340, 60));
        UIFactory.MakeButton(canvas.transform, "Join",
            new Vector2(0.5f, 0.5f), new Vector2(-90, -70), new Vector2(160, 56),
            () => StartCoroutine(JoinFlow(joinInput.text)), new Color(0.15f, 0.4f, 0.2f));
        UIFactory.MakeButton(canvas.transform, "Back",
            new Vector2(0.5f, 0.5f), new Vector2(90, -70), new Vector2(160, 56),
            () => BuildMenu(Screen.Main), new Color(0.25f, 0.25f, 0.28f));
    }

    // ---------- Bashlatma axinlari ----------

    NetworkBootstrap Boot()
    {
        var boot = FindFirstObjectByType<NetworkBootstrap>();
        if (boot == null) boot = gameObject.AddComponent<NetworkBootstrap>();
        return boot;
    }

    IEnumerator HostFlow(bool relay, bool loadSave)
    {
        if (NetworkManager.Singleton == null)
        {
            status.text = "Setup missing: run 'VHS Store > Setup Co-op (Network)' in the editor first.";
            yield break;
        }
        var boot = Boot();
        if (relay)
        {
            status.text = "Starting host (Unity Relay)...";
            var task = boot.HostRelay();
            yield return new WaitUntil(() => task.IsCompleted);
            if (task.Exception != null)
            {
                status.text = "Host failed: " + Trim(task.Exception);
                yield break;
            }
            hostedCode = task.Result;
        }
        else
        {
            boot.StartSolo();
        }

        // Lokal oyuncunun spawn olmasini gozle
        float t = 0;
        while (PlayerInteraction.Local == null && t < 10f) { t += Time.deltaTime; yield return null; }
        if (PlayerInteraction.Local == null) { status.text = "Player spawn failed."; yield break; }

        if (loadSave && SaveSystem.Exists())
            SaveSystem.Load(PlayerInteraction.Local);

        var hud = FindFirstObjectByType<HUDController>();
        if (hud != null && hostedCode != "") hud.SetCoopCode(hostedCode);
        CloseMenu();
    }

    IEnumerator JoinFlow(string code)
    {
        if (NetworkManager.Singleton == null)
        {
            status.text = "Setup missing: run 'VHS Store > Setup Co-op (Network)' in the editor first.";
            yield break;
        }
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length < 6)
        {
            status.text = "Enter a valid join code.";
            yield break;
        }
        var boot = Boot();
        status.text = "Joining...";
        var task = boot.JoinRelay(code);
        yield return new WaitUntil(() => task.IsCompleted);
        if (task.Exception != null)
        {
            status.text = "Join failed: " + Trim(task.Exception);
            yield break;
        }

        float t = 0;
        while (!NetworkManager.Singleton.IsConnectedClient && t < 15f) { t += Time.deltaTime; yield return null; }
        if (!NetworkManager.Singleton.IsConnectedClient)
        {
            NetworkManager.Singleton.Shutdown();
            status.text = "Could not connect (timeout). Check the code.";
            yield break;
        }

        while (PlayerInteraction.Local == null && t < 25f) { t += Time.deltaTime; yield return null; }
        CloseMenu();
    }

    static string Trim(System.Exception e)
    {
        var msg = e.InnerException != null ? e.InnerException.Message : e.Message;
        return msg.Length > 90 ? msg.Substring(0, 90) : msg;
    }

    void CloseMenu()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        GameState.uiOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
