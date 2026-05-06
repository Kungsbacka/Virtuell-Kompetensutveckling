using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;

public class InternetDetector : MonoBehaviour {
    [Header("Settings")]
    [SerializeField] private float checkInterval = 5f;
    [SerializeField] private string checkUrl = "https://clients3.google.com/generate_204";
    [SerializeField] private int timeoutSeconds = 2;

    [Header("Events")]
    [SerializeField] private UnityEvent<bool> OnConnectionStatusChanged;
    [SerializeField] private UnityEvent OnConnectionEstablished;
    [SerializeField] private UnityEvent OnConnectionLost;

    private bool? isConnected = null;
    private bool isChecking = false;
    private Coroutine checkCoroutine;

    public bool IsInternetConnectionEstablished() {
        return isConnected ?? false;
    }

    void OnEnable() {
        StartConnectionCheck();
    }

    void OnDisable() {
        StopConnectionCheck();
    }

    public void AddConnectionStatusChangedListener(UnityAction<bool> listener) {
        OnConnectionStatusChanged.AddListener(listener);
        if (listener != null && isConnected != null) {
            listener.Invoke(isConnected.Value);
        }
    }

    public void RemoveConnectionStatusChangedListener(UnityAction<bool> listener) {
        OnConnectionStatusChanged.RemoveListener(listener);
    }

    public void StartConnectionCheck() {
        if (checkCoroutine == null) {
            checkCoroutine = StartCoroutine(CheckConnectionPeriodically());
        }
    }

    public void StopConnectionCheck() {
        if (checkCoroutine != null) {
            StopCoroutine(checkCoroutine);
            checkCoroutine = null;
        }
    }

    private IEnumerator CheckConnectionPeriodically() {
        while (true) {
            yield return StartCoroutine(CheckInternetConnection());
            yield return new WaitForSeconds(checkInterval);
        }
    }

    public void CheckConnectionNow() {
        if (!isChecking) {
            StartCoroutine(CheckInternetConnection());
        }
    }

    private IEnumerator CheckInternetConnection() {
        if (isChecking) yield break;
        isChecking = true;

        bool connectionResult = false;
        if (Application.internetReachability != NetworkReachability.NotReachable) {
            yield return PerformHttpCheck(result => connectionResult = result);
        }

        if (connectionResult != isConnected) {
            isConnected = connectionResult;
            if (connectionResult) {
                OnConnectionEstablished?.Invoke();
            } else {
                OnConnectionLost?.Invoke();
            }
            OnConnectionStatusChanged?.Invoke(connectionResult);
        }

        isChecking = false;
    }

    private IEnumerator PerformHttpCheck(System.Action<bool> callback) {
        using UnityWebRequest request = UnityWebRequest.Get(checkUrl);
        request.timeout = timeoutSeconds;

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success) {
            callback(true);
        } else {
            callback(false);
        }
    }

}
