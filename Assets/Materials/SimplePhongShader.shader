Shader "Custom/SimplePhongShader"
{
    Properties
    {
        _LightColor ("Light Color", Color) = (1,1,1,1)
        _AmbientIntensity ("Ambient Intensity", Range(0,1)) = 0.2
        _DiffuseIntensity ("Diffuse Intensity", Range(0,1)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // Vertex shader input structure.
            struct appdata
            {
                float4 pos    : POSITION;
                float4 color  : COLOR;
                float3 normal : NORMAL;
            };

            // Fragment shader input structure.
            struct v2f
            {
                float4 pos       : SV_POSITION;
                float4 color     : COLOR;
                float3 normalDir : TEXCOORD0;
            };

            // Uniforms.
            float4 _LightColor;
            float3 _LightDirection;
            float  _AmbientIntensity;
            float  _DiffuseIntensity;


            // Vertex shader.
            v2f vert (appdata vertex)
            {
                v2f output;

                output.pos = UnityObjectToClipPos(vertex.pos);                          // Transform vertex position to clip space.
                output.normalDir = normalize(UnityObjectToWorldNormal(vertex.normal));  // Transform vertex normal to world space and normalize it.
                output.color = vertex.color;                                            // Pass vertex color to shader fragment.

                return output;
            }

            // Fragment shader.
            fixed4 frag (v2f i) : SV_Target
            {
                float3 normal   = normalize(i.normalDir);        // Normalize fragment interpolated normal (it's not normalized by default).
                float3 lightDir = normalize(_LightDirection);    // Normalize light source direction.

                float3 ambient = _AmbientIntensity * _LightColor.rgb;
                float3 diffuse = _DiffuseIntensity * max(0.0, dot(normal, lightDir)) * _LightColor.rgb;

                float3 finalColor = i.color.rgb * (ambient + diffuse);

                return float4(finalColor, 1.0);
            }
            ENDCG
        }
    }
}