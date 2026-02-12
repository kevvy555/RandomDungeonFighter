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

sampler SeedSampler : register(s0);

// texel size of seed texture (1/width, 1/height)
float2 TexelSize;
float Step;

float4 PS(VertexOutput input) : COLOR0
{
    // Seed texture encodes nearest feature position in RG as normalized UV.
    // If alpha == 0 => no seed.

    float2 uv = input.TexCoord;

    float4 best = tex2D(SeedSampler, uv);
    float bestDist = 1e20;

    if (best.a > 0.0)
    {
        float2 p = uv;
        float2 q = best.rg;
        float2 d = (q - p);
        // scale to pixels for comparison
        float2 dp = d / TexelSize;
        bestDist = dot(dp, dp);
    }

    float2 offsets[4] = {
        float2(0,-1),
        float2(-1,0),
        float2(1,0),
        float2(0,1)
    };

    for (int i = 0; i < 4; i++)
    {
        float2 duv = offsets[i] * Step * TexelSize;
        float2 suv = uv + duv;
        float4 cand = tex2D(SeedSampler, suv);
        if (cand.a <= 0.0)
            continue;

        float2 p = uv;
        float2 q = cand.rg;
        float2 d = (q - p);
        float2 dp = d / TexelSize;
        float dist = dot(dp, dp);
        if (dist < bestDist)
        {
            bestDist = dist;
            best = cand;
        }
    }

    return best;
}

technique T
{
    pass P
    {
        VertexShader = compile VS_PROFILE VS();
        PixelShader = compile PS_PROFILE PS();
    }
}
