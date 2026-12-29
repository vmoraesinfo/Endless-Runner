using System;
using UnityEngine;

/// <summary>
/// Troca a paisagem a cada `biomeLength` metros (Campo → Deserto → Neve → Noite → ...),
/// fazendo uma transição suave de céu, neblina, luz e cores do chão/árvores.
/// Trabalha em cópias dos materiais para não alterar os assets do projeto.
/// </summary>
[DefaultExecutionOrder(100)]
public class BiomeManager : MonoBehaviour
{
    [Serializable]
    public class Biome
    {
        public string name;
        public Color sky;
        public Color ground;
        public bool groundTexture;
        public Color leaves;
        public Color leavesDark;
        public Color light = Color.white;
        public float lightIntensity = 1.3f;
        public Color ambient = new Color(0.7f, 0.75f, 0.85f);

        // Céu (shader TiraTinta/Sky). `sky` acima é a cor do horizonte e da neblina.
        public Color zenith = new Color(0.14f, 0.45f, 0.88f);
        public Color hills = new Color(0.3f, 0.56f, 0.48f);
        public Color sunColor = new Color(1f, 0.93f, 0.5f);
        [Tooltip("Direção, altura e raio em graus. À noite vira lua.")]
        public Vector3 sun = new Vector3(-9f, 9f, 1.5f);
        [Tooltip("Alfa = quantidade de nuvem.")]
        public Color clouds = new Color(1f, 1f, 1f, 0.95f);
        public float stars;
        public float hillHeight = 1f;
        public float city;

        public static Biome Mix(Biome a, Biome b, float k) => new Biome
        {
            name = b.name,
            sky = Color.Lerp(a.sky, b.sky, k),
            ground = Color.Lerp(a.ground, b.ground, k),
            // A textura de grama só fica no bioma que usa; nos outros o chão é cor sólida (estilo low-poly).
            groundTexture = k < 0.5f ? a.groundTexture : b.groundTexture,
            leaves = Color.Lerp(a.leaves, b.leaves, k),
            leavesDark = Color.Lerp(a.leavesDark, b.leavesDark, k),
            light = Color.Lerp(a.light, b.light, k),
            lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, k),
            ambient = Color.Lerp(a.ambient, b.ambient, k),
            zenith = Color.Lerp(a.zenith, b.zenith, k),
            hills = Color.Lerp(a.hills, b.hills, k),
            sunColor = Color.Lerp(a.sunColor, b.sunColor, k),
            sun = Vector3.Lerp(a.sun, b.sun, k),
            clouds = Color.Lerp(a.clouds, b.clouds, k),
            stars = Mathf.Lerp(a.stars, b.stars, k),
            hillHeight = Mathf.Lerp(a.hillHeight, b.hillHeight, k),
            city = Mathf.Lerp(a.city, b.city, k),
        };
    }

    public Transform track;
    public Camera cam;
    public Light sun;
    public Material grass, leaves, leavesDark;
    public Material skyMaterial;
    public float biomeLength = 1200f;
    public float transitionSeconds = 2.5f;

    public Biome[] biomes =
    {
        new Biome { name = "CAMPO", sky = new Color(0.62f, 0.80f, 0.95f), ground = new Color(0.75f, 0.9f, 0.7f), groundTexture = true,
            leaves = new Color(0.30f, 0.62f, 0.25f), leavesDark = new Color(0.16f, 0.45f, 0.26f) },
        new Biome { name = "DESERTO", sky = new Color(0.98f, 0.80f, 0.55f), ground = new Color(0.90f, 0.74f, 0.48f),
            leaves = new Color(0.55f, 0.62f, 0.25f), leavesDark = new Color(0.35f, 0.55f, 0.30f),
            zenith = new Color(0.25f, 0.55f, 0.85f), hills = new Color(0.78f, 0.42f, 0.24f), hillHeight = 1.1f, clouds = new Color(1f, 0.97f, 0.9f, 0.7f),
            light = new Color(1f, 0.88f, 0.7f), lightIntensity = 1.45f, ambient = new Color(0.85f, 0.75f, 0.65f) },
        new Biome { name = "NEVE", sky = new Color(0.80f, 0.86f, 0.93f), ground = new Color(0.93f, 0.95f, 0.98f),
            leaves = new Color(0.85f, 0.9f, 0.95f), leavesDark = new Color(0.20f, 0.38f, 0.32f),
            zenith = new Color(0.36f, 0.58f, 0.86f), hills = new Color(0.55f, 0.68f, 0.86f), hillHeight = 1.3f, sunColor = new Color(1f, 0.97f, 0.85f),
            light = new Color(0.9f, 0.95f, 1f), lightIntensity = 1.2f, ambient = new Color(0.75f, 0.8f, 0.9f) },
        new Biome { name = "NOITE", sky = new Color(0.07f, 0.08f, 0.20f), ground = new Color(0.12f, 0.22f, 0.16f),
            leaves = new Color(0.10f, 0.25f, 0.18f), leavesDark = new Color(0.06f, 0.18f, 0.14f),
            zenith = new Color(0.02f, 0.02f, 0.1f), hills = new Color(0.03f, 0.06f, 0.14f), sunColor = new Color(0.98f, 0.96f, 0.82f),
            clouds = new Color(0.25f, 0.28f, 0.45f, 0.35f), stars = 1f,
            light = new Color(0.55f, 0.6f, 1f), lightIntensity = 0.45f, ambient = new Color(0.25f, 0.28f, 0.45f) },
    };

    public event Action<string> BiomeChanged;

    /// <summary>Paisagem mostrada agora (no meio da transição é a mistura das duas).</summary>
    public Biome Now { get; private set; }

    Material grassRt, leavesRt, leavesDarkRt, skyRt;
    Texture grassTex;
    int current = -1;
    Biome from, to;
    float blend = 1f;

    void Start()
    {
        grassRt = new Material(grass);
        leavesRt = new Material(leaves);
        leavesDarkRt = new Material(leavesDark);
        grassTex = grass.GetTexture("_BaseMap");
        if (skyMaterial != null)
        {
            skyRt = new Material(skyMaterial);
            cam.GetComponent<Skybox>().material = skyRt;
        }

        // Os segmentos já foram instanciados pelo TrackGenerator (Start dele roda antes por ordem de execução).
        foreach (var r in track.GetComponentsInChildren<Renderer>(true))
        {
            var m = r.sharedMaterial;
            if (m == grass) r.sharedMaterial = grassRt;
            else if (m == leaves) r.sharedMaterial = leavesRt;
            else if (m == leavesDark) r.sharedMaterial = leavesDarkRt;
        }

        current = 0;
        from = to = biomes[0];
        Apply(to);
    }

    void OnDestroy()
    {
        Destroy(grassRt);
        Destroy(leavesRt);
        Destroy(leavesDarkRt);
        Destroy(skyRt);
    }

    /// <summary>Chamado pelo GameManager com a distância percorrida na corrida.</summary>
    public void UpdateDistance(float distance)
    {
        int index = Mathf.FloorToInt(distance / biomeLength) % biomes.Length;
        if (index != current && current >= 0)
        {
            from = Now;
            to = biomes[index];
            current = index;
            blend = 0f;
            BiomeChanged?.Invoke(to.name);
        }

        if (blend < 1f)
        {
            blend = Mathf.Min(1f, blend + Time.deltaTime / transitionSeconds);
            Apply(Biome.Mix(from, to, Mathf.SmoothStep(0f, 1f, blend)));
        }
    }

    void Apply(Biome b)
    {
        Now = b;
        cam.backgroundColor = b.sky;
        RenderSettings.fogColor = b.sky;
        grassRt.SetColor("_BaseColor", b.ground);
        grassRt.SetTexture("_BaseMap", b.groundTexture ? grassTex : null);
        leavesRt.SetColor("_BaseColor", b.leaves);
        leavesDarkRt.SetColor("_BaseColor", b.leavesDark);
        sun.color = b.light;
        sun.intensity = b.lightIntensity;
        RenderSettings.ambientSkyColor = b.ambient;
        RenderSettings.ambientEquatorColor = b.ambient * 0.8f;

        if (skyRt == null) return;
        skyRt.SetColor("_Horizon", b.sky);
        skyRt.SetColor("_Zenith", b.zenith);
        skyRt.SetColor("_SunColor", b.sunColor);
        skyRt.SetVector("_Sun", b.sun);
        skyRt.SetColor("_CloudColor", b.clouds);
        skyRt.SetColor("_HillColor", b.hills);
        skyRt.SetFloat("_Stars", b.stars);
        skyRt.SetFloat("_Hills", b.hillHeight);
        skyRt.SetFloat("_City", b.city);
    }
}
