using System.Text;
using UnityEngine;

// [H] ile acilan XP LOG paneli:
// yuxarida yekun bolgu (nece kaset x5, hansi refler x500, hansi janrlar x1000)
// + yoxlama setri (bolgu cemi xpTotal-a uygundurmu), asagida son hadiseler.
public class XPLogUI : MonoBehaviour
{
    Canvas canvas;
    bool open;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H))
        {
            if (open) Close();
            else if (!GameState.uiOpen) Open();
        }
        if (open && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    void Open()
    {
        open = true;
        GameState.uiOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Build();
    }

    void Close()
    {
        open = false;
        GameState.uiOpen = false;
        if (canvas != null) Destroy(canvas.gameObject);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Build()
    {
        canvas = UIFactory.MakeCanvas("XPLogCanvas", 60);
        UIFactory.MakePanel(canvas.transform, new Color(0.04f, 0.04f, 0.06f, 0.93f));

        UIFactory.MakeText(canvas.transform, "XP LOG", 48, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(600, 60), new Color(1f, 0.9f, 0.6f));
        UIFactory.MakeText(canvas.transform, "[H] close", 22, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(400, 30), new Color(1f, 1f, 1f, 0.5f));

        // ---- Yekun bolgu (save-den berpa olunan kohne sessiyalar ucun de ishleyir) ----
        int awardedCassettes = 0;
        foreach (var c in FindObjectsByType<Cassette>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.xpAwarded) awardedCassettes++;

        int shelves = GameState.awardedShelves.Count;
        int genres = GameState.awardedGenres.Count;
        int calc = awardedCassettes * 5 + shelves * 500 + genres * 1000 + (GameState.storeAwarded ? 5000 : 0);

        var sb = new StringBuilder();
        sb.AppendLine($"Correct cassettes:   {awardedCassettes} x 5 = {awardedCassettes * 5} XP");
        sb.AppendLine($"Filled shelves:      {shelves} x 500 = {shelves * 500} XP" +
                      (shelves > 0 ? $"   ({string.Join(", ", GameState.awardedShelves)})" : ""));
        sb.AppendLine($"Completed genres:    {genres} x 1000 = {genres * 1000} XP" +
                      (genres > 0 ? $"   ({string.Join(", ", GameState.awardedGenres)})" : ""));
        sb.AppendLine($"Store bonus:         {(GameState.storeAwarded ? "5000 XP" : "—")}");
        sb.AppendLine($"─────────────────────────────");
        sb.AppendLine($"Earned total:  {GameState.xpTotal} XP     Spent: {GameState.xpTotal - GameState.xpBalance}     Balance: {GameState.xpBalance}");
        sb.AppendLine(calc == GameState.xpTotal
            ? "LEDGER CHECK: OK — breakdown matches total"
            : $"LEDGER CHECK: MISMATCH! breakdown = {calc}, total = {GameState.xpTotal}");

        UIFactory.MakeText(canvas.transform, sb.ToString(), 24, TextAnchor.UpperLeft,
            new Vector2(0.5f, 1f), new Vector2(-430, -110), new Vector2(900, 240),
            calc == GameState.xpTotal ? new Color(0.75f, 1f, 0.8f) : new Color(1f, 0.5f, 0.4f));

        // ---- Son hadiseler ----
        UIFactory.MakeText(canvas.transform, "Recent events:", 24, TextAnchor.UpperLeft,
            new Vector2(0.5f, 1f), new Vector2(-430, -350), new Vector2(600, 32), new Color(1f, 0.9f, 0.6f));

        var log = new StringBuilder();
        int shown = Mathf.Min(GameState.xpLog.Count, 18);
        for (int i = 0; i < shown; i++) log.AppendLine(GameState.xpLog[i]);
        if (GameState.xpLog.Count == 0)
            log.AppendLine("(no events this session — breakdown above covers earlier sessions)");

        UIFactory.MakeText(canvas.transform, log.ToString(), 21, TextAnchor.UpperLeft,
            new Vector2(0.5f, 1f), new Vector2(-430, -385), new Vector2(900, 560),
            new Color(1f, 1f, 1f, 0.85f));
    }
}
