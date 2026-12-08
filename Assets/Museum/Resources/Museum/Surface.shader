Shader "Museum/Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Glossiness ("Glossiness", Range(0,1)) = 0.22
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                half3 worldNormal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            half _Glossiness;

            Interpolators Vertex(Attributes input)
            {
                Interpolators o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Interpolators, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(input.position);
                o.worldPosition = mul(unity_ObjectToWorld, input.position).xyz;
                o.worldNormal = UnityObjectToWorldNormal(input.normal);
                return o;
            }

            fixed4 Fragment(Interpolators input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.worldNormal);
                half3 lightDir = normalize(half3(-0.32, 0.84, -0.33));
                half3 eyeDir = normalize(UnityWorldSpaceViewDir(input.worldPosition));
                half3 specularDir = normalize(eyeDir + lightDir);
                half diffuse = saturate(dot(normal, lightDir));
                half softFill = saturate(dot(normal, half3(0.54, 0.45, 0.40)));
                half ceilingPool = 0.90 + 0.10 * cos(input.worldPosition.z * 1.97);
                half highlight = pow(saturate(dot(normal, specularDir)), 24.0) * _Glossiness * 0.38;
                half3 warmth = half3(1.00, 0.96, 0.88);
                half3 color = _Color.rgb * (0.58 + 0.41 * diffuse + 0.15 * softFill) * ceilingPool * warmth;
                return fixed4(color + highlight * warmth, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
