using System;
using Photon.Pun;

public class TrashCounter : BaseCounter {


    public static event EventHandler OnAnyObjectTrashed;

    new public static void ResetStaticData() {
        OnAnyObjectTrashed = null;
    }


    protected override void InteractMaster(Player player) {
        if (player.HasKitchenObject()) {
            player.GetKitchenObject().DestroySelf();
            photonView.RPC(nameof(TrashedRpc), RpcTarget.All);
        }
    }

    [PunRPC]
    private void TrashedRpc() {
        OnAnyObjectTrashed?.Invoke(this, EventArgs.Empty);
    }

}
