#version 450

// The floor under the parts (ADR-0838, row B7.12): one square that lies on the lowest height of the parts, with no vertex buffer.
// The push block gives its centre and its two half sides in the space of the view, and the projection.

layout(push_constant) uniform Floor
{
    mat4 projection;
    vec4 centre;
    vec4 right;
    vec4 up;
} square;

layout(location = 0) out vec3 viewPosition;

void main()
{
    vec2 corner = vec2(float(gl_VertexIndex & 1), float(gl_VertexIndex >> 1)) * 2.0 - 1.0;
    viewPosition = square.centre.xyz + corner.x * square.right.xyz + corner.y * square.up.xyz;
    gl_Position = square.projection * vec4(viewPosition, 1.0);
}
