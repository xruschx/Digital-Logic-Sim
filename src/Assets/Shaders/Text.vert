#version 120

uniform vec4 posFixup; // assigned by MonoGame (y is negative when rendering to a texture)

attribute vec4 a_position; // xy: clip-space position; zw: world position
attribute vec4 a_col;
attribute vec4 a_glyphPos; // xy: position relative to centre of glyph (in em units); z: size of a pixel (in em units)
attribute vec4 a_mask;     // world-space min and max of the mask
attribute vec4 a_curves;   // x: index of the glyph's first curve; y: number of curves

varying vec2 v_worldPos;
varying vec4 v_col;
varying vec3 v_glyphPos;
varying vec4 v_mask;
varying vec2 v_curves;

void main()
{
	v_worldPos = a_position.zw;
	v_col = a_col;
	v_glyphPos = a_glyphPos.xyz;
	v_mask = a_mask;
	v_curves = a_curves.xy;
	gl_Position = vec4(a_position.x, a_position.y * posFixup.y, 0.0, 1.0);
}
