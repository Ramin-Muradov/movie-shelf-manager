using System.Collections.Generic;
using System.IO;
using UnityEngine;

// GDD 'Saving System' sheet-i: tek slot, JSON fayl.
// Auto-save: her yerlesdirme / goturme / skill alma zamani cagirilir.
public static class SaveSystem
{
    [System.Serializable]
    public class CassetteState
    {
        public string name;
        public bool onShelf;
        public string slotKey;      // "Shelf_A01/Slot_03"
        public Vector3 pos;         // yerde olanda
        public float rotY;
        public bool xpAwarded;
    }

    [System.Serializable]
    public class SkillUseEntry { public string id; public int uses; }

    [System.Serializable]
    public class SaveData
    {
        public int xpBalance, xpTotal;
        public List<string> ownedSkills = new();
        public List<SkillUseEntry> skillUses = new();
        public List<string> awardedShelves = new();
        public List<string> awardedGenres = new();
        public bool storeAwarded;
        public List<string> xpLog = new();
        public List<CassetteState> cassettes = new();
    }

    static string Path => System.IO.Path.Combine(Application.persistentDataPath, "vhs_save.json");

    public static bool Exists() => File.Exists(Path);

    public static void Delete()
    {
        if (File.Exists(Path)) File.Delete(Path);
    }

    public static void Save(Transform player)
    {
        var data = new SaveData
        {
            xpBalance = GameState.xpBalance,
            xpTotal = GameState.xpTotal,
            ownedSkills = new List<string>(GameState.ownedSkills),
            awardedShelves = new List<string>(GameState.awardedShelves),
            awardedGenres = new List<string>(GameState.awardedGenres),
            storeAwarded = GameState.storeAwarded,
            xpLog = new List<string>(GameState.xpLog)
        };
        foreach (var kv in GameState.skillUses)
            data.skillUses.Add(new SkillUseEntry { id = kv.Key, uses = kv.Value });

        foreach (var c in Object.FindObjectsByType<Cassette>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var cs = new CassetteState { name = c.name, xpAwarded = c.xpAwarded };
            if (c.IsOnShelf)
            {
                cs.onShelf = true;
                var shelf = c.placedIn.GetComponentInParent<Shelf>();
                cs.slotKey = $"{shelf.name}/{c.placedIn.name}";
            }
            else if (c.transform.parent != null && c.transform.parent.GetComponentInParent<Camera>() != null)
            {
                // Elde olan kaset: oyuncunun yanina "yere qoyulmush" kimi yazilir
                cs.onShelf = false;
                cs.pos = new Vector3(player.position.x, 0.022f, player.position.z);
                cs.rotY = 0f;
            }
            else
            {
                cs.onShelf = false;
                cs.pos = c.transform.position;
                cs.rotY = c.transform.eulerAngles.y;
            }
            data.cassettes.Add(cs);
        }

        File.WriteAllText(Path, JsonUtility.ToJson(data));
    }

    // Save fayli sehneye tetbiq olunur (Continue)
    public static void Load(PlayerInteraction player)
    {
        if (!Exists()) return;
        var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(Path));

        // GameState berpasi
        GameState.xpBalance = data.xpBalance;
        GameState.xpTotal = data.xpTotal;
        GameState.ownedSkills.Clear();
        foreach (var s in data.ownedSkills) GameState.ownedSkills.Add(s);
        GameState.skillUses.Clear();
        foreach (var u in data.skillUses) GameState.skillUses[u.id] = u.uses;
        GameState.awardedShelves.Clear();
        foreach (var s in data.awardedShelves) GameState.awardedShelves.Add(s);
        GameState.awardedGenres.Clear();
        foreach (var g in data.awardedGenres) GameState.awardedGenres.Add(g);
        GameState.storeAwarded = data.storeAwarded;
        GameState.xpLog.Clear();
        if (data.xpLog != null) GameState.xpLog.AddRange(data.xpLog);

        // Slot lugeti
        var slots = new Dictionary<string, ShelfSlot>();
        foreach (var shelf in Object.FindObjectsByType<Shelf>(FindObjectsSortMode.None))
            foreach (var slot in shelf.GetComponentsInChildren<ShelfSlot>())
            {
                slots[$"{shelf.name}/{slot.name}"] = slot;
                slot.occupied = false;
                slot.cassette = null;
            }

        // Kaset lugeti
        var cassettes = new Dictionary<string, Cassette>();
        foreach (var c in Object.FindObjectsByType<Cassette>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            cassettes[c.name] = c;
            c.placedIn = null;
        }

        var container = GameObject.Find("Cassettes");
        var containerT = container != null ? container.transform : null;

        foreach (var cs in data.cassettes)
        {
            if (!cassettes.TryGetValue(cs.name, out var c)) continue;
            c.xpAwarded = cs.xpAwarded;

            if (cs.onShelf && slots.TryGetValue(cs.slotKey, out var slot))
            {
                c.transform.SetParent(slot.transform, false);
                c.transform.localPosition = Vector3.zero;
                c.transform.localRotation = Quaternion.Euler(0, 90, 0);
                c.placedIn = slot;
                slot.occupied = true;
                slot.cassette = c;
                if (slot.genre != c.genre) player.ApplyWrongTint(c);
            }
            else
            {
                c.transform.SetParent(containerT, false);
                c.transform.SetPositionAndRotation(cs.pos, Quaternion.Euler(90f, cs.rotY, 0f));
            }
            c.gameObject.SetActive(true);
            c.Col.enabled = true;
        }

        // Sayğaclarin yeniden hesablanmasi
        GameState.correctCount = 0;
        foreach (var key in new List<string>(GameState.genreCorrect.Keys))
            GameState.genreCorrect[key] = 0;
        foreach (var kv in slots)
        {
            var slot = kv.Value;
            if (slot.occupied && slot.cassette != null && slot.cassette.genre == slot.genre)
            {
                GameState.correctCount++;
                GameState.genreCorrect[slot.genre]++;
            }
        }
    }
}
