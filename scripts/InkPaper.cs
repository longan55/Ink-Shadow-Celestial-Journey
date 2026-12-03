using Godot;

namespace InkArcher;

/// <summary>宣纸质感背景：纸纤维、淡墨晕染与边缘压暗。</summary>
public static class InkPaper
{
    private const string ShaderCode = @"
shader_type canvas_item;

uniform vec4 paper : source_color = vec4(0.930, 0.902, 0.833, 1.0);
uniform vec4 ink : source_color = vec4(0.13, 0.145, 0.15, 1.0);

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x),
               mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 5; i++) {
        v += a * noise(p);
        p *= 2.02;
        a *= 0.5;
    }
    return v;
}

void fragment() {
    vec2 uv = UV;
    float fiber = fbm(uv * vec2(190.0, 95.0));
    float wash = fbm(uv * 3.4 + vec2(11.0, 7.0));
    float grain = hash(floor(uv * vec2(1400.0, 800.0)));

    vec3 col = paper.rgb;
    col = mix(col, ink.rgb, smoothstep(0.55, 0.95, wash) * 0.09);
    col *= 0.965 + 0.045 * fiber;
    col *= 0.996 + 0.012 * (grain - 0.5);

    float edge = smoothstep(0.0, 0.09, uv.x) * smoothstep(1.0, 0.91, uv.x)
               * smoothstep(0.0, 0.07, uv.y) * smoothstep(1.0, 0.93, uv.y);
    col *= mix(0.90, 1.0, edge);

    COLOR = vec4(col, 1.0);
}
";

    public static ColorRect Create(Vector2 size)
    {
        var shader = new Shader { Code = ShaderCode };
        var rect = new ColorRect
        {
            Position = Vector2.Zero,
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = shader },
        };
        return rect;
    }
}
