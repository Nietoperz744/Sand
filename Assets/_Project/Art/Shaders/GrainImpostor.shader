Shader "Sandglass/GrainImpostor"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    // One grain is a quad that always faces the camera. The fragment shader turns it
    // into a small glossy ball, so a million grains cost two triangles each.
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "Grain"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _LightDirView;
            float4 _LightColor;

            UNITY_INSTANCING_BUFFER_START(GrainProps)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
            UNITY_INSTANCING_BUFFER_END(GrainProps)

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 p : TEXCOORD0;      // -1 to 1 across the ball
                float4 color : TEXCOORD1;
                float3 centerWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                float4 grain = UNITY_ACCESS_INSTANCED_PROP(GrainProps, _Color);
                float grainRadius = grain.a;

                float3 centerWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float3 camRight = float3(UNITY_MATRIX_V[0][0], UNITY_MATRIX_V[1][0], UNITY_MATRIX_V[2][0]);
                float3 camUp = float3(UNITY_MATRIX_V[0][1], UNITY_MATRIX_V[1][1], UNITY_MATRIX_V[2][1]);

                float3 posWS = centerWS + (camRight * input.positionOS.x + camUp * input.positionOS.y) * grainRadius;

                output.positionCS = TransformWorldToHClip(posWS);
                output.p = input.positionOS.xy;
                output.color = float4(grain.rgb, 1.0);
                output.centerWS = centerWS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.p;
                float d2 = dot(p, p);

                // Outside the ball: drop the pixel, so only a round grain is drawn.
                clip(1.0 - d2);

                float z = sqrt(max(0.0, 1.0 - d2));
                float3 normal = float3(p, z);

                // Each grain is turned a little, so highlights scatter like dry sand
                // instead of all pointing the same way. Driven by position, so it is free.
                float twist = frac(sin(dot(input.centerWS.xz, float2(12.9898, 78.233))) * 43758.5453) * 6.2831853;
                float s = sin(twist);
                float c = cos(twist);
                normal.xy = float2(normal.x * c - normal.y * s, normal.x * s + normal.y * c);

                float3 lightDir = normalize(_LightDirView.xyz);
                float diffuse = saturate(dot(normal, lightDir));

                // Sand lets light in a little, so the shaded side stays warm, not black.
                float wrap = saturate(dot(normal, lightDir) * 0.5 + 0.5);
                float3 albedo = input.color.rgb;

                // Kept just under 1.0, so grains do not pass the bloom threshold and turn
                // into white sparkle noise from a distance.
                float3 col = albedo * (0.24 + 0.52 * diffuse + 0.16 * wrap);

                // Sky bounce from above keeps the top of each grain from going flat.
                col += albedo * saturate(normal.y) * 0.06;

                // Wet sheen: a tight sharp highlight plus a faint broad one.
                float3 halfDir = normalize(lightDir + float3(0.0, 0.0, 1.0));
                float facing = saturate(dot(normal, halfDir));
                float spec = pow(facing, 110.0) * 0.10 + pow(facing, 16.0) * 0.015;
                col += _LightColor.rgb * spec * (0.4 + 0.6 * albedo);

                // Edge of each grain falls off, which reads as a round body in a heap.
                col *= 1.0 - 0.20 * pow(1.0 - z, 2.5);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
