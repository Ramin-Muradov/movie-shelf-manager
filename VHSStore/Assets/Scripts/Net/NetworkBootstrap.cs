using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using UnityEngine;

// Sebeke bashladicisi:
//  - Play Solo  -> lokal host (internet teleb etmir)
//  - Host Co-op -> Unity Relay allocation + 6 herfli JOIN KODU
//  - Join Co-op -> kodla Relay uzerinden qoshulma
public class NetworkBootstrap : MonoBehaviour
{
    public const int MaxPlayers = 8;   // GDD Game Modes: 1-8 oyuncu

    void Awake()
    {
        Application.runInBackground = true;   // iki pencereli testde vacibdir
    }

    static UnityTransport Transport => NetworkManager.Singleton.GetComponent<UnityTransport>();

    static async Task EnsureServices()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    // PlayerPrefab-in NetworkPrefabs siyahisinda oldugunu temin edir
    // (inspector-suz, kodla qurulan konfiqurasiya ucun)
    static void EnsurePrefabRegistered()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || nm.NetworkConfig.PlayerPrefab == null) return;
        try { nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = nm.NetworkConfig.PlayerPrefab }); }
        catch { /* artiq qeydiyyatdadirsa problem deyil */ }
    }

    public void StartSolo()
    {
        EnsurePrefabRegistered();
        NetworkManager.Singleton.StartHost();
    }

    public async Task<string> HostRelay()
    {
        EnsurePrefabRegistered();
        await EnsureServices();
        var allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

        var dtls = DtlsEndpoint(allocation.ServerEndpoints);
        Transport.SetRelayServerData(dtls.Host, (ushort)dtls.Port,
            allocation.AllocationIdBytes, allocation.Key, allocation.ConnectionData,
            null, true);

        NetworkManager.Singleton.StartHost();
        return joinCode;
    }

    public async Task JoinRelay(string joinCode)
    {
        EnsurePrefabRegistered();
        await EnsureServices();
        var joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode.Trim().ToUpper());

        var dtls = DtlsEndpoint(joinAllocation.ServerEndpoints);
        Transport.SetRelayServerData(dtls.Host, (ushort)dtls.Port,
            joinAllocation.AllocationIdBytes, joinAllocation.Key, joinAllocation.ConnectionData,
            joinAllocation.HostConnectionData, true);

        NetworkManager.Singleton.StartClient();
    }

    // Sifreli (dtls) relay endpoint-ini secir
    static Unity.Services.Relay.Models.RelayServerEndpoint DtlsEndpoint(
        System.Collections.Generic.List<Unity.Services.Relay.Models.RelayServerEndpoint> endpoints)
    {
        foreach (var e in endpoints)
            if (e.ConnectionType == "dtls") return e;
        return endpoints[0];
    }
}
