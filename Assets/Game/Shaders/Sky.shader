// Céu do jogo: degradê, sol/lua, nuvens, estrelas e silhueta no horizonte (morros ou prédios).
// Tudo desenhado por conta no pixel, sem textura, e só onde nada cobre o céu. Cores e quantidades vêm do BiomeManager.
Shader "TiraTinta/Sky"
{
    Properties
    {
        _Horizon ("Horizonte (igual à neblina)", Color) = (0.62, 0.80, 0.95, 1)
        _Zenith ("Alto do céu", Color) = (0.16, 0.45, 0.88, 1)
        _SunColor ("Sol ou lua", Color) = (1, 0.93, 0.55, 1)
        _Sun ("Sol: direção, altura e raio (graus)", Vector) = (-9, 8.5, 1.5, 0)
        _CloudColor ("Nuvens (alfa = quantidade)", Color) = (1, 1, 1, 0.95)
        _HillColor ("Morros ou prédios", Color) = (0.36, 0.6, 0.5, 1)
        _Stars ("Noite: estrelas, lua e janelas acesas", Range(0, 1)) = 0
        _Hills ("Altura dos morros", Range(0, 2)) = 1
        _City ("Altura dos prédios", Range(0, 2)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Horizon, _Zenith, _SunColor, _Sun, _CloudColor, _HillColor;
            float _Stars, _Hills, _City;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            float hash(float n) { return frac(sin(n * 12.9898) * 4375.85); }
            float wrap(float c, float n) { return c - n * floor(c / n); }

            // Nuvem de desenho: quatro bolas com a base reta. Uma por célula de 360/n graus.
            // Devolve x = cobertura, y = altura dentro da nuvem (para sombrear a base).
            float2 cloud(float2 p, float n, float seed, float2 heights, float2 sizes, float speed)
            {
                float w = 360.0 / n;
                float u = p.x + _Time.y * speed;
                float c = floor(u / w);
                float id = wrap(c, n) + seed;
                float size = lerp(sizes.x, sizes.y, hash(id + 0.3));
                float2 q;
                q.x = u - (c + 0.5) * w - (hash(id + 0.7) - 0.5) * (w - size * 3.6);
                q.y = p.y - lerp(heights.x, heights.y, hash(id + 0.1));
                q /= size;
                if (hash(id + 0.5) < 0.5) q.x = -q.x;
                float d = length(q - float2(-1.1, 0.2)) - 0.5;
                d = min(d, length(q - float2(-0.35, 0.55)) - 0.75);
                d = min(d, length(q - float2(0.5, 0.4)) - 0.6);
                d = min(d, length(q - float2(1.2, 0.15)) - 0.42);
                d = max(d, -q.y);
                return float2(smoothstep(0.05, -0.05, d) * step(0.3, hash(id + 0.9)), saturate(q.y));
            }

            // Morros low-poly: linha quebrada entre picos sorteados.
            float ridge(float x, float n, float seed)
            {
                float u = x * n / 360.0;
                float c = floor(u);
                return lerp(hash(wrap(c, n) + seed), hash(wrap(c + 1.0, n) + seed), u - c);
            }

            // Prédios: x = altura, y = número do prédio.
            float2 tower(float x, float n, float seed)
            {
                float id = wrap(floor(x * n / 360.0), n) + seed;
                return float2(hash(id), id);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float2 p = float2(atan2(d.x, d.z), asin(clamp(d.y, -1.0, 1.0))) * 57.29578; // graus: lado, altura
                if (p.y <= 0.0) return float4(_Horizon.rgb, 1);

                float t = saturate(p.y / 19.0);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, t * (1.6 - 0.6 * t));

                if (_Stars > 0.01)
                {
                    float2 cell = floor(p / 1.5);
                    float id = cell.x * 7.13 + cell.y * 91.7;
                    float2 at = (cell + 0.2 + 0.6 * float2(hash(id), hash(id + 1.7))) * 1.5;
                    float r = lerp(0.05, 0.11, hash(id + 3.1));
                    float blink = 0.7 + 0.3 * sin(_Time.y * 2.0 + id);
                    col += smoothstep(r, r * 0.4, length(p - at)) * step(0.45, hash(id + 5.3)) * blink * _Stars * saturate(p.y / 5.0);
                }

                // Sol (de dia) ou lua minguante (à noite), com brilho em volta.
                float2 s = p - _Sun.xy;
                float dist = length(s);
                float glow = saturate(1.0 - dist / (_Sun.z * 5.0));
                col = lerp(col, _SunColor.rgb, glow * glow * 0.45);
                float bite = smoothstep(-0.06, 0.06, length(s - float2(0.55, 0.3) * _Sun.z) - _Sun.z * 0.85);
                col = lerp(col, _SunColor.rgb, smoothstep(0.06, -0.06, dist - _Sun.z) * lerp(1.0, bite, _Stars));

                float2 far = cloud(p, 45.0, 11.0, float2(3.2, 6.0), float2(0.6, 0.95), 0.05);
                float2 near = cloud(p, 26.0, 47.0, float2(7.0, 15.0), float2(1.3, 2.1), 0.12);
                float3 shade = lerp(_CloudColor.rgb, _Zenith.rgb, 0.22);
                col = lerp(col, lerp(shade, _CloudColor.rgb, saturate(far.y * 2.5)), far.x * _CloudColor.a * 0.75);
                col = lerp(col, lerp(shade, _CloudColor.rgb, saturate(near.y * 2.5)), near.x * _CloudColor.a);

                // Some na neblina perto do chão, para emendar com a pista.
                float haze = saturate(p.y / 1.6);
                if (_Hills > 0.01)
                {
                    float back = (1.4 + 3.4 * ridge(p.x, 60.0, 5.0)) * _Hills;
                    float front = (0.5 + 2.0 * ridge(p.x + 1.3, 90.0, 71.0)) * _Hills;
                    float3 c1 = lerp(_Horizon.rgb, _HillColor.rgb, 0.45 * haze);
                    float3 c2 = lerp(_Horizon.rgb, _HillColor.rgb, 0.8 * haze);
                    col = lerp(col, c1, smoothstep(0.03, -0.03, p.y - back));
                    col = lerp(col, c2, smoothstep(0.03, -0.03, p.y - front));
                }
                if (_City > 0.01)
                {
                    float2 back = tower(p.x + 0.7, 200.0, 13.0);
                    float2 front = tower(p.x, 150.0, 211.0);
                    float3 c1 = lerp(_Horizon.rgb, _HillColor.rgb, 0.45 * haze);
                    float3 c2 = lerp(_Horizon.rgb, _HillColor.rgb, 0.8 * haze);
                    col = lerp(col, c1, smoothstep(0.03, -0.03, p.y - (2.5 + 5.0 * back.x) * _City));
                    float inFront = smoothstep(0.03, -0.03, p.y - (1.2 + 3.6 * front.x) * _City);
                    float2 w = float2(frac(p.x * 150.0 / 360.0) * 4.0, p.y / 0.55);
                    float2 pane = step(0.3, frac(w)) * step(frac(w), 0.75);
                    float lit = pane.x * pane.y * step(0.55, hash(front.y * 3.7 + floor(w.x) * 17.0 + floor(w.y) * 5.3));
                    c2 = lerp(c2, float3(1.0, 0.8, 0.4), lit * _Stars * haze * 0.85);
                    col = lerp(col, c2, inFront);
                }
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
