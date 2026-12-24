using UnityEngine;
using UnityEngine.EventSystems;

/// Butonun üstüne gelme ve tıklama sesleri.
public class UIButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public AudioSource source;
    public AudioClip hover;
    public AudioClip click;

    public void OnPointerEnter(PointerEventData e) { source.PlayOneShot(hover, 0.6f); }
    public void OnPointerClick(PointerEventData e) { source.PlayOneShot(click); }
}
