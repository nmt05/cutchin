using System;
using Photon.Pun;
using UnityEngine;

public class PlatesCounter : BaseCounter {


    public event EventHandler OnPlateSpawned;
    public event EventHandler OnPlateRemoved;


    [SerializeField] private KitchenObjectSO plateKitchenObjectSO;


    private float spawnPlateTimer;
    private float spawnPlateTimerMax = 4f;
    private int platesSpawnedAmount;
    private int platesSpawnedAmountMax = 4;


    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (KitchenGameManager.Instance == null) return;

        spawnPlateTimer += Time.deltaTime;
        if (spawnPlateTimer > spawnPlateTimerMax) {
            spawnPlateTimer = 0f;

            if (KitchenGameManager.Instance.IsGamePlaying() && platesSpawnedAmount < platesSpawnedAmountMax) {
                platesSpawnedAmount++;
                photonView.RPC(nameof(PlateSpawnedRpc), RpcTarget.All);
            }
        }
    }

    [PunRPC]
    private void PlateSpawnedRpc() {
        OnPlateSpawned?.Invoke(this, EventArgs.Empty);
    }

    [PunRPC]
    private void PlateRemovedRpc() {
        OnPlateRemoved?.Invoke(this, EventArgs.Empty);
    }

    protected override void InteractMaster(Player player) {
        if (!player.HasKitchenObject()) {
            if (platesSpawnedAmount > 0) {
                platesSpawnedAmount--;

                KitchenObject.SpawnKitchenObject(plateKitchenObjectSO, player);

                photonView.RPC(nameof(PlateRemovedRpc), RpcTarget.All);
            }
        }
    }

}
