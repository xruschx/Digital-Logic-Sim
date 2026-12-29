#version 120

uniform sampler2D ps_image; // (with premultiplied alpha)

varying vec2 v_texCoord;

void main()
{
	gl_FragColor = texture2D(ps_image, v_texCoord);
}
