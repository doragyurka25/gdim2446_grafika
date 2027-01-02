#version 330 core
uniform vec3 uLightColor;
uniform vec3 uLightPosition;
uniform vec3 uViewPos;
uniform float uShininess;
uniform sampler2D uTexture;
uniform int isSkybox;
uniform int uUseTexture;
uniform float uPenguinZ;

in vec4 outCol;
in vec3 outNormal;
in vec3 outWorldPosition;
in vec2 outTex;

out vec4 FragColor;

const vec3 fogColor = vec3(0.86, 0.90, 0.96);
const float fogStart = 12.0;
const float fogEnd = 20.0;

void main()
{
    if (isSkybox == 1)
    {
        FragColor = texture(uTexture, outTex);
        return;
    }
    vec4 base = uUseTexture == 1 ? texture(uTexture, outTex) : outCol;
    if (uUseTexture == 1 && base.a < 0.5) discard;

    vec3 norm = normalize(outNormal);
    vec3 lightDir = normalize(uLightPosition - outWorldPosition);
    float diffuse = max(dot(norm, lightDir), 0.0) * 0.6;
    vec3 viewDir = normalize(uViewPos - outWorldPosition);
    float specular = pow(max(dot(viewDir, reflect(-lightDir, norm)), 0.0), max(uShininess, 1.0)) * 0.2;
    vec3 color = base.rgb * (0.4 + diffuse * uLightColor) + specular * uLightColor;

    // fog depends only on how far ahead of the penguin the point is
    float fog = smoothstep(fogStart, fogEnd, uPenguinZ - outWorldPosition.z);
    FragColor = vec4(mix(color, fogColor, fog), base.a);
}