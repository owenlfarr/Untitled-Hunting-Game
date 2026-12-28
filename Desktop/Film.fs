#version 330
in vec2 fragTexCoord;
uniform sampler2D texture0;
uniform vec4 film;
out vec4 finalColor;
void main(){
    vec2 uv=fragTexCoord;
    vec2 t=1./vec2(textureSize(texture0,0));
    // A small cross filter softens harsh subpixel specular changes at the horizon.
    vec3 raw=texture(texture0,uv).rgb;
    vec3 nearColor=(texture(texture0,uv+t*vec2(1,0)).rgb+texture(texture0,uv-t*vec2(1,0)).rgb+
      texture(texture0,uv+t*vec2(0,1)).rgb+texture(texture0,uv-t*vec2(0,1)).rgb)*.25;
    vec3 color=mix(raw,nearColor,.18);
    float edge=smoothstep(.16,.77,length(uv-.5));
    vec2 ray=(uv-.5)*t*4.;
    color+=max(texture(texture0,uv+ray*2.).rgb-.74,vec3(0.))*.078;
    color*=1.-edge*(.17+.19*(1.-film.x));
    color+=vec3(.08,.008,.004)*edge*film.y;
    finalColor=vec4(color,1.);
}
