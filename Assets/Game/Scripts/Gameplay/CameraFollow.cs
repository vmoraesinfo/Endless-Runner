using UnityEngine;

/// <summary>Câmera atrás e acima do carro, abre o FOV com a velocidade/nitro e treme na batida.</summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 6.5f, -10.5f);
    public float lookAhead = 9f;
    public float lookHeight = 1.2f;
    [Range(0f, 1f)] public float followX = 0.55f;
    public float smoothX = 8f;
    public float baseFov = 60f;
    public float maxFov = 77f;
    public float boostFov = 12f;

    [Tooltip("Linhas de velocidade ligadas durante o nitro (opcional).")]
    public ParticleSystem speedLines;
    [Tooltip("Tremida leve da câmera em alta velocidade (metros).")]
    public float speedRumble = 0.045f;
    float linesRate = -1f;

    Camera cam;
    float x;
    float shakeTime;
    float shakeStrength;
    float speed01;
    bool boost;
    float kick;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    /// <summary>speed01: 0 = velocidade inicial, 1 = máxima.</summary>
    public void SetSpeed01(float value) => speed01 = value;

    public void SetBoost(bool on) => boost = on;

    /// <summary>
    /// Linhas de velocidade: cheias no nitro e, sem nitro, aparecendo aos poucos a partir de 15% da velocidade máxima
    /// (sensação de velocidade crescente ao longo da corrida).
    /// </summary>
    void UpdateSpeedLines()
    {
        if (speedLines == null) return;
        var em = speedLines.emission;
        if (linesRate < 0f) linesRate = em.rateOverTimeMultiplier;
        float k = boost ? 1f : Mathf.InverseLerp(0.15f, 1f, speed01) * 0.45f;
        em.rateOverTimeMultiplier = linesRate * k;
        if (k > 0.01f && !speedLines.isPlaying) speedLines.Play();
        else if (k <= 0.01f && speedLines.isPlaying) speedLines.Stop();
    }

    /// <summary>Pequeno "soco" de FOV, usado no raspão.</summary>
    public void Kick(float amount) => kick = Mathf.Max(kick, amount);

    public void Shake(float duration, float strength)
    {
        shakeTime = duration;
        shakeStrength = strength;
    }

    bool orbiting;
    float orbitAngle;
    float orbitBlend;

    /// <summary>Câmera cinematográfica da batida: gira em volta do carro (tempo real, funciona em câmera lenta).</summary>
    public void StartOrbit()
    {
        orbiting = true;
        if (speedLines != null) speedLines.Stop();
        orbitAngle = 0f;
        orbitBlend = 0f;
    }

    public void StopOrbit() => orbiting = false;

    void LateUpdate()
    {
        if (target == null) return;

        if (orbiting)
        {
            float dt = Time.unscaledDeltaTime;
            orbitAngle += 55f * dt;
            orbitBlend = Mathf.Min(1f, orbitBlend + dt * 2.5f);
            Vector3 center = target.position + Vector3.up * 0.8f;
            Vector3 around = Quaternion.Euler(0f, 150f + orbitAngle, 0f) * new Vector3(0f, 0f, 7.5f) + Vector3.up * 3f;
            transform.position = Vector3.Lerp(transform.position, center + around, orbitBlend * 0.25f + 0.05f);
            transform.LookAt(center);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, dt * 3f);
            return;
        }

        kick = Mathf.MoveTowards(kick, 0f, Time.unscaledDeltaTime * 20f);
        UpdateSpeedLines();
        if (cam != null)
        {
            float fov = Mathf.Lerp(baseFov, maxFov, speed01) + (boost ? boostFov : 0f) + kick;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 4f * Time.deltaTime);
        }

        x = Mathf.Lerp(x, target.position.x * followX, smoothX * Time.deltaTime);
        Vector3 basePos = new Vector3(x, target.position.y, target.position.z);
        Vector3 pos = basePos + offset;

        // Vibração sutil que cresce com a velocidade (o carro "treme" de tão rápido).
        float rumble = speedRumble * (boost ? 1.6f : Mathf.InverseLerp(0.3f, 1f, speed01));
        if (rumble > 0f)
        {
            float t = Time.time * 23f;
            pos += new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * rumble);
        }

        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            pos += Random.insideUnitSphere * shakeStrength;
        }

        transform.position = pos;
        transform.LookAt(basePos + new Vector3(0f, lookHeight, lookAhead));
    }
}
