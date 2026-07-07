using Unity.Netcode;
using UnityEngine;

// Network oyuncusu: oz kopyande kamera + idareetme ishe dushur,
// bashqalarinin kopyalarinda ise gorunen govde + ad etiketi qalir.
public class PlayerNetwork : NetworkBehaviour
{
    TextMesh nameTag;
    GameObject camGo, body;

    public override void OnNetworkSpawn()
    {
        var fpc = GetComponent<FirstPersonController>();
        var pi = GetComponent<PlayerInteraction>();
        camGo = transform.Find("PlayerCamera").gameObject;
        body = transform.Find("Body").gameObject;
        nameTag = transform.Find("NameTag").GetComponent<TextMesh>();
        nameTag.text = $"P{OwnerClientId + 1}";

        if (IsOwner)
        {
            PlayerInteraction.Local = pi;
            fpc.enabled = true;
            pi.enabled = true;
            camGo.SetActive(true);
            body.SetActive(false);
            nameTag.gameObject.SetActive(false);

            // Girish zonasinda spawn (oyunculari yan-yana duzur)
            var cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.position = new Vector3(-2f + (int)(OwnerClientId % 8) * 1.3f, 0.1f, -10f);
            cc.enabled = true;
        }
        else
        {
            fpc.enabled = false;
            pi.enabled = false;
            camGo.SetActive(false);
            body.SetActive(true);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && PlayerInteraction.Local == GetComponent<PlayerInteraction>())
            PlayerInteraction.Local = null;
    }

    void Update()
    {
        // Ad etiketi hemishe lokal kameraya baxir
        if (!IsOwner && nameTag != null)
        {
            var cam = Camera.main;
            if (cam != null)
                nameTag.transform.rotation =
                    Quaternion.LookRotation(nameTag.transform.position - cam.transform.position);
        }
    }
}
