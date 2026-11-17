using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

// Small, unscaled UI tweens; no package or animation-controller dependencies.
public sealed class FogUIAnimator : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private Coroutine motion;
    public static IEnumerator Tween(float seconds, Action<float> update)
    {
        update(0);
        for (float elapsed = 0; elapsed < seconds;)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            update(t * t * (3 - 2 * t));
        }
        update(1);
    }
    public static IEnumerator Move(RectTransform rect, Vector2 to, float seconds, float arc = 0)
    {
        Vector2 from = rect.anchoredPosition;
        yield return Tween(seconds, t => {
            if (rect != null) rect.anchoredPosition = Vector2.Lerp(from, to, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * arc);
        });
    }
    public static IEnumerator Flip(RectTransform rect, Action midpoint, float seconds = 0.3f)
    {
        yield return Tween(seconds / 2, t => { if (rect != null) rect.localScale = new Vector3(1 - t, 1, 1); });
        if (rect == null) yield break;
        midpoint();
        yield return Tween(seconds / 2, t => { if (rect != null) rect.localScale = new Vector3(t, 1, 1); });
    }
    public static IEnumerator Appear(RectTransform rect, bool show = true)
    {
        var group = rect.GetComponent<CanvasGroup>();
        if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
        Vector2 resting = rect.anchoredPosition;
        group.interactable = false;
        yield return Tween(show ? 0.28f : 0.18f, t => {
            if (rect == null || group == null) return;
            float a = show ? t : 1 - t;
            group.alpha = a;
            rect.localScale = Vector3.one * Mathf.Lerp(0.97f, 1, a);
            rect.anchoredPosition = resting + Vector2.down * (18 * (1 - a));
        });
        if (group != null) group.interactable = show;
    }
    public static IEnumerator Pulse(RectTransform rect, float seconds = 0.5f)
    {
        yield return Tween(seconds, t => { if (rect != null) rect.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * 0.09f); });
    }
    public void Lift(Vector2 to)
    {
        if (motion != null) StopCoroutine(motion);
        motion = StartCoroutine(Move((RectTransform)transform, to, 0.16f));
    }
    public void OnPointerDown(PointerEventData data)
    {
        var button = GetComponent<UnityEngine.UI.Button>();
        if (button != null && button.IsInteractable()) transform.localScale = Vector3.one * 0.96f;
    }
    public void OnPointerUp(PointerEventData data) => transform.localScale = Vector3.one;
    public void OnPointerExit(PointerEventData data) => transform.localScale = Vector3.one;
    private void OnDisable() { StopAllCoroutines(); motion = null; transform.localScale = Vector3.one; }
}
