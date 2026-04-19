Shader "YZ_SSGI/YZ-CaptureNormals"
{
    Properties
    {
        _WorldPositions("_WorldPositions", 2D) = "black" {}
    }
    SubShader
    {
        Tags
        {
            "RenderType"="Opaque" "Queue"="Overlay"
        }

        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            // URP 法线压缩宏
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };
            
            TEXTURE2D(_WorldPositions);
            SAMPLER(sampler_WorldPositions);

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // 采样相机法线纹理
                // URP 自动处理 OCT 压缩法线
                float3 normalWorld = SampleSceneNormals(i.uv);
                
                // 采样世界位置纹理获取 Alpha
                float depth = SAMPLE_TEXTURE2D(_WorldPositions, sampler_WorldPositions, i.uv).a;

                // 返回：世界空间法线 + 深度Alpha
                return float4(normalWorld, depth);
            }
            ENDHLSL
        }
    }
}