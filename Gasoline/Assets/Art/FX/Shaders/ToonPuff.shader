// Fumaça e fogo de desenho: contorno nítido e dois ou três tons. A textura guarda a "altura" do
// tufo (A) e o tom (R); o alfa da partícula corrói a borda, então ela encolhe em vez de apagar.
Shader "Gasoline/ToonPuff"
{
    Properties
    {
        _MainTex ("Tufo (R tom, A altura)", 2D) = "white" {}
        _Lit ("Tom claro", Color) = (1,1,1,1)
        _Shade ("Tom escuro", Color) = (0.55,0.55,0.68,1)
        _Hot ("Miolo quente (A = quanto)", Color) = (1,1,1,0)
        _Env ("Escurecer com o ambiente", Range(0,1)) = 0.6
        _HotAt ("Onde começa o miolo", Range(0,1)) = 0.3
        _Pull ("Quanto puxa para a câmera", Range(0,0.5)) = 0.12
        _Opacity ("Opacidade", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Lit, _Shade, _Hot; half _Env, _Opacity, _HotAt; float _Pull;
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; fixed4 col:COLOR; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata v)
            {
                v2f o;
                float3 vp = UnityObjectToViewPos(v.vertex);
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                float4 near = mul(UNITY_MATRIX_P, float4(vp * (1 - _Pull), 1));   // não corta reto no asfalto
                o.pos.z = near.z / near.w * o.pos.w;
                o.col = v.color;
                o.col.rgb *= lerp(1, saturate(UNITY_LIGHTMODEL_AMBIENT.rgb * 1.3 + 0.35), _Env);
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                half cut = (1 - i.col.a) * 0.92 + 0.05;
                half h = t.a - cut;
                fixed4 c;
                c.a = smoothstep(0, 0.07, h) * _Opacity;
                c.rgb = lerp(_Shade.rgb, _Lit.rgb, smoothstep(0.46, 0.54, t.r)) * i.col.rgb;
                c.rgb = lerp(c.rgb, _Hot.rgb, smoothstep(_HotAt, _HotAt + 0.06, h) * _Hot.a);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
