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

// Fraction to crop from each edge (0 = no crop, 1 = fully cropped).
// x = top, y = bottom, z = left, w = right.
float4 CropAmounts;

// How much the crop boundary curves inward at the sides (in UV units).
// 0 = straight line. Higher values = more curvature.
float Curvature;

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

float4 CurvedCropPS(VertexShaderOutput input) : COLOR0
{
    float4 color = tex2D(SpriteTextureSampler, input.TexCoord) * input.Color;

    float u = input.TexCoord.x;
    float v = input.TexCoord.y;

    // Squared displacement from centre for parabolic curves.
    // 0 at centre, 1 at edges.
    float hDisp = 4.0 * (u - 0.5) * (u - 0.5);
    float vDisp = 4.0 * (v - 0.5) * (v - 0.5);

    // Top crop: boundary shifts downward at edges (clips more at sides).
    if (CropAmounts.x > 0)
    {
        float bound = CropAmounts.x + Curvature * hDisp;
        if (v < bound) discard;
    }

    // Bottom crop: boundary shifts upward at edges.
    if (CropAmounts.y > 0)
    {
        float bound = 1.0 - CropAmounts.y - Curvature * hDisp;
        if (v > bound) discard;
    }

    // Left crop: boundary shifts rightward at edges.
    if (CropAmounts.z > 0)
    {
        float bound = CropAmounts.z + Curvature * vDisp;
        if (u < bound) discard;
    }

    // Right crop: boundary shifts leftward at edges.
    if (CropAmounts.w > 0)
    {
        float bound = 1.0 - CropAmounts.w - Curvature * vDisp;
        if (u > bound) discard;
    }

    return color;
}

technique CurvedCrop
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL SpriteVS();
        PixelShader = compile PS_SHADERMODEL CurvedCropPS();
    }
}
