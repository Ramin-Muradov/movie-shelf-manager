using UnityEngine;

// GDD 'Saving System' sheet-i: Main Menu — Continue / New Game.
// New Game kohne save-in uzerine yazmazdan evvel tesdiq sorushur.
public class MainMenuUI : MonoBehaviour
{
    Canvas canvas;

    void Awake()
    {
        GameState.uiOpen = true;   // FirstPersonController kursoru kilidlemesin
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BuildMenu(false);
    }

    void BuildMenu(bool confirmOverwrite)
    {
        if (canvas != null) Destroy(canvas.gameObject);
        canvas = UIFactory.MakeCanvas("MainMenuCanvas", 100);
        UIFactory.MakePanel(canvas.transform, new Color(0.03f, 0.03f, 0.05f, 0.97f));

        UIFactory.MakeText(canvas.transform, "VHS VIDEO STORE", 84, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 210), new Vector2(1400, 100), new Color(1f, 0.35f, 0.3f));
        UIFactory.MakeText(canvas.transform, "Movie Shelf Manager", 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(800, 40), new Color(1f, 1f, 1f, 0.6f));

        if (confirmOverwrite)
        {
            UIFactory.MakeText(canvas.transform, "Starting a new game will OVERWRITE your save.\nAre you sure?",
                30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 20),
                new Vector2(1000, 90), new Color(1f, 0.8f, 0.4f));
            UIFactory.MakeButton(canvas.transform, "Yes, start new",
                new Vector2(0.5f, 0.5f), new Vector2(-130, -80), new Vector2(230, 56),
                StartNewGame, new Color(0.5f, 0.15f, 0.12f));
            UIFactory.MakeButton(canvas.transform, "Cancel",
                new Vector2(0.5f, 0.5f), new Vector2(130, -80), new Vector2(230, 56),
                () => BuildMenu(false), new Color(0.2f, 0.2f, 0.24f));
            return;
        }

        float y = 20;
        if (SaveSystem.Exists())
        {
            UIFactory.MakeButton(canvas.transform, "Continue",
                new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(300, 60),
                ContinueGame, new Color(0.15f, 0.4f, 0.2f));
            y -= 80;
        }
        UIFactory.MakeButton(canvas.transform, "New Game",
            new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(300, 60),
            () => { if (SaveSystem.Exists()) BuildMenu(true); else StartNewGame(); },
            new Color(0.2f, 0.3f, 0.5f));
        y -= 80;
        UIFactory.MakeButton(canvas.transform, "Quit",
            new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(300, 60),
            Application.Quit, new Color(0.25f, 0.25f, 0.28f));
    }

    void ContinueGame()
    {
        var player = FindFirstObjectByType<PlayerInteraction>();
        SaveSystem.Load(player);
        CloseMenu();
    }

    void StartNewGame()
    {
        SaveSystem.Delete();
        // Sehne onsuz da teze veziyyetdedir (butun kasetler yerde, XP 0)
        CloseMenu();
    }

    void CloseMenu()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        GameState.uiOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
