#version 330
in vec3 vertexPosition;
in vec3 vertexNormal;
in vec4 vertexColor;
uniform mat4 mvp;
uniform mat4 matModel;
uniform int uMode;
uniform vec3 uEye;
uniform vec4 uParams;
out vec3 wp,localPos;
out vec3 norm;
out vec3 col;
void main(){
    vec3 at=vertexPosition;
    if(uMode==20){
        float k=(uEye.y-.018)/max(.04,uEye.y+at.y);
        at.xz=mix(vec2(uEye.x,-uEye.z),at.xz,k);
        at.x+=.067*sin(at.z*4.4+uParams.y*1.2);
        at.y=.018;
    }
    gl_Position=mvp*vec4(at,1.);
    // Keep perspective XY from Raylib, with enough depth for the full skyline.
    const float nearZ=.037, farZ=4000.;
    gl_Position.z=((farZ+nearZ)*gl_Position.w-2.*nearZ*farZ)/(farZ-nearZ);
    localPos=vertexPosition;
    wp=(matModel*vec4(at,1.)).xyz;
    norm=mat3(matModel)*vertexNormal;
    col=vertexColor.rgb;
}
