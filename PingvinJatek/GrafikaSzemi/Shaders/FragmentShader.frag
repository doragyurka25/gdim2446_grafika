#version 330 core
uniform vec3 uLightColor;
uniform vec3 uLightPosition;
uniform vec3 uViewPos;
uniform float uShininess;
uniform sampler2D uTexture;
uniform int isSkybox;
uniform int uUseTexture;

in vec4 outCol;
in vec3 outNormal;
in vec3 outWorldPosition;
in vec2 outTex;

out vec4 FragColor;

void main()
{
    if (isSkybox == 1)
    {
        FragColor = texture(uTexture, outTex);
        return;
    }
    vec4 base = uUseTexture == 1 ? texture(uTexture, outTex) : outCol;
    // transparent parts of the texture (tree cards)
    if (uUseTexture == 1 && base.a < 0.5) discard;
    vec3 norm = normalize(outNormal);
    vec3 lightDir = normalize(uLightPosition - outWorldPosition);
    float diffuse = max(dot(norm, lightDir), 0.0) * 0.6;
    vec3 viewDir = normalize(uViewPos - outWorldPosition);
    float specular = pow(max(dot(viewDir, reflect(-lightDir, norm)), 0.0), max(uShininess, 1.0)) * 0.2;
    FragColor = vec4(base.rgb * (0.4 + diffuse * uLightColor) + specular * uLightColor, base.a);
}
