Shader "Tideglass/Reef"
{
    Properties
    {
        _Depth ("Water", Color) = (0.1, 0.6, 0.7, 1)
        _Floor ("Sand", Float) = 0
        _Glint ("Nacre", Float) = 0
        _Hue ("Pearl color", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varying
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 tint : TEXCOORD1;
                float3 local : TEXCOORD2;
            };
            CBUFFER_START(UnityPerMaterial)
                float4 _Depth, _Hue;
                float _Floor, _Glint;
            CBUFFER_END

            Varying vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varying o;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.local = v.vertex.xyz;
                o.pos = TransformWorldToHClip(o.world);
                float3 normal = TransformObjectToWorldNormal(v.normal);
                if (_Glint==1) normal=normalize(lerp(normal,TransformObjectToWorldNormal(o.local),.72));
                float3 sun = normalize(float3(-0.45,0.82,-0.3));
                float3 eye = normalize(_WorldSpaceCameraPos-o.world);
                float diffuse = max(0,dot(normal,sun));
                float spark = pow(saturate(dot(normal,normalize(sun+eye))),16);
                float edge = pow(1-saturate(dot(normal,eye)),3);
                o.tint = v.color.rgb*_Hue.rgb*(float3(.39,.51,.59) + .55*diffuse)
                       + spark*(.11+_Glint*.57) + edge*float3(.04,.15,.18);
                if (_Glint==1) o.tint+=float3(.24,.08,.21)*edge;
                if (_Glint==2) o.tint=v.color.rgb*1.14+spark*.2;
                return o;
            }

            float4 frag(Varying i) : SV_Target
            {
                float2 uv = i.world.xz;
                float time = _Time.y*.7;
                if (_Floor==3)
                {
                    float3 d=normalize(i.local);
                    float rays=pow(.5+.5*sin(atan2(d.x+.4,-d.z-.38)*19+time*.5),6);
                    float glow=pow(saturate(dot(d,normalize(float3(-.4,.8,-.38)))),6);
                    return float4(lerp(_Depth.rgb,float3(.68,1,.92),saturate(d.y)*.65+glow*.4)+rays*glow*.11,1);
                }
                float2 wave = uv + .32*sin(uv.yx*2.3+time);
                float lines = sin(wave.x*3.9+time) + cos(wave.y*4.5-time) + .4*sin(wave.x*2+wave.y*4);
                float light = pow(saturate(1-abs(lines)*.93),4);
                float3 color = i.tint;
                if (_Floor>.5)
                {
                    float grain=sin(uv.x*15+3*cos(uv.y*2.2+sin(uv.x)))*.022;
                    float dune=.5+.25*cos(uv.x*.72+uv.y*.37)+.25*sin(uv.y*1.3+cos(uv.x));
                    color=lerp(float3(.045,.29,.36),float3(.72,.76,.58),.22+.6*dune)+grain;
                    color=lerp(color,_Depth.rgb,.24);
                }
                color += (_Floor>.5 ? .17 : .065)*light;
                if (_Floor==2) color*=.38+.62*smoothstep(.14,.81,length(i.local.xz));
                float dist = distance(i.world,_WorldSpaceCameraPos);
                float stripe=uv.x*1.72+uv.y*.8+time*.45+i.world.y*.62;
                float shaft=.5+.5*sin(stripe+.7*sin(stripe*.47+time*.3));
                color += float3(.13,.2,.17)*pow(shaft,5)*smoothstep(.4,9,dist);
                return float4(lerp(color,_Depth.rgb,smoothstep(1,32,dist)*.98),1);
            }
            ENDHLSL
        }
    }
}
