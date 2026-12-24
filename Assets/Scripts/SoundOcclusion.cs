using UnityEngine;

/// Oyuncu ile ses kaynağı arasında duvar varsa sesi boğar ve kısar.
[RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
public class SoundOcclusion : MonoBehaviour
{
    public LayerMask walls;
    public float blockedCutoff = 700f;
    public float blockedVolume = 0.45f;

    AudioSource source;
    AudioLowPassFilter filter;
    Transform listener;
    float baseVolume;
    float open = 1f; // 1 = açık, 0 = duvar arkası

    public bool Blocked { get; private set; }

    void Start()
    {
        source = GetComponent<AudioSource>();
        filter = GetComponent<AudioLowPassFilter>();
        listener = FindObjectOfType<AudioListener>().transform;
        baseVolume = source.volume;
    }

    void Update()
    {
        Blocked = Physics.Linecast(listener.position, transform.position, walls, QueryTriggerInteraction.Ignore);
        open = Mathf.MoveTowards(open, Blocked ? 0f : 1f, Time.deltaTime * 4f); // ani geçiş olmasın
        filter.cutoffFrequency = Mathf.Lerp(blockedCutoff, 22000f, open * open);
        source.volume = baseVolume * Mathf.Lerp(blockedVolume, 1f, open);
    }
}
