#version 330 core
layout (location = 0) in vec3 vPos;
layout (location = 1) in vec4 vCol;
layout (location = 2) in vec3 vNorm;
layout (location = 3) in vec2 vTex;

uniform mat4 uModel;
uniform mat3 uNormal;
uniform mat4 uView;
uniform mat4 uProjection;
uniform int isSkybox;

out vec4 outCol;
out vec3 outNormal;
out vec3 outWorldPosition;
out vec2 outTex;

void main()
{
    outCol = vCol;
    outTex = vTex;
    outNormal = uNormal * vNorm;
    vec4 world = uModel * vec4(vPos, 1.0);
    outWorldPosition = world.xyz;
    vec4 position = uProjection * uView * world;
    // the skybox is always at maximal depth
    gl_Position = isSkybox == 1 ? position.xyww : position;
}
