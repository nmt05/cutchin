using UnityEngine;

public class DeliveryCounter : BaseCounter {


    public static DeliveryCounter Instance { get; private set; }


    private void Awake() {
        Instance = this;
    }


    protected override void InteractMaster(Player player) {
        if (player.HasKitchenObject()) {
            if (player.GetKitchenObject().TryGetPlate(out PlateKitchenObject plateKitchenObject)) {
                DeliveryManager.Instance.DeliverRecipe(plateKitchenObject);

                player.GetKitchenObject().DestroySelf();
            }
        }
    }

}
