using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class PlateKitchenObject : KitchenObject {


    public event EventHandler<OnIngredientAddedEventArgs> OnIngredientAdded;
    public class OnIngredientAddedEventArgs : EventArgs {
        public KitchenObjectSO kitchenObjectSO;
    }


    [SerializeField] private List<KitchenObjectSO> validKitchenObjectSOList;


    private List<KitchenObjectSO> kitchenObjectSOList;


    private void Awake() {
        kitchenObjectSOList = new List<KitchenObjectSO>();
    }

    public bool TryAddIngredient(KitchenObjectSO kitchenObjectSO) {
        if (!validKitchenObjectSOList.Contains(kitchenObjectSO)) {
            return false;
        }
        if (kitchenObjectSOList.Contains(kitchenObjectSO)) {
            return false;
        }

        if (!PhotonNetwork.IsMasterClient) {
            return false;
        }

        int index = KitchenGameMultiplayer.Instance.GetKitchenObjectSOIndex(kitchenObjectSO);
        if (index < 0) {
            Debug.LogError($"KitchenObjectSO '{kitchenObjectSO.name}' not in KitchenObjectListSO");
            return false;
        }

        photonView.RPC(nameof(AddIngredientRpc), RpcTarget.AllBuffered, index);
        return true;
    }

    [PunRPC]
    private void AddIngredientRpc(int kitchenObjectSOIndex) {
        KitchenObjectSO so = KitchenGameMultiplayer.Instance.GetKitchenObjectSOFromIndex(kitchenObjectSOIndex);
        if (so == null) return;
        if (kitchenObjectSOList == null) kitchenObjectSOList = new List<KitchenObjectSO>();
        if (kitchenObjectSOList.Contains(so)) return;

        kitchenObjectSOList.Add(so);

        OnIngredientAdded?.Invoke(this, new OnIngredientAddedEventArgs {
            kitchenObjectSO = so
        });
    }

    public List<KitchenObjectSO> GetKitchenObjectSOList() {
        return kitchenObjectSOList;
    }

}
