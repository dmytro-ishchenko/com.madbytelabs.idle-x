Shader "Hidden/After/Portrait"
{
    Properties { _MainTex ("Synty palette", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Depth;
            float4x4 _View, _LightView;
            float4 _Tone, _Fabric;
            float _Coat, _Freckles, _Detail, _Head, _Shadow, _Skin, _Silver;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
                float3 light : TEXCOORD3;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                float3 p = mul(_View, world).xyz;
                o.pos = float4(p.xy, p.z * .18 + .5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y *= -1;
                #endif
                #if !defined(UNITY_REVERSED_Z)
                    o.pos.z = 1 - o.pos.z;
                #endif
                o.uv = v.texcoord;
                o.local = world.xyz - float3(0, _Head, 0);
                o.normal = mul((float3x3)_View, UnityObjectToWorldNormal(v.normal));
                o.light = mul(_LightView, world).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Shadow > 0) return float4(i.light.zzz, 1);
                float3 a = tex2D(_MainTex, i.uv).rgb;
                float3 n = normalize(i.normal);
                float y = i.local.y;
                if (_Tone.a > 0)
                {
                    float3 source = a;
                    float3 dye = _Tone.rgb * (.62 + 2.6 * dot(a, float3(.33,.45,.22)));
                    float gray = smoothstep(.073,.122,abs(i.local.x)) * (1 - smoothstep(.14,.24,y));
                    a = lerp(a, lerp(dye, float3(.51,.46,.39), gray * _Silver), _Tone.a);
                    // Tessa's hair shares a mesh with the goggles. Keep the palette's metal and lenses.
                    if (_Detail == 1) a = source.b > source.r*.6 ? source * float3(.90,1.13,1.27)
                        : source * float3(1.64,1.39,1.17);
                    if (_Detail == 2 && source.r > source.g*2.6) a = float3(.63,.22,.053);
                }
                else if (_Coat > .5)
                {
                    float fabric = 1 - smoothstep(-.069,-.049,y);
                    if (y > -.167 && a.r > a.g*1.38 && a.g > a.b*1.14 && abs(i.local.x) < .092) fabric = 1 - smoothstep(-.162,-.151,y);
                    float3 dyed = _Fabric.rgb * (.39 + 2.25 * dot(a, float3(.33,.45,.22)));
                    a = lerp(a * float3(_Skin,_Skin*.96,_Skin*.92), dyed, fabric * _Fabric.a);
                    if (_Freckles > .5 && y > .024 && y < .061 && i.local.z > .095 && abs(i.local.x)<.091)
                    {
                        float2 p = i.local.xy * 76;
                        float2 seed = frac(sin(mul(float2x2(51,71,12,37), floor(p))) * 755);
                        float spot = distance(frac(p), .18 + seed*.64);
                        a *= 1 - .57*(1 - smoothstep(.09,.22,spot))*step(.24,seed.x);
                    }
                }

                float3 key = normalize(float3(-.54,.74,.83));
                float kd = dot(n, key);
                float visibility = 0;
                [unroll] for (int x=-2; x<=2; ++x)
                [unroll] for (int j=-2; j<=2; ++j)
                {
                    float2 uv = i.light.xy*.5+.5 + float2(x,j)*.0024;
                    float z = tex2D(_Depth,uv).r;
                    visibility += step(z, i.light.z + .012 + .019*(1-saturate(kd))) * .04;
                }
                float3 ambient = lerp(float3(.3,.15,.11), float3(.54,.58,.67), n.y*.5+.5);
                ambient += .099*pow(saturate(n.y+.31),3);
                float3 lit = a * (ambient + float3(1.03,.94,.81) * saturate(kd+.08) * (.13+.87*visibility));
                lit *= float3(1.03,1,.985);
                lit += float3(.047,.026,.013)*saturate(-n.y+.12) * sqrt(a);
                lit = lit / (1 + .44*lit) * 1.07;
                float edge = pow(saturate(dot(n,normalize(float3(.86,.47,-.18)))),3);
                lit += edge * float3(1.36,.84,.42) * (.32+sqrt(a));
                lit += pow(saturate(dot(n,normalize(float3(-.8,.23,-.15)))),5) * float3(.17,.25,.32);
                lit *= .64 + .36*smoothstep(-.21,.025,y);
                lit *= .85 + .15*saturate(i.local.z*8+.25);
                return float4(lit, 1);
            }
            ENDCG
        }
    }
}
