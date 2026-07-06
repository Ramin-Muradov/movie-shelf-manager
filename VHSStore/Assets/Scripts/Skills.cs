using System.Collections.Generic;

// GDD 'Skill Tree' sheet-indeki 10 skill.
// Passive: bir defe alinir, hemiselik. Active: alinir -> 1 istifade; yeniden almaq olar.
public class SkillDef
{
    public string id, name, desc;
    public int cost;
    public bool active;
    public string[] reqs;

    public SkillDef(string id, string name, int cost, bool active, string[] reqs, string desc)
    {
        this.id = id; this.name = name; this.cost = cost;
        this.active = active; this.reqs = reqs; this.desc = desc;
    }
}

public static class Skills
{
    public static readonly SkillDef[] All =
    {
        new("bh1",          "Bigger Hands I",   800, false, null,                          "Carry capacity 5 -> 7"),
        new("bh2",          "Bigger Hands II", 2500, false, new[]{"bh1"},                  "Carry capacity 7 -> 10"),
        new("genre_sense",  "Genre Sense",     1200, true,  null,                          "[G] Highlight all scattered cassettes of held genre"),
        new("fast_feet",    "Fast Feet",       1000, false, null,                          "+15% move speed"),
        new("sprint",       "Sprint",          2000, false, new[]{"fast_feet"},            "Hold Shift to sprint (short bursts)"),
        new("eagle_eye",    "Eagle Eye",       1500, false, null,                          "Hover also shows the cassette's genre"),
        new("long_reach",   "Long Reach",      1800, false, null,                          "Pick up / place from farther away"),
        new("shelf_radar",  "Shelf Radar",     2200, true,  new[]{"genre_sense"},          "[R] Highlight nearest matching shelf with free slots"),
        new("quick_hands",  "Quick Hands",     3000, false, new[]{"bh1"},                  "Faster pick up / place animations"),
        new("tidy_master",  "Tidy Master",     5000, false, new[]{"bh2","quick_hands"},    "Placing also shelves all same-genre cassettes in hand"),
    };

    static readonly Dictionary<string, SkillDef> byId = new();

    static Skills()
    {
        foreach (var s in All) byId[s.id] = s;
    }

    public static SkillDef Get(string id) => byId[id];

    public static bool ReqsMet(SkillDef def)
    {
        if (def.reqs == null) return true;
        foreach (var r in def.reqs)
            if (!GameState.Has(r)) return false;
        return true;
    }

    public static bool CanBuy(SkillDef def)
    {
        if (GameState.xpBalance < def.cost) return false;
        if (!ReqsMet(def)) return false;
        if (!def.active && GameState.Has(def.id)) return false;   // passive teker alinir
        return true;
    }

    public static void Buy(SkillDef def)
    {
        GameState.xpBalance -= def.cost;
        GameState.ownedSkills.Add(def.id);
        if (def.active)
            GameState.skillUses[def.id] = GameState.Uses(def.id) + 1;
    }
}
