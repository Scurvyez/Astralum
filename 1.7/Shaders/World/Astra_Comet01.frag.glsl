#version 450

layout(location = 0) in vec3 vUv;
layout(location = 1) flat in vec4 vVisualData;

layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _ComaColor;        // @color @default = vec4(0.72, 0.95, 0.88, 1.0)
    vec4 _IonColor;         // @color @default = vec4(0.38, 0.65, 1.0, 1.0)
    vec4 _DustColor;        // @color @default = vec4(1.0, 0.88, 0.68, 1.0)

    float _ComaIntensity;   // @default = 1.4
    float _CoreIntensity;    // @default = 2.0
    float _IonIntensity;    // @default = 0.85
    float _DustIntensity;   // @default = 0.65

    float _ComaStructure;   // @default = 0.22
    float _IonStructure;    // @default = 0.55
    float _DustStructure;   // @default = 0.30
    float _TailMotion;      // @default = 0.12
} u;

const float TAU = 6.28318530718;

float hash21(vec2 p)
{
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);

    return fract(p.x * p.y);
}

float noise2(vec2 p)
{
    vec2 i = floor(p);
    vec2 f = fract(p);

    vec2 w = f * f * (3.0 - 2.0 * f);

    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));

    return mix(mix(a, b, w.x), mix(c, d, w.x), w.y);
}

vec3 renderComa(vec2 uv, float seed, float phase, float activity)
{
    vec2 p = uv * 2.0 - 1.0;

    float r2 = dot(p, p);
    float r = sqrt(r2);

    float edge = 1.0 - smoothstep(0.65, 1.0, r);
    vec2 drift = vec2(cos(phase), sin(phase)) * 0.15;
    float n = noise2(p * 4.5 + vec2(seed * 31.0, seed * 17.0) + drift);
    float structure = 1.0 + (n * 2.0 - 1.0) * u._ComaStructure * activity;
    float coma = exp(-4.5 * r2) * structure * edge;
    float innerGlow = exp(-24.0 * r2) * edge;
    float core = exp(-180.0 * r2) * edge;
    vec3 tint = mix(vec3(0.88, 1.0, 0.92), vec3(1.0, 0.98, 1.12), seed);

    vec3 color = u._ComaColor.rgb * tint * (coma + innerGlow * 0.35) * u._ComaIntensity * u._ComaColor.a;
    color += vec3(1.0, 0.98, 0.94) * core * u._CoreIntensity;

    return color;
}

vec3 renderIonTail(vec2 uv, float seed, float phase, float activity)
{
    float along = clamp(uv.x, 0.0, 1.0);
    float across = uv.y * 2.0 - 1.0;

    float edge = 1.0 - smoothstep(0.65, 1.0, abs(across));
    float wave = sin(along * 9.0 - phase + seed * TAU) * sin(along * 4.0 + phase);

    float displacement = wave * u._TailMotion * activity * along;
    float shifted = across - displacement;

    float profile = exp(-7.0 * shifted * shifted);
    float frequency = mix(17.0, 31.0, seed);

    float filamentWave = sin(shifted * frequency + sin(along * 5.0 + seed * 13.0) * 1.4);
    float filaments = pow(0.5 + 0.5 * filamentWave, 4.0);
    float filamentNoise = noise2(vec2(along * 3.0, shifted * 15.0) + vec2(seed * 37.0, seed * 19.0));

    float streamer = filaments * mix(0.45, 1.0, filamentNoise);
    float pulse = 0.85 + 0.15 * sin(along * 15.0 - phase + seed * TAU);
    float structure = mix(1.0, 0.55 + streamer * pulse, clamp(u._IonStructure * activity, 0.0, 1.0));

    float centralFilament = exp(-48.0 * shifted * shifted);

    float fade = pow(1.0 - along, 1.6);
    float intensity = (profile * structure + centralFilament * 0.30) * edge * fade * u._IonIntensity;
    vec3 tint = mix(vec3(0.92, 1.0, 1.08), vec3(1.08, 1.04, 0.95), seed);

    return u._IonColor.rgb * tint * u._IonColor.a * intensity;
}

vec3 renderDustTail(vec2 uv, float seed, float phase, float activity)
{
    float along = clamp(uv.x, 0.0, 1.0);
    float across = uv.y * 2.0 - 1.0;

    float edge = 1.0 - smoothstep(0.45, 1.0, abs(across));
    float shifted = across - 0.08 * along * sin(seed * TAU);
    float profile = exp(-2.8 * shifted * shifted);
    
    float bands = sin(shifted * mix(8.0, 15.0, seed) + along * 2.5 + along * along * 3.0 + seed * TAU);
    bands = 0.5 + 0.5 * bands;

    vec2 drift = vec2(cos(phase), sin(phase)) * u._TailMotion * 0.2;
    float n = noise2(vec2(along * 2.0, shifted * 6.0) + vec2(seed * 23.0, seed * 41.0) + drift);
    float structure = mix(1.0, 0.65 + bands * 0.25 + n * 0.25, clamp(u._DustStructure * activity, 0.0, 1.0));

    float fade = pow(1.0 - along, 2.1);
    float intensity = profile * structure * edge * fade * u._DustIntensity;
    vec3 tint = mix(vec3(1.08, 1.0, 0.90), vec3(0.96, 1.0, 1.12), seed);

    return u._DustColor.rgb * tint * u._DustColor.a * intensity;
}

void main()
{
    float brightness = clamp(vUv.z, 0.0, 1.0);

    float component = vVisualData.r * 2.0;
    float seed = vVisualData.g;
    float phase = vVisualData.b * TAU;
    float activity = vVisualData.a;

    vec3 color;

    if (component < 0.5)
    {
        color = renderComa(vUv.xy, seed, phase, activity);
    }
    else if (component < 1.5)
    {
        color = renderIonTail(vUv.xy, seed, phase, activity);
    }
    else
    {
        color = renderDustTail(vUv.xy, seed, phase, activity);
    }

    outColor = vec4(color * brightness, 0.0);
}
