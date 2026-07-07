using Unity.Netcode.Components;

// Oyuncunun oz herekerini OZU idare edir (owner-authoritative) —
// standart NetworkTransform server-authoritative oldugu ucun bu variant lazimdir.
public class ClientNetworkTransform : NetworkTransform
{
    protected override bool OnIsServerAuthoritative() => false;
}
