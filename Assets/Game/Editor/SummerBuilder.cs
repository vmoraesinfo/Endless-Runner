using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Quinta parte do GameBuilder: conteúdo do evento de verão (cocos, mar, coqueiros, guarda-sóis, pranchas)
/// e o Jipe da Praia. Tudo leva <see cref="SeasonalObject"/> e some sozinho fora da época.
/// </summary>
public static partial class GameBuilder
{
    class SummerMats { public Material coco, pulp, husk, red, white, yellow, cyan, pole, sea, foam; }
    static SummerMats summer;

    static SummerMats SummerMaterials()
    {
        if (summer != null && summer.coco != null) return summer;
        summer = new SummerMats
        {
            coco = Mat("CocoGreen", new Color(0.35f, 0.8f, 0.2f), null, null, null, 0.5f, 0f, new Color(0.06f, 0.18f, 0.02f)),
            pulp = Mat("CocoPulp", new Color(1f, 0.99f, 0.93f), null, null, null, 0.3f, 0f, new Color(0.3f, 0.3f, 0.27f)),
            husk = Mat("CocoBrown", new Color(0.4f, 0.24f, 0.12f), null, null, null, 0.1f),
            red = Mat("BeachRed", new Color(0.96f, 0.22f, 0.25f), null, null, null, 0.3f),
            white = Mat("BeachWhite", new Color(0.98f, 0.98f, 0.96f), null, null, null, 0.3f),
            yellow = Mat("BeachYellow", new Color(1f, 0.83f, 0.08f), null, null, null, 0.3f),
            cyan = Mat("BeachCyan", new Color(0.05f, 0.75f, 0.85f), null, null, null, 0.3f),
            pole = Mat("BeachPole", new Color(0.8f, 0.78f, 0.72f), null, null, null, 0.3f),
            sea = Mat("Sea", new Color(0.05f, 0.6f, 0.75f), null, null, null, 0.7f),
            foam = Mat("SeaFoam", new Color(0.92f, 0.98f, 1f), null, null, null, 0.2f),
        };
        return summer;
    }

    static void NoShadows(Transform t)
    {
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------------------------------------------------------------- peças

    /// <summary>Visual de coco verde com canudo e sombrinha dentro da moeda (o Coin troca sozinho no verão).</summary>
    static void AddCoconutToCoin(GameObject coinRoot)
    {
        var s = SummerMaterials();
        var c = new GameObject("Coconut").transform;
        c.SetParent(coinRoot.transform, false);
        Primitive(PrimitiveType.Sphere, "Shell", c, s.coco, Vector3.zero, new Vector3(1.05f, 1.1f, 1.05f));
        Primitive(PrimitiveType.Cylinder, "Pulp", c, s.pulp, new Vector3(0, 0.46f, 0), new Vector3(0.62f, 0.05f, 0.62f));
        Primitive(PrimitiveType.Cylinder, "Straw", c, s.red, new Vector3(0.16f, 0.75f, 0), new Vector3(0.09f, 0.32f, 0.09f), new Vector3(0, 0, -18f));
        Primitive(PrimitiveType.Cylinder, "Parasol", c, s.yellow, new Vector3(-0.2f, 0.82f, 0), new Vector3(0.5f, 0.03f, 0.5f), new Vector3(0, 0, 22f));
        NoShadows(c);
        c.gameObject.SetActive(false);
        coinRoot.GetComponent<Coin>().coconutVisual = c.gameObject;
    }

    /// <summary>Junta as peças de cada material numa malha só (asset em Prefabs/), para o coqueiro custar 2 desenhos em vez de 12.</summary>
    static Dictionary<Material, Mesh> palmMeshes;

    static Dictionary<Material, Mesh> PalmMeshes(Material trunk, Material leaves)
    {
        if (palmMeshes != null && palmMeshes.Count == 2 && palmMeshes.Values.All(m => m != null)) return palmMeshes;
        var temp = new GameObject("PalmTemp").transform;
        // Tronco em 4 gomos, cada um mais inclinado que o anterior.
        Vector3 at = Vector3.zero;
        for (int i = 0; i < 4; i++)
        {
            var rot = Quaternion.Euler(0, 0, -4f - i * 5f);
            Vector3 half = rot * Vector3.up * 0.72f;
            float w = 0.5f - i * 0.06f;
            Primitive(PrimitiveType.Cylinder, "T" + i, temp, trunk, at + half, new Vector3(w, 0.76f, w), rot.eulerAngles);
            at += half * 2f;
        }
        // Copa: 8 folhas em duas partes, a ponta caindo.
        for (int i = 0; i < 8; i++)
        {
            var yaw = Quaternion.Euler(0, i * 45f + (i % 2) * 8f, 0);
            float lift = i % 2 == 0 ? 12f : -8f;
            var inner = yaw * Quaternion.Euler(-lift, 0, 0);
            Vector3 mid = at + inner * new Vector3(0, 0, 1.5f);
            Primitive(PrimitiveType.Cube, "La" + i, temp, leaves, at + inner * new Vector3(0, 0, 0.8f), new Vector3(0.62f, 0.09f, 1.6f), inner.eulerAngles);
            var outer = yaw * Quaternion.Euler(38f - lift * 0.5f, 0, 0);
            Primitive(PrimitiveType.Cube, "Lb" + i, temp, leaves, mid + outer * new Vector3(0, 0, 0.75f), new Vector3(0.46f, 0.08f, 1.6f), outer.eulerAngles);
        }

        palmMeshes = new Dictionary<Material, Mesh>();
        foreach (var group in temp.GetComponentsInChildren<MeshFilter>().GroupBy(f => f.GetComponent<MeshRenderer>().sharedMaterial))
        {
            var mesh = new Mesh();
            mesh.CombineMeshes(group.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = f.transform.localToWorldMatrix }).ToArray(), true, true);
            string path = $"{PrefabDir}/Palm{(group.Key == trunk ? "Trunk" : "Leaves")}.asset";
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (asset == null) { AssetDatabase.CreateAsset(mesh, path); asset = mesh; }
            else { EditorUtility.CopySerialized(mesh, asset); Object.DestroyImmediate(mesh); }
            palmMeshes[group.Key] = asset;
        }
        Object.DestroyImmediate(temp.gameObject);
        return palmMeshes;
    }

    /// <summary>Coqueiro de uns 7 m. Usa o material das folhas do jogo, então escurece junto com a paisagem.</summary>
    static Transform Palm(Transform parent, string name, Material trunk, Material leaves)
    {
        var palm = new GameObject(name).transform;
        palm.SetParent(parent, false);
        foreach (var part in PalmMeshes(trunk, leaves))
        {
            var go = new GameObject(part.Value.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(palm, false);
            go.GetComponent<MeshFilter>().sharedMesh = part.Value;
            go.GetComponent<MeshRenderer>().sharedMaterial = part.Key;
        }
        return palm;
    }

    /// <summary>Prancha de surfe em pé, com listra. Comprimento 2.6.</summary>
    static Transform Surfboard(Transform parent, string name, Material body, Material stripe)
    {
        var b = new GameObject(name).transform;
        b.SetParent(parent, false);
        Primitive(PrimitiveType.Sphere, "Body", b, body, Vector3.zero, new Vector3(0.72f, 2.6f, 0.13f));
        Primitive(PrimitiveType.Sphere, "Stripe", b, stripe, Vector3.zero, new Vector3(0.2f, 2.5f, 0.15f));
        return b;
    }

    // ---------------------------------------------------------------- estrada

    /// <summary>Mar do lado direito, coqueiros no lugar das árvores e enfeites de praia sorteados.</summary>
    static void AddSummerDecor(Transform segment, RoadSegment seg, Mats m, float len)
    {
        var s = SummerMaterials();
        var root = new GameObject("Summer").transform;
        root.SetParent(segment, false);
        root.gameObject.AddComponent<SeasonalObject>().season = SeasonKind.Summer;

        Primitive(PrimitiveType.Quad, "Sea", root, s.sea, new Vector3(37.5f, 0.01f, len / 2f), new Vector3(41f, len, 1f), new Vector3(90f, 0f, 0f));
        Primitive(PrimitiveType.Quad, "Foam", root, s.foam, new Vector3(16.8f, 0.02f, len / 2f), new Vector3(0.9f, len, 1f), new Vector3(90f, 0f, 0f));

        var palms = new List<Transform>();
        for (int i = 0; i < 7; i++) palms.Add(Palm(root, "Palm" + i, m.trunk, m.leaves));
        seg.summerDecorations = palms.ToArray();

        var slots = new List<Transform>(seg.variantSlots);
        foreach (float side in new[] { -1f, 1f })
        {
            var slot = new GameObject("BeachSlot" + (side < 0 ? "L" : "R")).transform;
            slot.SetParent(root, false);
            slot.localPosition = new Vector3(side * (side < 0 ? 9f : 10.5f), 0f, side < 0 ? 8f : 18f);

            // Guarda-sol com toalha e bola.
            var parasol = new GameObject("Parasol").transform;
            parasol.SetParent(slot, false);
            Primitive(PrimitiveType.Cylinder, "Pole", parasol, s.pole, new Vector3(0, 1.3f, 0), new Vector3(0.1f, 1.3f, 0.1f));
            Primitive(PrimitiveType.Sphere, "Top", parasol, side < 0 ? s.red : s.cyan, new Vector3(0, 2.5f, 0), new Vector3(3.2f, 1.1f, 3.2f));
            Primitive(PrimitiveType.Sphere, "Cap", parasol, s.white, new Vector3(0, 2.72f, 0), new Vector3(1.9f, 0.8f, 1.9f));
            Primitive(PrimitiveType.Cube, "Towel", parasol, s.yellow, new Vector3(side * 1.2f, 0.04f, -0.4f), new Vector3(1f, 0.05f, 2.2f), new Vector3(0, 12f, 0));
            Primitive(PrimitiveType.Sphere, "Ball", parasol, s.white, new Vector3(-side * 1.1f, 0.4f, -1.2f), Vector3.one * 0.8f);
            Primitive(PrimitiveType.Sphere, "BallBand", parasol, s.red, new Vector3(-side * 1.1f, 0.4f, -1.2f), new Vector3(0.84f, 0.3f, 0.84f), new Vector3(25f, 0, 20f));

            // Três pranchas fincadas na areia.
            var boards = new GameObject("Boards").transform;
            boards.SetParent(slot, false);
            var pairs = new[] { (s.yellow, s.red), (s.cyan, s.white), (s.red, s.yellow) };
            for (int i = 0; i < 3; i++)
            {
                var b = Surfboard(boards, "Board" + i, pairs[i].Item1, pairs[i].Item2);
                b.localPosition = new Vector3((i - 1) * 1f, 1.15f, 0);
                b.localRotation = Quaternion.Euler(0, 0, (i - 1) * -7f);
            }

            // Barraca de coco.
            var kiosk = new GameObject("Kiosk").transform;
            kiosk.SetParent(slot, false);
            Primitive(PrimitiveType.Cube, "Counter", kiosk, s.yellow, new Vector3(0, 0.55f, 0), new Vector3(2.6f, 1.1f, 1.4f));
            Primitive(PrimitiveType.Cube, "PostL", kiosk, s.husk, new Vector3(-1.2f, 1.4f, 0), new Vector3(0.14f, 2.8f, 0.14f));
            Primitive(PrimitiveType.Cube, "PostR", kiosk, s.husk, new Vector3(1.2f, 1.4f, 0), new Vector3(0.14f, 2.8f, 0.14f));
            Primitive(PrimitiveType.Cube, "RoofA", kiosk, s.red, new Vector3(0, 2.95f, -0.5f), new Vector3(3.2f, 0.12f, 1.3f), new Vector3(-24f, 0, 0));
            Primitive(PrimitiveType.Cube, "RoofB", kiosk, s.white, new Vector3(0, 2.95f, 0.5f), new Vector3(3.2f, 0.12f, 1.3f), new Vector3(24f, 0, 0));
            for (int i = 0; i < 3; i++)
                Primitive(PrimitiveType.Sphere, "Coco" + i, kiosk, s.coco, new Vector3((i - 1) * 0.65f, 1.35f, -0.25f), Vector3.one * 0.5f);

            new GameObject("Empty").transform.SetParent(slot, false); // às vezes nada, para não poluir
            slots.Add(slot);
        }
        seg.variantSlots = slots.ToArray();
    }

    // ---------------------------------------------------------------- garagem e carro

    /// <summary>Coqueiros e pranchas atrás do carro, na vitrine da garagem.</summary>
    static void BuildSummerShowroom(Transform showroom, float size)
    {
        var s = SummerMaterials();
        var root = new GameObject("Summer").transform;
        root.SetParent(showroom, false);
        root.gameObject.AddComponent<SeasonalObject>().season = SeasonKind.Summer;
        var trunk = Mat("Trunk", new Color(0.42f, 0.28f, 0.17f), null, null, null, 0f);
        foreach (float side in new[] { -1f, 1f })
        {
            var palm = Palm(root, "Palm" + (side < 0 ? "L" : "R"), trunk, s.coco);
            palm.localPosition = new Vector3(side * size * 0.62f, 0, size * 0.75f);
            palm.localScale = Vector3.one * size * 0.13f;
            palm.localRotation = Quaternion.Euler(0, side < 0 ? 0f : 180f, 0);
            var board = Surfboard(root, "Board" + (side < 0 ? "L" : "R"), side < 0 ? s.yellow : s.cyan, side < 0 ? s.red : s.white);
            board.localScale = Vector3.one * size * 0.17f;
            board.localPosition = new Vector3(side * size * 0.42f, size * 0.21f, size * 0.7f);
            board.localRotation = Quaternion.Euler(0, 0, side * -8f);
        }
        NoShadows(root);
    }

    /// <summary>Jipe azul com duas pranchas no teto.</summary>
    static void BuildBeachJeep(string path)
    {
        var jeep = AssetDatabase.LoadAssetAtPath<GameObject>(UnityCarsDir + "/Car8.prefab");
        if (jeep == null) { Debug.LogWarning("[GameBuilder] Car8 não encontrado; Jipe da Praia não criado."); return; }
        var s = SummerMaterials();
        var root = new GameObject("BeachJeep");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(jeep, root.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        Bounds b = RendererBounds(model);
        float k = b.size.z * 0.8f / 2.6f; // prancha com 80% do comprimento do jipe
        for (int i = 0; i < 2; i++)
        {
            float side = i * 2 - 1;
            var board = Surfboard(root.transform, "Board" + i, i == 0 ? s.yellow : s.white, i == 0 ? s.red : s.cyan);
            board.localScale = Vector3.one * k;
            board.localPosition = new Vector3(b.center.x + side * b.size.x * 0.2f, b.max.y + 0.09f * k, b.center.z);
            board.localRotation = Quaternion.Euler(90f, 0, 0);
        }
        foreach (float z in new[] { -0.16f, 0.12f })
            Primitive(PrimitiveType.Cube, "Rack", root.transform, s.husk, new Vector3(b.center.x, b.max.y, b.center.z + z * b.size.z), new Vector3(b.size.x * 0.75f, 0.05f * k, 0.09f * k));
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }
}
