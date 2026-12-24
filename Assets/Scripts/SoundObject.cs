using UnityEngine;

/// Odadaki tahmin edilebilir eşya. E ile dinlenir, F ile seçilir.
[RequireComponent(typeof(AudioSource))]
public class SoundObject : MonoBehaviour
{
    public string displayName;
    public AudioClip clip;

    AudioSource source;
    Vector3 baseScale;
    float punch;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        baseScale = transform.localScale;
    }

    public void Listen()
    {
        source.Stop();
        source.clip = clip;
        source.pitch = Random.Range(0.97f, 1.03f); // varyasyon: her seferinde biraz farklı
        source.Play();
        punch = 1f;
    }

    void Update()
    {
        if (punch <= 0f) return;
        punch = Mathf.Max(0f, punch - Time.deltaTime * 4f);
        transform.localScale = baseScale * (1f + 0.08f * punch);
    }
}
