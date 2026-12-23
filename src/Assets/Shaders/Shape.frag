#version 120

// Note: must match ShapeType enum
#define LINE_TYPE 0
#define POINT_TYPE 1
#define QUAD_TYPE 2
#define TRIANGLE_TYPE 3
#define SATVAL_TYPE 4
#define HUE_TYPE 5
#define DIAMOND_TYPE 6
#define POINT_OUTLINE_TYPE 7

varying vec2 v_typeAA;
varying vec4 v_col;
varying vec4 v_uvSize;
varying vec4 v_pos;
varying vec4 v_endPoints;
varying vec4 v_mask;

float saturate(float v)
{
	return clamp(v, 0.0, 1.0);
}

vec3 hsvToRgb(vec3 c)
{
	// Thanks to http://lolengine.net/blog/2013/07/27/rgb-to-hsv-in-glsl
	vec4 K = vec4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
	vec3 p = abs(fract(c.xxx + K.xyz) * 6.0 - K.www);
	return c.z * mix(K.xxx, clamp(p - K.xxx, 0.0, 1.0), c.y);
}

float boxSdf(vec2 p, vec2 halfSize)
{
	vec2 offset = abs(p) - halfSize;
	float unsignedDst = length(max(offset, 0.0));
	float dstInsideBox = max(min(offset.x, 0.0), min(offset.y, 0.0));
	return unsignedDst + dstInsideBox;
}

float alphaFromSdf(float sdf)
{
	float invTexelSize = v_typeAA.y;
	if (invTexelSize <= 0.0) return 1.0; // anti-aliasing disabled

	// -0.5 = texel fully inside shape; +0.5 = texel fully outside shape (well, approximately anyway...)
	return saturate(0.5 - sdf * invTexelSize);
}

float distanceToLineSegment(vec2 p, vec2 a, vec2 b)
{
	vec2 lineDelta = b - a;
	float sqrLineLength = dot(lineDelta, lineDelta);
	if (sqrLineLength == 0.0) return length(p - a);

	float t = saturate(dot(p - a, lineDelta) / sqrLineLength);
	return length(p - (a + lineDelta * t));
}

float lineAlpha()
{
	float thickness = v_uvSize.w;
	float dst = distanceToLineSegment(v_pos.xy, v_endPoints.xy, v_endPoints.zw);
	return 1.0 - smoothstep(0.0, 1.0, (dst - thickness) * v_typeAA.y);
}

float circleOutlineAlpha()
{
	float innerRadiusT = v_uvSize.z;

	// Calculate distance from centre of quad (dst > 1 is outside circle)
	float dst = length((v_uvSize.xy - 0.5) * 2.0);

	// Smoothly blend from 0 to 1 alpha across edge of circle
	float delta = fwidth(dst);
	float edge = max(dst - 1.0, innerRadiusT - dst);
	return 1.0 - smoothstep(-delta, delta, edge);
}

float diamondAlpha()
{
	vec2 size = v_uvSize.zw;
	vec2 p = abs(v_uvSize.xy - 0.5) * size;

	if (size.x < size.y)
	{
		size = size.yx;
		p = p.yx;
	}

	return size.x * 0.5 - p.x > p.y ? 1.0 : 0.0;
}

void main()
{
	vec2 worldPos = v_pos.xy;
	if (worldPos.x < v_mask.x || worldPos.y < v_mask.y || worldPos.x > v_mask.z || worldPos.y > v_mask.w) discard;

	int type = int(v_typeAA.x + 0.5);
	vec4 col = v_col;

	if (type == LINE_TYPE)
	{
		col.a *= lineAlpha();
	}
	else if (type == POINT_TYPE)
	{
		col.a *= alphaFromSdf(length(v_pos.zw) - v_uvSize.z);
	}
	else if (type == POINT_OUTLINE_TYPE)
	{
		col.a *= circleOutlineAlpha();
	}
	else if (type == DIAMOND_TYPE)
	{
		col.a *= diamondAlpha();
	}
	else if (type != TRIANGLE_TYPE)
	{
		// Hue is stored in red channel for saturation/value display
		if (type == SATVAL_TYPE) col = vec4(hsvToRgb(vec3(v_col.r, v_uvSize.xy)), 1.0);
		else if (type == HUE_TYPE) col = vec4(hsvToRgb(vec3(v_uvSize.y, 1.0, 1.0)), 1.0);

		col.a *= alphaFromSdf(boxSdf(v_pos.zw, v_uvSize.zw * 0.5));
	}

	gl_FragColor = col;
}
