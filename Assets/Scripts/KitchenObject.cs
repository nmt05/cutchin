using Photon.Pun;
using UnityEngine;

public class KitchenObject : MonoBehaviourPun, IPunInstantiateMagicCallback {


    [SerializeField] private KitchenObjectSO kitchenObjectSO;


    private IKitchenObjectParent kitchenObjectParent;


    public KitchenObjectSO GetKitchenObjectSO() {
        return kitchenObjectSO;
    }

    public void OnPhotonInstantiate(PhotonMessageInfo info) {
        object[] data = info.photonView.InstantiationData;
        if (data == null || data.Length == 0) return;

        int parentViewId = (int)data[0];
        SetKitchenObjectParentLocal(parentViewId);
    }

    public void SetKitchenObjectParent(IKitchenObjectParent newParent) {
        if (!PhotonNetwork.IsMasterClient) {
            Debug.LogWarning("SetKitchenObjectParent called from non-master client; ignoring.");
            return;
        }
        photonView.RPC(nameof(SetKitchenObjectParentRpc), RpcTarget.All, newParent.GetPhotonView().ViewID);
    }

    [PunRPC]
    private void SetKitchenObjectParentRpc(int parentViewId) {
        SetKitchenObjectParentLocal(parentViewId);
    }

    private void SetKitchenObjectParentLocal(int parentViewId) {
        PhotonView parentPv = PhotonView.Find(parentViewId);
        if (parentPv == null) {
            Debug.LogWarning($"KitchenObject parent view {parentViewId} not found");
            return;
        }
        IKitchenObjectParent newParent = parentPv.GetComponent<IKitchenObjectParent>();
        if (newParent == null) {
            Debug.LogWarning("Parent PhotonView has no IKitchenObjectParent component");
            return;
        }

        if (this.kitchenObjectParent != null) {
            this.kitchenObjectParent.ClearKitchenObject();
        }

        this.kitchenObjectParent = newParent;

        if (newParent.HasKitchenObject()) {
            Debug.LogError("IKitchenObjectParent already has a KitchenObject!");
        }

        newParent.SetKitchenObject(this);

        transform.parent = newParent.GetKitchenObjectFollowTransform();
        transform.localPosition = Vector3.zero;
    }

    public IKitchenObjectParent GetKitchenObjectParent() {
        return kitchenObjectParent;
    }

    public void DestroySelf() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (kitchenObjectParent != null) {
            kitchenObjectParent.ClearKitchenObject();
        }
        PhotonNetwork.Destroy(gameObject);
    }

    public bool TryGetPlate(out PlateKitchenObject plateKitchenObject) {
        if (this is PlateKitchenObject) {
            plateKitchenObject = this as PlateKitchenObject;
            return true;
        } else {
            plateKitchenObject = null;
            return false;
        }
    }


    public static KitchenObject SpawnKitchenObject(KitchenObjectSO kitchenObjectSO, IKitchenObjectParent kitchenObjectParent) {
        return KitchenGameMultiplayer.Instance.SpawnKitchenObject(kitchenObjectSO, kitchenObjectParent);
    }

}
