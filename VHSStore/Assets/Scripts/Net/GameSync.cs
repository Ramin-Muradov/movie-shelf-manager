using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Kaset emeliyyatlarinin server-tesdiqli sinxronu (GDD: shared world).
// Butun state deyishiklikleri HOST-dan kecir:
//   istek (ServerRpc) -> validasiya -> hamiya yayim (ClientRpc)
// Gec qoshulan oyuncuya magazanin tam veziyyeti snapshot kimi gonderilir.
public class GameSync : NetworkBehaviour
{
    public static GameSync I;

    Cassette[] cassettes;                       // index -> kaset (ad sirasina gore sabit)
    readonly Dictionary<Cassette, int> cassetteIds = new();
    ShelfSlot[] slots;                          // slotId -> slot (ref adi + slot nomresi sirasi)
    readonly Dictionary<ShelfSlot, int> slotIds = new();
    int[] heldBy;                               // server: kaset kimin elindedir (-1 = hec kim)

    void Awake() { I = this; }

    public override void OnNetworkSpawn()
    {
        BuildRegistry();
        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }

    // Deterministik registry: eyni build -> eyni index-ler her clientde
    void BuildRegistry()
    {
        cassettes = FindObjectsByType<Cassette>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        System.Array.Sort(cassettes, (a, b) => string.CompareOrdinal(a.name, b.name));
        cassetteIds.Clear();
        for (int i = 0; i < cassettes.Length; i++) cassetteIds[cassettes[i]] = i;

        var allSlots = FindObjectsByType<ShelfSlot>(FindObjectsSortMode.None);
        System.Array.Sort(allSlots, (a, b) =>
        {
            string ka = a.GetComponentInParent<Shelf>().name, kb = b.GetComponentInParent<Shelf>().name;
            int c = string.CompareOrdinal(ka, kb);
            return c != 0 ? c : a.slotIndex.CompareTo(b.slotIndex);
        });
        slots = allSlots;
        slotIds.Clear();
        for (int i = 0; i < slots.Length; i++) slotIds[slots[i]] = i;

        heldBy = new int[cassettes.Length];
        for (int i = 0; i < heldBy.Length; i++) heldBy[i] = -1;
    }

    public int IdOf(Cassette c) => cassetteIds.TryGetValue(c, out var i) ? i : -1;
    public int IdOf(ShelfSlot s) => slotIds.TryGetValue(s, out var i) ? i : -1;
    Cassette Cass(int i) => i >= 0 && i < cassettes.Length ? cassettes[i] : null;
    ShelfSlot Slot(int i) => i >= 0 && i < slots.Length ? slots[i] : null;

    static bool Mine(ulong who) => who == NetworkManager.Singleton.LocalClientId;

    // ---------- Yerden goturme ----------

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestPickupServerRpc(int idx, RpcParams p = default)
    {
        var c = Cass(idx);
        ulong who = p.Receive.SenderClientId;
        if (c == null || c.IsOnShelf || heldBy[idx] != -1) return;
        heldBy[idx] = (int)who;
        PickupClientRpc(idx, who);
    }

    [ClientRpc]
    void PickupClientRpc(int idx, ulong who)
    {
        PlayerInteraction.Local.NetApplyPickup(Cass(idx), Mine(who));
    }

    // ---------- Refden goturme ----------

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestTakeServerRpc(int idx, RpcParams p = default)
    {
        var c = Cass(idx);
        ulong who = p.Receive.SenderClientId;
        if (c == null || !c.IsOnShelf || heldBy[idx] != -1) return;
        heldBy[idx] = (int)who;
        TakeClientRpc(idx, who);
        HostAutoSave();
    }

    [ClientRpc]
    void TakeClientRpc(int idx, ulong who)
    {
        PlayerInteraction.Local.NetApplyTake(Cass(idx), Mine(who));
    }

    // ---------- Refe qoyma (Tidy Master ile bir nechesi birden ola biler) ----------

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestPlaceServerRpc(int[] idxs, int targetSlotId, RpcParams p = default)
    {
        ulong who = p.Receive.SenderClientId;
        var target = Slot(targetSlotId);
        if (target == null) return;
        var shelf = target.GetComponentInParent<Shelf>();

        var chosen = new HashSet<ShelfSlot>();
        var cassArr = new List<int>();
        var slotArr = new List<int>();

        for (int k = 0; k < idxs.Length; k++)
        {
            var c = Cass(idxs[k]);
            if (c == null || heldBy[idxs[k]] != (int)who) continue;

            ShelfSlot s;
            if (k == 0 && !target.occupied && !chosen.Contains(target)) s = target;
            else s = NearestFree(shelf, target.transform.position, chosen);
            if (s == null) break;

            chosen.Add(s);
            heldBy[idxs[k]] = -1;
            cassArr.Add(idxs[k]);
            slotArr.Add(IdOf(s));
        }

        if (cassArr.Count == 0) return;
        PlaceClientRpc(cassArr.ToArray(), slotArr.ToArray(), who);
        HostAutoSave();
    }

    ShelfSlot NearestFree(Shelf shelf, Vector3 refPos, HashSet<ShelfSlot> chosen)
    {
        ShelfSlot best = null;
        float bd = float.MaxValue;
        foreach (var s in shelf.GetComponentsInChildren<ShelfSlot>())
        {
            if (s.occupied || chosen.Contains(s)) continue;
            float d = (s.transform.position - refPos).sqrMagnitude;
            if (d < bd) { bd = d; best = s; }
        }
        return best;
    }

    [ClientRpc]
    void PlaceClientRpc(int[] cassIdxs, int[] slotIdxs, ulong who)
    {
        for (int i = 0; i < cassIdxs.Length; i++)
            PlayerInteraction.Local.NetApplyPlace(Cass(cassIdxs[i]), Slot(slotIdxs[i]), Mine(who));
    }

    // ---------- Atma ----------

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestThrowServerRpc(int idx, Vector3 origin, Vector3 velocity, RpcParams p = default)
    {
        ulong who = p.Receive.SenderClientId;
        if (Cass(idx) == null || heldBy[idx] != (int)who) return;
        heldBy[idx] = -1;
        ThrowClientRpc(idx, origin, velocity, who);
    }

    [ClientRpc]
    void ThrowClientRpc(int idx, Vector3 origin, Vector3 velocity, ulong who)
    {
        PlayerInteraction.Local.NetApplyThrow(Cass(idx), origin, velocity, Mine(who));
    }

    // Host-un fizikasi sakitleshende yekun movqe hamiya duzeldilir
    public void BroadcastSettle(Cassette c, Vector3 pos, Vector3 rotEuler)
    {
        if (IsServer) SettleClientRpc(IdOf(c), pos, rotEuler);
    }

    [ClientRpc]
    void SettleClientRpc(int idx, Vector3 pos, Vector3 rotEuler)
    {
        PlayerInteraction.Local.NetApplySettle(Cass(idx), pos, rotEuler);
    }

    // ---------- Gec qoshulan ucun tam snapshot ----------

    void OnClientConnected(ulong clientId)
    {
        if (clientId == NetworkManager.ServerClientId) return;

        const int B = 120;
        var target = new ClientRpcParams
        {
            Send = new ClientRpcSendParams { TargetClientIds = new[] { clientId } }
        };

        for (int start = 0; start < cassettes.Length; start += B)
        {
            int n = Mathf.Min(B, cassettes.Length - start);
            var idxs = new int[n];
            var states = new byte[n];
            var slotIdArr = new int[n];
            var poss = new Vector3[n];
            var rots = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                int idx = start + i;
                var c = cassettes[idx];
                idxs[i] = idx;
                if (heldBy[idx] != -1) states[i] = 2;                     // kimlerinse elinde
                else if (c.IsOnShelf)
                {
                    states[i] = 1;
                    slotIdArr[i] = IdOf(c.placedIn);
                }
                else
                {
                    states[i] = 0;
                    poss[i] = c.transform.position;
                    rots[i] = c.transform.eulerAngles;
                }
            }

            bool last = start + n >= cassettes.Length;
            SnapshotClientRpc(idxs, states, slotIdArr, poss, rots, last, target);
        }
    }

    [ClientRpc]
    void SnapshotClientRpc(int[] idxs, byte[] states, int[] slotIdArr,
                           Vector3[] poss, Vector3[] rots, bool final, ClientRpcParams _ = default)
    {
        for (int i = 0; i < idxs.Length; i++)
            PlayerInteraction.Local.NetApplySnapshotItem(
                Cass(idxs[i]), states[i], Slot(slotIdArr[i]), poss[i], rots[i]);

        if (final) RecountCounters();
    }

    // Sayğaclar dunya veziyyetinden yeniden hesablanir
    public void RecountCounters()
    {
        GameState.correctCount = 0;
        foreach (var key in new List<string>(GameState.genreCorrect.Keys))
            GameState.genreCorrect[key] = 0;
        foreach (var s in slots)
        {
            if (s.occupied && s.cassette != null && s.cassette.genre == s.genre)
            {
                GameState.correctCount++;
                if (GameState.genreCorrect.ContainsKey(s.genre)) GameState.genreCorrect[s.genre]++;
            }
        }
    }

    // ---------- Oyuncu chixanda elindeki kasetler yere dushur ----------

    void OnClientDisconnected(ulong clientId)
    {
        Vector3 dropAt = Vector3.zero;
        if (NetworkManager.ConnectedClients.TryGetValue(clientId, out var cl) && cl.PlayerObject != null)
            dropAt = cl.PlayerObject.transform.position;

        int n = 0;
        for (int i = 0; i < heldBy.Length; i++)
        {
            if (heldBy[i] != (int)clientId) continue;
            heldBy[i] = -1;
            var pos = dropAt + new Vector3(0.3f * n, 0, 0.2f * (n % 2));
            DropAtClientRpc(i, new Vector3(pos.x, 0.022f, pos.z), Random.Range(0f, 360f));
            n++;
        }
        if (n > 0) HostAutoSave();
    }

    [ClientRpc]
    void DropAtClientRpc(int idx, Vector3 pos, float rotY)
    {
        PlayerInteraction.Local.NetApplyDropAt(Cass(idx), pos, rotY);
    }

    // ---------- Host auto-save (bir frame sonra — state tetbiq olunsun deye) ----------

    void HostAutoSave()
    {
        if (IsServer && PlayerInteraction.Local != null)
            PlayerInteraction.Local.NetAutoSaveDeferred();
    }
}
