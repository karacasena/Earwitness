using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Oyunun akışı: menü -> 5 tur tahmin -> kapı açılır -> çıkış. 3 yanlışta oyun biter.
public class GameManager : MonoBehaviour
{
    public enum State { Menu, Playing, DoorOpen, Won, Lost }

    public static GameManager Instance { get; private set; }

    [Header("Oyun")]
    public SoundObject[] objects;
    public TapeRecorder tape;
    public int rounds = 5;
    public int maxMistakes = 3;
    public Transform doorPivot;
    public Light[] lamps;
    public Renderer[] bulbs;
    public Material bulbOn;

    [Header("Ses kaynakları")]
    public AudioSource music;
    public AudioSource roomTone;
    public AudioSource heartbeat;
    public AudioSource stinger;
    public AudioSource uiSource;
    public AudioSource doorSource;
    public AudioSource bulbSource;

    [Header("Klipler")]
    public AudioClip correctClip;
    public AudioClip wrongClip;
    public AudioClip winClip;
    public AudioClip loseClip;

    [Header("Arayüz")]
    public GameObject menuPanel;
    public GameObject hudPanel;
    public GameObject endPanel;
    public Text promptText;
    public Text statusText;
    public Text roomText;
    public Text messageText;
    public Text endTitle;

    public State Current { get; private set; }
    public int Round { get; private set; }
    public int Mistakes { get; private set; }
    public bool ClueHeard { get; private set; }
    public SoundObject Answer { get { return Round < order.Count ? order[Round] : null; } }
    public bool CanMove { get { return Current == State.Playing || Current == State.DoorOpen; } }

    readonly List<SoundObject> order = new List<SoundObject>();
    float musicVolume, roomVolume;
    float[] lampIntensity;
    Coroutine messageRoutine;

    void Awake()
    {
        Instance = this;
        musicVolume = music.volume;
        roomVolume = roomTone.volume;
        lampIntensity = new float[lamps.Length];
        for (int i = 0; i < lamps.Length; i++) lampIntensity[i] = lamps[i].intensity;
        heartbeat.volume = 0f;

        // Her oyunda farklı sıra
        var pool = new List<SoundObject>(objects);
        while (order.Count < rounds && pool.Count > 0)
        {
            int i = Random.Range(0, pool.Count);
            order.Add(pool[i]);
            pool.RemoveAt(i);
        }

        menuPanel.SetActive(true);
        hudPanel.SetActive(false);
        endPanel.SetActive(false);
        LockCursor(false);
    }

    void Update()
    {
        // Teyp çalarken müzik ve ambiyans kısılır: sessizlik oyuncuyu dinlemeye zorlar.
        // Kapı açılınca gerilim müziği tamamen susar.
        bool listening = tape.IsPlaying;
        float m = Current == State.DoorOpen || Current == State.Won || Current == State.Lost ? 0f
                : listening ? musicVolume * 0.1f : musicVolume;
        float r = listening ? roomVolume * 0.25f : roomVolume;
        float h = Current == State.Playing && Mistakes > 0 ? (listening ? 0.15f : 0.3f + 0.25f * Mistakes) : 0f;
        music.volume = Mathf.MoveTowards(music.volume, m, Time.deltaTime * 0.6f);
        roomTone.volume = Mathf.MoveTowards(roomTone.volume, r, Time.deltaTime * 0.8f);
        heartbeat.volume = Mathf.MoveTowards(heartbeat.volume, h, Time.deltaTime);
    }

    public void StartGame()
    {
        if (Current != State.Menu) return;
        Current = State.Playing;
        menuPanel.SetActive(false);
        hudPanel.SetActive(true);
        LockCursor(true);
        RefreshStatus();
        ShowMessage("Press E on the tape recorder, then search the house.", 6f);
    }

    public void PlayClue()
    {
        if (Current != State.Playing || tape.IsPlaying) return;
        ClueHeard = true;
        tape.Play(Answer.clip, TapeRecorder.EffectForRound(Round));
        string[] hints = { "What makes this sound?", "Only a fragment...", "The tape is running slow...",
                           "It sounds like it is behind a wall...", "The tape is playing backwards..." };
        ShowMessage(hints[Mathf.Min(Round, hints.Length - 1)], 4f);
    }

    public void Guess(SoundObject obj)
    {
        if (Current != State.Playing) return;
        if (!ClueHeard) { ShowMessage("Listen to the tape first.", 3f); return; }

        if (obj == Answer)
        {
            stinger.PlayOneShot(correctClip);
            bulbs[Round].sharedMaterial = bulbOn;
            bulbSource.PlayDelayed(0.25f);
            Round++;
            ClueHeard = false;
            if (Round >= order.Count) StartCoroutine(OpenDoor());
            else ShowMessage("Correct: " + obj.displayName + ". Listen to the next tape.", 4f);
        }
        else
        {
            Mistakes++;
            stinger.PlayOneShot(wrongClip);
            // Her yanlışta ev kararır, kalp atışı hızlanır
            DimLamps(1f - 0.25f * Mistakes);
            heartbeat.pitch = 0.85f + 0.2f * Mistakes;
            if (!heartbeat.isPlaying) heartbeat.Play();
            if (Mistakes >= maxMistakes) End(State.Lost, "YOU MISHEARD", loseClip);
            else ShowMessage("Wrong. It was not the " + obj.displayName + ".", 3f);
        }
        RefreshStatus();
    }

    IEnumerator OpenDoor()
    {
        Current = State.DoorOpen;
        DimLamps(1f);
        ShowMessage("The front door is open. Get out!", 6f);
        yield return new WaitForSeconds(0.8f);
        doorSource.Play();
        yield return new WaitForSeconds(0.35f); // önce kilit, sonra gıcırtı
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
        {
            doorPivot.localRotation = Quaternion.Euler(0f, -100f * Mathf.SmoothStep(0f, 1f, t), 0f);
            yield return null;
        }
        doorPivot.localRotation = Quaternion.Euler(0f, -100f, 0f);
    }

    void DimLamps(float amount)
    {
        for (int i = 0; i < lamps.Length; i++) lamps[i].intensity = lampIntensity[i] * amount;
    }

    public void SetRoom(string roomName) { roomText.text = roomName; }

    public void Win()
    {
        if (Current == State.DoorOpen) End(State.Won, "YOU ESCAPED", winClip);
    }

    void End(State state, string title, AudioClip clip)
    {
        Current = state;
        uiSource.PlayOneShot(clip);
        endTitle.text = title;
        hudPanel.SetActive(false);
        endPanel.SetActive(true);
        LockCursor(false);
    }

    public void Restart() { StartCoroutine(Reload()); }

    IEnumerator Reload()
    {
        yield return new WaitForSeconds(0.25f); // tıklama sesi kesilmesin
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void ShowPrompt(SoundObject obj, TapeRecorder t)
    {
        if (obj != null) promptText.text = obj.displayName + "\n[E] Listen    [F] This is the sound";
        else if (t != null) promptText.text = Current == State.Playing ? "Tape recorder\n[E] Play" : "";
        else promptText.text = "";
    }

    void RefreshStatus()
    {
        statusText.text = "Correct " + Round + " / " + rounds +
                          "     Mistakes " + Mistakes + " / " + maxMistakes;
    }

    void ShowMessage(string text, float seconds)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
    }

    IEnumerator MessageRoutine(string text, float seconds)
    {
        messageText.text = text;
        yield return new WaitForSeconds(seconds);
        messageText.text = "";
    }
}
