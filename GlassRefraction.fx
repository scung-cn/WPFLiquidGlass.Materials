sampler2D input : register(s0); // 未模糊背景，用于边缘折射
sampler2D blurredInput : register(s1); // 高斯模糊后的背景

//--- 从 WPF 传入的参数 ---

// Border 的实际尺寸 (Width, Height)
float2 BorderSize : register(c4);
// Border 的圆角半径 (CornerRadius)
float CornerRadius : register(c5);
// 折射影响宽度 (WPF DIP)
float EffectWidth : register(c6);
// 折射位移 (WPF DIP)
float RefractionDips : register(c7);
// 红/蓝通道相对绿通道的色散位移 (WPF DIP)
float DispersionDips : register(c8);

//----------------------------------------------------------
// 通用 2D 圆角矩形有向距离函数 (SDF)
// p: 当前像素坐标 (相对于矩形中心)
// b: 矩形的半尺寸 (Width/2, Height/2)
// r: 圆角半径
// 返回值: <0 在内部, =0 在边缘, >0 在外部
//----------------------------------------------------------
float sdRoundRect(float2 p, float2 b, float r, out float2 q)
{
    q = abs(p) - (b - r);
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
}

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 pixelPos = (uv - 0.5) * BorderSize;
    float2 halfSize = BorderSize * 0.5;
    float2 q;
    float sdfDistance = sdRoundRect(pixelPos, halfSize, CornerRadius, q);
    float2 normalGradient = max(q, 0.0);
    float gradientLengthSquared = dot(normalGradient, normalGradient);
    if (gradientLengthSquared > 1e-6)
        normalGradient *= rsqrt(gradientLengthSquared);
    else
        normalGradient = q.x > q.y ? float2(1.0, 0.0) : float2(0.0, 1.0);
    float2 uvPerDip = 1.0 / max(BorderSize, float2(1.0, 1.0));
    float4 blurred = tex2D(blurredInput, uv);

    // 轻微模糊铺满玻璃；边缘在模糊底层上叠加折射和色散。
    float edgeFactor = smoothstep(-max(EffectWidth, 0.001), 0.0, sdfDistance) * step(0.001, EffectWidth);

    float2 sampleDirection = -sign(pixelPos) * normalGradient;
    float2 refractionOffset = sampleDirection * RefractionDips * edgeFactor * uvPerDip;
    float2 dispersionOffset = sampleDirection * DispersionDips * edgeFactor * uvPerDip;
    float2 uvG = uv + refractionOffset;
    float2 uvR = uvG + dispersionOffset;
    float2 uvB = uvG - dispersionOffset;

    float4 r = tex2D(input, uvR);
    float4 g = tex2D(input, uvG);
    float4 b = tex2D(input, uvB);
    float4 refracted = float4(r.r, g.g, b.b, max(r.a, max(g.a, b.a)));

    return lerp(blurred, refracted, edgeFactor * 0.7);
}
