using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Quarta parte do GameBuilder: conteúdo do evento de Natal (presentes, luzes, bonecos de neve, neve caindo)
/// e os carros exclusivos (Picape do Noel e Lenda Dourada).
/// Tudo que é do Natal leva <see cref="SeasonalObject"/> e some sozinho fora da época.
/// </summary>
public static partial class GameBuilder
{
    const string ExclusiveDir = PrefabDir + "/Cars";

    // Carros exclusivos: entram no fim da garagem (os índices dos carros antigos não mudam).
    static readonly (string path, string name, string exclusive, int paint)[] ExclusiveCars =
    {
        (ExclusiveDir + "/SantaPickup.prefab", "Picape do Noel", "natal", 1),
        (ExclusiveDir + "/GoldenLegend.prefab", "Lenda Dourada", "calendario", 5),
        (ExclusiveDir + "/BeachJeep.prefab", "Jipe da Praia", "verao", 2),
    };

    class XmasMats { public Material red, green, gold, white, orange, black, bulbRed, bulbGreen, bulbGold, bulbBlue, snow; }
    static XmasMats xmas;

    static XmasMats XmasMaterials()
    {
        if (xmas != null && xmas.red != null) return xmas;
        xmas = new XmasMats
        {
            red = Mat("GiftRed", new Color(0.85f, 0.12f, 0.15f), null, null, null, 0.5f, 0f, new Color(0.25f, 0f, 0f)),
            green = Mat("GiftGreen", new Color(0.12f, 0.6f, 0.25f), null, null, null, 0.5f, 0f, new Color(0f, 0.15f, 0.04f)),
            gold = Mat("GiftRibbon", new Color(1f, 0.82f, 0.2f), null, null, null, 0.8f, 0.6f, new Color(0.45f, 0.32f, 0f)),
            white = Mat("SnowWhite", new Color(0.97f, 0.98f, 1f), null, null, null, 0.2f),
            orange = Mat("CarrotOrange", new Color(1f, 0.5f, 0.1f), null, null, null, 0.2f),
            black = Mat("CoalBlack", new Color(0.08f, 0.08f, 0.1f), null, null, null, 0.3f),
            bulbRed = Mat("BulbRed", new Color(1f, 0.2f, 0.2f), null, null, null, 0.6f, 0f, new Color(3f, 0.3f, 0.3f)),
            bulbGreen = Mat("BulbGreen", new Color(0.2f, 1f, 0.35f), null, null, null, 0.6f, 0f, new Color(0.3f, 3f, 0.5f)),
            bulbGold = Mat("BulbGold", new Color(1f, 0.85f, 0.3f), null, null, null, 0.6f, 0f, new Color(3f, 2.2f, 0.4f)),
            bulbBlue = Mat("BulbBlue", new Color(0.3f, 0.6f, 1f), null, null, null, 0.6f, 0f, new Color(0.4f, 1.2f, 3f)),
            snow = Mat("Snowflake", Color.white, null, null, null, 0f, 0f, new Color(1.2f, 1.2f, 1.3f)),
        };
        return xmas;
    }

    // ---------------------------------------------------------------- presentes

    /// <summary>Caixa de presente com fita em cruz e laço. Tamanho ~1 (cabe no lugar da moeda).</summary>
    static Transform Gift(Transform parent, string name, Material box, float size)
    {
        var x = XmasMaterials();
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        Primitive(PrimitiveType.Cube, "Box", g, box, Vector3.zero, Vector3.one * size);
        Primitive(PrimitiveType.Cube, "RibbonX", g, x.gold, Vector3.zero, new Vector3(size * 1.02f, size * 1.02f, size * 0.18f));
        Primitive(PrimitiveType.Cube, "RibbonZ", g, x.gold, Vector3.zero, new Vector3(size * 0.18f, size * 1.02f, size * 1.02f));
        Primitive(PrimitiveType.Cube, "BowL", g, x.gold, new Vector3(-size * 0.15f, size * 0.6f, 0), new Vector3(size * 0.28f, size * 0.2f, size * 0.12f), new Vector3(0, 0, 30f));
        Primitive(PrimitiveType.Cube, "BowR", g, x.gold, new Vector3(size * 0.15f, size * 0.6f, 0), new Vector3(size * 0.28f, size * 0.2f, size * 0.12f), new Vector3(0, 0, -30f));
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        return g;
    }

    /// <summary>Visual de presente dentro da moeda (o Coin troca sozinho no Natal).</summary>
    static void AddGiftToCoin(GameObject coinRoot, GameObject coinVisual)
    {
        var coin = coinRoot.GetComponent<Coin>();
        coin.coinVisual = coinVisual;
        var gift = Gift(coinRoot.transform, "Gift", XmasMaterials().red, 0.85f);
        gift.localRotation = Quaternion.Euler(0f, 45f, 0f);
        gift.gameObject.SetActive(false);
        coin.giftVisual = gift.gameObject;
    }

    // ---------------------------------------------------------------- estrada de Natal

    /// <summary>Pisca-pisca nos postes da mureta e um enfeite sorteado (boneco de neve, pinheiro com estrela, presentes).</summary>
    static void AddXmasDecor(Transform segment, RoadSegment seg, float len)
    {
        var x = XmasMaterials();
        var root = new GameObject("Xmas").transform;
        root.SetParent(segment, false);
        root.gameObject.AddComponent<SeasonalObject>();

        var bulbs = new[] { x.bulbRed, x.bulbGreen, x.bulbGold, x.bulbBlue };
        int n = 0;
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 8; i++)
            {
                var b = Primitive(PrimitiveType.Sphere, $"Bulb{n}", root, bulbs[n % bulbs.Length], new Vector3(side * 6.4f, 0.9f, i * 3f + 1.5f), Vector3.one * 0.22f);
                b.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                n++;
            }

        var slots = new List<Transform>(seg.variantSlots);
        foreach (float side in new[] { -1f, 1f })
        {
            var slot = new GameObject("XmasSlot" + (side < 0 ? "L" : "R")).transform;
            slot.SetParent(root, false);
            slot.localPosition = new Vector3(side * (side < 0 ? 9f : 10.5f), 0f, side < 0 ? 8f : 18f);

            var snowman = new GameObject("Snowman").transform;
            snowman.SetParent(slot, false);
            Primitive(PrimitiveType.Sphere, "Bottom", snowman, x.white, new Vector3(0, 0.75f, 0), Vector3.one * 1.5f);
            Primitive(PrimitiveType.Sphere, "Middle", snowman, x.white, new Vector3(0, 1.85f, 0), Vector3.one * 1.1f);
            Primitive(PrimitiveType.Sphere, "Head", snowman, x.white, new Vector3(0, 2.7f, 0), Vector3.one * 0.75f);
            Primitive(PrimitiveType.Cylinder, "Nose", snowman, x.orange, new Vector3(0, 2.7f, -0.45f), new Vector3(0.1f, 0.22f, 0.1f), new Vector3(90f, 0, 0));
            Primitive(PrimitiveType.Cylinder, "HatBrim", snowman, x.black, new Vector3(0, 3.02f, 0), new Vector3(0.75f, 0.03f, 0.75f));
            Primitive(PrimitiveType.Cylinder, "Hat", snowman, x.black, new Vector3(0, 3.3f, 0), new Vector3(0.5f, 0.28f, 0.5f));
            Primitive(PrimitiveType.Cube, "Scarf", snowman, x.red, new Vector3(0, 2.35f, 0), new Vector3(0.85f, 0.15f, 0.85f));
            snowman.localRotation = Quaternion.Euler(0, side < 0 ? 140f : -140f, 0);

            var tree = new GameObject("XmasTree").transform;
            tree.SetParent(slot, false);
            Primitive(PrimitiveType.Cylinder, "Trunk", tree, Mat("Trunk", new Color(0.42f, 0.28f, 0.17f), null, null, null, 0f), new Vector3(0, 0.5f, 0), new Vector3(0.4f, 0.5f, 0.4f));
            Primitive(PrimitiveType.Cube, "L1", tree, x.green, new Vector3(0, 1.6f, 0), new Vector3(2.6f, 1.2f, 2.6f), new Vector3(0, 45f, 0));
            Primitive(PrimitiveType.Cube, "L2", tree, x.green, new Vector3(0, 2.6f, 0), new Vector3(1.9f, 1.1f, 1.9f), new Vector3(0, 20f, 0));
            Primitive(PrimitiveType.Cube, "L3", tree, x.green, new Vector3(0, 3.5f, 0), new Vector3(1.1f, 1f, 1.1f), new Vector3(0, 65f, 0));
            Primitive(PrimitiveType.Cube, "Star", tree, x.bulbGold, new Vector3(0, 4.25f, 0), Vector3.one * 0.45f, new Vector3(0, 0, 45f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                float h = 1.4f + (i % 3) * 0.9f;
                float r = 1.3f - (i % 3) * 0.35f;
                Primitive(PrimitiveType.Sphere, "Ball" + i, tree, bulbs[i % bulbs.Length], new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), Vector3.one * 0.25f);
            }

            var pile = new GameObject("GiftPile").transform;
            pile.SetParent(slot, false);
            Gift(pile, "G1", x.red, 1.1f).localPosition = new Vector3(0, 0.55f, 0);
            Gift(pile, "G2", x.green, 0.8f).localPosition = new Vector3(1f, 0.4f, 0.3f);
            var g3 = Gift(pile, "G3", Mat("GiftBlue", new Color(0.2f, 0.4f, 0.9f), null, null, null, 0.5f), 0.7f);
            g3.localPosition = new Vector3(0.2f, 1.45f, 0.1f);
            g3.localRotation = Quaternion.Euler(0, 25f, 0);

            new GameObject("Empty").transform.SetParent(slot, false); // às vezes nada, para não poluir
            slots.Add(slot);
        }
        seg.variantSlots = slots.ToArray();
    }

    /// <summary>Neve caindo: partículas na frente da câmera (ou da vitrine da garagem), só no Natal.</summary>
    static ParticleSystem BuildSnow(Transform parent, Vector3 localPos, Vector3 box, float fall, float drift)
    {
        var ps = BuildBurst("Snow", parent, XmasMaterials().snow, Color.white, 0.12f, 0f, 0f);
        ps.gameObject.AddComponent<SeasonalObject>();
        ps.transform.localPosition = localPos;
        ps.transform.localRotation = Quaternion.identity;
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 5f;
        main.startLifetime = 3f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 500;
        main.prewarm = true;
        var em = ps.emission;
        em.SetBursts(new ParticleSystem.Burst[0]);
        em.rateOverTime = 140f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        vel.y = new ParticleSystem.MinMaxCurve(-fall * 1.2f, -fall * 0.8f);
        vel.z = new ParticleSystem.MinMaxCurve(-drift, -drift * 0.6f);
        var size = ps.sizeOverLifetime;
        size.enabled = false;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        r.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    // ---------------------------------------------------------------- carros exclusivos

    static void BuildExclusiveCars()
    {
        EnsureFolder(ExclusiveDir);
        var x = XmasMaterials();

        // Picape do Noel: picape vermelha com presentes na caçamba e pisca-pisca.
        var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(AwbDir + "/Pick Up_11.prefab");
        if (pickup != null)
        {
            var root = new GameObject("SantaPickup");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(pickup, root.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            Bounds b = RendererBounds(model);
            float len = b.size.z;
            float s = len * 0.11f;
            var load = new GameObject("Gifts").transform;
            load.SetParent(root.transform, false);
            // Caçamba: terço de trás do carro, um pouco acima do meio da altura.
            float bed = b.min.y + b.size.y * 0.5f;
            float zBack = b.min.z + len * 0.2f;
            Gift(load, "G1", x.green, s).localPosition = new Vector3(b.center.x - s * 0.6f, bed + s * 0.5f, zBack);
            Gift(load, "G2", x.bulbGold, s * 0.85f).localPosition = new Vector3(b.center.x + s * 0.6f, bed + s * 0.42f, zBack + s * 0.2f);
            var g3 = Gift(load, "G3", x.white, s * 0.8f);
            g3.localPosition = new Vector3(b.center.x, bed + s * 1.35f, zBack + s * 0.1f);
            g3.localRotation = Quaternion.Euler(0, 30f, 0);
            Gift(load, "G4", x.red, s * 0.75f).localPosition = new Vector3(b.center.x, bed + s * 0.38f, zBack + s * 1.1f);
            // Luzinhas no teto.
            var bulbs = new[] { x.bulbRed, x.bulbGreen, x.bulbGold, x.bulbBlue };
            for (int i = 0; i < 6; i++)
                Primitive(PrimitiveType.Sphere, "Bulb" + i, root.transform, bulbs[i % 4],
                    new Vector3(b.center.x + (i - 2.5f) * b.size.x * 0.13f, b.max.y + s * 0.05f, b.center.z + len * 0.05f), Vector3.one * s * 0.25f);
            PrefabUtility.SaveAsPrefabAsset(root, ExclusiveCars[0].path);
            Object.DestroyImmediate(root);
        }
        else Debug.LogWarning("[GameBuilder] Picape do pack Awb não encontrada; Picape do Noel não criada.");

        // Lenda Dourada: hiper esportivo pintado de dourado (pintura de fábrica) com aerofólio.
        var hyper = AssetDatabase.LoadAssetAtPath<GameObject>(UnityCarsDir + "/Car3.prefab");
        if (hyper != null)
        {
            var root = new GameObject("GoldenLegend");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(hyper, root.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            PrefabUtility.SaveAsPrefabAsset(root, ExclusiveCars[1].path);
            Object.DestroyImmediate(root);
        }
        else Debug.LogWarning("[GameBuilder] Car3 não encontrado; Lenda Dourada não criada.");

        BuildBeachJeep(ExclusiveCars[2].path);
    }
}
