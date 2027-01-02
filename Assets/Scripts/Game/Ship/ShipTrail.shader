// The wake behind a ship, for a Trail Renderer (Texture Mode: Tile, alpha 1 at the ship and 0 at the tail).
// The trail itself must have ONE constant width, at least Width at the tail: the widening is done here.
// A trail that widens by itself bends its UVs, and the lines come out jagged.
// It draws the sea tile again on top of itself, bent, and adds wave lines in the sea's own style.
// Assumes the tiles of EndlessOcean2D: centred on whole multiples of the tile size, camera not rotated.
Shader "AllAboard/ShipWake"
{
    Properties
    {
        [NoScaleOffset] _SeaTex ("Sea tile (the ocean's sprite)", 2D) = "white" {}
        _SeaSize ("Sea tile size, world units (X, Y)", Vector) = (2.56, 2.56, 0, 0)
        _WidthAtShip ("Width at the ship", Range(0.2, 3)) = 1
        _WidthAtTail ("Width at the tail", Range(0.2, 5)) = 1.7
        _LineColor ("Line color", Color) = (0.32, 0.57, 0.87, 1)
        _Thickness ("Line thickness", Range(0, 0.2)) = 0.042
        _Arcs ("Arcs between the lines (0 = none)", Range(0, 1)) = 0
        _ArcGap ("Distance between arcs", Range(0.4, 4)) = 1.15
        _Push ("Push the sea aside", Range(0, 0.6)) = 0.15
        _Ripple ("Ripple of the sea", Range(0, 0.3)) = 0.05
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SeaTex);
            SAMPLER(sampler_SeaTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _SeaSize;
                half4 _LineColor;
                float _WidthAtShip;
                float _WidthAtTail;
                float _Thickness;
                float _Arcs;
                float _ArcGap;
                float _Push;
                float _Ripple;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.position.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.world = world.xy;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // 1 on a line, 0 away from it. Distances in world units.
            float Stroke(float distanceToLine, float halfThickness)
            {
                const float soft = 0.02;
                if (halfThickness <= 0.004) return 0;
                return 1 - smoothstep(halfThickness - soft, halfThickness + soft, abs(distanceToLine));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float behind = input.uv.x;              // world units behind the ship
                float side = input.uv.y * 2 - 1;        // -1 one edge, 0 middle, 1 the other edge
                float life = input.color.a;             // 1 at the ship, 0 at the tail

                // Which way is "outward" here, and how wide the trail and the wake are
                float2 slope = float2(ddx(side) / ddx(input.world.x), ddy(side) / ddy(input.world.y));
                float slopeLength = max(length(slope), 0.001);
                float2 outward = slope / slopeLength * sign(side);
                float halfWidth = 0.5 * lerp(_WidthAtTail, _WidthAtShip, life);
                float across = min(abs(side) / (slopeLength * halfWidth), 1);   // 0 middle, 1 the edge of the wake

                // 1. The sea, pushed aside and rippling. Nothing moves at the edges, so there is no seam.
                float push = _Push * sin(across * PI);
                push += _Ripple * sin(behind * 1.8 - across * 2 - _Time.y * 4) * sin(across * PI);
                float2 seaUV = input.world / _SeaSize.xy;
                float2 bentUV = (input.world - outward * push * life) / _SeaSize.xy + 0.5;
                half3 sea = SAMPLE_TEXTURE2D_GRAD(_SeaTex, sampler_SeaTex, bentUV, ddx(seaUV), ddy(seaUV)).rgb;

                // 2. Two long lines, one along each edge
                float thickness = _Thickness * sqrt(life);
                float wobble = 0.04 * sin(behind * 2.2 - _Time.y * 3);
                float pulse = 0.75 + 0.35 * sin(behind * 2.6 - _Time.y * 2);
                float arms = Stroke((0.86 - across) * halfWidth + wobble, thickness * pulse);

                // 3. Small arcs between them, thinner towards their ends
                float bow = behind - across * across * halfWidth * 0.7;
                float toArc = (frac(bow / _ArcGap) - 0.5) * _ArcGap;
                float arcs = Stroke(toArc, thickness * smoothstep(0.62, 0.45, across) * _Arcs);

                half lines = saturate(max(arms, arcs)) * _LineColor.a;
                half alpha = saturate((1 - across) * 8) * saturate(life * 6);
                return half4(lerp(sea, _LineColor.rgb, lines), alpha);
            }
            ENDHLSL
        }
    }
}
