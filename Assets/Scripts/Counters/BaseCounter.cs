using System;
using Photon.Pun;
using UnityEngine;

public class BaseCounter : MonoBehaviourPun, IKitchenObjectParent {


    public static event EventHandler OnAnyObjectPlacedHere;

    public static void ResetStaticData() {
        OnAnyObjectPlacedHere = null;
    }


    [SerializeField] private Transform counterTopPoint;


    private KitchenObject kitchenObject;


    public void Interact(Player player) {
        if (player == null) return;
        if (!PhotonNetwork.IsConnected || !PhotonNetwork.InRoom) return;
        photonView.RPC(nameof(InteractMasterRpc), RpcTarget.MasterClient, player.photonView.ViewID);
    }

    public void InteractAlternate(Player player) {
        if (player == null) return;
        if (!PhotonNetwork.IsConnected || !PhotonNetwork.InRoom) return;
        photonView.RPC(nameof(InteractAlternateMasterRpc), RpcTarget.MasterClient, player.photonView.ViewID);
    }

    [PunRPC]
    private void InteractMasterRpc(int playerViewId) {
        if (!PhotonNetwork.IsMasterClient) return;
        Player player = ResolvePlayer(playerViewId);
        if (player == null) return;
        InteractMaster(player);
    }

    [PunRPC]
    private void InteractAlternateMasterRpc(int playerViewId) {
        if (!PhotonNetwork.IsMasterClient) return;
        Player player = ResolvePlayer(playerViewId);
        if (player == null) return;
        InteractAlternateMaster(player);
    }

    private static Player ResolvePlayer(int viewId) {
        PhotonView pv = PhotonView.Find(viewId);
        if (pv == null) return null;
        return pv.GetComponent<Player>();
    }

    protected virtual void InteractMaster(Player player) {
        Debug.LogError("BaseCounter.InteractMaster();");
    }

    protected virtual void InteractAlternateMaster(Player player) {
        // default no-op
    }


    public Transform GetKitchenObjectFollowTransform() {
        return counterTopPoint;
    }

    public void SetKitchenObject(KitchenObject kitchenObject) {
        this.kitchenObject = kitchenObject;

        if (kitchenObject != null) {
            OnAnyObjectPlacedHere?.Invoke(this, EventArgs.Empty);
        }
    }

    public KitchenObject GetKitchenObject() {
        return kitchenObject;
    }

    public void ClearKitchenObject() {
        kitchenObject = null;
    }

    public bool HasKitchenObject() {
        return kitchenObject != null;
    }

    public PhotonView GetPhotonView() {
        return photonView;
    }

}
