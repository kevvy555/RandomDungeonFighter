#if OPENGL
#define VS_PROFILE vs_3_0
#define PS_PROFILE ps_3_0
#else
#define VS_PROFILE vs_4_0_level_9_1
#define PS_PROFILE ps_4_0_level_9_1
#endif

float4x4 MatrixTransform;

struct VertexInput
{
    float4 Position : POSITION0;
    float4 Color : COLOR0;
    float2 TexCoord : TEXCOORD0;
};

struct VertexOutput
{
    float4 Position : SV_Position;
    float4 Color : COLOR0;
    float2 TexCoord : TEXCOORD0;
};

VertexOutput VS(VertexInput input)
{
    VertexOutput o;
    o.Position = mul(input.Position, MatrixTransform);
    o.Color = input.Color;
    o.TexCoord = input.TexCoord;
    return o;
}

// These are exposed to C# as Texture2D parameters (see parameter dump).
texture TextureSampler;
sampler2D MaskSamp = sampler_state
{
    Texture = <TextureSampler>;
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture SeedSampler;
sampler2D SeedSamp = sampler_state
{
    Texture = <SeedSampler>;
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};

float2 TexelSize;
float PixelsPerTile;

float4 FloorColor;
float4 WallColor;
float EdgePx;

float DebugMode;

float4 PS(VertexOutput input) : COLOR0
{
    float2 uv = input.TexCoord;

    // sanity: prove the effect is running (no texture sampling needed)
    if (DebugMode > 98.5)
        return float4(1, 0, 1, 1);

    float mask = tex2D(MaskSamp, uv).r;

    if (DebugMode < 0.5)
    {
        // normal
    }
    else if (DebugMode < 1.5)
    {
        // debug 1: mask.
        return float4(mask, mask, mask, 1);
    }

    float4 seed = tex2D(SeedSamp, uv);
    if (DebugMode < 2.5)
    {
        // debug 2: seed.
        return float4(seed.r, seed.g, seed.a, 1);
    }

    if (seed.a <= 0.0)
    {
        float4 c0 = lerp(FloorColor, WallColor, mask);
        c0.a = 1;
        return c0;
    }

    float2 p = uv;
    float2 q = seed.rg;

    float2 dp = (q - p) / TexelSize;
    float dist2 = dot(dp, dp);

    // Edge blend using squared distance to avoid sqrt.
    float edge2 = EdgePx * EdgePx;
    float a = saturate((edge2 - dist2) / edge2);
    if (mask < 0.5)
        a = 1.0 - a;

    float4 c1 = lerp(FloorColor, WallColor, a);
    c1.a = 1;
    return c1;
}

technique T
{
    pass P
    {
        VertexShader = compile VS_PROFILE VS();
        PixelShader = compile PS_PROFILE PS();
    }
}
