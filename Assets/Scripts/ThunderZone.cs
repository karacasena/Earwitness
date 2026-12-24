using System.Collections;
using UnityEngine;

/// Oyuncu pencereye yaklaşınca önce şimşek çakar, sonra gök gürler.
public class ThunderZone : MonoBehaviour
{
    public AudioSource source;
    public Light flash;
    public float cooldown = 25f;

    float nextTime;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || Time.time < nextTime) return;
        if (!GameManager.Instance.CanMove) return;
        nextTime = Time.time + cooldown;
        StartCoroutine(Strike());
    }

    IEnumerator Strike()
    {
        float normal = flash.intensity;
        flash.intensity = 7f;
        yield return new WaitForSeconds(0.08f);
        flash.intensity = normal;
        yield return new WaitForSeconds(0.07f);
        flash.intensity = 5f;
        yield return new WaitForSeconds(0.1f);
        flash.intensity = normal;
        yield return new WaitForSeconds(0.5f); // ses ışıktan sonra gelir
        source.pitch = Random.Range(0.85f, 1.05f);
        source.Play();
    }
}
