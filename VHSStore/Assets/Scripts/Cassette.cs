using UnityEngine;

// Bir VHS kaseti: filmin adi, janri ve aid oldugu ref.
public class Cassette : MonoBehaviour
{
    public string movieName;
    public string genre;
    public string shelfId;
    public ShelfSlot placedIn;   // hansi slotda dayanir (null = yerde ve ya elde)
    public bool xpAwarded;       // +5 XP bu kaset ucun artiq verilib (ferming olmasin)

    public bool IsOnShelf => placedIn != null;

    Collider col;
    public Collider Col => col != null ? col : col = GetComponent<Collider>();
}
