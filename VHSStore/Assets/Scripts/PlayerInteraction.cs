using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gameplay + M2 sistemleri:
//  - Ag stroke, slot kolgesi, yashil/qirmizi kaset flash-lari
//  - XP: duzgun kaset +5, tam duzgun ref +500, janr +1000, magaza +5000
//  - Skill effektleri: kapasite, reach, Genre Sense [G], Shelf Radar [R],
//    Eagle Eye, Quick Hands, Tidy Master
//  - Auto-save: her yerlesdirme/goturme/skill almadan sonra
public class PlayerInteraction : MonoBehaviour
{
    static readonly int ColorID = Shader.PropertyToID("_Color");
    static readonly Color FlashGreen = new(0.15f, 0.95f, 0.25f);
    static readonly Color FlashRed = new(0.95f, 0.10f, 0.08f);
    static readonly Color SenseYellow = new(1f, 0.85f, 0.15f);
    static readonly Color RadarGreen = new(0.25f, 1f, 0.45f);
    static readonly Color HoverWhite = Color.white;

    readonly List<Cassette> held = new();
    int heldIndex;
    Camera cam;
    HUDController hud;
    Transform cassetteContainer;
    MaterialPropertyBlock mpb;
    PhysicsMaterial throwPhysMat;
    Shelf hoveredShelf;
    Transform outlineBox;
    Transform ghostBox;
    float targetFov;
    bool inspecting;

    Cassette Current => held.Count > 0 ? held[Mathf.Clamp(heldIndex, 0, held.Count - 1)] : null;

    void Start()
    {
        cam = GetComponentInChildren<Camera>();
        hud = FindFirstObjectByType<HUDController>();
        var container = GameObject.Find("Cassettes");
        cassetteContainer = container != null ? container.transform : null;
        mpb = new MaterialPropertyBlock();
        targetFov = cam.fieldOfView;

        throwPhysMat = new PhysicsMaterial("Throw")
        {
            bounciness = 0.35f,
            bounceCombine = PhysicsMaterialCombine.Maximum,
            dynamicFriction = 0.55f,
            staticFriction = 0.55f
        };

        CreateHelperVisuals();
    }

    void CreateHelperVisuals()
    {
        outlineBox = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        outlineBox.name = "HoverOutline";
        Destroy(outlineBox.GetComponent<Collider>());
        outlineBox.localScale = new Vector3(0.152f, 0.263f, 0.040f);
        var om = new Material(Shader.Find("VHS/Outline")) { color = Color.white };
        outlineBox.GetComponent<Renderer>().sharedMaterial = om;
        outlineBox.gameObject.SetActive(false);

        ghostBox = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        ghostBox.name = "SlotGhost";
        Destroy(ghostBox.GetComponent<Collider>());
        ghostBox.localScale = new Vector3(0.14f, 0.25f, 0.033f);
        var gm = new Material(Shader.Find("VHS/Ghost"));
        gm.color = new Color(1f, 1f, 1f, 0.35f);
        ghostBox.GetComponent<Renderer>().sharedMaterial = gm;
        ghostBox.gameObject.SetActive(false);
    }

    void Update()
    {
        if (GameState.uiOpen)
        {
            hud.SetPrompt("");
            hud.SetTitle("");
            return;
        }

        HandleScroll();
        HandleInspect();
        AnimateHeld();

        outlineBox.gameObject.SetActive(false);
        ghostBox.gameObject.SetActive(false);
        ClearShelfHover();
        hud.SetPrompt("");
        hud.SetTitle("");
        hud.SetCarry(held.Count, GameState.Capacity);
        UpdateSkillHint();

        if (Cursor.lockState != CursorLockMode.Locked) return;

        var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(ray, out var hit, GameState.Reach))
        {
            var cassette = hit.collider.GetComponentInParent<Cassette>();
            var shelf = hit.collider.GetComponentInParent<Shelf>();

            if (cassette != null && !held.Contains(cassette))
                HoverCassette(cassette);
            else if (shelf != null && Current != null)
                HoverShelf(shelf, hit.point);
            else if (shelf != null)
                ShowShelfInfo(shelf);   // el bosh olanda da refin doluluğu gorunur
        }

        if (Input.GetKeyDown(KeyCode.F) && Current != null) Throw(Current);

        // Aktiv skill-ler
        if (Input.GetKeyDown(KeyCode.G) && Current != null && GameState.Uses("genre_sense") > 0)
            UseGenreSense();
        if (Input.GetKeyDown(KeyCode.R) && Current != null && GameState.Uses("shelf_radar") > 0)
            UseShelfRadar();
    }

    void UpdateSkillHint()
    {
        if (Current == null) { hud.SetSkillHint(""); return; }
        var parts = new List<string>();
        if (GameState.Uses("genre_sense") > 0) parts.Add($"[G] Genre Sense ({GameState.Uses("genre_sense")})");
        if (GameState.Uses("shelf_radar") > 0) parts.Add($"[R] Shelf Radar ({GameState.Uses("shelf_radar")})");
        hud.SetSkillHint(string.Join("   ", parts));
    }

    // ---------- Hover ----------

    void HoverCassette(Cassette c)
    {
        outlineBox.SetPositionAndRotation(c.transform.position, c.transform.rotation);
        outlineBox.gameObject.SetActive(true);

        // Eagle Eye: adin yaninda janr da gorunur
        hud.SetTitle(GameState.Has("eagle_eye") ? $"{c.movieName}   [{c.genre}]" : c.movieName);

        if (c.IsOnShelf)
        {
            hud.SetPrompt(held.Count < GameState.Capacity
                ? "Press [Q] to Pick up from Shelf"
                : $"Hands full ({held.Count}/{GameState.Capacity})");
            if (Input.GetKeyDown(KeyCode.Q)) TakeFromShelf(c);
        }
        else
        {
            hud.SetPrompt(held.Count < GameState.Capacity
                ? "Press [E] to Pick up"
                : $"Hands full ({held.Count}/{GameState.Capacity})");
            if (Input.GetKeyDown(KeyCode.E)) PickUp(c);
        }
    }

    void HoverShelf(Shelf shelf, Vector3 hitPoint)
    {
        // Yalniz refin achiq (on) terefinden yerlesdirmek olar
        var openDir = -shelf.transform.forward;
        if (Vector3.Dot(transform.position - shelf.transform.position, openDir) < 0f) return;

        hoveredShelf = shelf;
        foreach (var r in ShelfStructure(shelf)) Tint(r, HoverWhite, 0.18f);

        var slot = FindFreeSlot(shelf, hitPoint);
        if (slot == null)
        {
            hud.SetPrompt("Shelf is full (10/10)");
            return;
        }

        ghostBox.SetPositionAndRotation(slot.transform.position,
            slot.transform.rotation * Quaternion.Euler(0, 90, 0));
        ghostBox.gameObject.SetActive(true);

        hud.SetPrompt($"Press [E] to Place   —   {CountFilled(shelf)}/10");
        if (Input.GetKeyDown(KeyCode.E)) Place(Current, shelf, slot);
    }

    // El bosh olanda refe baxish: janr + doluluq (+ tam duzgun ise ishare)
    void ShowShelfInfo(Shelf shelf)
    {
        var openDir = -shelf.transform.forward;
        if (Vector3.Dot(transform.position - shelf.transform.position, openDir) < 0f) return;

        int filled = CountFilled(shelf);
        string code = shelf.name.Replace("Shelf_", "");
        string status = $"{shelf.genre}  —  Shelf {code}   {filled}/10";
        if (filled == 10) status += ShelfFullCorrect(shelf) ? "   FULL - ALL CORRECT" : "   FULL";
        hud.SetTitle(status);
    }

    static int CountFilled(Shelf shelf)
    {
        int n = 0;
        foreach (var s in shelf.GetComponentsInChildren<ShelfSlot>())
            if (s.occupied) n++;
        return n;
    }

    static ShelfSlot FindFreeSlot(Shelf shelf, Vector3 hitPoint)
    {
        ShelfSlot best = null;
        float bestDist = float.MaxValue;
        foreach (var s in shelf.GetComponentsInChildren<ShelfSlot>())
        {
            if (s.occupied) continue;
            float d = (s.transform.position - hitPoint).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = s; }
        }
        return best;
    }

    // ---------- Goturme / qoyma / atma ----------

    void PickUp(Cassette c)
    {
        if (held.Count >= GameState.Capacity) return;
        AddToHand(c);
    }

    void TakeFromShelf(Cassette c)
    {
        if (held.Count >= GameState.Capacity) return;
        var slot = c.placedIn;
        if (slot != null)
        {
            slot.occupied = false;
            slot.cassette = null;
            if (slot.genre == c.genre)
            {
                GameState.correctCount--;
                GameState.genreCorrect[c.genre]--;
            }
        }
        c.placedIn = null;
        ClearCassetteTint(c);
        AddToHand(c);
        AutoSave();
    }

    void AddToHand(Cassette c)
    {
        var rb = c.GetComponent<Rigidbody>();
        if (rb != null) Destroy(rb);

        held.Add(c);
        heldIndex = held.Count - 1;
        c.Col.enabled = false;
        c.transform.SetParent(cam.transform, true);
        hud.SetCarry(held.Count, GameState.Capacity);
    }

    void Place(Cassette c, Shelf shelf, ShelfSlot slot)
    {
        held.Remove(c);
        PlaceSingle(c, slot);

        // Tidy Master: eldeki eyni janrli kasetlerin hamisi bir defede duzulur
        if (GameState.Has("tidy_master"))
        {
            var sameGenre = held.FindAll(o => o.genre == c.genre);
            foreach (var o in sameGenre)
            {
                var s2 = FindFreeSlot(shelf, slot.transform.position);
                if (s2 == null) break;
                held.Remove(o);
                PlaceSingle(o, s2);
            }
        }

        heldIndex = Mathf.Clamp(heldIndex, 0, Mathf.Max(0, held.Count - 1));
        hud.SetCarry(held.Count, GameState.Capacity);
        AutoSave();
    }

    // Bir kaseti slota oturdur ve XP zencirini yoxlayir
    void PlaceSingle(Cassette c, ShelfSlot slot)
    {
        c.transform.SetParent(slot.transform, false);
        c.transform.localPosition = Vector3.zero;
        c.transform.localRotation = Quaternion.Euler(0, 90, 0);
        c.gameObject.SetActive(true);
        c.Col.enabled = true;
        c.placedIn = slot;
        slot.occupied = true;
        slot.cassette = c;

        bool correct = slot.genre == c.genre;
        if (correct)
        {
            GameState.correctCount++;
            GameState.genreCorrect[c.genre]++;

            // +5: her kaset ucun yalniz BIR defe (goturub-qoyma ferming olmasin)
            if (!c.xpAwarded)
            {
                c.xpAwarded = true;
                Award(5, $"Correct: {c.movieName} -> {slot.genre} [{slot.shelfId}]");
            }

            // +500: refin butun 10 slotu duzgun kasetlerle dolanda
            var shelf = slot.GetComponentInParent<Shelf>();
            if (shelf != null && ShelfFullCorrect(shelf) && GameState.awardedShelves.Add(shelf.name))
                Award(500, $"Shelf filled 10/10: {shelf.name} ({shelf.genre})");

            // +1000: janrin butun kasetleri duzgun yerlesdirilende
            if (GameState.genreCorrect[c.genre] >= GameState.genreTotals[c.genre]
                && GameState.awardedGenres.Add(c.genre))
                Award(1000, $"Genre completed: {c.genre} ({GameState.genreTotals[c.genre]} cassettes)");

            // +5000: butun magaza tamamlananda
            if (GameState.correctCount >= GameState.totalCassettes && !GameState.storeAwarded)
            {
                GameState.storeAwarded = true;
                Award(5000, "STORE COMPLETED!");
            }
        }

        var flash = correct ? FlashGreen : FlashRed;
        StartCoroutine(FlashRenderers(new List<Renderer>(c.GetComponentsInChildren<Renderer>()),
            flash, correct ? 0f : 0.5f));
    }

    static bool ShelfFullCorrect(Shelf shelf)
    {
        foreach (var s in shelf.GetComponentsInChildren<ShelfSlot>())
            if (!s.occupied || s.cassette == null || s.cassette.genre != s.genre)
                return false;
        return true;
    }

    void Award(int amount, string reason)
    {
        GameState.AddXP(amount);
        GameState.LogXP(amount, reason);
        hud.ShowXPPopup(amount);
    }

    void AutoSave()
    {
        SaveSystem.Save(transform);
        hud.ShowSaving();
    }

    void Throw(Cassette c)
    {
        held.Remove(c);
        heldIndex = Mathf.Clamp(heldIndex, 0, Mathf.Max(0, held.Count - 1));

        c.transform.SetParent(cassetteContainer, true);
        c.transform.position = cam.transform.position + cam.transform.forward * 0.45f;
        c.gameObject.SetActive(true);
        c.Col.enabled = true;
        c.Col.sharedMaterial = throwPhysMat;

        var rb = c.gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.3f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity = cam.transform.forward * 3.8f + Vector3.up * 1.6f;
        rb.angularVelocity = new Vector3(
            Random.Range(-9f, 9f), Random.Range(-6f, 6f), Random.Range(-9f, 9f));

        StartCoroutine(SettleThrown(c, rb));
        hud.SetCarry(held.Count, GameState.Capacity);
    }

    IEnumerator SettleThrown(Cassette c, Rigidbody rb)
    {
        float t = 0f;
        yield return new WaitForSeconds(0.6f);
        while (rb != null && !rb.IsSleeping() && t < 4f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        if (rb != null) Destroy(rb);
    }

    // ---------- Aktiv skill-ler ----------

    // [G] Genre Sense: eldeki kasetle EYNI janrda olan yerdeki kasetler sari parildayir
    void UseGenreSense()
    {
        GameState.skillUses["genre_sense"]--;
        var genre = Current.genre;
        var targets = new List<Cassette>();
        foreach (var c in FindObjectsByType<Cassette>(FindObjectsSortMode.None))
            if (c.genre == genre && !c.IsOnShelf && !held.Contains(c))
                targets.Add(c);
        StartCoroutine(PulseCassettes(targets, SenseYellow, 12f));
        AutoSave();
    }

    // [R] Shelf Radar: eldeki kasetin janrina uygun EN YAXIN bosh slotlu ref isiqlanir
    void UseShelfRadar()
    {
        GameState.skillUses["shelf_radar"]--;
        var genre = Current.genre;
        Shelf best = null;
        float bestDist = float.MaxValue;
        foreach (var s in FindObjectsByType<Shelf>(FindObjectsSortMode.None))
        {
            if (s.genre != genre) continue;
            if (FindFreeSlot(s, s.transform.position) == null) continue;
            float d = (s.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = s; }
        }
        if (best != null) StartCoroutine(PulseShelf(best, RadarGreen, 8f));
        AutoSave();
    }

    IEnumerator PulseCassettes(List<Cassette> targets, Color col, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float w = 0.45f + 0.3f * Mathf.Sin(t * 7f);
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                var c = targets[i];
                if (c == null || c.IsOnShelf || held.Contains(c))
                {
                    if (c != null) ClearCassetteTint(c);
                    targets.RemoveAt(i);
                    continue;
                }
                foreach (var r in c.GetComponentsInChildren<Renderer>()) Tint(r, col, w);
            }
            yield return null;
        }
        foreach (var c in targets) if (c != null) ClearCassetteTint(c);
    }

    IEnumerator PulseShelf(Shelf shelf, Color col, float duration)
    {
        var renderers = new List<Renderer>(ShelfStructure(shelf));
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float w = 0.35f + 0.25f * Mathf.Sin(t * 6f);
            foreach (var r in renderers) if (r != null) Tint(r, col, w);
            yield return null;
        }
        foreach (var r in renderers) if (r != null) ClearTint(r);
    }

    // ---------- Elde gorunush, cycle, zoom, inspect ----------

    void AnimateHeld()
    {
        var pileBottom = new Vector3(0.24f, -0.26f, 0.50f);
        var stackUp = Quaternion.Euler(70f, 0f, 0f) * Vector3.back;
        float smooth = 1f - Mathf.Exp(-GameState.AnimSpeed * Time.deltaTime);

        for (int k = 0; k < held.Count; k++)
        {
            var c = held[(heldIndex + k) % held.Count];
            c.gameObject.SetActive(true);

            Vector3 targetPos;
            Quaternion targetRot;
            if (k == 0 && inspecting)
            {
                targetPos = new Vector3(0f, -0.03f, 0.42f);
                targetRot = Quaternion.identity;
            }
            else
            {
                float j1 = Jit(c, 1), j2 = Jit(c, 2), j3 = Jit(c, 3);
                targetPos = pileBottom
                    + stackUp * ((held.Count - 1 - k) * 0.037f)
                    + new Vector3(j1 * 0.014f, 0f, j2 * 0.010f);
                targetRot = Quaternion.Euler(70f + j3 * 6f, j2 * 16f, j1 * 9f);
            }

            c.transform.localPosition = Vector3.Lerp(c.transform.localPosition, targetPos, smooth);
            c.transform.localRotation = Quaternion.Slerp(c.transform.localRotation, targetRot, smooth);
        }
    }

    static float Jit(Cassette c, int salt)
    {
        float v = Mathf.Sin((c.GetInstanceID() + salt * 17) * 12.9898f) * 43758.5453f;
        return v - Mathf.Floor(v) - 0.5f;
    }

    void HandleScroll()
    {
        float s = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(s) > 0.01f)
        {
            if (held.Count > 1)
            {
                heldIndex = (heldIndex + (s > 0 ? 1 : -1) + held.Count) % held.Count;
                hud.SetTitle("");
            }
            else if (held.Count == 0)
            {
                targetFov = s > 0 ? 40f : 60f;
            }
        }
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 8f);
    }

    void HandleInspect()
    {
        inspecting = Input.GetMouseButton(1) && Current != null;
        hud.SetInspect(inspecting ? $"{Current.movieName}\n[{Current.genre}]" : null);
    }

    // ---------- Highlight ----------

    void ClearShelfHover()
    {
        if (hoveredShelf != null)
            foreach (var r in ShelfStructure(hoveredShelf)) ClearTint(r);
        hoveredShelf = null;
    }

    void ClearCassetteTint(Cassette c)
    {
        foreach (var r in c.GetComponentsInChildren<Renderer>()) ClearTint(r);
    }

    // Save yuklenende sehv yerlesdirilmis kasetlerin qirmizi isharesini berpa edir
    public void ApplyWrongTint(Cassette c)
    {
        foreach (var r in c.GetComponentsInChildren<Renderer>()) Tint(r, FlashRed, 0.5f);
    }

    static readonly List<Renderer> tmpRenderers = new();
    static List<Renderer> ShelfStructure(Shelf s)
    {
        tmpRenderers.Clear();
        foreach (var r in s.GetComponentsInChildren<Renderer>())
            if (r.GetComponentInParent<Cassette>() == null)
                tmpRenderers.Add(r);
        return tmpRenderers;
    }

    void Tint(Renderer r, Color flash, float w)
    {
        var orig = r.sharedMaterial != null && r.sharedMaterial.HasProperty(ColorID)
            ? r.sharedMaterial.color : Color.white;
        r.GetPropertyBlock(mpb);
        mpb.SetColor(ColorID, Color.Lerp(orig, flash, w));
        r.SetPropertyBlock(mpb);
    }

    void ClearTint(Renderer r)
    {
        r.SetPropertyBlock(null);
    }

    IEnumerator FlashRenderers(List<Renderer> renderers, Color col, float endWeight)
    {
        const float dur = 0.9f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float w = Mathf.Lerp(0.85f, endWeight, t / dur);
            foreach (var r in renderers) if (r != null) Tint(r, col, w);
            yield return null;
        }
        foreach (var r in renderers)
        {
            if (r == null) continue;
            if (endWeight <= 0f) ClearTint(r);
            else Tint(r, col, endWeight);
        }
    }
}
