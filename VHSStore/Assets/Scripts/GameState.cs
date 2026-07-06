using System.Collections.Generic;
using UnityEngine;

// Oyunun umumi veziyyeti: progress, XP, skill-ler, bonus qeydleri.
// Save sistemi bu melumatlari yazib-oxuyur.
public static class GameState
{
    public static int correctCount;
    public static int totalCassettes;
    public static int shelfCount;

    // XP
    public static int xpBalance;    // xerclenmemish XP (skill almaq ucun)
    public static int xpTotal;      // umumi qazanilmish XP

    // Skill-ler
    public static readonly HashSet<string> ownedSkills = new();
    public static readonly Dictionary<string, int> skillUses = new();   // aktiv skill istifadeleri

    // Bir defe verilen bonuslarin qeydi
    public static readonly HashSet<string> awardedShelves = new();
    public static readonly HashSet<string> awardedGenres = new();
    public static bool storeAwarded;

    // Janr statistikasi
    public static readonly Dictionary<string, int> genreTotals = new();
    public static readonly Dictionary<string, int> genreCorrect = new();

    // UI menyusu achiqdir (main menu / skill tree / xp log) — input kilidi
    public static bool uiOpen;

    // XP tarixcesi: her qazanc bir setir ([H] paneli gosterir, save-de saxlanilir)
    public static readonly List<string> xpLog = new();

    public static void LogXP(int amount, string reason)
    {
        xpLog.Insert(0, $"+{amount} XP   {reason}");
        if (xpLog.Count > 300) xpLog.RemoveAt(xpLog.Count - 1);
    }

    public static bool Has(string skillId) => ownedSkills.Contains(skillId);
    public static int Uses(string skillId) => skillUses.TryGetValue(skillId, out var v) ? v : 0;

    // Skill effektleri
    public static int Capacity => Has("bh2") ? 10 : Has("bh1") ? 7 : 5;
    public static float Reach => Has("long_reach") ? 5.0f : 3.2f;
    public static float SpeedMult => Has("fast_feet") ? 1.15f : 1f;
    public static float AnimSpeed => Has("quick_hands") ? 14f : 9f;

    public static void AddXP(int amount)
    {
        xpBalance += amount;
        xpTotal += amount;
    }

    // Yeni sessiya: hesablari sifirla ve janr cemlerini say
    public static void InitRun(Cassette[] allCassettes, int shelves)
    {
        correctCount = 0;
        xpBalance = 0; xpTotal = 0;
        ownedSkills.Clear(); skillUses.Clear();
        awardedShelves.Clear(); awardedGenres.Clear();
        storeAwarded = false;
        genreTotals.Clear(); genreCorrect.Clear();
        xpLog.Clear();

        totalCassettes = allCassettes.Length;
        shelfCount = shelves;
        foreach (var c in allCassettes)
        {
            genreTotals.TryGetValue(c.genre, out var t);
            genreTotals[c.genre] = t + 1;
            genreCorrect[c.genre] = 0;
        }
    }
}
