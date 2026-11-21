using UnityEngine;

// Prediction and flight use the same swept ballistic segments, including walls and ceilings.
public sealed class StoneFlight : MonoBehaviour
{
    public const float Radius = .09f;
    public const float Step = 1f / 30f;
    public static Vector3 Gravity => Vector3.down * 12f;
    Transform owner;
    Vector3 origin, velocity;
    float age, duration, hearingRange, enemyWaitDuration;
    LayerMask collisionMask;
    AudioClip impactClip;
    bool landed;
    static Material stoneMaterial;
    static AudioClip fallbackImpact;
    static RaycastHit[] sweepHits = new RaycastHit[16];
    static Collider[] overlapHits = new Collider[16];

    public static bool IsObstructed(Vector3 position, Transform ignore, LayerMask mask)
    {
        int count;
        while ((count = Physics.OverlapSphereNonAlloc(position, Radius, overlapHits, mask,
            QueryTriggerInteraction.Ignore)) == overlapHits.Length)
            System.Array.Resize(ref overlapHits, overlapHits.Length * 2);
        for (int i = 0; i < count; i++)
        {
            Collider hit = overlapHits[i];
            if ((ignore == null || !hit.transform.IsChildOf(ignore)) && hit.GetComponentInParent<StoneFlight>() == null)
                return true;
        }
        return false;
    }

    public static Vector3 Position(Vector3 start, Vector3 speed, float time)
        => start + speed * time + Gravity * (.5f * time * time);

    public static bool Sweep(Vector3 from, Vector3 to, Transform ignore, LayerMask mask, out RaycastHit nearest)
    {
        nearest = default;
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < .000001f) return false;
        float distance = float.PositiveInfinity;
        int count;
        while ((count = Physics.SphereCastNonAlloc(from, Radius, delta.normalized, sweepHits, delta.magnitude,
            mask, QueryTriggerInteraction.Ignore)) == sweepHits.Length)
            System.Array.Resize(ref sweepHits, sweepHits.Length * 2);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = sweepHits[i];
            if ((ignore != null && hit.transform.IsChildOf(ignore)) || hit.collider.GetComponentInParent<StoneFlight>() != null) continue;
            if (hit.distance >= distance) continue;
            distance = hit.distance;
            nearest = hit;
        }
        return distance < float.PositiveInfinity;
    }

    public static StoneFlight Launch(Transform owner, Vector3 origin, Vector3 velocity, float duration,
        float hearingRange, LayerMask mask, AudioClip clip, float enemyWaitDuration = 2.5f)
    {
        GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        stone.name = "Thrown Stone";
        stone.transform.position = origin;
        stone.transform.localScale = new Vector3(.18f, .13f, .15f);
        // Collision is swept explicitly so fast stones cannot tunnel through geometry.
        stone.GetComponent<Collider>().enabled = false;
        Destroy(stone.GetComponent<Collider>());
        if (stoneMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            stoneMaterial = new Material(shader) { color = new Color(.32f, .29f, .24f) };
        }
        stone.GetComponent<Renderer>().sharedMaterial = stoneMaterial;
        var flight = stone.AddComponent<StoneFlight>();
        flight.owner = owner; flight.origin = origin; flight.velocity = velocity;
        flight.duration = duration; flight.hearingRange = hearingRange;
        flight.enemyWaitDuration = Mathf.Max(0f, enemyWaitDuration);
        flight.collisionMask = mask; flight.impactClip = clip;
        return flight;
    }

    void Update()
    {
        if (landed) return;
        float next = Mathf.Min(age + Time.deltaTime, duration);
        // Keep sweeps small even when the frame rate drops.
        while (age < next)
        {
            float end = Mathf.Min(next, age + Step);
            Vector3 from = Position(origin, velocity, age), to = Position(origin, velocity, end);
            if (Sweep(from, to, owner, collisionMask, out RaycastHit hit))
            {
                transform.position = hit.point + hit.normal * Radius;
                Land(hit.point);
                return;
            }
            float stepTime = end - age;
            age = end;
            transform.position = to;
            transform.Rotate(new Vector3(170, 240, 90) * stepTime, Space.Self);
        }
        if (age >= duration) Destroy(gameObject); // No imaginary landing sound if the ground disappeared.
    }

    void Land(Vector3 position)
    {
        if (landed) return;
        landed = true;
        Sounds.MakeSound(new Sound(position, hearingRange, Sound.SoundType.Interesting,
            inspectionDuration: enemyWaitDuration));
        var audio = gameObject.AddComponent<AudioSource>();
        SixPathStudios.SettingsUI.SettingsPreferences.RouteNewEffect(audio);
        audio.spatialBlend = 1f; audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = 1f; audio.maxDistance = hearingRange;
        audio.PlayOneShot(impactClip != null ? impactClip : ImpactSound());
        Destroy(gameObject, 3f);
    }

    static AudioClip ImpactSound()
    {
        if (fallbackImpact != null) return fallbackImpact;
        // A short dry stone tap is available even in older scenes without an assigned SFX asset.
        const int rate = 22050;
        float[] samples = new float[3308];
        var random = new System.Random(41);
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            samples[i] = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-65f * t) * .55f +
                Mathf.Sin(2f * Mathf.PI * 760f * t) * Mathf.Exp(-100f * t) * .25f;
        }
        fallbackImpact = AudioClip.Create("Stone Impact", samples.Length, 1, rate, false);
        fallbackImpact.SetData(samples, 0);
        return fallbackImpact;
    }
}
