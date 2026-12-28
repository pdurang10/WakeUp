using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Figura que huye (Flee) o esquiva como con un torero (Dodge).
/// Solo se puede recoger cuando se cansa.
/// </summary>
public class CollectibleMover : MonoBehaviour
{
    public enum Mode { Flee, Dodge }

    public Mode mode = Mode.Flee;
    public float detectDistance = 2.5f;
    public float speed = 1.2f;
    public float maxRadius = 4f;    // no se aleja mas de esto de donde empieza
    public float stamina = 5f;      // segundos huyendo antes de cansarse
    public int dodges = 4;          // esquivas antes de cansarse
    public float restTime = 4f;     // segundos para atraparlo

    // Cansado, cerca y delante: se puede coger con E
    public bool CanCatch
    {
        get
        {
            Camera c = Camera.main;
            if (rest <= 0f || c == null) return false;
            Vector3 to = transform.position - c.transform.position;
            return new Vector2(to.x, to.z).magnitude < detectDistance &&
                Vector3.Angle(c.transform.forward, to) < 45f;
        }
    }

    private Animation anim;
    private Collider body;
    private Transform[] wheels;
    private Quaternion[] lastWheel;
    private Vector3 home, center, stepDir;
    private float energy, rest, step, spin, spinDelta;
    private int dodgesLeft, side = 1;

    private void Start()
    {
        anim = GetComponentInChildren<Animation>();
        body = GetComponent<Collider>();
        home = transform.position;
        center = body.bounds.center - transform.position;
        wheels = GetComponentsInChildren<Transform>().Where(t => t.name.Contains("SpinJoint")).ToArray();
        lastWheel = new Quaternion[wheels.Length];
        energy = stamina;
        dodgesLeft = dodges;
        body.enabled = false;
        Play("idle");
    }

    private void Update()
    {
        spinDelta = 0f;
        Camera cam = Camera.main;
        if (Time.timeScale == 0f || cam == null) return;

        if (rest > 0f) // cansado: ahora se deja coger
        {
            // Sigue cansado mientras estes cerca
            Vector3 toMe = transform.position - cam.transform.position;
            float flat = new Vector2(toMe.x, toMe.z).magnitude;
            if (flat > detectDistance) rest -= Time.deltaTime;

            // E mirando hacia la figura, aunque algo tape el collider
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame &&
                flat < detectDistance && Vector3.Angle(cam.transform.forward, toMe) < 45f)
                GetComponent<HorrorCollectiblePickup>().Interact();

            if (rest <= 0f)
            {
                body.enabled = false;
                energy = stamina;
                dodgesLeft = dodges;
            }
            return;
        }

        Vector3 away = transform.position - cam.transform.position;
        away.y = 0f;
        bool near = away.magnitude < detectDistance;

        if (mode == Mode.Flee) Flee(near, away.normalized);
        else Dodge(near, away.normalized);
    }

    private void Flee(bool near, Vector3 away)
    {
        if (!near) { Play("idle"); return; }

        bool moved = false;
        foreach (float angle in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f })
        {
            Vector3 dir = Quaternion.Euler(0, angle, 0) * away;
            if (!CanMove(dir)) continue;
            Face(dir);
            Move(dir * speed * Time.deltaTime);
            Play("move");
            moved = true;
            break;
        }

        energy -= Time.deltaTime;
        if (!moved || energy <= 0f) Tire(); // acorralado = atrapado
    }

    private void Dodge(bool near, Vector3 away)
    {
        if (near) Face(-away); // mira al jugador

        if (step > 0f)
        {
            step -= Time.deltaTime;
            if (CanMove(stepDir)) Move(stepDir * speed * Time.deltaTime);
            return;
        }

        if (!near || away == Vector3.zero) { Play("idle"); return; }
        if (dodgesLeft <= 0) { Tire(); return; }

        side = -side;
        if (!CanMove(transform.right * side)) side = -side;
        stepDir = transform.right * side;
        step = 0.8f;
        dodgesLeft--;
        Play(side > 0 ? "right" : "left");
    }

    private void Tire()
    {
        rest = restTime;
        body.enabled = true;
        Play("tired");
    }

    private bool CanMove(Vector3 dir)
    {
        Vector3 offset = transform.position + dir * 0.3f - home;
        offset.y = 0f;
        if (offset.magnitude > maxRadius) return false;
        return !Physics.Raycast(transform.position + center, dir, 0.4f, ~0, QueryTriggerInteraction.Ignore);
    }

    private void Face(Vector3 dir)
    {
        if (dir == Vector3.zero) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(dir), 540f * Time.deltaTime);
    }

    private void Move(Vector3 delta)
    {
        transform.position += delta;
        spinDelta = delta.magnitude * 1000f;
        spin += spinDelta;
    }

    private void Play(string key)
    {
        if (anim == null || anim[key] == null) return;
        anim[key].wrapMode = WrapMode.Loop;
        anim.CrossFade(key, 0.15f);
    }

    private void LateUpdate()
    {
        // Gira las ruedas encima de la animacion
        for (int i = 0; i < wheels.Length; i++)
        {
            bool untouched = wheels[i].localRotation == lastWheel[i];
            wheels[i].Rotate(transform.right, untouched ? spinDelta : spin, Space.World);
            lastWheel[i] = wheels[i].localRotation;
        }
    }
}