using System;
using TMPro;
using UnityEngine;

public class CheatHUD : MonoBehaviour {


    [SerializeField] private TMP_Text frozenLabel;
    [SerializeField] private TMP_Text helpLabel;


    private bool subscribed;


    private void Start() {
        if (helpLabel != null) helpLabel.text = "Cheat: P = Freeze Time";
        Hide();
        TrySubscribe();
    }

    private void Update() {
        if (!subscribed) TrySubscribe();
    }

    private void TrySubscribe() {
        if (KitchenGameManager.Instance == null) return;
        KitchenGameManager.Instance.OnTimeFreezeToggled += KitchenGameManager_OnTimeFreezeToggled;
        subscribed = true;
        Refresh();
    }

    private void OnDestroy() {
        if (subscribed && KitchenGameManager.Instance != null) {
            KitchenGameManager.Instance.OnTimeFreezeToggled -= KitchenGameManager_OnTimeFreezeToggled;
        }
    }

    private void KitchenGameManager_OnTimeFreezeToggled(object sender, EventArgs e) {
        Refresh();
    }

    private void Refresh() {
        if (KitchenGameManager.Instance != null && KitchenGameManager.Instance.IsTimeFrozen()) Show();
        else Hide();
    }

    private void Show() {
        if (frozenLabel != null) {
            frozenLabel.gameObject.SetActive(true);
            frozenLabel.text = "TIME FROZEN";
        }
    }

    private void Hide() {
        if (frozenLabel != null) frozenLabel.gameObject.SetActive(false);
    }

}
