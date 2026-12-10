// Liquid Glass Engineering: the WPF glass pixel shader (ps_3_0).
//
// Applied by GlassShaderEffect to a surface's lens: a live copy of the scene's
// backdrop (and of any glass beneath) laid out `margin` beyond the surface on
// every side, frosted by WPF's BlurEffect for Regular glass. The shader
// refracts and tones it (mixing a menu panel's glass toward the legibility
// backing), adds the increased-contrast border, the rim light and the
// pointer glow (in that order, as on every port), and returns
// premultiplied glass that WPF composites over the real backdrop (the
// composite of spec/OPTICS.md with `base` drawn by WPF).

#include "LiquidGlass.hlsli"

sampler2D Input : register(s0);          // premultiplied backdrop (frosted for Regular)

float4 LensGeometry : register(c0);      // lens size (xy) and surface size (zw), layout units
float4 ShapeOptics : register(c1);       // corner extent, corner exponent, refraction, frosted bevel width
float4 MaterialOptics : register(c2);    // regular (0/1), dark (0/1), nested (0/1), increased contrast (0/1)
float4 TintOptics : register(c3);        // tint rgb, tint on (0/1)
float4 GlowOptics : register(c4);        // glow center (xy, from the surface center), radius, amount
float4 FillWeights : register(c5);       // Regular fill: 1-D tap weights for offsets 0..3
float4 FillOptics : register(c6);        // Regular fill: weight for offset 4, tap spacing (layout units), unused, unused
float4 DdxUvDdyUv : register(c7);        // supplied by WPF: d(uv)/dx (xy) and d(uv)/dy (zw) per device pixel
float4 FrostedOptics : register(c8);     // frosted material enabled, tint opacity, center and edge backdrop mix
float4 SurfaceOptics : register(c9);    // segment scales, popup diffusion radius, segment pass (0 default, 1 body, 2 labels)

float4 Unpremultiply(float4 c)
{
    return float4(c.rgb / max(c.a, 1e-5), c.a);
}

// The wide fill blur, sampled from the frost over a sparse 9 x 9 grid (FrostFillKernel).
float4 FillAt(float2 uv, float2 tapStep)
{
    float weights[5] = { FillWeights.x, FillWeights.y, FillWeights.z, FillWeights.w, FillOptics.x };
    float4 fill = 0;
    [unroll] for (int j = -4; j <= 4; j++)
    {
        float4 row = 0;
        [unroll] for (int i = -4; i <= 4; i++)
            row += weights[abs(i)] * tex2Dlod(Input, float4(uv + float2(i, j) * tapStep, 0, 0));
        fill += weights[abs(j)] * row;
    }
    return fill;
}

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 lens = LensGeometry.xy;
    float2 size = LensGeometry.zw;
    // One device pixel in layout units, measured from the texture itself, so
    // DPI and render transforms are always accounted for: the larger of the
    // layout lengths one device pixel spans along x and along y. Each is the
    // length of the full derivative vector, so rotation (where du/dy and dv/dx
    // carry it all) and skew count as well as scale.
    float pixel = max(max(length(lens * DdxUvDdyUv.xy), length(lens * DdxUvDdyUv.zw)), 1e-4);
    float2 p = uv * lens - 0.5 * lens;
    float3 field = lgShapeField(p, size, ShapeOptics.xy);
    // The rim's outer shade ends one unit (plus a pixel) outside the outline.
    if (field.x > 1.0 + pixel) return 0;

    float regular = MaterialOptics.x;
    float dark = MaterialOptics.y;
    float frosted = FrostedOptics.x;
    float depth = max(0.0, -field.x);
    float bevel = 1.0 - smoothstep(0.0, max(1.0, ShapeOptics.w), depth);
    float2 offset = frosted > 0.5 ? -field.yz * bevel * ShapeOptics.z : lgRefractionOffset(field, ShapeOptics.z);
    if (SurfaceOptics.x > 0.0)
    {
        float2 position = abs(p) / max(1.0, 0.5 * size);
        float across = 1.0 - smoothstep(0.05, 0.98, position.x);
        float magnification = lerp(1.0, SurfaceOptics.x, across);
        float side = smoothstep(0.32, 0.98, position.x) * (1.0 - smoothstep(0.05, 0.92, position.y));
        offset = float2(sign(p.x) * side * SurfaceOptics.y, p.y / magnification - p.y);
    }
    float2 suv = uv + offset / lens;
    if (SurfaceOptics.w > 1.5)
    {
        // Keep the center legible and bend only the labels passing through the capsule's bevel.
        float inkBevel = 1.0 - smoothstep(1.0, 9.0, depth);
        return tex2Dlod(Input, float4(uv + offset * inkBevel / lens, 0, 0)) * lgCoverage(field.x, pixel);
    }
    float4 scene = tex2Dlod(Input, float4(suv, 0, 0));
    if (SurfaceOptics.z > 0.0)
    {
        // Keep contours legible through the bevel and diffuse them behind the menu text.
        float2 d = SurfaceOptics.z / lens;
        float4 diffuse = scene * 0.28;
        diffuse += (tex2Dlod(Input, float4(suv + float2(d.x, 0), 0, 0)) +
                    tex2Dlod(Input, float4(suv - float2(d.x, 0), 0, 0)) +
                    tex2Dlod(Input, float4(suv + float2(0, d.y), 0, 0)) +
                    tex2Dlod(Input, float4(suv - float2(0, d.y), 0, 0))) * 0.11;
        diffuse += (tex2Dlod(Input, float4(suv + d * 0.72, 0, 0)) +
                    tex2Dlod(Input, float4(suv - d * 0.72, 0, 0)) +
                    tex2Dlod(Input, float4(suv + float2(d.x, -d.y) * 0.72, 0, 0)) +
                    tex2Dlod(Input, float4(suv - float2(d.x, -d.y) * 0.72, 0, 0))) * 0.07;
        scene = lerp(scene, diffuse, smoothstep(3.0, 24.0, depth));
    }
    float4 src = Unpremultiply(scene);
    if (regular > 0.5)
    {
        float4 fill = Unpremultiply(FillAt(suv, FillOptics.yy / lens));
        src.rgb = lgFrostColor(src.rgb, fill.rgb, dark);
    }

    float cover = lgCoverage(field.x, pixel);
    float4 glass;
    if (frosted > 0.5)
    {
        // The input has already been blurred. Keep its tones visible through a neutral tint.
        float edge = 1.0 - smoothstep(0.15, 0.90, depth / max(1.0, ShapeOptics.w));
        float backdrop = src.a * lerp(FrostedOptics.z, FrostedOptics.w, edge);
        float3 color = lerp(TintOptics.rgb, src.rgb, backdrop);
        // Cover the sharp backdrop wherever the owner window supplied pixels for the blur.
        float alpha = lerp(FrostedOptics.y, 0.99, smoothstep(0.10, 0.72, src.a)) * cover;
        if (SurfaceOptics.w > 0.5) alpha = cover;
        glass = float4(color * alpha, alpha);
    }
    else
    {
        glass = lgComposeBody(src, 0, field, regular, dark, MaterialOptics.z, TintOptics.rgb, TintOptics.a, pixel, 0);
    }

    // Increased contrast: a 1-unit inner border (black 0.18 light, white 0.28
    // dark), beneath the rim light so the specular line keeps its brightness.
    float band = (cover - lgCoverage(field.x + 1.0, pixel)) * MaterialOptics.w;
    float4 border = float4(dark.xxx, 1.0) * lerp(0.18, 0.28, dark) * band;
    glass = border + glass * (1.0 - border.a);

    float4 rim = 0.32 * lgRimOverlay(field, dark, pixel, TintOptics.rgb, TintOptics.a);
    glass = rim + glass * (1.0 - rim.a);

    float4 glow = lgGlow(p, GlowOptics.xy, max(GlowOptics.z, 1e-3), dark, GlowOptics.w, cover);
    return glow + glass * (1.0 - glow.a);
}
