#version 450

layout(location = 1) in vec3 vUv;

layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _CoreColor;     // @color @default = vec4(0.75, 0.9, 1.0, 1.0)
    float _Intensity;    // @default = 2.25
    float _CorePower;    // @default = 4.0
    float _TailPower;    // @default = 2.2
    float _FadeIn;       // @default = 0.15
    float _FadeOut;      // @default = 0.30
} u;

void main()
{
    float along = clamp(vUv.x, 0.0, 1.0);
    float across = abs(vUv.y - 0.5) * 2.0;
    float progress = clamp(vUv.z, 0.0, 1.0);

    // existing spatial brightness profile
    float tail = pow(along, u._TailPower);
    float core = pow(clamp(1.0 - across, 0.0, 1.0), u._CorePower);

    // lifetime brightness envelope
    float fadeIn = smoothstep(0.0, max(u._FadeIn, 0.0001), progress);
    float fadeOut = smoothstep(0.0, max(u._FadeOut, 0.0001), 1.0 - progress);

    float lifetimeFade = fadeIn * fadeOut;

    float alpha = tail * core * lifetimeFade * u._CoreColor.a;
    vec3 color = u._CoreColor.rgb * u._Intensity;

    outColor = vec4(color * alpha, alpha);
}