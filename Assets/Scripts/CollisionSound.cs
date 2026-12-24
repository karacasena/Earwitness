using UnityEngine;

/// Çarpışma sesi: çarpma ne kadar sertse ses o kadar yüksek.
[RequireComponent(typeof(AudioSource))]
public class CollisionSound : MonoBehaviour
{
    public AudioClip[] clips;
    public float minImpact = 0.4f;
    public float maxImpact = 4f;

    AudioSource source;
    float nextTime;

    public int Hits { get; private set; }

    void Awake()
    {
        source = GetComponent<AudioSource>();
        nextTime = Time.time + 1f; // sahne açılırken yere oturma sesi çıkmasın
    }

    void OnCollisionEnter(Collision c)
    {
        float impact = c.relativeVelocity.magnitude;
        if (Time.time < nextTime || impact < minImpact) return;
        nextTime = Time.time + 0.08f;
        source.pitch = Random.Range(0.9f, 1.1f);
        source.PlayOneShot(clips[Random.Range(0, clips.Length)],
            Mathf.Lerp(0.2f, 1f, Mathf.InverseLerp(minImpact, maxImpact, impact)));
        Hits++;
    }
}
