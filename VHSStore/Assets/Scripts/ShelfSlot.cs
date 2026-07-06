using UnityEngine;

// Refdeki bir kaset slotu. Sonraki merhelede kaset yerlesdirme (snap) bu komponent uzerinden isleyecek.
public class ShelfSlot : MonoBehaviour
{
    public string shelfId;   // A-O
    public string genre;     // Comedy, Sci-Fi, ...
    public int slotIndex;    // 1-10
    public bool occupied;
    public Cassette cassette;   // slotda dayanan kaset (bonus yoxlamalari ucun)
}
