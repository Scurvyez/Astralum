#version 450

layout(location = 1) in vec2 vUv;

layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _LineColor;    // @color @default = vec4(1.0, 1.0, 1.0, 0.75)
    float _EndpointFade; // @default = 0.0
} u;

void main()
{
    float distanceFromCenter = abs(vUv.y * 2.0 - 1.0);
    float profile = 1.0 - smoothstep(0.15, 1.0, distanceFromCenter);

    float endpointFade = 1.0;

    if (u._EndpointFade > 0.0)
    {
        float distanceFromEndpoint = min(vUv.x, 1.0 - vUv.x);

        endpointFade = smoothstep(0.0, u._EndpointFade, distanceFromEndpoint);
    }

    float brightness = profile * endpointFade * u._LineColor.a;

    outColor = vec4(u._LineColor.rgb * brightness, brightness);
}