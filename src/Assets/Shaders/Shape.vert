#version 120
// Vertex positions are transformed to clip space on the CPU (see ShapeDrawer), so there is not much left to do here.

uniform vec4 posFixup; // assigned by MonoGame (y is negative when rendering to a texture)

attribute vec4 a_position;  // xy: clip-space position; z: shape type; w: inverse texel size (or zero if anti-aliasing is disabled)
attribute vec4 a_col;
attribute vec4 a_uvSize;    // xy: uv; zw: size data (meaning depends on shape type)
attribute vec4 a_pos;       // xy: world position; zw: position relative to centre of shape
attribute vec4 a_endPoints; // world positions of the start and end of the line
attribute vec4 a_mask;      // world-space min and max of the mask

varying vec2 v_typeAA;
varying vec4 v_col;
varying vec4 v_uvSize;
varying vec4 v_pos;
varying vec4 v_endPoints;
varying vec4 v_mask;

void main()
{
	v_typeAA = a_position.zw;
	v_col = a_col;
	v_uvSize = a_uvSize;
	v_pos = a_pos;
	v_endPoints = a_endPoints;
	v_mask = a_mask;
	gl_Position = vec4(a_position.x, a_position.y * posFixup.y, 0.0, 1.0);
}
