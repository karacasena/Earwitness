using System.Collections;
using UnityEngine;

/// Teyp: gizli sesi her turda daha zor bir hâlde çalar.
/// Efektler orijinal klipten oyun sırasında üretilir; ses dosyası değişirse ipucu da değişir.
public class TapeRecorder : MonoBehaviour
{
    public enum Effect { Normal, Fragment, Slow, Muffled, Reversed }

    public AudioSource voice;      // ipucu sesi
    public AudioSource mechanism;  // tuş sesi
    public AudioSource hiss;       // bant cızırtısı (loop)
    public AudioLowPassFilter lowPass;
    public AudioClip buttonClip;
    public Transform[] reels;

    public bool IsPlaying { get; private set; }

    public static Effect EffectForRound(int round)
    {
        return (Effect)Mathf.Clamp(round, 0, 4);
    }

    public void Play(AudioClip clip, Effect effect)
    {
        StopAllCoroutines();
        StartCoroutine(PlayRoutine(clip, effect));
    }

    IEnumerator PlayRoutine(AudioClip clip, Effect effect)
    {
        IsPlaying = true;
        voice.Stop();
        mechanism.PlayOneShot(buttonClip);
        hiss.Play();
        yield return new WaitForSeconds(0.9f);

        voice.pitch = 1f;
        lowPass.cutoffFrequency = 22000f;
        AudioClip toPlay = clip;
        switch (effect)
        {
            case Effect.Fragment: toPlay = Process(clip, 0.5f, false); break;
            case Effect.Slow: voice.pitch = 0.5f; break;
            case Effect.Muffled: toPlay = Muffle(clip, 1000f); break;
            case Effect.Reversed: toPlay = Process(clip, clip.length, true); break;
        }
        voice.clip = toPlay;
        voice.Play();
        yield return new WaitForSeconds(toPlay.length / voice.pitch + 0.4f);

        // Bitişte tuş sesi yok: oyuncu onu ipucunun parçası sanıyordu
        hiss.Stop();
        if (toPlay != clip) Destroy(toPlay);
        IsPlaying = false;
    }

    /// Klibin en yüksek yerinden "seconds" saniye alır, istenirse ters çevirir.
    static AudioClip Process(AudioClip clip, float seconds, bool reverse)
    {
        int ch = clip.channels;
        int frames = Mathf.Min(clip.samples, Mathf.CeilToInt(seconds * clip.frequency));
        var all = new float[clip.samples * ch];
        clip.GetData(all, 0);

        // Kısa parça sessiz bir yere denk gelmesin: en yüksek noktanın 20 ms öncesinden başla
        int peak = 0;
        for (int i = 0; i < all.Length; i++)
            if (Mathf.Abs(all[i]) > Mathf.Abs(all[peak])) peak = i;
        int start = Mathf.Clamp(peak / ch - clip.frequency / 50, 0, clip.samples - frames);
        var data = new float[frames * ch];
        System.Array.Copy(all, start * ch, data, 0, data.Length);

        if (reverse)
            for (int a = 0, b = frames - 1; a < b; a++, b--)
                for (int c = 0; c < ch; c++)
                {
                    float t = data[a * ch + c];
                    data[a * ch + c] = data[b * ch + c];
                    data[b * ch + c] = t;
                }

        // Kesilen yerde "tık" olmasın diye 10 ms fade
        int fade = Mathf.Min(frames / 2, clip.frequency / 100);
        for (int i = 0; i < fade; i++)
            for (int c = 0; c < ch; c++)
            {
                data[i * ch + c] *= (float)i / fade;
                data[(frames - 1 - i) * ch + c] *= (float)i / fade;
            }

        var result = AudioClip.Create(clip.name + "_clue", frames, ch, clip.frequency, false);
        result.SetData(data, 0);
        return result;
    }

    /// Tizleri keser (duvar arkası hissi), sonra sesi eşitler: ince sesler cızırtıda kaybolmasın.
    static AudioClip Muffle(AudioClip clip, float cutoff)
    {
        int ch = clip.channels;
        var data = new float[clip.samples * ch];
        clip.GetData(data, 0);
        float k = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / clip.frequency);
        float peak = 0.0001f;
        for (int c = 0; c < ch; c++)
        {
            float a = 0f, b = 0f;
            for (int i = c; i < data.Length; i += ch)
            {
                a += k * (data[i] - a);
                b += k * (a - b);
                data[i] = b;
                peak = Mathf.Max(peak, Mathf.Abs(b));
            }
        }
        for (int i = 0; i < data.Length; i++) data[i] *= 0.7f / peak;

        var result = AudioClip.Create(clip.name + "_clue", clip.samples, ch, clip.frequency, false);
        result.SetData(data, 0);
        return result;
    }

    void Update()
    {
        if (!IsPlaying) return;
        foreach (var r in reels) r.Rotate(0f, 120f * Time.deltaTime, 0f, Space.Self);
    }
}
