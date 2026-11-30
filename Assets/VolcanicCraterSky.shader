Shader "MonsterEscape/Volcanic Crater Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.direction = vertex.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction);
                float y = dir.y;
                float2 ring = dir.xz / max(length(dir.xz), 0.001);
                float glow = exp(-max(y, 0.0) * 5.5);
                float3 sky = lerp(float3(0.032, 0.034, 0.052), float3(0.62, 0.145, 0.032), glow);

                // Direction-based noise wraps around the crater without a seam.
                float2 cloudCoords = ring * (3.5 + y * 8.0) + float2(y * 14.0, y * 5.0);
                float ash = Noise(cloudCoords) * 0.62 + Noise(cloudCoords * 2.2 + 8.0) * 0.38;
                float veils = smoothstep(0.32, 0.78, ash) * smoothstep(0.02, 0.16, y)
                    * (1.0 - smoothstep(0.65, 0.98, y));
                sky = lerp(sky, float3(0.065, 0.047, 0.056), veils * 0.75);

                float farRim = 0.16 + Noise(ring * 6.0 + 14.0) * 0.20
                    + Noise(ring * 18.0) * 0.075;
                float nearRim = 0.08 + Noise(ring * 4.0 + 3.0) * 0.20
                    + Noise(ring * 12.0 + 8.0) * 0.08;
                float basalt = Noise(ring * (16.0 + y * 8.0) + float2(y * 6.0, y * 33.0));
                float3 distantRock = lerp(float3(0.12, 0.044, 0.043), float3(0.24, 0.084, 0.056), basalt);
                float3 nearRock = lerp(float3(0.035, 0.023, 0.033), float3(0.125, 0.052, 0.047), basalt);
                sky = lerp(sky, distantRock, 1.0 - smoothstep(farRim - 0.005, farRim + 0.005, y));
                sky = lerp(sky, nearRock, 1.0 - smoothstep(nearRim - 0.004, nearRim + 0.004, y));
                float haze = exp(-abs(y + 0.015) * 13.0) * 0.56;
                sky = lerp(sky, float3(0.30, 0.091, 0.041), haze);
                return half4(sky, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
