using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class CanvasFader : MonoBehaviour {

    [SerializeField] private Canvas canvas;
    [SerializeField] private RawImage image;

    private TaskCompletionSource<bool> _fadeTcs;
    private float _fadeFrom;
    private float _fadeTo;
    private float _fadeDuration;
    private float _fadeElapsed;
    private bool _fadeDisableOnComplete;

    private void Start() {
        canvas.enabled = false;
    }

    public Task FadeIn(float duration) {
        _fadeTcs?.TrySetCanceled();
        canvas.enabled = true;
        SetAlpha(1f);
        StartFade(1f, 0f, duration, disableOnComplete: true);
        return _fadeTcs.Task;
    }

    public Task FadeOut(float duration) {
        _fadeTcs?.TrySetCanceled();
        canvas.enabled = true;
        SetAlpha(0f);
        StartFade(0f, 1f, duration, disableOnComplete: false);
        return _fadeTcs.Task;
    }

    private void StartFade(float from, float to, float duration, bool disableOnComplete) {
        _fadeTcs = new TaskCompletionSource<bool>();
        _fadeFrom = from;
        _fadeTo = to;
        _fadeDuration = duration;
        _fadeElapsed = 0f;
        _fadeDisableOnComplete = disableOnComplete;
    }

    private void Update() {
        if (_fadeTcs == null) return;

        _fadeElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_fadeElapsed / _fadeDuration);
        SetAlpha(Mathf.Lerp(_fadeFrom, _fadeTo, t));

        // Add a small buffer to the fade duration to ensure the fade is complete
        if (_fadeElapsed >= _fadeDuration + 0.1f) {
            SetAlpha(_fadeTo);
            if (_fadeDisableOnComplete) canvas.enabled = false;
            _fadeTcs.TrySetResult(true);
            _fadeTcs = null;
        }
    }

    private void SetAlpha(float a) {
        var c = image.color;
        c.a = a;
        image.color = c;
    }
}
