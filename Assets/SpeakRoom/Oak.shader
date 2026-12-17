Shader "SpeakRoom/Daylight Oak"
{
    Properties
    {
        _BaseMap("Oak", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Palm0, _Palm1, _Palm2, _Palm3;
                float4 _Axis0, _Axis1, _Axis2, _Axis3;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.world = world.xz;
                o.uv = v.uv;
                o.positionCS = TransformWorldToHClip(world);
                return o;
            }
            half contact(float2 p, float4 palm, float4 axis)
            {
                float2 offset=p-palm.xy;
                float2 local=float2(dot(offset,axis.xy),dot(offset,float2(axis.y,-axis.x)));
                float2 q=local*axis.zw;
                float d=dot(q,q);
                half shape=saturate(1.0h-(half)d);
                return palm.z*shape*shape*(0.8h+0.2h*shape);
            }
            half4 frag(Varyings i): SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half shadow=contact(i.world,_Palm0,_Axis0)+contact(i.world,_Palm1,_Axis1)
                    +contact(i.world,_Palm2,_Axis2)+contact(i.world,_Palm3,_Axis3);
                half3 oak=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                return half4(oak*half3(1.06h,1.045h,1.01h)*(1-min(shadow,.58h)),1);
            }
            ENDHLSL
        }
    }
}
