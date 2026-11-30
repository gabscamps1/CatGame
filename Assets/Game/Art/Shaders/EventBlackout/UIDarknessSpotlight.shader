Shader "UI/DarknessSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture (nao usado)", 2D) = "white" {}

        [Header(Darkness)]
        _DarkColor ("Cor da Escuridao (A = opacidade)", Color) = (0, 0, 0, 0.97)

        [Header(Edge)]
        _Softness ("Suavidade da Borda", Range(0, 1)) = 0.5
        _Falloff ("Curva da Borda", Range(0.2, 4)) = 1

        // Controlados pelo DarknessEffect a cada frame.
        [HideInInspector] _Center ("Centro da Luz (UV)", Vector) = (0.5, 0.5, 0, 0)
        [HideInInspector] _Radius ("Raio da Luz (alturas da imagem)", Float) = 0.22
        [HideInInspector] _Aspect ("Aspect (Largura / Altura)", Float) = 1.7778
        [HideInInspector] _Intensity ("Intensidade", Float) = 0

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _DarkColor;
            float _Softness;
            float _Falloff;
            float4 _Center;
            float _Radius;
            float _Aspect;
            float _Intensity;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color;
                return OUT;
            }

            // Centro, raio, pulsar e revelar sao calculados uma vez por frame no DarknessEffect.
            // Aqui sobra so o que muda por pixel.
            fixed4 frag(v2f IN) : SV_Target
            {
                // Distancia em alturas da imagem, para o circulo ficar redondo em qualquer proporcao
                float d = length((IN.texcoord - _Center.xy) * float2(_Aspect, 1.0));

                // Borda suave com antialiasing
                float aa = fwidth(d);
                float inner = min(_Radius * (1.0 - _Softness), _Radius - aa);
                float m = pow(smoothstep(inner, _Radius, d), _Falloff);

                fixed4 col = IN.color;
                col.rgb *= _DarkColor.rgb;
                col.a *= _DarkColor.a * m * _Intensity;
                return col;
            }
            ENDCG
        }
    }
}
