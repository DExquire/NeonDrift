// Stylised toon lighting for the night city: two-tone half-lambert with tinted shadows, rim light,
// toon specular, emission map (lit windows), vertex colour tint, fog and an optional "x-ray" dither
// hole that keeps the player visible when buildings stand between car and camera.
Shader "NeonDrift/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _EmissionMap ("Emission Map", 2D) = "white" {}
        _EmissionColor ("Emission Color", Color) = (0,0,0,0)
        _ShadowTint ("Shadow Tint", Color) = (0.32,0.24,0.55,1)
        _RimColor ("Rim Color", Color) = (0.55,0.3,1,0.6)
        _RimPower ("Rim Power", Float) = 3
        _Gloss ("Gloss", Range(0,1)) = 0.3
        _Xray ("X-Ray", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"

        sampler2D _MainTex;
        float4 _MainTex_ST;
        sampler2D _EmissionMap;
        fixed4 _Color;
        fixed4 _EmissionColor;
        fixed4 _ShadowTint;
        fixed4 _RimColor;
        float _RimPower;
        float _Gloss;
        float _Xray;
        float4 _XrayCenter; // global: xy = screen uv of player, z = player eye depth, w = radius

        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            fixed4 color : COLOR;
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 worldNormal : TEXCOORD1;
            float3 worldPos : TEXCOORD2;
            float4 screenPos : TEXCOORD3;
            fixed4 color : COLOR;
            SHADOW_COORDS(4)
            UNITY_FOG_COORDS(5)
        };

        v2f vert (appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = TRANSFORM_TEX(v.uv, _MainTex);
            o.worldNormal = UnityObjectToWorldNormal(v.normal);
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.color = v.color;
            o.screenPos = ComputeScreenPos(o.pos);
            o.screenPos.z = -UnityObjectToViewPos(v.vertex).z;
            TRANSFER_SHADOW(o);
            UNITY_TRANSFER_FOG(o, o.pos);
            return o;
        }

        void XrayClip (v2f i)
        {
            float2 suv = i.screenPos.xy / i.screenPos.w;
            float2 d = suv - _XrayCenter.xy;
            d.x *= _ScreenParams.x / _ScreenParams.y;
            float radius = max(_XrayCenter.w, 0.0001);
            float edge = saturate((length(d) - radius * 0.55) / (radius * 0.45));
            float2 pix = floor(suv * _ScreenParams.xy);
            float dither = frac(52.9829189 * frac(dot(pix, float2(0.06711056, 0.00583715))));
            float inFront = step(i.screenPos.z, _XrayCenter.z - 2.0);
            float active = step(0.5, _Xray) * inFront;
            clip(1.0 - active * (1.0 - edge + dither * 0.999));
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

            fixed4 fragBase (v2f i) : SV_Target
            {
                XrayClip(i);
                fixed4 albedo = tex2D(_MainTex, i.uv) * _Color * i.color;
                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.worldPos);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                float halfLambert = dot(n, l) * 0.5 + 0.5;
                float lit = smoothstep(0.42, 0.58, halfLambert * atten);
                float3 direct = _LightColor0.rgb * lerp(_ShadowTint.rgb, float3(1,1,1), lit);
                float3 h = normalize(l + v);
                float spec = smoothstep(0.7, 0.75, pow(saturate(dot(n, h)), 8.0 + 56.0 * _Gloss)) * _Gloss * lit;
                float rim = pow(1.0 - saturate(dot(n, v)), _RimPower) * _RimColor.a;
                float3 col = albedo.rgb * (UNITY_LIGHTMODEL_AMBIENT.rgb + direct)
                           + spec * _LightColor0.rgb
                           + rim * _RimColor.rgb
                           + tex2D(_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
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
                XrayClip(i);
                fixed4 albedo = tex2D(_MainTex, i.uv) * _Color * i.color;
                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.worldPos * _WorldSpaceLightPos0.w);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                float diff = smoothstep(0.0, 0.3, dot(n, l) * 0.5 + 0.5);
                float3 col = albedo.rgb * _LightColor0.rgb * diff * atten;
                UNITY_APPLY_FOG_COLOR(i.fogCoord, col, fixed4(0,0,0,0));
                return fixed4(col, 1);
            }
            ENDCG
        }

        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    FallBack Off
}
