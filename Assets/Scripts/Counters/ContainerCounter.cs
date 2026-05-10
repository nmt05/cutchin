using System;
using Photon.Pun;
using UnityEngine;

public class ContainerCounter : BaseCounter {


    public event EventHandler OnPlayerGrabbedObject;


    [SerializeField] private KitchenObjectSO kitchenObjectSO;


    protected override void InteractMaster(Player player) {
        if (!player.HasKitchenObject()) {
            KitchenObject.SpawnKitchenObject(kitchenObjectSO, player);
            photonView.RPC(nameof(GrabbedObjectRpc), RpcTarget.All);
        }
    }

    [PunRPC]
    private void GrabbedObjectRpc() {
        OnPlayerGrabbedObject?.Invoke(this, EventArgs.Empty);
    }

}
