using UnityEngine;

/// Birinci şahıs hareket, adım sesleri ve eşyalarla etkileşim.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Camera cam;
    public AudioSource footSource;
    public float speed = 2.6f;
    public float mouseSensitivity = 2f;
    public float stepDistance = 1.35f;
    public float reach = 2.6f;

    CharacterController body;
    float pitch, walked, fall;
    int lastStep = -1;
    FloorSurface surface;

    public int StepsPlayed { get; private set; }

    void Awake() { body = GetComponent<CharacterController>(); }

    void Update()
    {
        var game = GameManager.Instance;
        if (game == null || !game.CanMove) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0)) game.LockCursor(true);
        }
        else
        {
            transform.Rotate(0f, Input.GetAxis("Mouse X") * mouseSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -80f, 80f);
            cam.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }
        if (Input.GetKeyDown(KeyCode.Escape)) game.LockCursor(false);

        Move(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), Time.deltaTime);
        Interact(game);
    }

    public void Move(Vector2 input, float dt)
    {
        Vector3 dir = transform.right * input.x + transform.forward * input.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        fall = body.isGrounded ? -1f : fall - 9.81f * dt;

        Vector3 before = transform.position;
        body.Move((dir * speed + Vector3.up * fall) * dt);

        UpdateSurface();

        // Adım sesi süreye değil gidilen yola bağlı: duvara yürürken adım çalmaz
        Vector3 delta = transform.position - before;
        delta.y = 0f;
        walked += delta.magnitude;
        if (walked >= stepDistance)
        {
            walked = 0f;
            PlayFootstep();
        }
    }

    // Ayağın altındaki zemini bul: adım sesi ve ekrandaki oda adı buna göre değişir
    void UpdateSurface()
    {
        RaycastHit hit;
        if (!Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out hit, 1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
        var found = hit.collider.GetComponent<FloorSurface>();
        if (found == null || found == surface) return;
        surface = found;
        GameManager.Instance.SetRoom(found.roomName);
    }

    void PlayFootstep()
    {
        if (surface == null) return;
        var footsteps = surface.footsteps;
        // Aynı klip art arda gelmesin, pitch ve ses de biraz değişsin
        int i = Random.Range(0, footsteps.Length);
        if (i == lastStep) i = (i + 1) % footsteps.Length;
        lastStep = i;
        footSource.pitch = Random.Range(0.92f, 1.08f);
        footSource.PlayOneShot(footsteps[i], Random.Range(0.75f, 1f));
        StepsPlayed++;
    }

    void Interact(GameManager game)
    {
        SoundObject obj = null;
        TapeRecorder tape = null;
        RaycastHit hit;
        if (Physics.SphereCast(cam.transform.position, 0.08f, cam.transform.forward, out hit, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            obj = hit.collider.GetComponentInParent<SoundObject>();
            tape = hit.collider.GetComponentInParent<TapeRecorder>();
        }

        game.ShowPrompt(obj, tape);
        if (tape != null && Input.GetKeyDown(KeyCode.E)) game.PlayClue();
        if (obj != null && Input.GetKeyDown(KeyCode.E)) obj.Listen();
        if (obj != null && Input.GetKeyDown(KeyCode.F)) game.Guess(obj);
    }

    // Yerdeki kutuya çarpınca it
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var rb = hit.collider.attachedRigidbody;
        if (rb == null || rb.isKinematic || hit.normal.y > 0.7f) return; // üstünde duruyorsak itme
        Vector3 push = -hit.normal;
        push.y = 0f;
        if (rb.velocity.magnitude < 1.5f) rb.velocity = push.normalized * 3f + Vector3.up * 0.8f;
    }
}
