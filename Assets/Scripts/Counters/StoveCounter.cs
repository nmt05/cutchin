using System;
using Photon.Pun;
using UnityEngine;

public class StoveCounter : BaseCounter, IHasProgress {


    public event EventHandler<IHasProgress.OnProgressChangedEventArgs> OnProgressChanged;
    public event EventHandler<OnStateChangedEventArgs> OnStateChanged;
    public class OnStateChangedEventArgs : EventArgs {
        public State state;
    }


    public enum State {
        Idle,
        Frying,
        Fried,
        Burned,
    }


    [SerializeField] private FryingRecipeSO[] fryingRecipeSOArray;
    [SerializeField] private BurningRecipeSO[] burningRecipeSOArray;


    private State state;
    private float fryingTimer;
    private FryingRecipeSO fryingRecipeSO;
    private float burningTimer;
    private BurningRecipeSO burningRecipeSO;


    private void Start() {
        state = State.Idle;
    }

    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (!HasKitchenObject()) return;

        switch (state) {
            case State.Idle:
                break;
            case State.Frying:
                fryingTimer += Time.deltaTime;
                photonView.RPC(nameof(SyncProgressRpc), RpcTarget.All, fryingTimer / fryingRecipeSO.fryingTimerMax);

                if (fryingTimer > fryingRecipeSO.fryingTimerMax) {
                    KitchenObjectSO inputSO = GetKitchenObject().GetKitchenObjectSO();
                    GetKitchenObject().DestroySelf();

                    KitchenObject.SpawnKitchenObject(fryingRecipeSO.output, this);

                    burningRecipeSO = GetBurningRecipeSOWithInput(fryingRecipeSO.output);
                    burningTimer = 0f;
                    BroadcastStateChange(State.Fried);
                }
                break;
            case State.Fried:
                burningTimer += Time.deltaTime;
                if (burningRecipeSO != null) {
                    photonView.RPC(nameof(SyncProgressRpc), RpcTarget.All, burningTimer / burningRecipeSO.burningTimerMax);

                    if (burningTimer > burningRecipeSO.burningTimerMax) {
                        GetKitchenObject().DestroySelf();
                        KitchenObject.SpawnKitchenObject(burningRecipeSO.output, this);
                        BroadcastStateChange(State.Burned);
                        photonView.RPC(nameof(SyncProgressRpc), RpcTarget.All, 0f);
                    }
                }
                break;
            case State.Burned:
                break;
        }
    }

    protected override void InteractMaster(Player player) {
        if (!HasKitchenObject()) {
            if (player.HasKitchenObject()) {
                if (HasRecipeWithInput(player.GetKitchenObject().GetKitchenObjectSO())) {
                    player.GetKitchenObject().SetKitchenObjectParent(this);

                    fryingRecipeSO = GetFryingRecipeSOWithInput(GetKitchenObject().GetKitchenObjectSO());
                    fryingTimer = 0f;
                    BroadcastStateChange(State.Frying);
                    photonView.RPC(nameof(SyncProgressRpc), RpcTarget.All, fryingTimer / fryingRecipeSO.fryingTimerMax);
                }
            }
        } else {
            if (player.HasKitchenObject()) {
                if (player.GetKitchenObject().TryGetPlate(out PlateKitchenObject plateKitchenObject)) {
                    if (plateKitchenObject.TryAddIngredient(GetKitchenObject().GetKitchenObjectSO())) {
                        GetKitchenObject().DestroySelf();
                        BroadcastStateChange(State.Idle);
                        photonView.RPC(nameof(SyncProgressRpc), RpcTarget.All, 0f);
                    }
                }
            } else {
                GetKitchenObject().SetKitchenObjectParent(player);
                BroadcastStateChange(State.Idle);
                photonView.RPC(nameof(SyncProgressRpc), RpcTarget.All, 0f);
            }
        }
    }

    private void BroadcastStateChange(State newState) {
        photonView.RPC(nameof(SyncStateRpc), RpcTarget.All, (int)newState);
    }

    [PunRPC]
    private void SyncStateRpc(int newState) {
        state = (State)newState;
        OnStateChanged?.Invoke(this, new OnStateChangedEventArgs { state = state });
    }

    [PunRPC]
    private void SyncProgressRpc(float progressNormalized) {
        OnProgressChanged?.Invoke(this, new IHasProgress.OnProgressChangedEventArgs {
            progressNormalized = progressNormalized
        });
    }

    private bool HasRecipeWithInput(KitchenObjectSO inputKitchenObjectSO) {
        return GetFryingRecipeSOWithInput(inputKitchenObjectSO) != null;
    }

    private FryingRecipeSO GetFryingRecipeSOWithInput(KitchenObjectSO inputKitchenObjectSO) {
        foreach (FryingRecipeSO fryingRecipeSO in fryingRecipeSOArray) {
            if (fryingRecipeSO.input == inputKitchenObjectSO) {
                return fryingRecipeSO;
            }
        }
        return null;
    }

    private BurningRecipeSO GetBurningRecipeSOWithInput(KitchenObjectSO inputKitchenObjectSO) {
        foreach (BurningRecipeSO burningRecipeSO in burningRecipeSOArray) {
            if (burningRecipeSO.input == inputKitchenObjectSO) {
                return burningRecipeSO;
            }
        }
        return null;
    }

    public bool IsFried() {
        return state == State.Fried;
    }

}
