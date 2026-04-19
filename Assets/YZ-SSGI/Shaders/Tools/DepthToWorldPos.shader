Shader "YZ_SSGI/YZ-DepthToWorldPos"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Overlay"
        }

        LOD 100
        Cull Off
        ZTest Always
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            
            sampler2D _MainTex;
            float4 _MainTex_ST;
            
            float3 _cam_world_position;
            float3 _cam_world_forward;
            
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                #ifdef UNITY_ANDROID
                    uv.y = 1.0 - uv.y;
                #endif
                
                float rawDepth = SampleSceneDepth(uv);
                float depth = rawDepth;
                
                #if UNITY_REVERSED_Z
                    // DirectX/Vulkan平台：直接使用原始深度
                    depth = rawDepth;
                #else
                    // OpenGL/ES平台：转换到NDC [-1, 1] 范围
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
                #endif
                
                // 深度 → 世界坐标
                float3 worldPos = ComputeWorldSpacePosition(uv, depth, unity_MatrixInvVP);
                
                // 相机方向点积
                float3 camWorldPos = _WorldSpaceCameraPos.xyz;
                float viewDotForward = dot(worldPos - camWorldPos, _cam_world_forward);

                // 输出：世界坐标 RGB + 点积 A
                return float4(worldPos, viewDotForward);
            }
            ENDHLSL
        }
    }
    FallBack Off
}