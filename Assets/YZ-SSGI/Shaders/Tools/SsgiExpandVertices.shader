Shader "YZ_SSGI/YZ-ExpandVertices"
{
    Properties
    {
        [HideInInspector] _AlphaCutoff("Alpha Cutoff ", Range(0, 1)) = 0.5
        [HideInInspector] _EmissionColor("Emission Color", Color) = (1,1,1,1)
        [PerRendererData] _ClipDepthBias("ClipDepthBias", Float) = -1
        [PerRendererData] _SSGIVertexExpand("SSGIVertexExpand", Vector) = (0,0,0,0)
        [PerRendererData] _ExpandRangeMin("ExpandRangeMin", Float) = 25
        [PerRendererData] _ExpandRangeMax("ExpandRangeMax", Float) = 50
        [PerRendererData] _ExpandNormalVsVertexPos("ExpandNormalVsVertexPos", Float) = 0.5
        [PerRendererData] _SSGIVertexOffset("SSGIVertexOffset", Vector) = (0,0,0,0)
        [HideInInspector] _QueueOffset("_QueueOffset", Float) = 0
        [HideInInspector] _QueueControl("_QueueControl", Float) = -1

        [HideInInspector][NoScaleOffset] unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset] unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset] unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
    }

    SubShader
    {
        LOD 100
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }

        Cull Back
        AlphaToMask Off

        Pass
        {
            Name "Forward"
            Tags
            {
                "LightMode"="UniversalForward"
            }

            Blend One Zero
            ZWrite On
            ZTest LEqual
            ColorMask RGBA

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float4 positionOS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float3 _SSGIVertexExpand;
                float3 _SSGIVertexOffset;
                float _ClipDepthBias;
                float _ExpandNormalVsVertexPos;
                float _ExpandRangeMin;
                float _ExpandRangeMax;
            CBUFFER_END

            TEXTURE2D(_YZ_SSGI_ScreenCapture);
            SAMPLER(sampler_YZ_SSGI_ScreenCapture);
            TEXTURE2D(_YZ_SSGI_SSGIObjects);
            SAMPLER(sampler_YZ_SSGI_SSGIObjects);
            TEXTURE2D(_YZ_SSGI_Normals_LQ);
            SAMPLER(sampler_YZ_SSGI_Normals_LQ);

            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                float3 normalOS = normalize(input.normalOS);
                float3 vertexDir = normalize(input.positionOS.xyz);
                float3 expandDir = normalize(lerp(normalOS, vertexDir, _ExpandNormalVsVertexPos));

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 positionVS = TransformWorldToView(positionWS);
                float eyeDepth = -positionVS.z;

                float distanceFactor = saturate((eyeDepth - _ExpandRangeMin) / (_ExpandRangeMax - _ExpandRangeMin));
                float3 offset = expandDir * _SSGIVertexExpand * distanceFactor + _SSGIVertexOffset;

                float3 finalPositionOS = input.positionOS.xyz + offset;
                float3 finalPositionWS = TransformObjectToWorld(finalPositionOS);
                output.positionHCS = TransformWorldToHClip(finalPositionWS);
                output.screenPos = ComputeScreenPos(output.positionHCS);
                output.positionOS = input.positionOS;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.screenPos.xy / input.screenPos.w;
                float3 color = SAMPLE_TEXTURE2D(_YZ_SSGI_ScreenCapture, sampler_YZ_SSGI_ScreenCapture, uv).rgb;
                float objectMask = SAMPLE_TEXTURE2D(_YZ_SSGI_SSGIObjects, sampler_YZ_SSGI_SSGIObjects, uv).r;
                float4 normalDepth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, uv);

                float depthBias = (_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = mul(unity_ObjectToWorld, float4(input.positionOS.xyz, 1)).xyz;
                float viewDot = dot(worldPos - _cam_world_position, _cam_world_forward);

                float depthTestA = step(viewDot, normalDepth.a * depthBias);
                float depthTestB = step(normalDepth.a / depthBias, viewDot);
                float alpha = min(depthTestA, depthTestB);

                clip(alpha - 0.5);
                return half4(color * objectMask, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode"="DepthOnly"
            }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float4 positionOS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float3 _SSGIVertexExpand;
                float3 _SSGIVertexOffset;
                float _ClipDepthBias;
                float _ExpandNormalVsVertexPos;
                float _ExpandRangeMin;
                float _ExpandRangeMax;
            CBUFFER_END

            TEXTURE2D(_YZ_SSGI_Normals_LQ);
            SAMPLER(sampler_YZ_SSGI_Normals_LQ);
            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 normalOS = normalize(input.normalOS);
                float3 vertexDir = normalize(input.positionOS.xyz);
                float3 expandDir = normalize(lerp(normalOS, vertexDir, _ExpandNormalVsVertexPos));

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 positionVS = TransformWorldToView(positionWS);
                float eyeDepth = -positionVS.z;

                float distanceFactor = saturate((eyeDepth - _ExpandRangeMin) / (_ExpandRangeMax - _ExpandRangeMin));
                float3 offset = expandDir * _SSGIVertexExpand * distanceFactor + _SSGIVertexOffset;

                float3 finalPositionOS = input.positionOS.xyz + offset;
                float3 finalPositionWS = TransformObjectToWorld(finalPositionOS);
                output.positionHCS = TransformWorldToHClip(finalPositionWS);
                output.screenPos = ComputeScreenPos(output.positionHCS);
                output.positionOS = input.positionOS;
                return output;
            }

            half4 frag(Varyings input) : SV_TARGET
            {
                float2 uv = input.screenPos.xy / input.screenPos.w;
                float4 normalDepth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, uv);
                float depthBias = (_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = mul(unity_ObjectToWorld, float4(input.positionOS.xyz, 1)).xyz;
                float viewDot = dot(worldPos - _cam_world_position, _cam_world_forward);

                float depthTestA = step(viewDot, normalDepth.a * depthBias);
                float depthTestB = step(normalDepth.a / depthBias, viewDot);
                float alpha = min(depthTestA, depthTestB);

                clip(alpha - 0.5);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags
            {
                "LightMode"="DepthNormalsOnly"
            }

            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 positionOS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float3 _SSGIVertexExpand;
                float3 _SSGIVertexOffset;
                float _ClipDepthBias;
                float _ExpandNormalVsVertexPos;
                float _ExpandRangeMin;
                float _ExpandRangeMax;
            CBUFFER_END

            TEXTURE2D(_YZ_SSGI_Normals_LQ);
            SAMPLER(sampler_YZ_SSGI_Normals_LQ);
            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 normalOS = normalize(input.normalOS);
                float3 vertexDir = normalize(input.positionOS.xyz);
                float3 expandDir = normalize(lerp(normalOS, vertexDir, _ExpandNormalVsVertexPos));

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 positionVS = TransformWorldToView(positionWS);
                float eyeDepth = -positionVS.z;

                float distanceFactor = saturate((eyeDepth - _ExpandRangeMin) / (_ExpandRangeMax - _ExpandRangeMin));
                float3 offset = expandDir * _SSGIVertexExpand * distanceFactor + _SSGIVertexOffset;

                float3 finalPositionOS = input.positionOS.xyz + offset;
                float3 finalPositionWS = TransformObjectToWorld(finalPositionOS);
                output.positionHCS = TransformWorldToHClip(finalPositionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.screenPos = ComputeScreenPos(output.positionHCS);
                output.positionOS = input.positionOS;
                return output;
            }

            half4 frag(Varyings input) : SV_TARGET
            {
                float2 uv = input.screenPos.xy / input.screenPos.w;
                float4 normalDepth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, uv);
                float depthBias = (_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = mul(unity_ObjectToWorld, float4(input.positionOS.xyz, 1)).xyz;
                float viewDot = dot(worldPos - _cam_world_position, _cam_world_forward);

                float depthTestA = step(viewDot, normalDepth.a * depthBias);
                float depthTestB = step(normalDepth.a / depthBias, viewDot);
                float alpha = min(depthTestA, depthTestB);

                clip(alpha - 0.5);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}