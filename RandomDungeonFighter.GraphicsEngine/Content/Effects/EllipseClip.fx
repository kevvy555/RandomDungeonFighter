#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0
#define PS_SHADERMODEL ps_4_0
#endif

float4x4 MatrixTransform;

Texture2D SpriteTexture;
sampler2D SpriteTextureSampler = sampler_state
{
    Texture = <SpriteTexture>;
};

// Ellipse parameters in full-texture UV space.
float2 EllipseCenter; // typically (0.5, 0.5)
float2 EllipseRadii;  // typically (0.5, 0.5)

// Width of the smooth alpha falloff at the ellipse boundary
// (in squared-distance units). 0 = hard clip.
float EdgeSmoothing;

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 TexCoord : TEXCOORD0;
};

VertexShaderOutput SpriteVS(
    float4 position : POSITION0,
    float4 color : COLOR0,
    float2 texCoord : TEXCOORD0)
{
    VertexShaderOutput output;
    output.Position = mul(position, MatrixTransform);
    output.Color = color;
    output.TexCoord = texCoord;
    return output;
}

float4 EllipseClipPS(VertexShaderOutput input) : COLOR0
{
    float4 color = tex2D(SpriteTextureSampler, input.TexCoord) * input.Color;

    float2 d = (input.TexCoord - EllipseCenter) / EllipseRadii;
    float dist = dot(d, d); // 1.0 at the ellipse boundary

    if (EdgeSmoothing > 0)
    {
        color.a *= smoothstep(1.0 + EdgeSmoothing, 1.0 - EdgeSmoothing, dist);
    }
    else
    {
        if (dist > 1.0)
            discard;
    }

    return color;
}

technique EllipseClip
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL SpriteVS();
        PixelShader = compile PS_SHADERMODEL EllipseClipPS();
    }
}
