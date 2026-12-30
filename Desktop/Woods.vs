#version 330
in vec3 vertexPosition;
in vec3 vertexNormal;
in vec4 vertexColor;
uniform mat4 mvp;
uniform mat4 matModel;
out vec3 wp,localPos;
out vec3 norm;
out vec3 col;
void main(){
    gl_Position=mvp*vec4(vertexPosition,1.);
    // Keep perspective XY from Raylib, with enough depth for the full skyline.
    const float nearZ=.037, farZ=4000.;
    gl_Position.z=((farZ+nearZ)*gl_Position.w-2.*nearZ*farZ)/(farZ-nearZ);
    localPos=vertexPosition;
    wp=(matModel*vec4(vertexPosition,1.)).xyz;
    norm=mat3(matModel)*vertexNormal;
    col=vertexColor.rgb;
}
