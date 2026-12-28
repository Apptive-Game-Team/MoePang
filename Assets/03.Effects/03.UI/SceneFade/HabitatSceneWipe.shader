Shader "MoePang/UI/HabitatSceneWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Graphic Texture", 2D) = "white" {}
        _Front ("Wipe Position", Float) = -0.34
        _Direction ("Wipe Direction", Float) = 1
        _Solid ("Full Coverage", Float) = 0
        _Elapsed ("Animation Time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ HABITAT_OCEAN HABITAT_DESERT HABITAT_FOREST HABITAT_POLAR
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float _Front;
            float _Direction;
            float _Solid;
            float _Elapsed;

            Varyings Vert(appdata_base input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = float2(input.texcoord.x, 1.0 - input.texcoord.y);
                return output;
            }

            float Pulse(float value, float center, float width)
            {
                float offset = (value - center) / width;
                return exp(-offset * offset);
            }

            float Grain(float2 uv)
            {
                return frac(52.9829189 * frac(dot(floor(uv * float2(360, 640)), float2(0.06711056, 0.00583715))));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float x = input.uv.x;
                float y = input.uv.y;
                float t = _Elapsed;
                float3 body;
                float alpha;

                #if defined(HABITAT_OCEAN)
                float swell = sin(16 * y - 4 * t) + .43 * sin(36 * y + 5 * t);
                float curl = .12 * Pulse(y, .68, .115) + .07 * Pulse(y, .24, .09);
                float edge = _Front + .22 * (y - .5) + .057 * swell + curl;
                float d = _Direction * (edge - x);
                float bend = .028 * sin(13 * y - t * 7) + .017 * sin(33 * y + 10 * x);
                float flow = 12 * x - 9 * y + 1.3 * sin(10 * y + 5 * x - t * 2.3);
                float depth = smoothstep(0, 1.1, .28 + x * .29 + y * .53 + .07 * cos(flow));
                body = lerp(float3(25, 146, 187), float3(15, 62, 120), depth);
                float caustic = Pulse(sin(flow * 1.6), 1, .15) * Pulse(cos(18 * y + 11 * x), .6, .65);
                body = lerp(body, float3(110, 224, 225), caustic * .23);
                body = lerp(body, float3(59, 213, 214), Pulse(d + bend, .16, .065) * .63);
                body = lerp(body, float3(121, 240, 234), Pulse(d + bend, .071, .038) * .82);
                float lace = smoothstep(.05, .77, sin(74 * y + 34 * d + 1.6 * sin(39 * y)) * cos(86 * d - 56 * y));
                float cap = Pulse(y, .68, .085) + .85 * Pulse(y, .24, .079);
                float foam = Pulse(d, .014, .014 + .022 * cap) * (.83 + .15 * cap) + Pulse(d + bend, .12, .016) * lace * .53;
                body = lerp(body, float3(226, 255, 252), saturate(foam));
                alpha = smoothstep(-.024, .008, d + .005 * cos(112 * y));
                #elif defined(HABITAT_DESERT)
                float gust = .06 * sin(19 * y + 7 * t) + .028 * sin(54 * y - 6 * t) + .014 * sin(103 * y);
                float d = _Direction * (_Front + .36 * (y - .5) + gust - x);
                float flow = 19 * y + 4 * x + 1.1 * sin(6 * y - 3 * x - t * 2);
                float grain = Grain(input.uv);
                float dune = .5 + .5 * cos(flow);
                float depth = saturate(.23 + y * .45 + dune * .22 + grain * .046);
                body = lerp(float3(250, 196, 112), float3(143, 66, 39), depth);
                body = lerp(body, float3(255, 210, 130), Pulse(sin(flow * 2.4 + 3 * x), 1, .12) * .20);
                float strata = sin(93 * y + 12 * x + 2.2 * sin(13 * y + x - 3 * t));
                float streaks = Pulse(strata, 1, .13) * smoothstep(.12, .72, sin(33 * y + 7 * x));
                body = lerp(body, float3(255, 212, 128), streaks * (.17 + .65 * Pulse(d, .045, .14)));
                body = lerp(body, float3(255, 218, 149), Pulse(d - .032 * sin(43 * y), .044, .072) * .65);
                body = lerp(body, float3(252, 229, 171), step(.985, grain) * (.19 + Pulse(d, 0, .10) * .45));
                float diffuse = smoothstep(-.14, .10, d + .032 * sin(85 * y));
                alpha = saturate(diffuse * (.79 + .21 * smoothstep(-.01, .20, d)) + Pulse(d, -.105, .083) * streaks * .19);
                #elif defined(HABITAT_FOREST)
                float canopy = .064 * cos(24 * y + 1.25 * cos(15 * y)) + .031 * cos(59 * y - 1.8 * t);
                float d = _Direction * (_Front + .20 * (y - .5) + canopy - x);
                float curl = sin(16 * y + 4 * x + 1.6 * sin(8 * x - 8 * y - t * 2));
                float depth = saturate(.27 + y * .46 + x * .15 + .105 * curl);
                body = lerp(float3(110, 158, 84), float3(11, 65, 59), depth);
                float shafts = Pulse(sin(15 * x - 8 * y + 1.2 * sin(3 * y + t)), 1, .15);
                body = lerp(body, float3(171, 202, 103), shafts * Pulse(y, .15, .48) * .19);
                float crown = .028 * sin(46 * y + 3 * t) + .017 * cos(95 * y);
                body = lerp(body, float3(28, 92, 64), Pulse(d + crown, .13, .07) * .64);
                body = lerp(body, float3(120, 177, 84), Pulse(d + crown, .065, .038) * .74);
                body = lerp(body, float3(185, 216, 115), Pulse(d, .014, .023) * .62);
                float shade = cos(14 * x + 10 * y + sin(6 * y)) * cos(17 * x - 13 * y + 1.2 * sin(9 * x));
                shade = smoothstep(.30, .78, shade + .18 * sin(19 * y - 21 * x));
                body = lerp(body, float3(23, 79, 54), shade * .26);
                alpha = smoothstep(-.025, .025, d);
                #elif defined(HABITAT_POLAR)
                float snow = .062 * sin(17 * y - 5 * t) + .037 * cos(42 * y - 9 * t) + .02 * sin(73 * y);
                float d = _Direction * (_Front + .31 * (y - .5) + snow - x);
                float wind = 24 * y - 6 * x + sin(5 * x + 8 * y - 2.2 * t);
                float facets = abs(sin(7 * x + 8 * y) * sin(9 * x - 3.7 * y));
                float depth = saturate(.34 + y * .39 + facets * .21);
                body = lerp(float3(156, 211, 244), float3(62, 102, 162), depth);
                body = lerp(body, float3(183, 220, 252), Pulse(sin(wind), 1, .19) * .23);
                float powder = .029 * sin(61 * y - 10 * t) + .011 * cos(133 * y);
                body = lerp(body, float3(234, 248, 255), Pulse(d + powder, .042, .054) * .88);
                float streaks = Pulse(sin(wind * 3.2), 1, .15) * Pulse(d, .008, .16);
                body = lerp(body, float3(246, 254, 255), step(.984, Grain(input.uv)) * .42 + streaks * .43);
                float wisps = .024 * sin(92 * y - 15 * t) + .060 * sin(37 * y - 5 * t);
                alpha = smoothstep(-.106, .087, d + wisps);
                #else
                float lean = .26 * (y - .48) + .028 * sin(17 * y - t * 6) + .016 * sin(51 * y);
                float d = _Direction * (_Front + lean - x);
                float sunlight = Pulse(x + y * .19, .12, .49) * Pulse(y, .13, .69);
                body = lerp(float3(126, 183, 80), float3(207, 225, 115), sunlight * .90);
                float lowerField = smoothstep(.29, 1.09, y + .073 * sin(8 * x - t * 1.4));
                body = lerp(body, float3(70, 137, 58), lowerField * .60);
                float field = sin(68 * x + 19 * y + sin(22 * x + 12 * y));
                body = lerp(body, float3(92, 148, 57), Pulse(field, 1, .14) * smoothstep(.54, .99, y) * .23);
                float sweep = 18 * y + 4 * x + 1.33 * sin(4 * x - 3 * y - t * 2.2);
                float broken = smoothstep(-.15, .78, sin(11 * x + 8 * y - t * 2.8));
                float wisps = Pulse(sin(sweep * 1.7), 1, .10) * broken;
                body = lerp(body, float3(239, 247, 172), wisps * (.34 + Pulse(d, .09, .125) * .25));
                float glow = Pulse(d, .025, .033) * (.43 + .25 * sin(20 * y - 3 * t));
                body = lerp(body, float3(237, 246, 162), glow);
                alpha = smoothstep(-.055, .027, d + .011 * cos(114 * y));
                #endif

                float3 color = body / 255.0;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                color = GammaToLinearSpace(color);
                #endif
                return float4(color, max(alpha, _Solid));
            }
            ENDCG
        }
    }
}
