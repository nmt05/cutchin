using System;
using Photon.Pun;
using UnityEngine;

public class Player : MonoBehaviourPun, IKitchenObjectParent {


    public static event EventHandler OnAnyPlayerSpawned;

    public static Player LocalInstance { get; private set; }

    public static Player Instance => LocalInstance;


    public event EventHandler OnPickedSomething;
    public event EventHandler<OnSelectedCounterChangedEventArgs> OnSelectedCounterChanged;
    public class OnSelectedCounterChangedEventArgs : EventArgs {
        public BaseCounter selectedCounter;
    }


    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private LayerMask countersLayerMask;
    [SerializeField] private Transform kitchenObjectHoldPoint;


    private bool isWalking;
    private Vector3 lastInteractDir;
    private BaseCounter selectedCounter;
    private KitchenObject kitchenObject;
    private Vector3 lastSyncedPosition;

    private float speedMultiplier = 1f;
    private float speedBuffEndTime;
    private const float MOUSE_KILL_RADIUS = 2.5f;


    private void Start() {
        if (photonView.IsMine) {
            LocalInstance = this;

            if (GameInput.Instance != null) {
                GameInput.Instance.OnInteractAction += GameInput_OnInteractAction;
                GameInput.Instance.OnInteractAlternateAction += GameInput_OnInteractAlternateAction;
            }

            OnAnyPlayerSpawned?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnDestroy() {
        if (photonView.IsMine && GameInput.Instance != null) {
            GameInput.Instance.OnInteractAction -= GameInput_OnInteractAction;
            GameInput.Instance.OnInteractAlternateAction -= GameInput_OnInteractAlternateAction;
        }
    }

    private void GameInput_OnInteractAlternateAction(object sender, EventArgs e) {
        if (!photonView.IsMine) return;
        if (KitchenGameManager.Instance == null || !KitchenGameManager.Instance.IsGamePlaying()) return;

        if (selectedCounter != null) {
            selectedCounter.InteractAlternate(this);
        }
    }

    private void GameInput_OnInteractAction(object sender, EventArgs e) {
        if (!photonView.IsMine) return;
        if (KitchenGameManager.Instance == null || !KitchenGameManager.Instance.IsGamePlaying()) return;

        if (selectedCounter != null) {
            selectedCounter.Interact(this);
        }
    }

    private void Update() {
        if (photonView.IsMine) {
            HandleMovement();
            HandleInteractions();
            HandleMouseKill();
        } else {
            isWalking = (transform.position - lastSyncedPosition).sqrMagnitude > 0.00005f;
            lastSyncedPosition = transform.position;
        }

        if (speedMultiplier != 1f && Time.time > speedBuffEndTime) {
            speedMultiplier = 1f;
        }
    }

    private void HandleMouseKill() {
        if (!Input.GetKeyDown(KeyCode.Space)) return;
        if (!PhotonNetwork.IsConnected || !PhotonNetwork.InRoom) return;

        Mouse[] mice = UnityEngine.Object.FindObjectsOfType<Mouse>();
        foreach (Mouse m in mice) {
            if (m == null) continue;
            if (Vector3.Distance(transform.position, m.transform.position) <= MOUSE_KILL_RADIUS) {
                m.photonView.RPC("KillRpc", RpcTarget.MasterClient);
            }
        }

        Spider[] spiders = UnityEngine.Object.FindObjectsOfType<Spider>();
        foreach (Spider s in spiders) {
            if (s == null) continue;
            if (Vector3.Distance(transform.position, s.transform.position) <= MOUSE_KILL_RADIUS) {
                s.photonView.RPC("KillRpc", RpcTarget.MasterClient);
            }
        }
    }

    private static bool IsBlockedByMouse(Vector3 candidatePos) {
        const float ENEMY_BLOCK_RADIUS = 0.7f;

        Mouse[] mice = UnityEngine.Object.FindObjectsOfType<Mouse>();
        foreach (Mouse m in mice) {
            if (m == null) continue;
            Vector3 mp = m.transform.position;
            mp.y = candidatePos.y;
            if (Vector3.Distance(candidatePos, mp) < ENEMY_BLOCK_RADIUS) return true;
        }

        Spider[] spiders = UnityEngine.Object.FindObjectsOfType<Spider>();
        foreach (Spider s in spiders) {
            if (s == null) continue;
            Vector3 sp = s.transform.position;
            sp.y = candidatePos.y;
            if (Vector3.Distance(candidatePos, sp) < ENEMY_BLOCK_RADIUS) return true;
        }

        return false;
    }

    public void GiveSpeedBuff(float duration, float multiplier) {
        if (!PhotonNetwork.IsMasterClient) return;
        photonView.RPC(nameof(ApplySpeedBuffRpc), RpcTarget.All, duration, multiplier);
    }

    [PunRPC]
    public void ApplySpeedBuffRpc(float duration, float multiplier) {
        speedMultiplier = multiplier;
        speedBuffEndTime = Time.time + duration;
    }

    public bool IsWalking() {
        return isWalking;
    }

    private void HandleInteractions() {
        Vector2 inputVector = GameInput.Instance.GetMovementVectorNormalized();

        Vector3 moveDir = new Vector3(inputVector.x, 0f, inputVector.y);

        if (moveDir != Vector3.zero) {
            lastInteractDir = moveDir;
        }

        float interactDistance = 2f;
        if (Physics.Raycast(transform.position, lastInteractDir, out RaycastHit raycastHit, interactDistance, countersLayerMask)) {
            if (raycastHit.transform.TryGetComponent(out BaseCounter baseCounter)) {
                if (baseCounter != selectedCounter) {
                    SetSelectedCounter(baseCounter);
                }
            } else {
                SetSelectedCounter(null);
            }
        } else {
            SetSelectedCounter(null);
        }
    }

    private void HandleMovement() {
        Vector2 inputVector = GameInput.Instance.GetMovementVectorNormalized();

        Vector3 moveDir = new Vector3(inputVector.x, 0f, inputVector.y);

        float moveDistance = moveSpeed * speedMultiplier * Time.deltaTime;
        float playerRadius = .7f;
        float playerHeight = 2f;
        bool canMove = !Physics.CapsuleCast(transform.position, transform.position + Vector3.up * playerHeight, playerRadius, moveDir, moveDistance);

        if (!canMove) {
            Vector3 moveDirX = new Vector3(moveDir.x, 0, 0).normalized;
            canMove = (moveDir.x < -.5f || moveDir.x > +.5f) && !Physics.CapsuleCast(transform.position, transform.position + Vector3.up * playerHeight, playerRadius, moveDirX, moveDistance);

            if (canMove) {
                moveDir = moveDirX;
            } else {
                Vector3 moveDirZ = new Vector3(0, 0, moveDir.z).normalized;
                canMove = (moveDir.z < -.5f || moveDir.z > +.5f) && !Physics.CapsuleCast(transform.position, transform.position + Vector3.up * playerHeight, playerRadius, moveDirZ, moveDistance);

                if (canMove) {
                    moveDir = moveDirZ;
                }
            }
        }

        if (canMove && IsBlockedByMouse(transform.position + moveDir * moveDistance)) {
            canMove = false;
        }

        if (canMove) {
            transform.position += moveDir * moveDistance;
        }

        isWalking = moveDir != Vector3.zero;

        float rotateSpeed = 10f;
        transform.forward = Vector3.Slerp(transform.forward, moveDir, Time.deltaTime * rotateSpeed);
    }

    private void SetSelectedCounter(BaseCounter selectedCounter) {
        this.selectedCounter = selectedCounter;

        OnSelectedCounterChanged?.Invoke(this, new OnSelectedCounterChangedEventArgs {
            selectedCounter = selectedCounter
        });
    }

    public Transform GetKitchenObjectFollowTransform() {
        return kitchenObjectHoldPoint;
    }

    public void SetKitchenObject(KitchenObject kitchenObject) {
        this.kitchenObject = kitchenObject;

        if (kitchenObject != null) {
            OnPickedSomething?.Invoke(this, EventArgs.Empty);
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
