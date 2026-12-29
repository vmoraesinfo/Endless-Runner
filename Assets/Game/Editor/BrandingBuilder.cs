using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

/// <summary>
/// Identidade visual do Tira Tinta (estilo "pop": amarelo, preto e branco, recortes de adesivo e tinta espirrada).
/// Fotografa os carros do jogo com fundo transparente, recorta com contorno de adesivo e monta:
///  - Ícone do app (normal + adaptativo do Android) e Store/icon-512.png.
///  - Store/feature-graphic-1024x500.png.
///  - Logo da tela de abertura.
/// Uso: menu "Endless Runner/Render Branding" ou -executeMethod BrandingBuilder.Render
/// </summary>
public static class BrandingBuilder
{
    const string Dir = "Assets/Game/Branding";
    const string IconAsset = Dir + "/AppIcon.png";
    const string IconForeAsset = Dir + "/AppIconForeground.png";
    const string IconBackAsset = Dir + "/AppIconBackground.png";
    const string LogoAsset = Dir + "/Logo.png";
    const string StoreDir = "Store";
    const string HeroCar = "Assets/Low Poly Cars/Models/Sports Racing Car.fbx";
    const string OtherCar = "Assets/Low Poly Cars/Models/Standard Racing Car.fbx";
    const int PaintRed = 1, PaintBlue = 2; // índices de Paints.All

    static readonly Color Yellow = new Color(1f, 0.84f, 0.04f);
    static readonly Color YellowDeep = new Color(1f, 0.68f, 0f);
    static readonly Color Ink = new Color(0.06f, 0.06f, 0.07f);
    static readonly Color Red = new Color(0.95f, 0.18f, 0.27f);
    static readonly Color Cyan = new Color(0.10f, 0.78f, 0.92f);

    [MenuItem("Endless Runner/Render Branding")]
    public static void Render()
    {
        // Sem compilação assíncrona: senão a foto sai antes dos shaders ficarem prontos (objetos somem).
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory(StoreDir);
        Directory.CreateDirectory(Dir);

        var hero = Trim(ShootCar(HeroCar, PaintRed, -32f, 7f));
        var other = Trim(ShootCar(OtherCar, PaintBlue, -32f, 7f));
        var tira = Trim(ShootText("TIRA", Color.white));
        var tinta = Trim(ShootText("TINTA", Red));

        // ---------- Ícone ----------
        var icon = Background(1024, 1024);
        Over(icon, Splat(1024, 1024, 512, 500, 400, Cyan, 11, 16f));
        Over(icon, Sticker(FitInto(hero, 1024, 1024, new Rect(60, 200, 904, 620)), 26f, 14f));
        SavePng(icon, IconAsset, false);
        SavePng(Shrink(icon, 2), StoreDir + "/icon-512.png", false);

        // Ícone adaptativo: o Android corta as bordas, então o desenho fica no centro (~62%).
        SavePng(Background(1024, 1024), IconBackAsset, false);
        var fore = new Layer(1024, 1024);
        Over(fore, Splat(1024, 1024, 512, 505, 270, Cyan, 11, 11f));
        Over(fore, Sticker(FitInto(hero, 1024, 1024, new Rect(205, 330, 614, 370)), 18f, 10f));
        SavePng(fore, IconForeAsset, true);

        // ---------- Arte de destaque (feita no dobro do tamanho e reduzida) ----------
        const int W = 2048, H = 1000;
        var art = Background(W, H);
        Over(art, Splat(W, H, 1420, 520, 430, Cyan, 5, 16f));
        Over(art, Sticker(FitInto(other, W, H, new Rect(1130, 470, 560, 400)), 18f, 10f));
        Over(art, Splat(W, H, 1235, 395, 105, Red, 23, 10f));
        Over(art, Sticker(FitInto(hero, W, H, new Rect(1130, 70, 860, 590)), 24f, 13f));
        Over(art, Title(tira, tinta, W, H, new Rect(90, 130, 950, 760)));
        SavePng(Shrink(art, 2), StoreDir + "/feature-graphic-1024x500.png", false);

        // ---------- Logo ----------
        SavePng(Title(tira, tinta, 1200, 960, new Rect(70, 70, 1060, 820)), LogoAsset, true);

        AssetDatabase.Refresh();
        foreach (var path in new[] { IconAsset, IconForeAsset, IconBackAsset, LogoAsset }) Import(path, path == LogoAsset);
        ApplyToPlayer();
        AssetDatabase.SaveAssets();
        Debug.Log("[Branding] Ícone, logo e arte da loja gerados e aplicados ao app.");
    }

    /// <summary>Foto de um carro com fundo transparente e contorno de adesivo, para usar na interface.</summary>
    public static void SaveCarPhoto(string prefab, int paint, string pngPath)
    {
        bool async = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        var car = Trim(ShootCar(prefab, paint, -32f, 0f));
        SavePng(Shrink(Sticker(FitInto(car, 1024, 704, new Rect(50, 50, 924, 604)), 22f, 0f), 4), pngPath, true);
        ShaderUtil.allowAsyncCompilation = async;
        AssetDatabase.ImportAsset(pngPath);
        Import(pngPath, true);
    }

    static void Import(string path, bool sprite)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static void ApplyToPlayer()
    {
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(IconAsset) }, IconKind.Any);
#if UNITY_ANDROID
        var back = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBackAsset);
        var fore = AssetDatabase.LoadAssetAtPath<Texture2D>(IconForeAsset);
        var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
        foreach (var i in icons) i.SetTextures(back, fore);
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, icons);
#endif
        // Tela de abertura com a cara do jogo no lugar da padrão.
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.backgroundColor = Yellow;
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;
        PlayerSettings.SplashScreen.overlayOpacity = 0f;
        PlayerSettings.SplashScreen.logos = new[]
        {
            PlayerSettings.SplashScreenLogo.Create(2f, AssetDatabase.LoadAssetAtPath<Sprite>(LogoAsset)),
        };
    }

    // ---------------------------------------------------------------- fotos com fundo transparente

    /// <summary>Imagem em memória (cor sem pré-multiplicar + alfa). Origem embaixo à esquerda.</summary>
    class Layer
    {
        public readonly int w, h;
        public readonly Color[] px;
        public Layer(int w, int h) { this.w = w; this.h = h; px = new Color[w * h]; }
    }

    static Layer ShootCar(string model, int paint, float yaw, float roll)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.8f, 0.8f, 0.85f);
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.5f;
        light.transform.rotation = Quaternion.Euler(38f, 150f, 0f);

        var car = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        foreach (var t in car.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Ground")) t.gameObject.SetActive(false);
        CarPaint.Apply(car, paint);
        Bounds b = BoundsOf(car);
        car.transform.localScale *= 4.4f / Mathf.Max(b.size.z, 0.01f);
        b = BoundsOf(car);
        car.transform.position -= b.center;
        var pivot = new GameObject("Pivot").transform;
        car.transform.SetParent(pivot, true);
        pivot.rotation = Quaternion.Euler(0f, yaw, 0f);

        var cam = NewCamera();
        cam.fieldOfView = 38f;
        cam.transform.position = new Vector3(2.4f, 2.3f, 7.4f);
        cam.transform.LookAt(Vector3.zero);
        cam.transform.Rotate(0f, 0f, roll, Space.Self); // inclinado: sensação de curva
        return Capture(cam, 1600, 1600);
    }

    static Layer ShootText(string text, Color color)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var t = new GameObject("Text").AddComponent<TextMeshPro>();
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Poppins-Bold SDF.asset");
        t.text = text;
        t.fontSize = 36f;
        t.characterSpacing = -2f;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(30f, 8f);
        t.ForceMeshUpdate();
        var cam = NewCamera();
        cam.orthographic = true;
        cam.orthographicSize = 4f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        return Capture(cam, 2000, 1000);
    }

    static Camera NewCamera()
    {
        var cam = new GameObject("Cam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.allowHDR = false;
        return cam;
    }

    /// <summary>
    /// Fotografa duas vezes, sobre preto e sobre branco: a diferença entre as duas dá a transparência exata,
    /// sem depender de o pipeline guardar o canal alfa.
    /// </summary>
    static Layer Capture(Camera cam, int w, int h)
    {
        Color[] Shot(Color bg)
        {
            cam.backgroundColor = bg;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render(); // a 1ª só aquece os shaders
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            var c = tex.GetPixels();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            return c;
        }

        var black = Shot(Color.black);
        var white = Shot(Color.white);
        var layer = new Layer(w, h);
        for (int i = 0; i < layer.px.Length; i++)
        {
            Color k = black[i], n = white[i];
            float a = Mathf.Clamp01(1f - Mathf.Min(n.r - k.r, Mathf.Min(n.g - k.g, n.b - k.b)));
            if (a < 0.02f) continue;
            layer.px[i] = new Color(Mathf.Clamp01(k.r / a), Mathf.Clamp01(k.g / a), Mathf.Clamp01(k.b / a), a);
        }
        return layer;
    }

    // ---------------------------------------------------------------- composição

    /// <summary>Fundo amarelo com raios e retícula de quadrinhos.</summary>
    static Layer Background(int w, int h)
    {
        var l = new Layer(w, h);
        float unit = Mathf.Max(w, h);
        var center = new Vector2(w * 0.5f, h * 0.45f);
        float cell = unit / 30f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var d = new Vector2(x, y) - center;
            float r = d.magnitude / unit;
            Color c = Color.Lerp(Yellow, YellowDeep, Mathf.SmoothStep(0f, 1f, r * 1.1f));

            float ray = Mathf.Sin(Mathf.Atan2(d.y, d.x) * 12f) * Mathf.Max(1f, d.magnitude) / 12f;
            c = Color.Lerp(c, Color.Lerp(c, Color.white, 0.32f), Mathf.Clamp01(ray + 0.5f));

            // Retícula a 45°, com pontos que crescem para os cantos.
            float u = (x + y) * 0.7071f / cell, v = (x - y) * 0.7071f / cell;
            float dx = u - Mathf.Round(u), dy = v - Mathf.Round(v);
            float dot = Mathf.InverseLerp(0.22f, 0.68f, r) * 0.42f;
            float cover = Mathf.Clamp01((dot - Mathf.Sqrt(dx * dx + dy * dy)) * cell + 0.5f);
            if (dot > 0.02f) c = Color.Lerp(c, new Color(0.98f, 0.48f, 0f), cover * 0.75f);
            c.a = 1f;
            l.px[y * w + x] = c;
        }
        return l;
    }

    /// <summary>Mancha de tinta com respingos, contornada de preto.</summary>
    static Layer Splat(int w, int h, float cx, float cy, float radius, Color color, int seed, float outline)
    {
        var rnd = new System.Random(seed);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // Braços: cada um é uma sequência de círculos que afina e termina numa gota.
        var circles = new List<Vector3> { new Vector3(cx, cy, radius * 0.66f) };
        int arms = 13;
        for (int i = 0; i < arms; i++)
        {
            float ang = (i + R(-0.3f, 0.3f)) / arms * Mathf.PI * 2f;
            float len = radius * R(0.78f, 1.12f), thick = radius * R(0.10f, 0.19f);
            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            for (int s = 0; s <= 24; s++)
            {
                float k = s / 24f;
                float t = thick * (1f - 0.45f * Mathf.Sin(k * Mathf.PI * 0.9f)); // cintura fina, ponta redonda
                circles.Add(new Vector3(cx + dir.x * Mathf.Lerp(radius * 0.5f, len, k), cy + dir.y * Mathf.Lerp(radius * 0.5f, len, k), t));
            }
            if (i % 2 == 0)
            {
                float far = len + radius * R(0.2f, 0.36f);
                circles.Add(new Vector3(cx + dir.x * far, cy + dir.y * far, thick * R(0.35f, 0.65f)));
            }
        }

        var l = new Layer(w, h);
        foreach (var c in circles)
        {
            int x0 = Mathf.Max(0, (int)(c.x - c.z - 2)), x1 = Mathf.Min(w - 1, (int)(c.x + c.z + 2));
            int y0 = Mathf.Max(0, (int)(c.y - c.z - 2)), y1 = Mathf.Min(h - 1, (int)(c.y + c.z + 2));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float a = Mathf.Clamp01(c.z - Mathf.Sqrt((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y)) + 0.5f);
                if (a > l.px[y * w + x].a) l.px[y * w + x] = new Color(color.r, color.g, color.b, a);
            }
        }
        var res = Outline(l, outline, Ink);
        Over(res, l);
        return res;
    }

    /// <summary>Recorte de adesivo: borda branca grossa e contorno preto por fora.</summary>
    static Layer Sticker(Layer l, float white, float black)
    {
        var res = Outline(l, white + black, Ink);
        Over(res, Outline(l, white, Color.white));
        Over(res, l);
        return res;
    }

    /// <summary>"TIRA" sobre "TINTA", inclinado, com contorno preto e borda branca de adesivo.</summary>
    static Layer Title(Layer tira, Layer tinta, int w, int h, Rect area)
    {
        var letters = new Layer(w, h);
        float line = area.height * 0.47f;
        Over(letters, FitInto(tira, w, h, new Rect(area.x, area.y + area.height - line, area.width, line * 0.92f), 0f));
        Over(letters, FitInto(tinta, w, h, new Rect(area.x, area.y, area.width, line)));
        letters = Rotate(letters, 5f);

        float s = area.width / 950f;
        var black = Outline(letters, 24f * s, Ink);
        var res = Outline(letters, 40f * s, Color.white);
        Over(res, black);
        Over(res, letters);
        return res;
    }

    static void Over(Layer dst, Layer src)
    {
        for (int i = 0; i < dst.px.Length; i++)
        {
            Color s = src.px[i];
            if (s.a <= 0f) continue;
            Color d = dst.px[i];
            float a = s.a + d.a * (1f - s.a);
            float k = s.a / a;
            dst.px[i] = new Color(Mathf.Lerp(d.r, s.r, k), Mathf.Lerp(d.g, s.g, k), Mathf.Lerp(d.b, s.b, k), a);
        }
    }

    /// <summary>Silhueta engordada em `radius` pixels (transformada de distância exata, em duas passadas).</summary>
    static Layer Outline(Layer l, float radius, Color color)
    {
        int w = l.w, h = l.h;
        var grid = new float[w * h];
        for (int i = 0; i < grid.Length; i++) grid[i] = l.px[i].a >= 0.5f ? 0f : 1e12f;
        int n = Mathf.Max(w, h);
        var f = new float[n];
        var d = new float[n];
        var v = new int[n];
        var z = new float[n + 1];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++) f[y] = grid[y * w + x];
            Distance(f, d, v, z, h);
            for (int y = 0; y < h; y++) grid[y * w + x] = d[y];
        }
        var res = new Layer(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++) f[x] = grid[y * w + x];
            Distance(f, d, v, z, w);
            for (int x = 0; x < w; x++)
                res.px[y * w + x] = new Color(color.r, color.g, color.b, Mathf.Clamp01(radius - Mathf.Sqrt(d[x]) + 0.5f));
        }
        return res;
    }

    /// <summary>Distância ao quadrado em 1D (Felzenszwalb e Huttenlocher).</summary>
    static void Distance(float[] f, float[] d, int[] v, float[] z, int n)
    {
        int k = 0;
        v[0] = 0;
        z[0] = float.NegativeInfinity;
        z[1] = float.PositiveInfinity;
        for (int q = 1; q < n; q++)
        {
            float s;
            while (true)
            {
                int p = v[k];
                s = (float)(((double)f[q] + (double)q * q - ((double)f[p] + (double)p * p)) / (2.0 * (q - p)));
                if (s > z[k] || k == 0) break;
                k--;
            }
            if (s <= z[k]) { v[k] = q; z[k + 1] = float.PositiveInfinity; continue; }
            k++;
            v[k] = q;
            z[k] = s;
            z[k + 1] = float.PositiveInfinity;
        }
        k = 0;
        for (int q = 0; q < n; q++)
        {
            while (z[k + 1] < q) k++;
            float dq = q - v[k];
            d[q] = dq * dq + f[v[k]];
        }
    }

    static Layer Trim(Layer l)
    {
        int x0 = l.w, x1 = -1, y0 = l.h, y1 = -1;
        for (int y = 0; y < l.h; y++)
        for (int x = 0; x < l.w; x++)
        {
            if (l.px[y * l.w + x].a < 0.1f) continue;
            x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
            y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
        }
        if (x1 < 0) throw new Exception("[Branding] A foto saiu vazia.");
        var res = new Layer(x1 - x0 + 1, y1 - y0 + 1);
        for (int y = 0; y < res.h; y++) Array.Copy(l.px, (y + y0) * l.w + x0, res.px, y * res.w, res.w);
        return res;
    }

    /// <summary>Encaixa a imagem no retângulo (em pixels, origem embaixo) sem deformar. alignX: 0 = esquerda, 0,5 = centro.</summary>
    static Layer FitInto(Layer src, int w, int h, Rect area, float alignX = 0.5f)
    {
        var res = new Layer(w, h);
        float scale = Mathf.Min(area.width / src.w, area.height / src.h);
        float ox = area.x + (area.width - src.w * scale) * alignX, oy = area.y + (area.height - src.h * scale) * 0.5f;
        int samples = Mathf.Clamp(Mathf.CeilToInt(1f / scale), 1, 4); // média ao reduzir, para não serrilhar
        for (int y = Mathf.Max(0, (int)oy); y < Mathf.Min(h, oy + src.h * scale); y++)
        for (int x = Mathf.Max(0, (int)ox); x < Mathf.Min(w, ox + src.w * scale); x++)
        {
            Vector4 sum = Vector4.zero;
            for (int j = 0; j < samples; j++)
            for (int i = 0; i < samples; i++)
                sum += Sample(src, (x + (i + 0.5f) / samples - ox) / scale - 0.5f, (y + (j + 0.5f) / samples - oy) / scale - 0.5f);
            res.px[y * w + x] = Unpremultiply(sum / (samples * samples));
        }
        return res;
    }

    static Layer Rotate(Layer src, float degrees)
    {
        var res = new Layer(src.w, src.h);
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        float cx = src.w * 0.5f, cy = src.h * 0.5f;
        // Gira em torno do centro do desenho, não da tela.
        double sx = 0, sy = 0, n = 0;
        for (int y = 0; y < src.h; y += 4)
        for (int x = 0; x < src.w; x += 4)
            if (src.px[y * src.w + x].a > 0.5f) { sx += x; sy += y; n++; }
        if (n > 0) { cx = (float)(sx / n); cy = (float)(sy / n); }
        for (int y = 0; y < src.h; y++)
        for (int x = 0; x < src.w; x++)
        {
            float dx = x - cx, dy = y - cy;
            res.px[y * src.w + x] = Unpremultiply(Sample(src, cx + dx * c + dy * s, cy - dx * s + dy * c));
        }
        return res;
    }

    /// <summary>Amostra bilinear com alfa pré-multiplicado.</summary>
    static Vector4 Sample(Layer l, float x, float y)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        Vector4 At(int px, int py)
        {
            if (px < 0 || py < 0 || px >= l.w || py >= l.h) return Vector4.zero;
            Color c = l.px[py * l.w + px];
            return new Vector4(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
        }
        return Vector4.Lerp(Vector4.Lerp(At(x0, y0), At(x0 + 1, y0), fx), Vector4.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy);
    }

    static Color Unpremultiply(Vector4 v) => v.w < 0.001f ? default : new Color(v.x / v.w, v.y / v.w, v.z / v.w, v.w);

    static Layer Shrink(Layer src, int factor)
    {
        var res = new Layer(src.w / factor, src.h / factor);
        for (int y = 0; y < res.h; y++)
        for (int x = 0; x < res.w; x++)
        {
            Vector4 sum = Vector4.zero;
            for (int j = 0; j < factor; j++)
            for (int i = 0; i < factor; i++)
            {
                Color c = src.px[(y * factor + j) * src.w + x * factor + i];
                sum += new Vector4(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
            }
            res.px[y * res.w + x] = Unpremultiply(sum / (factor * factor));
        }
        return res;
    }

    static void SavePng(Layer l, string path, bool alpha)
    {
        var tex = new Texture2D(l.w, l.h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
        tex.SetPixels(l.px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(false);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
