#version 120

uniform vec4 posFixup; // assigned by MonoGame (y is negative when rendering to a texture)

attribute vec4 a_position; // xy: clip-space position; zw: texture coordinate

varying vec2 v_texCoord;

void main()
{
	v_texCoord = a_position.zw;
	gl_Position = vec4(a_position.x, a_position.y * posFixup.y, 0.0, 1.0);
}
