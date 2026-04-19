Shader "YZ_SSGI/SSGIObjects"
{
    Properties
    {
        [PerRendererData] _SSGIEmitIntensity("SSGIEmitIntensity", Float) = 1
        [PerRendererData] _ClipDepthBias("ClipDepthBias", Float) = -1
        [PerRendererData] _SSGILightReceiveIntensity("SSGILightReceiveIntensity", Float) = 1
        [PerRendererData] _AlphaTestTexture("_AlphaTestTexture", 2D) = "white" {}
        [PerRendererData] _AlphaTestCutoff("_AlphaTestCutoff", Float) = 0.5
        [PerRendererData] _SSGIShadowReceiveIntensity("SSGIShadowReceiveIntensity", Float) = 1
        [PerRendererData] _SSGIOmniDirectional("SSGIOmniDirectional", Float) = 1
    }

    SubShader
    {
        LOD 0
        Tags
        {
            "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"
        }

        Cull Back
        AlphaToMask Off

        HLSLINCLUDE
        #pragma target 3.5
        #pragma prefer_hlslcc gles
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_AlphaTestTexture);
        SAMPLER(sampler_AlphaTestTexture);
        TEXTURE2D(_YZ_SSGI_Normals_HQ);
        SAMPLER(sampler_YZ_SSGI_Normals_HQ);

        CBUFFER_START(UnityPerMaterial)
            float4 _AlphaTestTexture_ST;
            float _AlphaTestCutoff;
            float _ClipDepthBias;
            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;

            float _SSGIEmitIntensity;
            float _SSGIOmniDirectional;
            float _SSGILightReceiveIntensity;
            float _SSGIShadowReceiveIntensity;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags
            {
                "LightMode"="UniversalForwardOnly"
            }

            ZWrite On
            ColorMask RGBA

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define _ALPHATEST_ON 1

            struct VertexInput
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float4 vertexOS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VertexOutput vert(VertexInput v)
            {
                VertexOutput o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.clipPos = TransformObjectToHClip(v.vertex.xyz);
                o.screenPos = ComputeScreenPos(o.clipPos);
                o.vertexOS = v.vertex;
                o.uv = TRANSFORM_TEX(v.uv, _AlphaTestTexture);
                return o;
            }

            half4 frag(VertexOutput i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 screenPosNorm = i.screenPos / i.screenPos.w;
                float4 normalTex = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_HQ, sampler_YZ_SSGI_Normals_HQ, screenPosNorm.xy);

                float depthBias = (_ClipDepthBias < 0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = TransformObjectToWorld(i.vertexOS.xyz);
                float depthDot = dot(worldPos - _cam_world_position, _cam_world_forward);
                float depthCondition =
                    normalTex.a * depthBias > depthDot
                    && normalTex.a / depthBias < depthDot
                        ? 1.0
                        : 0.0;

                float alpha = depthCondition * SAMPLE_TEXTURE2D(_AlphaTestTexture, sampler_AlphaTestTexture, i.uv).a;
                clip(alpha - _AlphaTestCutoff);

                float3 color = float3(
                    max(_SSGIEmitIntensity, 0) * _SSGIOmniDirectional,
                    _SSGILightReceiveIntensity,
                    _SSGIShadowReceiveIntensity
                );
                return half4(color, alpha);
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
            #define _ALPHATEST_ON 1

            struct VertexInput
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float4 vertexOS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            VertexOutput vert(VertexInput v)
            {
                VertexOutput o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clipPos = TransformObjectToHClip(v.vertex.xyz);
                o.screenPos = ComputeScreenPos(o.clipPos);
                o.vertexOS = v.vertex;
                o.uv = TRANSFORM_TEX(v.uv, _AlphaTestTexture);
                return o;
            }

            half4 frag(VertexOutput i) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 screenPosNorm = i.screenPos / i.screenPos.w;
                float4 normalTex = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_HQ, sampler_YZ_SSGI_Normals_HQ, screenPosNorm.xy);
                float depthBias = (_ClipDepthBias < 0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = TransformObjectToWorld(i.vertexOS.xyz);
                float depthDot = dot(worldPos - _cam_world_position, _cam_world_forward);
                float depthCondition = (normalTex.a * depthBias > depthDot && normalTex.a / depthBias < depthDot)
                                           ? 1.0
                                           : 0.0;
                float alpha = depthCondition * SAMPLE_TEXTURE2D(_AlphaTestTexture, sampler_AlphaTestTexture, i.uv).a;
                clip(alpha - _AlphaTestCutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "SceneSelectionPass"
            Tags
            {
                "LightMode"="SceneSelectionPass"
            }

            Cull Off

            HLSLPROGRAM
            #define _RECEIVE_SHADOWS_OFF 1
            #define _ALPHATEST_ON 1

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct VertexInput
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float4 vertexOS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            int _ObjectId;
            int _PassValue;

            VertexOutput vert(VertexInput v)
            {
                VertexOutput o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.clipPos = TransformObjectToHClip(v.vertex.xyz);
                o.screenPos = ComputeScreenPos(o.clipPos);
                o.vertexOS = v.vertex;
                o.uv = TRANSFORM_TEX(v.uv, _AlphaTestTexture);

                return o;
            }

            half4 frag(VertexOutput i) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float4 screenPosNorm = i.screenPos / i.screenPos.w;
                float4 normalTex = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_HQ, sampler_YZ_SSGI_Normals_HQ, screenPosNorm.xy);

                float depthBias = (_ClipDepthBias < 0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = TransformObjectToWorld(i.vertexOS.xyz);
                float depthDot = dot(worldPos - _cam_world_position, _cam_world_forward);

                float depthCondition =
                    normalTex.a * depthBias > depthDot
                    && normalTex.a / depthBias < depthDot
                        ? 1.0
                        : 0.0;
                float alpha = depthCondition * SAMPLE_TEXTURE2D(_AlphaTestTexture, sampler_AlphaTestTexture, i.uv).a;

                #ifdef _ALPHATEST_ON
                clip(alpha - 0.01);
                #endif

                return half4(_ObjectId, _PassValue, 1.0, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ScenePickingPass"
            Tags
            {
                "LightMode"="Picking"
            }

            HLSLPROGRAM
            #define _RECEIVE_SHADOWS_OFF 1
            #define _ALPHATEST_ON 1

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct VertexInput
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float4 vertexOS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 _SelectionID;

            VertexOutput vert(VertexInput v)
            {
                VertexOutput o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.clipPos = TransformObjectToHClip(v.vertex.xyz);
                o.screenPos = ComputeScreenPos(o.clipPos);
                o.vertexOS = v.vertex;
                o.uv = TRANSFORM_TEX(v.uv, _AlphaTestTexture);

                return o;
            }

            half4 frag(VertexOutput i) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float4 screenPosNorm = i.screenPos / i.screenPos.w;
                float4 normalTex = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_HQ, sampler_YZ_SSGI_Normals_HQ, screenPosNorm.xy);

                float depthBias = (_ClipDepthBias < 0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = TransformObjectToWorld(i.vertexOS.xyz);
                float depthDot = dot(worldPos - _cam_world_position, _cam_world_forward);

                float depthCondition =
                    normalTex.a * depthBias > depthDot
                    && normalTex.a / depthBias < depthDot
                        ? 1.0
                        : 0.0;
                float alpha = depthCondition * SAMPLE_TEXTURE2D(_AlphaTestTexture, sampler_AlphaTestTexture, i.uv).a;

                #ifdef _ALPHATEST_ON
                clip(alpha - 0.01);
                #endif

                return _SelectionID;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags
            {
                "LightMode"="DepthNormalsOnly"
            }

            ZTest LEqual
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define _ALPHATEST_ON 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 vertexOS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO
            };

            VertexOutput vert(VertexInput v)
            {
                VertexOutput o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clipPos = TransformObjectToHClip(v.vertex.xyz);
                o.screenPos = ComputeScreenPos(o.clipPos);
                o.vertexOS = v.vertex;
                o.uv = TRANSFORM_TEX(v.uv, _AlphaTestTexture);
                o.normalWS = TransformObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag(VertexOutput i) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 screenPosNorm = i.screenPos / i.screenPos.w;
                float4 normalTex = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_HQ, sampler_YZ_SSGI_Normals_HQ, screenPosNorm.xy);
                float depthBias = (_ClipDepthBias < 0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0;
                float3 worldPos = TransformObjectToWorld(i.vertexOS.xyz);
                float depthDot = dot(worldPos - _cam_world_position, _cam_world_forward);
                float depthCondition =
                    normalTex.a * depthBias > depthDot
                    && normalTex.a / depthBias < depthDot
                        ? 1.0
                        : 0.0;
                float alpha = depthCondition * SAMPLE_TEXTURE2D(_AlphaTestTexture, sampler_AlphaTestTexture, i.uv).a;
                clip(alpha - _AlphaTestCutoff);
                return half4(NormalizeNormalPerPixel(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}