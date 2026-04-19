Shader "YZ_SSGI/ThicknessMaskBack"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
        }
        LOD 100
        Cull Front

        Pass
        {
            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #define ASE_NEEDS_VERT_POSITION
            
            struct appdata
            {
                float4 vertex : POSITION;
                float4 texcoord : TEXCOORD0;
                float4 texcoord1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                float3 ase_normal : NORMAL;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
                float4 ase_texcoord1 : TEXCOORD1;
            };

            uniform sampler2D _MainTex;
            uniform fixed4 _Color;
            uniform float _object_thickness_pivot_vs_normal;
            uniform float _thickness_mask_expand;
            uniform float3 _cam_world_position;
            uniform float3 _cam_world_forward;
            
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.texcoord.xy = v.texcoord.xy;
                o.texcoord.zw = v.texcoord1.xy;

                // ase common template code
                float3 objToWorldDir17 = normalize(mul(unity_ObjectToWorld, float4(v.vertex.xyz, 0)).xyz);
                float3 ase_worldNormal = UnityObjectToWorldNormal(v.ase_normal);
                float3 normalizedWorldNormal = normalize(ase_worldNormal);
                float3 lerpResult18 = lerp(objToWorldDir17, normalizedWorldNormal, _object_thickness_pivot_vs_normal);
                float3 worldToObjDir14 = mul(unity_WorldToObject,
                                               float4((lerpResult18 * _thickness_mask_expand), 0)).xyz;

                o.ase_texcoord1 = v.vertex;

                v.vertex.xyz += worldToObjDir14;
                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // ase common template code
                float3 objToWorld34 = mul(unity_ObjectToWorld, float4(i.ase_texcoord1.xyz, 1)).xyz;
                float dotResult6_g1 = dot((objToWorld34 - _cam_world_position), _cam_world_forward);
                float4 temp_cast_0 = (dotResult6_g1).xxxx;


                fixed4 myColorVar = temp_cast_0;
                return myColorVar;
            }
            ENDHLSL
        }
    }

    Fallback Off
}