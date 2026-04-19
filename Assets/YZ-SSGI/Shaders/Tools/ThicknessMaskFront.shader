Shader "YZ_SSGI/ThicknessMaskFront"
{
    Properties
    {
        [HideInInspector] _AlphaCutoff("Alpha Cutoff ", Range(0, 1)) = 0.5
        [HideInInspector] _EmissionColor("Emission Color", Color) = (1,1,1,1)
        [ASEBegin]_SSGIAdditionalThickness("_SSGIAdditionalThickness", Float) = 0
        [PerRendererData]_ClipDepthBias("ClipDepthBias", Float) = -1
        [PerRendererData]_SSGICastShadows("_SSGICastShadows", Float) = 1
        [ASEEnd][PerRendererData]_AlphaTestTexture("_AlphaTestTexture", 2D) = "white" {}
        [HideInInspector] _texcoord( "", 2D ) = "white" {}

        [HideInInspector] _QueueOffset("_QueueOffset", Float) = 0
        [HideInInspector] _QueueControl("_QueueControl", Float) = -1

        [HideInInspector][NoScaleOffset] unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset] unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset] unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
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

        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Filtering.hlsl"

        #ifndef ASE_TESS_FUNCS
        #define ASE_TESS_FUNCS

        float4 FixedTess(float tessValue)
        {
            return tessValue;
        }

        float CalcDistanceTessFactor(float4 vertex, float minDist, float maxDist, float tess, float4x4 o2w,
                                     float3 cameraPos)
        {
            float3 wpos = mul(o2w, vertex).xyz;
            float dist = distance(wpos, cameraPos);
            float f = clamp(1.0 - (dist - minDist) / (maxDist - minDist), 0.01, 1.0) * tess;
            return f;
        }

        float4 CalcTriEdgeTessFactors(float3 triVertexFactors)
        {
            float4 tess;
            tess.x = 0.5 * (triVertexFactors.y + triVertexFactors.z);
            tess.y = 0.5 * (triVertexFactors.x + triVertexFactors.z);
            tess.z = 0.5 * (triVertexFactors.x + triVertexFactors.y);
            tess.w = (triVertexFactors.x + triVertexFactors.y + triVertexFactors.z) / 3.0f;
            return tess;
        }

        float CalcEdgeTessFactor(float3 wpos0, float3 wpos1, float edgeLen, float3 cameraPos, float4 scParams)
        {
            float dist = distance(0.5 * (wpos0 + wpos1), cameraPos);
            float len = distance(wpos0, wpos1);
            float f = max(len * scParams.y / (edgeLen * dist), 1.0);
            return f;
        }

        float DistanceFromPlane(float3 pos, float4 plane)
        {
            float d = dot(float4(pos, 1.0f), plane);
            return d;
        }

        bool WorldViewFrustumCull(float3 wpos0, float3 wpos1, float3 wpos2, float cullEps, float4 planes[6])
        {
            float4 planeTest;
            planeTest.x = ((DistanceFromPlane(wpos0, planes[0]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[0]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[0]) > -cullEps) ? 1.0f : 0.0f);
            planeTest.y = ((DistanceFromPlane(wpos0, planes[1]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[1]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[1]) > -cullEps) ? 1.0f : 0.0f);
            planeTest.z = ((DistanceFromPlane(wpos0, planes[2]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[2]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[2]) > -cullEps) ? 1.0f : 0.0f);
            planeTest.w = ((DistanceFromPlane(wpos0, planes[3]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[3]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[3]) > -cullEps) ? 1.0f : 0.0f);
            return !all(planeTest);
        }

        float4 DistanceBasedTess(float4 v0, float4 v1, float4 v2, float tess, float minDist, float maxDist,
                                 float4x4 o2w, float3 cameraPos)
        {
            float3 f;
            f.x = CalcDistanceTessFactor(v0, minDist, maxDist, tess, o2w, cameraPos);
            f.y = CalcDistanceTessFactor(v1, minDist, maxDist, tess, o2w, cameraPos);
            f.z = CalcDistanceTessFactor(v2, minDist, maxDist, tess, o2w, cameraPos);

            return CalcTriEdgeTessFactors(f);
        }

        float4 EdgeLengthBasedTess(float4 v0, float4 v1, float4 v2, float edgeLength, float4x4 o2w, float3 cameraPos,
                                   float4 scParams)
        {
            float3 pos0 = mul(o2w, v0).xyz;
            float3 pos1 = mul(o2w, v1).xyz;
            float3 pos2 = mul(o2w, v2).xyz;
            float4 tess;
            tess.x = CalcEdgeTessFactor(pos1, pos2, edgeLength, cameraPos, scParams);
            tess.y = CalcEdgeTessFactor(pos2, pos0, edgeLength, cameraPos, scParams);
            tess.z = CalcEdgeTessFactor(pos0, pos1, edgeLength, cameraPos, scParams);
            tess.w = (tess.x + tess.y + tess.z) / 3.0f;
            return tess;
        }

        float4 EdgeLengthBasedTessCull(float4 v0, float4 v1, float4 v2, float edgeLength, float maxDisplacement,
                                       float4x4 o2w, float3 cameraPos,
                                       float4 scParams, float4 planes[6])
        {
            float3 pos0 = mul(o2w, v0).xyz;
            float3 pos1 = mul(o2w, v1).xyz;
            float3 pos2 = mul(o2w, v2).xyz;
            float4 tess;

            if (WorldViewFrustumCull(pos0, pos1, pos2, maxDisplacement, planes))
            {
                tess = 0.0f;
            }
            else
            {
                tess.x = CalcEdgeTessFactor(pos1, pos2, edgeLength, cameraPos, scParams);
                tess.y = CalcEdgeTessFactor(pos2, pos0, edgeLength, cameraPos, scParams);
                tess.z = CalcEdgeTessFactor(pos0, pos1, edgeLength, cameraPos, scParams);
                tess.w = (tess.x + tess.y + tess.z) / 3.0f;
            }
            return tess;
        }
        #endif
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags
            {
                "LightMode"="UniversalForwardOnly"
            }

            Blend One Zero, One Zero
            ZWrite On
            ZTest LEqual
            Offset 0 , 0
            ColorMask RGBA

            HLSLPROGRAM
            #define _RECEIVE_SHADOWS_OFF 1
            #define _ALPHATEST_ON 1
            #define ASE_SRP_VERSION 120106

            #pragma multi_compile _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3

            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma shader_feature _ _SAMPLE_GI
            #pragma multi_compile _ DEBUG_DISPLAY

            #pragma vertex vert
            #pragma fragment frag

            #define SHADERPASS SHADERPASS_UNLIT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"

            #define ASE_NEEDS_VERT_POSITION
            #define ASE_NEEDS_VERT_NORMAL
            #define ASE_NEEDS_FRAG_POSITION

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                float4 ase_texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float4 ase_texcoord3 : TEXCOORD3;
                float4 ase_texcoord4 : TEXCOORD4;
                float4 ase_texcoord5 : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _AlphaTestTexture_ST;
                float _ClipDepthBias;
                float _SSGIAdditionalThickness;
                float _SSGICastShadows;
            CBUFFER_END

            float _object_thickness_pivot_vs_normal;
            float _thickness_mask_expand;
            sampler2D _YZ_SSGI_ThicknessMask_Prepass;
            float3 _cam_world_position;
            float3 _cam_world_forward;
            float _object_min_thickness;
            sampler2D _YZ_SSGI_Normals_LQ;
            float _default_clip_depth_bias;
            sampler2D _AlphaTestTexture;

            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o = (VertexOutput)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 objToWorldDir153 = normalize(mul(GetObjectToWorldMatrix(), float4(v.vertex.xyz, 0)).xyz);
                float3 ase_worldNormal = TransformObjectToWorldNormal(v.ase_normal);
                float3 normalizedWorldNormal = normalize(ase_worldNormal);
                float3 lerpResult157 = lerp(objToWorldDir153, normalizedWorldNormal, _object_thickness_pivot_vs_normal);
                float3 worldToObjDir159 = mul(GetWorldToObjectMatrix(),
                                              float4((lerpResult157 * _thickness_mask_expand), 0)).xyz;

                float4 ase_clipPos = TransformObjectToHClip((v.vertex).xyz);
                float4 screenPos = ComputeScreenPos(ase_clipPos);
                o.ase_texcoord3 = screenPos;

                o.ase_texcoord4 = v.vertex;
                o.ase_texcoord5.xy = v.ase_texcoord.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord5.zw = 0;

                float3 defaultVertexValue = float3(0, 0, 0);
                float3 vertexValue = worldToObjDir159;

                v.vertex.xyz += vertexValue;
                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);
                float4 positionCS = TransformWorldToHClip(positionWS);
                o.clipPos = positionCS;

                return o;
            }

            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }

            half4 frag(VertexOutput IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float4 ShadowCoords = float4(0, 0, 0, 0);

                float4 screenPos = IN.ase_texcoord3;
                float4 ase_screenPosNorm = screenPos / screenPos.w;
                ase_screenPosNorm.z = (UNITY_NEAR_CLIP_VALUE >= 0)
                                          ? ase_screenPosNorm.z
                                          : ase_screenPosNorm.z * 0.5 + 0.5;
                float3 objToWorld146 = mul(GetObjectToWorldMatrix(), float4(IN.ase_texcoord4.xyz, 1)).xyz;
                float dotResult6_g50 = dot((objToWorld146 - _cam_world_position), _cam_world_forward);
                float3 appendResult57 = (float3(
                    (abs((tex2D(_YZ_SSGI_ThicknessMask_Prepass, ase_screenPosNorm.xy).r - dotResult6_g50)) +
                        _object_min_thickness + _SSGIAdditionalThickness), _SSGICastShadows, 0.0));

                float4 tex2DNode1_g48 = tex2D(_YZ_SSGI_Normals_LQ, ase_screenPosNorm.xy);
                float temp_output_29_0_g48 = ((_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0);
                float3 objToWorld35_g48 = mul(GetObjectToWorldMatrix(), float4(IN.ase_texcoord4.xyz, 1)).xyz;
                float dotResult6_g49 = dot((objToWorld35_g48 - _cam_world_position), _cam_world_forward);
                float temp_output_34_0_g48 = dotResult6_g49;
                float2 uv_AlphaTestTexture = IN.ase_texcoord5.xy * _AlphaTestTexture_ST.xy + _AlphaTestTexture_ST.zw;

                float3 BakedAlbedo = 0;
                float3 BakedEmission = 0;
                float3 Color = appendResult57;
                float Alpha = (min(((tex2DNode1_g48.a * temp_output_29_0_g48) > temp_output_34_0_g48 ? 1.0 : 0.0),
                                   ((tex2DNode1_g48.a / temp_output_29_0_g48) < temp_output_34_0_g48
                                        ? 1.0
                                        : 0.0)) *
                    tex2D(_AlphaTestTexture, uv_AlphaTestTexture).a);
                float AlphaClipThreshold = 0.5;
                float AlphaClipThresholdShadow = 0.5;

                #ifdef _ALPHATEST_ON
                clip(Alpha - AlphaClipThreshold);
                #endif

                #if defined(_DBUFFER)
                ApplyDecalToBaseColor(IN.clipPos, Color);
                #endif

                #if defined(_ALPHAPREMULTIPLY_ON)
                Color *= Alpha;
                #endif

                #ifdef LOD_FADE_CROSSFADE
                LODDitheringTransition(IN.clipPos.xyz, unity_LODFade.x);
                #endif

                #ifdef ASE_FOG
                Color = MixFog(Color, IN.fogFactor);
                #endif

                return half4(Color, Alpha);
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
            AlphaToMask Off

            HLSLPROGRAM
            #define _RECEIVE_SHADOWS_OFF 1
            #define _ALPHATEST_ON 1
            #define ASE_SRP_VERSION 120106


            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define ASE_NEEDS_VERT_POSITION
            #define ASE_NEEDS_VERT_NORMAL


            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                float4 ase_texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
                float3 worldPos : TEXCOORD0;
                #endif
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR) && defined(ASE_NEEDS_FRAG_SHADOWCOORDS)
                float4 shadowCoord : TEXCOORD1;
                #endif
                float4 ase_texcoord2 : TEXCOORD2;
                float4 ase_texcoord3 : TEXCOORD3;
                float4 ase_texcoord4 : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _AlphaTestTexture_ST;
                float _ClipDepthBias;
                float _SSGIAdditionalThickness;
                float _SSGICastShadows;
                #ifdef ASE_TESSELLATION
                float _TessPhongStrength;
                float _TessValue;
                float _TessMin;
                float _TessMax;
                float _TessEdgeLength;
                float _TessMaxDisp;
                #endif
            CBUFFER_END

            float _object_thickness_pivot_vs_normal;
            float _thickness_mask_expand;
            sampler2D _YZ_SSGI_Normals_LQ;
            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;
            sampler2D _AlphaTestTexture;


            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o = (VertexOutput)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 objToWorldDir153 = normalize(mul(GetObjectToWorldMatrix(), float4(v.vertex.xyz, 0)).xyz);
                float3 ase_worldNormal = TransformObjectToWorldNormal(v.ase_normal);
                float3 normalizedWorldNormal = normalize(ase_worldNormal);
                float3 lerpResult157 = lerp(objToWorldDir153, normalizedWorldNormal, _object_thickness_pivot_vs_normal);
                float3 worldToObjDir159 = mul(GetWorldToObjectMatrix(),
                                              float4((lerpResult157 * _thickness_mask_expand), 0)).xyz;

                float4 ase_clipPos = TransformObjectToHClip((v.vertex).xyz);
                float4 screenPos = ComputeScreenPos(ase_clipPos);
                o.ase_texcoord2 = screenPos;

                o.ase_texcoord3 = v.vertex;
                o.ase_texcoord4.xy = v.ase_texcoord.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord4.zw = 0;
                float3 defaultVertexValue = float3(0, 0, 0);
                float3 vertexValue = worldToObjDir159;
                v.vertex.xyz += vertexValue;
                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);

                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
                o.worldPos = positionWS;
                #endif

                o.clipPos = TransformWorldToHClip(positionWS);

                return o;
            }

            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }

            half4 frag(VertexOutput IN) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float4 ShadowCoords = float4(0, 0, 0, 0);

                float4 screenPos = IN.ase_texcoord2;
                float4 ase_screenPosNorm = screenPos / screenPos.w;
                ase_screenPosNorm.z = (UNITY_NEAR_CLIP_VALUE >= 0)
                                          ? ase_screenPosNorm.z
                                          : ase_screenPosNorm.z * 0.5 + 0.5;
                float4 tex2DNode1_g48 = tex2D(_YZ_SSGI_Normals_LQ, ase_screenPosNorm.xy);
                float temp_output_29_0_g48 = ((_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0);
                float3 objToWorld35_g48 = mul(GetObjectToWorldMatrix(), float4(IN.ase_texcoord3.xyz, 1)).xyz;
                float dotResult6_g49 = dot((objToWorld35_g48 - _cam_world_position), _cam_world_forward);
                float temp_output_34_0_g48 = dotResult6_g49;
                float2 uv_AlphaTestTexture = IN.ase_texcoord4.xy * _AlphaTestTexture_ST.xy + _AlphaTestTexture_ST.zw;


                float Alpha = (min(((tex2DNode1_g48.a * temp_output_29_0_g48) > temp_output_34_0_g48 ? 1.0 : 0.0),
                                   ((tex2DNode1_g48.a / temp_output_29_0_g48) < temp_output_34_0_g48
                                        ? 1.0
                                        : 0.0)) *
                    tex2D(_AlphaTestTexture, uv_AlphaTestTexture).a);
                float AlphaClipThreshold = 0.5;

                #ifdef _ALPHATEST_ON
                clip(Alpha - AlphaClipThreshold);
                #endif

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
            #define ASE_SRP_VERSION 120106

            #pragma vertex vert
            #pragma fragment frag

            #define ATTRIBUTES_NEED_NORMAL
            #define ATTRIBUTES_NEED_TANGENT
            #define SHADERPASS SHADERPASS_DEPTHONLY

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

            #define ASE_NEEDS_VERT_POSITION
            #define ASE_NEEDS_VERT_NORMAL

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                float4 ase_texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float4 ase_texcoord : TEXCOORD0;
                float4 ase_texcoord1 : TEXCOORD1;
                float4 ase_texcoord2 : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _AlphaTestTexture_ST;
                float _ClipDepthBias;
                float _SSGIAdditionalThickness;
                float _SSGICastShadows;
                float _object_thickness_pivot_vs_normal;
                float _thickness_mask_expand;
                sampler2D _YZ_SSGI_Normals_LQ;
                float _default_clip_depth_bias;
                float3 _cam_world_position;
                float3 _cam_world_forward;
                sampler2D _AlphaTestTexture;
                int _ObjectId;
                int _PassValue;
            CBUFFER_END

            struct SurfaceDescription
            {
                float Alpha;
                float AlphaClipThreshold;
            };

            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o;
                ZERO_INITIALIZE(VertexOutput, o);

                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 objToWorldDir153 = normalize(mul(GetObjectToWorldMatrix(), float4(v.vertex.xyz, 0)).xyz);
                float3 ase_worldNormal = TransformObjectToWorldNormal(v.ase_normal);
                float3 normalizedWorldNormal = normalize(ase_worldNormal);
                float3 lerpResult157 = lerp(objToWorldDir153, normalizedWorldNormal, _object_thickness_pivot_vs_normal);
                float3 worldToObjDir159 = mul(GetWorldToObjectMatrix(),
                                              float4((lerpResult157 * _thickness_mask_expand), 0)).xyz;

                float4 ase_clipPos = TransformObjectToHClip((v.vertex).xyz);
                float4 screenPos = ComputeScreenPos(ase_clipPos);
                o.ase_texcoord = screenPos;

                o.ase_texcoord1 = v.vertex;
                o.ase_texcoord2.xy = v.ase_texcoord.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord2.zw = 0;

                float3 defaultVertexValue = float3(0, 0, 0);
                float3 vertexValue = worldToObjDir159;
                v.vertex.xyz += vertexValue;
                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);
                o.clipPos = TransformWorldToHClip(positionWS);

                return o;
            }

            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }

            half4 frag(VertexOutput IN) : SV_TARGET
            {
                SurfaceDescription surfaceDescription = (SurfaceDescription)0;

                float4 screenPos = IN.ase_texcoord;
                float4 ase_screenPosNorm = screenPos / screenPos.w;
                ase_screenPosNorm.z = (UNITY_NEAR_CLIP_VALUE >= 0)
                                          ? ase_screenPosNorm.z
                                          : ase_screenPosNorm.z * 0.5 + 0.5;
                float4 tex2DNode1_g48 = tex2D(_YZ_SSGI_Normals_LQ, ase_screenPosNorm.xy);
                float temp_output_29_0_g48 = ((_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0);
                float3 objToWorld35_g48 = mul(GetObjectToWorldMatrix(), float4(IN.ase_texcoord1.xyz, 1)).xyz;
                float dotResult6_g49 = dot((objToWorld35_g48 - _cam_world_position), _cam_world_forward);
                float temp_output_34_0_g48 = dotResult6_g49;
                float2 uv_AlphaTestTexture = IN.ase_texcoord2.xy * _AlphaTestTexture_ST.xy + _AlphaTestTexture_ST.zw;


                surfaceDescription.Alpha = (min(
                    ((tex2DNode1_g48.a * temp_output_29_0_g48) > temp_output_34_0_g48 ? 1.0 : 0.0),
                    ((tex2DNode1_g48.a / temp_output_29_0_g48) < temp_output_34_0_g48 ? 1.0 : 0.0)) * tex2D(
                    _AlphaTestTexture, uv_AlphaTestTexture).a);
                surfaceDescription.AlphaClipThreshold = 0.5;

                #if _ALPHATEST_ON
                float alphaClipThreshold = 0.01f;
                #if ALPHA_CLIP_THRESHOLD
                alphaClipThreshold = surfaceDescription.AlphaClipThreshold;
                #endif
                clip(surfaceDescription.Alpha - alphaClipThreshold);
                #endif

                half4 outColor = half4(_ObjectId, _PassValue, 1.0, 1.0);
                return outColor;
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
            #define ASE_SRP_VERSION 120106


            #pragma vertex vert
            #pragma fragment frag

            #define ATTRIBUTES_NEED_NORMAL
            #define ATTRIBUTES_NEED_TANGENT
            #define SHADERPASS SHADERPASS_DEPTHONLY

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

            #define ASE_NEEDS_VERT_POSITION
            #define ASE_NEEDS_VERT_NORMAL

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                float4 ase_texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float4 ase_texcoord : TEXCOORD0;
                float4 ase_texcoord1 : TEXCOORD1;
                float4 ase_texcoord2 : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _AlphaTestTexture_ST;
                float _ClipDepthBias;
                float _SSGIAdditionalThickness;
                float _SSGICastShadows;
            CBUFFER_END

            float _object_thickness_pivot_vs_normal;
            float _thickness_mask_expand;
            sampler2D _YZ_SSGI_Normals_LQ;
            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;
            sampler2D _AlphaTestTexture;

            float4 _SelectionID;

            struct SurfaceDescription
            {
                float Alpha;
                float AlphaClipThreshold;
            };

            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o;
                ZERO_INITIALIZE(VertexOutput, o);

                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 objToWorldDir153 = normalize(mul(GetObjectToWorldMatrix(), float4(v.vertex.xyz, 0)).xyz);
                float3 ase_worldNormal = TransformObjectToWorldNormal(v.ase_normal);
                float3 normalizedWorldNormal = normalize(ase_worldNormal);
                float3 lerpResult157 = lerp(objToWorldDir153, normalizedWorldNormal, _object_thickness_pivot_vs_normal);
                float3 worldToObjDir159 = mul(GetWorldToObjectMatrix(),
                                              float4((lerpResult157 * _thickness_mask_expand), 0)).xyz;

                float4 ase_clipPos = TransformObjectToHClip((v.vertex).xyz);
                float4 screenPos = ComputeScreenPos(ase_clipPos);
                o.ase_texcoord = screenPos;

                o.ase_texcoord1 = v.vertex;
                o.ase_texcoord2.xy = v.ase_texcoord.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord2.zw = 0;

                float3 defaultVertexValue = float3(0, 0, 0);
                float3 vertexValue = worldToObjDir159;
                v.vertex.xyz += vertexValue;

                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);
                o.clipPos = TransformWorldToHClip(positionWS);
                return o;
            }

            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }

            half4 frag(VertexOutput IN) : SV_TARGET
            {
                SurfaceDescription surfaceDescription = (SurfaceDescription)0;

                float4 screenPos = IN.ase_texcoord;
                float4 ase_screenPosNorm = screenPos / screenPos.w;
                ase_screenPosNorm.z = (UNITY_NEAR_CLIP_VALUE >= 0)
                                          ? ase_screenPosNorm.z
                                          : ase_screenPosNorm.z * 0.5 + 0.5;
                float4 tex2DNode1_g48 = tex2D(_YZ_SSGI_Normals_LQ, ase_screenPosNorm.xy);
                float temp_output_29_0_g48 = ((_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0);
                float3 objToWorld35_g48 = mul(GetObjectToWorldMatrix(), float4(IN.ase_texcoord1.xyz, 1)).xyz;
                float dotResult6_g49 = dot((objToWorld35_g48 - _cam_world_position), _cam_world_forward);
                float temp_output_34_0_g48 = dotResult6_g49;
                float2 uv_AlphaTestTexture = IN.ase_texcoord2.xy * _AlphaTestTexture_ST.xy + _AlphaTestTexture_ST.zw;

                surfaceDescription.Alpha = (min(
                    ((tex2DNode1_g48.a * temp_output_29_0_g48) > temp_output_34_0_g48 ? 1.0 : 0.0),
                    ((tex2DNode1_g48.a / temp_output_29_0_g48) < temp_output_34_0_g48 ? 1.0 : 0.0)) * tex2D(
                    _AlphaTestTexture, uv_AlphaTestTexture).a);
                surfaceDescription.AlphaClipThreshold = 0.5;

                #if _ALPHATEST_ON
                float alphaClipThreshold = 0.01f;
                clip(surfaceDescription.Alpha - alphaClipThreshold);
                #endif

                half4 outColor = 0;
                outColor = _SelectionID;

                return outColor;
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
            #define _RECEIVE_SHADOWS_OFF 1
            #define _ALPHATEST_ON 1
            #define ASE_SRP_VERSION 120106

            #pragma vertex vert
            #pragma fragment frag

            #define ATTRIBUTES_NEED_NORMAL
            #define ATTRIBUTES_NEED_TANGENT
            #define VARYINGS_NEED_NORMAL_WS

            #define SHADERPASS SHADERPASS_DEPTHNORMALSONLY

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

            #define ASE_NEEDS_VERT_POSITION
            #define ASE_NEEDS_VERT_NORMAL

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                float4 ase_texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float4 ase_texcoord1 : TEXCOORD1;
                float4 ase_texcoord2 : TEXCOORD2;
                float4 ase_texcoord3 : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _AlphaTestTexture_ST;
                float _ClipDepthBias;
                float _SSGIAdditionalThickness;
                float _SSGICastShadows;
            CBUFFER_END

            float _object_thickness_pivot_vs_normal;
            float _thickness_mask_expand;
            sampler2D _YZ_SSGI_Normals_LQ;
            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;
            sampler2D _AlphaTestTexture;

            struct SurfaceDescription
            {
                float Alpha;
                float AlphaClipThreshold;
            };

            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o;
                ZERO_INITIALIZE(VertexOutput, o);

                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 objToWorldDir153 = normalize(mul(GetObjectToWorldMatrix(), float4(v.vertex.xyz, 0)).xyz);
                float3 ase_worldNormal = TransformObjectToWorldNormal(v.ase_normal);
                float3 normalizedWorldNormal = normalize(ase_worldNormal);
                float3 lerpResult157 = lerp(objToWorldDir153, normalizedWorldNormal, _object_thickness_pivot_vs_normal);
                float3 worldToObjDir159 = mul(GetWorldToObjectMatrix(),
                                              float4((lerpResult157 * _thickness_mask_expand), 0)).xyz;

                float4 ase_clipPos = TransformObjectToHClip((v.vertex).xyz);
                float4 screenPos = ComputeScreenPos(ase_clipPos);
                o.ase_texcoord1 = screenPos;

                o.ase_texcoord2 = v.vertex;
                o.ase_texcoord3.xy = v.ase_texcoord.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord3.zw = 0;

                float3 defaultVertexValue = float3(0, 0, 0);
                float3 vertexValue = worldToObjDir159;
                v.vertex.xyz += vertexValue;

                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.ase_normal);

                o.clipPos = TransformWorldToHClip(positionWS);
                o.normalWS.xyz = normalWS;

                return o;
            }

            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }

            half4 frag(VertexOutput IN) : SV_TARGET
            {
                SurfaceDescription surfaceDescription = (SurfaceDescription)0;

                float4 screenPos = IN.ase_texcoord1;
                float4 ase_screenPosNorm = screenPos / screenPos.w;
                ase_screenPosNorm.z = (UNITY_NEAR_CLIP_VALUE >= 0)
                                          ? ase_screenPosNorm.z
                                          : ase_screenPosNorm.z * 0.5 + 0.5;
                float4 tex2DNode1_g48 = tex2D(_YZ_SSGI_Normals_LQ, ase_screenPosNorm.xy);
                float temp_output_29_0_g48 = ((_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0);
                float3 objToWorld35_g48 = mul(GetObjectToWorldMatrix(), float4(IN.ase_texcoord2.xyz, 1)).xyz;
                float dotResult6_g49 = dot((objToWorld35_g48 - _cam_world_position), _cam_world_forward);
                float temp_output_34_0_g48 = dotResult6_g49;
                float2 uv_AlphaTestTexture = IN.ase_texcoord3.xy * _AlphaTestTexture_ST.xy + _AlphaTestTexture_ST.zw;

                surfaceDescription.Alpha = (min(
                    ((tex2DNode1_g48.a * temp_output_29_0_g48) > temp_output_34_0_g48 ? 1.0 : 0.0),
                    ((tex2DNode1_g48.a / temp_output_29_0_g48) < temp_output_34_0_g48 ? 1.0 : 0.0)) * tex2D(
                    _AlphaTestTexture, uv_AlphaTestTexture).a);
                surfaceDescription.AlphaClipThreshold = 0.5;

                #if _ALPHATEST_ON
                clip(surfaceDescription.Alpha - surfaceDescription.AlphaClipThreshold);
                #endif

                float3 normalWS = IN.normalWS;

                return half4(NormalizeNormalPerPixel(normalWS), 0.0);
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

            ZTest LEqual
            ZWrite On

            HLSLPROGRAM
            #define _RECEIVE_SHADOWS_OFF 1
            #define _ALPHATEST_ON 1
            #define ASE_SRP_VERSION 120106

            #pragma exclude_renderers glcore gles gles3
            #pragma vertex vert
            #pragma fragment frag

            #define ATTRIBUTES_NEED_NORMAL
            #define ATTRIBUTES_NEED_TANGENT
            #define ATTRIBUTES_NEED_TEXCOORD1
            #define VARYINGS_NEED_NORMAL_WS
            #define VARYINGS_NEED_TANGENT_WS

            #define SHADERPASS SHADERPASS_DEPTHNORMALSONLY

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

            #define ASE_NEEDS_VERT_POSITION
            #define ASE_NEEDS_VERT_NORMAL

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                float4 ase_texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float4 ase_texcoord1 : TEXCOORD1;
                float4 ase_texcoord2 : TEXCOORD2;
                float4 ase_texcoord3 : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _AlphaTestTexture_ST;
                float _ClipDepthBias;
                float _SSGIAdditionalThickness;
                float _SSGICastShadows;
            CBUFFER_END

            float _object_thickness_pivot_vs_normal;
            float _thickness_mask_expand;
            sampler2D _YZ_SSGI_Normals_LQ;
            float _default_clip_depth_bias;
            float3 _cam_world_position;
            float3 _cam_world_forward;
            sampler2D _AlphaTestTexture;

            struct SurfaceDescription
            {
                float Alpha;
                float AlphaClipThreshold;
            };

            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o;
                ZERO_INITIALIZE(VertexOutput, o);

                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 objToWorldDir153 = normalize(mul(GetObjectToWorldMatrix(), float4(v.vertex.xyz, 0)).xyz);
                float3 ase_worldNormal = TransformObjectToWorldNormal(v.ase_normal);
                float3 normalizedWorldNormal = normalize(ase_worldNormal);
                float3 lerpResult157 = lerp(objToWorldDir153, normalizedWorldNormal, _object_thickness_pivot_vs_normal);
                float3 worldToObjDir159 = mul(GetWorldToObjectMatrix(),
                                              float4((lerpResult157 * _thickness_mask_expand), 0)).xyz;

                float4 ase_clipPos = TransformObjectToHClip((v.vertex).xyz);
                float4 screenPos = ComputeScreenPos(ase_clipPos);
                o.ase_texcoord1 = screenPos;

                o.ase_texcoord2 = v.vertex;
                o.ase_texcoord3.xy = v.ase_texcoord.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord3.zw = 0;

                float3 defaultVertexValue = float3(0, 0, 0);
                float3 vertexValue = worldToObjDir159;
                v.vertex.xyz += vertexValue;
                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.ase_normal);

                o.clipPos = TransformWorldToHClip(positionWS);
                o.normalWS.xyz = normalWS;

                return o;
            }

            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }

            half4 frag(VertexOutput IN) : SV_TARGET
            {
                SurfaceDescription surfaceDescription = (SurfaceDescription)0;

                float4 screenPos = IN.ase_texcoord1;
                float4 ase_screenPosNorm = screenPos / screenPos.w;
                ase_screenPosNorm.z = (UNITY_NEAR_CLIP_VALUE >= 0)
                                          ? ase_screenPosNorm.z
                                          : ase_screenPosNorm.z * 0.5 + 0.5;
                float4 tex2DNode1_g48 = tex2D(_YZ_SSGI_Normals_LQ, ase_screenPosNorm.xy);
                float temp_output_29_0_g48 = ((_ClipDepthBias < 0.0 ? _default_clip_depth_bias : _ClipDepthBias) + 1.0);
                float3 objToWorld35_g48 = mul(GetObjectToWorldMatrix(), float4(IN.ase_texcoord2.xyz, 1)).xyz;
                float dotResult6_g49 = dot((objToWorld35_g48 - _cam_world_position), _cam_world_forward);
                float temp_output_34_0_g48 = dotResult6_g49;
                float2 uv_AlphaTestTexture = IN.ase_texcoord3.xy * _AlphaTestTexture_ST.xy + _AlphaTestTexture_ST.zw;


                surfaceDescription.Alpha = (min(
                    ((tex2DNode1_g48.a * temp_output_29_0_g48) > temp_output_34_0_g48 ? 1.0 : 0.0),
                    ((tex2DNode1_g48.a / temp_output_29_0_g48) < temp_output_34_0_g48 ? 1.0 : 0.0)) * tex2D(
                    _AlphaTestTexture, uv_AlphaTestTexture).a);
                surfaceDescription.AlphaClipThreshold = 0.5;

                #if _ALPHATEST_ON
                clip(surfaceDescription.Alpha - surfaceDescription.AlphaClipThreshold);
                #endif

                #ifdef LOD_FADE_CROSSFADE
                LODDitheringTransition(IN.clipPos.xyz, unity_LODFade.x);
                #endif

                float3 normalWS = IN.normalWS;

                return half4(NormalizeNormalPerPixel(normalWS), 0.0);
            }
            ENDHLSL
        }
    }
    CustomEditor "UnityEditor.ShaderGraphUnlitGUI"
    FallBack "Hidden/Shader Graph/FallbackError"
    Fallback Off
}