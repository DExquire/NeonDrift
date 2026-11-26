// Rain-soaked asphalt. Real reflections are too expensive for a top-down arcade game, so the shader fakes
// them: for the 16 nearest neon lights (set globally by NeonReflections) it draws a soft streak stretched
// from the light towards the camera plus a light pool, broken up by a puddle noise mask.
Shader "NeonDrift/WetAsphalt"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _NoiseTex ("Noise", 2D) = "gray" {}
        _NoiseScale ("Noise Scale", Float) = 0.045
        _Wetness ("Wetness", Range(0,2)) = 1
        _ShadowTint ("Shadow Tint", Color) = (0.35,0.28,0.6,1)
        _SkyColor ("Sky Reflection", Color) = (0.16,0.07,0.3,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" }

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"
        #define NEON_MAX 16

        fixed4 _Color;
        sampler2D _NoiseTex;
        float _NoiseScale;
        float _Wetness;
        fixed4 _ShadowTint;
        fixed4 _SkyColor;
        float4 _NeonPos[NEON_MAX]; // xyz = light position, w = intensity
        float4 _NeonCol[NEON_MAX]; // rgb = colour, a = streak width
        float4 _ReflDir;           // xy = camera forward on ground, zw = camera right on ground

        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            fixed4 color : COLOR;
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float3 worldPos : TEXCOORD0;
            fixed4 color : COLOR;
            SHADOW_COORDS(1)
            UNITY_FOG_COORDS(2)
        };

        v2f vert (appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.color = v.color;
            TRANSFER_SHADOW(o);
            UNITY_TRANSFER_FOG(o, o.pos);
            return o;
        }

        float PuddleMask (float2 p, out float detail)
        {
            float n1 = tex2D(_NoiseTex, p * _NoiseScale).r;
            detail = tex2D(_NoiseTex, p * _NoiseScale * 4.3 + float2(0.37, 0.71)).r;
            return smoothstep(0.48, 0.62, n1);
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBase
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma target 3.0

            fixed4 fragBase (v2f i) : SV_Target
            {
                float2 p = i.worldPos.xz;
                float detail;
                float puddle = PuddleMask(p, detail);
                float wet = lerp(0.35, 1.0, puddle) * _Wetness;

                float3 albedo = _Color.rgb * i.color.rgb * lerp(1.0, 0.55, puddle) * (0.8 + 0.4 * detail);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                float ndl = saturate(_WorldSpaceLightPos0.y) * 0.5 + 0.5;
                float3 direct = _LightColor0.rgb * lerp(_ShadowTint.rgb, float3(1,1,1), smoothstep(0.4, 0.6, ndl * atten));
                float3 col = albedo * (UNITY_LIGHTMODEL_AMBIENT.rgb + direct);

                float3 refl = float3(0,0,0);
                float3 pool = float3(0,0,0);
                for (int k = 0; k < NEON_MAX; k++)
                {
                    float4 lp = _NeonPos[k];
                    float4 lc = _NeonCol[k];
                    float2 d = p - lp.xz;
                    float along = dot(d, _ReflDir.xy);   // negative = towards the camera
                    float across = dot(d, _ReflDir.zw);
                    float h = max(lp.y, 0.5);
                    float len = 1.5 + h * 1.7;
                    float toward = max(-along, 0.0);
                    float width = max(lc.a, 0.05) * (0.45 + 0.6 * toward / len);
                    float lengthFade = along < 0.0 ? exp(along / len) : exp(-along * along * 1.5);
                    float streak = exp(-(across * across) / (width * width)) * lengthFade;
                    float distSq = dot(d, d);
                    refl += lc.rgb * (lp.w * streak);
                    pool += lc.rgb * (lp.w * exp(-distSq / (h * h * 1.2 + 4.0)));
                }
                float breakup = 0.45 + 0.9 * detail;
                col += refl * wet * breakup;
                col += pool * 0.22 * (0.6 + 0.4 * puddle) * albedo * 6.0;
                col += _SkyColor.rgb * wet * 0.35 * (0.6 + 0.4 * detail);

                UNITY_APPLY_FOG(i.fogCoord, col);
                return fixed4(col, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog

            fixed4 fragAdd (v2f i) : SV_Target
            {
                float detail;
                float puddle = PuddleMask(i.worldPos.xz, detail);
                float3 albedo = _Color.rgb * i.color.rgb * (0.8 + 0.4 * detail);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                float3 col = _LightColor0.rgb * atten * (albedo * 1.5 + puddle * 0.25 * _Wetness);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, col, fixed4(0,0,0,0));
                return fixed4(col, 1);
            }
            ENDCG
        }

        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    FallBack Off
}
