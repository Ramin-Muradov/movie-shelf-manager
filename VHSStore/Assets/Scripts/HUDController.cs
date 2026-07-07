using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// GDD 'UI & Controls' sheet-ine uygun HUD:
// merkez prompt, asagi-orta film adi, sag-asagi carry, sol-yuxari progress + XP,
// '+N XP' popup, sag-yuxari 'saving...' gostericisi.
public class HUDController : MonoBehaviour
{
    Text prompt, title, carry, topLeft, inspect, complete, xpPopup, saving, skillHint, coopCode;
    Font font;
    Coroutine popupCo, savingCo;

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // uGUI duymeleri ucun EventSystem
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject("HUD");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        MakeText(canvas.transform, "Crosshair", "·", 36, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
        prompt = MakeText(canvas.transform, "Prompt", "", 26, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(900, 40));
        title = MakeText(canvas.transform, "MovieTitle", "", 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(1200, 44));
        title.color = new Color(1f, 0.95f, 0.75f);
        carry = MakeText(canvas.transform, "Carry", "", 28, TextAnchor.MiddleRight,
            new Vector2(1f, 0f), new Vector2(-30, 34), new Vector2(400, 40));
        skillHint = MakeText(canvas.transform, "SkillHint", "", 22, TextAnchor.MiddleRight,
            new Vector2(1f, 0f), new Vector2(-30, 72), new Vector2(600, 34));
        skillHint.color = new Color(0.75f, 0.9f, 1f);
        topLeft = MakeText(canvas.transform, "Progress", "", 24, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(24, -18), new Vector2(600, 120));
        xpPopup = MakeText(canvas.transform, "XPPopup", "", 30, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(200, -60), new Vector2(300, 40));
        xpPopup.color = new Color(0.4f, 1f, 0.5f, 0f);
        saving = MakeText(canvas.transform, "Saving", "", 22, TextAnchor.UpperRight,
            new Vector2(1f, 1f), new Vector2(-24, -18), new Vector2(300, 34));
        saving.color = new Color(1f, 1f, 1f, 0.7f);
        coopCode = MakeText(canvas.transform, "CoopCode", "", 26, TextAnchor.UpperRight,
            new Vector2(1f, 1f), new Vector2(-24, -50), new Vector2(500, 36));
        coopCode.color = new Color(0.5f, 0.9f, 1f);
        inspect = MakeText(canvas.transform, "Inspect", "", 46, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(1400, 140));
        inspect.color = new Color(1f, 0.95f, 0.75f);
        complete = MakeText(canvas.transform, "Complete", "", 64, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 240), new Vector2(1600, 90));
        complete.color = new Color(0.35f, 1f, 0.45f);

        // M2 menyulari (runtime elave olunur — sehneni yeniden qurmaq lazim deyil)
        gameObject.AddComponent<SkillTreeUI>();
        gameObject.AddComponent<XPLogUI>();
        gameObject.AddComponent<MainMenuUI>();
    }

    void Start()
    {
        var all = Object.FindObjectsByType<Cassette>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int shelves = Object.FindObjectsByType<Shelf>(FindObjectsSortMode.None).Length;
        GameState.InitRun(all, shelves);
    }

    void Update()
    {
        topLeft.text = $"Shelves: {GameState.shelfCount}\n" +
                       $"Placed: {GameState.correctCount} / {GameState.totalCassettes}\n" +
                       $"XP: {GameState.xpBalance}";
        // Tamamlanma serti: butun kasetler oz dogru refindedir
        complete.text = GameState.totalCassettes > 0 && GameState.correctCount >= GameState.totalCassettes
            ? "STORE COMPLETE!"
            : "";
    }

    public void SetPrompt(string s) => prompt.text = s;
    public void SetTitle(string s) => title.text = s;
    public void SetCarry(int c, int max) => carry.text = $"Cassettes: {c} / {max}";
    public void SetInspect(string s) => inspect.text = s ?? "";
    public void SetSkillHint(string s) => skillHint.text = s ?? "";
    public void SetCoopCode(string code) => coopCode.text = string.IsNullOrEmpty(code) ? "" : $"CO-OP CODE: {code}";

    // '+N XP' popup — yuxari suzulub yox olur
    public void ShowXPPopup(int amount)
    {
        if (popupCo != null) StopCoroutine(popupCo);
        popupCo = StartCoroutine(XPPopupAnim(amount));
    }

    IEnumerator XPPopupAnim(int amount)
    {
        xpPopup.text = $"+{amount} XP";
        var rt = xpPopup.rectTransform;
        float t = 0f;
        const float dur = 1.1f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = t / dur;
            rt.anchoredPosition = new Vector2(200, -95 + k * 45f);
            var c = xpPopup.color; c.a = 1f - k * k;
            xpPopup.color = c;
            yield return null;
        }
        xpPopup.text = "";
    }

    // Auto-save gostericisi
    public void ShowSaving()
    {
        if (savingCo != null) StopCoroutine(savingCo);
        savingCo = StartCoroutine(SavingAnim());
    }

    IEnumerator SavingAnim()
    {
        saving.text = "saving...";
        yield return new WaitForSeconds(0.8f);
        saving.text = "";
    }

    Text MakeText(Transform parent, string name, string txt, int size, TextAnchor align,
                  Vector2 anchor, Vector2 pos, Vector2 dim)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.text = txt;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = dim;
        var sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.85f);
        sh.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }
}
