#version 450

// The sun with its soft shadow and the light of the sky, on a part and on the floor (ADR-0838, row B7.12). A part in the sun
// keeps the colour of mesh.frag: the sun adds no light, and only its shadow makes a part darker. The floor is a pool of light
// that ends softly, so the shadow shows on the dark ground of the scene.

layout(constant_id = 0) const bool Floor = false;

layout(location = 0) in vec3 viewPosition;
layout(location = 0) out vec4 outColor;

// The colour of the part (row B18.2), after the two matrices of mesh.vert. The floor does not read it.
layout(push_constant) uniform Tint
{
    layout(offset = 128) vec4 colour;
} tint;

layout(set = 0, binding = 0) uniform Light
{
    mat4 toSun;    // from the space of the view to the clip space of the sun; z is 1 near the sun and 0 far from it
    vec4 sun;      // the direction to the sun in the space of the view; w is the force of the shadow, 0 to 1
    vec4 sky;      // the up of the world in the space of the view; w is the tangent of the half angle of the sun
    vec4 across;   // the two sides of the picture of the sun, and its depth, in millimetres; w is the side of one texel, 0 to 1
    vec4 toCentre; // the centre of the floor in the space of the view; w is the radius of its light
    vec4 lit;      // the colour of the floor in the sun
    vec4 shade;    // the colour of the floor in the shadow
} light;

layout(set = 0, binding = 1) uniform sampler2D depths;
layout(set = 0, binding = 2) uniform sampler2DShadow compared;

const int SearchCount = 24;
const int ShadowCount = 48;
const float Golden = 2.39996323;
const float WidestShadow = 0.05; // of the picture of the sun

// A point of a disc of radius 1 that the points of the loop fill evenly.
vec2 onDisc(int index, int count)
{
    float angle = float(index) * Golden;
    return sqrt((float(index) + 0.5) / float(count)) * vec2(cos(angle), sin(angle));
}

// The part of the sun that the point sees, 0 to 1. The edge of a shadow is sharp near the part that makes it, and it becomes
// soft with the distance. Each sample compares with the depth of the plane of the face at its place, so a face makes no
// shadow on itself. With no force the shadow waits, and a slow card takes no sample.
float sunSeen(vec3 normal)
{
    if (light.sun.w <= 0.0)
        return 1.0;
    vec3 clip = (light.toSun * vec4(viewPosition, 1.0)).xyz;
    vec2 place = vec2(clip.x * 0.5 + 0.5, 0.5 - clip.y * 0.5);

    // The normal in the axes of the sun: the rows of toSun, without their scale.
    vec3 turned = mat3(light.toSun) * normal * vec3(light.across.xy * 0.5, light.across.z);
    vec2 slope = -turned.xy / max(turned.z, 0.1) * light.across.xy / light.across.z * vec2(1.0, -1.0);
    float texel = light.across.w;
    float margin = Floor ? 0.0 : (abs(slope.x) + abs(slope.y) + max(light.across.x, light.across.y) / light.across.z) * texel;
    float depth = clip.z + margin;

    float softness = light.sky.w * light.across.z;
    vec2 widest = min(vec2(WidestShadow), (1.0 - clip.z) * softness / light.across.xy) + 1.5 * texel;
    if (any(greaterThan(abs(place - 0.5), 0.5 + widest)))
        return 1.0;
    float sum = 0.0;
    float count = 0.0;
    for (int index = 0; index < SearchCount; index++)
    {
        vec2 offset = onDisc(index, SearchCount) * widest;
        float stored = textureLod(depths, place + offset, 0.0).r;
        float own = max(depth + dot(offset, slope), 1e-6);
        if (stored > own)
        {
            sum += stored - own;
            count += 1.0;
        }
    }
    if (count == 0.0)
        return 1.0;
    if (count == float(SearchCount))
        return 0.0;

    vec2 radius = min(vec2(WidestShadow), sum / count * softness / light.across.xy) + 1.5 * texel;
    float seen = 0.0;
    for (int index = 0; index < ShadowCount; index++)
    {
        vec2 offset = onDisc(index, ShadowCount) * radius;
        seen += textureLod(compared, vec3(place + offset, max(depth + dot(offset, slope), 1e-6)), 0.0);
    }
    return seen / float(ShadowCount);
}

void main()
{
    if (Floor)
    {
        vec3 fromCentre = viewPosition - light.toCentre.xyz;
        float s = dot(fromCentre, fromCentre) / (light.toCentre.w * light.toCentre.w);
        if (s >= 1.0)
            discard;
        float seen = mix(1.0, sunSeen(light.sky.xyz), light.sun.w);
        // Half a step of the screen, different at each pixel, so the dark floor shows no bands.
        float grain = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))) - 0.5;
        float cover = (1.0 - s) * (1.0 - s);
        outColor = vec4(mix(light.shade.rgb, light.lit.rgb, seen) * cover + grain / 255.0, cover);
        return;
    }

    // The y of the picture goes down, so the cross product goes away from the eye.
    vec3 normal = -normalize(cross(dFdx(viewPosition), dFdy(viewPosition)));
    float working = 0.35 + 0.65 * abs(dot(normal, normalize(vec3(0.3, 0.5, 1.0))));
    float facing = dot(normal, light.sun.xyz);
    float toward = smoothstep(0.0, 0.15, facing);
    float seen = toward > 0.0 ? toward * sunSeen(normal) : 0.0;
    vec3 sky = vec3(0.44, 0.50, 0.58) * (1.0 + 0.25 * dot(normal, light.sky.xyz));
    // A round part goes softly from its lit side to its dark side.
    sky *= 1.0 + 0.3 * smoothstep(-0.4, 0.0, facing) * (1.0 - toward);
    outColor = vec4(tint.colour.rgb * working * mix(vec3(1.0), sky, (1.0 - seen) * light.sun.w), 1.0);
}
