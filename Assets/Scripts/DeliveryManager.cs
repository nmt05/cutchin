using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class DeliveryManager : MonoBehaviourPun {


    public event EventHandler OnRecipeSpawned;
    public event EventHandler OnRecipeCompleted;
    public event EventHandler OnRecipeSuccess;
    public event EventHandler OnRecipeFailed;


    public static DeliveryManager Instance { get; private set; }


    [SerializeField] private RecipeListSO recipeListSO;


    private List<RecipeSO> waitingRecipeSOList;
    private float spawnRecipeTimer;
    private float spawnRecipeTimerMax = 4f;
    private int waitingRecipesMax = 4;
    private int successfulRecipesAmount;


    private void Awake() {
        Instance = this;
        waitingRecipeSOList = new List<RecipeSO>();
    }

    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (KitchenGameManager.Instance == null) return;

        spawnRecipeTimer -= Time.deltaTime;
        if (spawnRecipeTimer <= 0f) {
            spawnRecipeTimer = spawnRecipeTimerMax;

            if (KitchenGameManager.Instance.IsGamePlaying() && waitingRecipeSOList.Count < waitingRecipesMax) {
                int recipeIndex = UnityEngine.Random.Range(0, recipeListSO.recipeSOList.Count);
                photonView.RPC(nameof(SpawnRecipeRpc), RpcTarget.All, recipeIndex);
            }
        }
    }

    [PunRPC]
    public void SpawnRecipeRpc(int recipeIndex) {
        Debug.Log($"[DeliveryManager] SpawnRecipeRpc fired. index={recipeIndex} IsMaster={PhotonNetwork.IsMasterClient} recipeListSOnull={recipeListSO == null}");
        if (recipeListSO == null) return;
        if (recipeIndex < 0 || recipeIndex >= recipeListSO.recipeSOList.Count) return;

        waitingRecipeSOList.Add(recipeListSO.recipeSOList[recipeIndex]);
        OnRecipeSpawned?.Invoke(this, EventArgs.Empty);
    }

    public void DeliverRecipe(PlateKitchenObject plateKitchenObject) {
        if (!PhotonNetwork.IsMasterClient) return;

        for (int i = 0; i < waitingRecipeSOList.Count; i++) {
            RecipeSO waitingRecipeSO = waitingRecipeSOList[i];

            if (waitingRecipeSO.kitchenObjectSOList.Count == plateKitchenObject.GetKitchenObjectSOList().Count) {
                bool plateContentsMatchesRecipe = true;
                foreach (KitchenObjectSO recipeKitchenObjectSO in waitingRecipeSO.kitchenObjectSOList) {
                    bool ingredientFound = false;
                    foreach (KitchenObjectSO plateKitchenObjectSO in plateKitchenObject.GetKitchenObjectSOList()) {
                        if (plateKitchenObjectSO == recipeKitchenObjectSO) {
                            ingredientFound = true;
                            break;
                        }
                    }
                    if (!ingredientFound) {
                        plateContentsMatchesRecipe = false;
                    }
                }

                if (plateContentsMatchesRecipe) {
                    photonView.RPC(nameof(RecipeSuccessRpc), RpcTarget.All, i);
                    return;
                }
            }
        }

        photonView.RPC(nameof(RecipeFailedRpc), RpcTarget.All);
    }

    [PunRPC]
    public void RecipeSuccessRpc(int recipeIndex) {
        if (recipeIndex < 0 || recipeIndex >= waitingRecipeSOList.Count) return;
        successfulRecipesAmount++;
        waitingRecipeSOList.RemoveAt(recipeIndex);
        OnRecipeCompleted?.Invoke(this, EventArgs.Empty);
        OnRecipeSuccess?.Invoke(this, EventArgs.Empty);
    }

    [PunRPC]
    public void RecipeFailedRpc() {
        OnRecipeFailed?.Invoke(this, EventArgs.Empty);
    }

    public List<RecipeSO> GetWaitingRecipeSOList() {
        return waitingRecipeSOList;
    }

    public int GetSuccessfulRecipesAmount() {
        return successfulRecipesAmount;
    }

}
