using UnityEngine;
using UnityEngine.UI;

// GDD 'Skill Tree' sheet-i: Tab ile acilir, XP xerclenerek skill alinir.
// Kilidli skill 'Terlebi' sutunundaki skill alinmayibsa alina bilmez.
public class SkillTreeUI : MonoBehaviour
{
    Canvas canvas;
    bool open;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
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
        Rebuild();
    }

    void Close()
    {
        open = false;
        GameState.uiOpen = false;
        if (canvas != null) Destroy(canvas.gameObject);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Panel her acilishda/alishda yeniden qurulur (status/balans yenilensin)
    void Rebuild()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        canvas = UIFactory.MakeCanvas("SkillTreeCanvas", 50);
        UIFactory.MakePanel(canvas.transform, new Color(0.04f, 0.04f, 0.06f, 0.93f));

        UIFactory.MakeText(canvas.transform, "SKILL TREE", 52, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(800, 70), new Color(1f, 0.9f, 0.6f));
        UIFactory.MakeText(canvas.transform, $"XP: {GameState.xpBalance}", 34, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0, -115), new Vector2(400, 44), new Color(0.4f, 1f, 0.5f));
        UIFactory.MakeText(canvas.transform, "[Tab] close", 22, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(400, 30), new Color(1f, 1f, 1f, 0.5f));

        for (int i = 0; i < Skills.All.Length; i++)
            BuildRow(Skills.All[i], i);
    }

    void BuildRow(SkillDef def, int index)
    {
        float y = -170f - index * 78f;
        var row = UIFactory.MakePanel(canvas.transform, new Color(1f, 1f, 1f, 0.06f));
        var rt = row.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0, y);
        rt.sizeDelta = new Vector2(1000, 70);

        bool owned = GameState.Has(def.id);
        bool reqsMet = Skills.ReqsMet(def);

        string nameLine = $"{def.name}   —   {def.cost} XP";
        if (def.active) nameLine += $"   (uses: {GameState.Uses(def.id)})";
        UIFactory.MakeText(row.transform, nameLine, 26, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(18, -8), new Vector2(700, 30),
            owned ? new Color(0.5f, 1f, 0.6f) : Color.white);

        string sub = def.desc;
        if (!reqsMet)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var r in def.reqs) names.Add(Skills.Get(r).name);
            sub = $"Requires: {string.Join(" + ", names)}";
        }
        UIFactory.MakeText(row.transform, sub, 20, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(18, -38), new Vector2(700, 26),
            reqsMet ? new Color(1f, 1f, 1f, 0.65f) : new Color(1f, 0.6f, 0.5f, 0.9f));

        // Sag terefde status / al duymesi
        if (!def.active && owned)
        {
            UIFactory.MakeText(row.transform, "OWNED", 24, TextAnchor.MiddleRight,
                new Vector2(1f, 0.5f), new Vector2(-24, 0), new Vector2(200, 30), new Color(0.5f, 1f, 0.6f));
            return;
        }

        bool canBuy = Skills.CanBuy(def);
        string btnLabel = def.active && owned ? "+1 USE" : "BUY";
        var btn = UIFactory.MakeButton(row.transform, btnLabel,
            new Vector2(1f, 0.5f), new Vector2(-20, 0), new Vector2(130, 46),
            () => TryBuy(def),
            canBuy ? new Color(0.15f, 0.45f, 0.2f) : new Color(0.25f, 0.25f, 0.28f));
        btn.interactable = canBuy;
    }

    void TryBuy(SkillDef def)
    {
        if (!Skills.CanBuy(def)) return;
        Skills.Buy(def);

        // Auto-save: skill alinanda da yadda saxlanilir (GDD Saving System)
        var player = FindFirstObjectByType<PlayerInteraction>();
        if (player != null) SaveSystem.Save(player.transform);
        var hud = FindFirstObjectByType<HUDController>();
        if (hud != null) hud.ShowSaving();

        Rebuild();
    }
}
