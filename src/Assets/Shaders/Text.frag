#version 120

// Contains the quadratic bezier curves of all glyphs. Each curve is stored in two consecutive texels: (p0, p1), (p2, unused).
// Note: size must match GlyphCurveTexture
#define TEXTURE_SIZE vec2(1024.0, 512.0)
uniform sampler2D ps_curves;

varying vec2 v_worldPos;
varying vec4 v_col;
varying vec3 v_glyphPos;
varying vec4 v_mask;
varying vec2 v_curves;

float saturate(float v)
{
	return clamp(v, 0.0, 1.0);
}

vec4 readTexel(float index)
{
	float y = floor(index / TEXTURE_SIZE.x);
	float x = index - y * TEXTURE_SIZE.x;
	return texture2D(ps_curves, (vec2(x, y) + 0.5) / TEXTURE_SIZE);
}

// Calculate roots of quadratic equation (value/s for which: a*t^2 + b*t + c = 0)
vec2 calculateQuadraticRoots(float a, float b, float c)
{
	const float epsilon = 1e-5;
	vec2 roots = vec2(-99999.0);

	// For a straight line, solve: b*t + c = 0; therefore t = -c/b
	if (abs(a) < epsilon)
	{
		if (b != 0.0) roots.x = -c / b;
	}
	else
	{
		// Solve using quadratic formula: t = (-b +- sqrt(b^2 - 4ac)) / (2a)
		// If the value under the sqrt is negative, the equation has no real roots
		float discriminant = b * b - 4.0 * a * c;

		// Allow discriminant to be slightly negative to avoid a curve being missed due
		// to precision limitations. Must be clamped to zero before it's used in sqrt though!
		if (discriminant > -epsilon)
		{
			float s = sqrt(max(0.0, discriminant));
			roots.x = (-b + s) / (2.0 * a);
			roots.y = (-b - s) / (2.0 * a);
		}
	}

	return roots;
}

// Fraction of the pixel to the left of the point where the ray crosses the curve at the given t value
float crossing(float t, float a, float b, float c, float invPixelSize)
{
	const float epsilon = 1e-4; // allow slightly outside of [0, 1] segment to tolerate precision issues
	if (t < -epsilon || t > 1.0 + epsilon) return 0.0;

	t = saturate(t);
	float dst = (a * t + b) * t + c; // distance to intersection (negative if to left of pixel)
	return saturate(0.5 + dst * invPixelSize);
}

void main()
{
	if (v_worldPos.x < v_mask.x || v_worldPos.y < v_mask.y || v_worldPos.x > v_mask.z || v_worldPos.y > v_mask.w) discard;

	float pixelSize = v_glyphPos.z;
	float invPixelSize = 1.0 / pixelSize;
	float firstTexel = floor(v_curves.x + 0.5) * 2.0;
	int numCurves = int(v_curves.y + 0.5);

	// Calculate the fraction [0, 1] of the pixel that is covered by the glyph (along the x axis).
	// This is done by looking at the distances to the intersection points of a horizontal ray
	// (at the pixel pos) with all the curves of the glyph.
	// Three rays with a slight y offset are tested for the sake of anti-aliasing.
	vec3 coverage = vec3(0.0);

	for (int i = 0; i < numCurves; i++)
	{
		float texel = firstTexel + float(i) * 2.0;
		vec4 p01 = readTexel(texel);
		vec2 p2Glyph = readTexel(texel + 1.0).xy;

		for (int ray = 0; ray < 3; ray++)
		{
			// Get positions of curve's control points relative to the current pixel
			vec2 samplePos = v_glyphPos.xy + vec2(0.0, (float(ray) - 1.0) * pixelSize / 3.0);
			vec2 p0 = p01.xy - samplePos;
			vec2 p1 = p01.zw - samplePos;
			vec2 p2 = p2Glyph - samplePos;

			// Check if curve segment is going downwards (this means that a ray crossing
			// it from left to right would be exiting the shape at this point).
			// Note: curves are assumed to be monotonic (strictly increasing or decreasing on the y axis)
			bool isDownwardCurve = p0.y > 0.0 || p2.y < 0.0;

			// Skip curves that are entirely above or below the ray
			// When two curves are in the same direction (upward or downward), only one of them should be
			// counted at their meeting point to avoid double-counting. When in opposite directions, however,
			// the curve is not crossing the contour (but rather just grazing it) and so the curves should
			// either both be skipped, or both counted (so as not to affect the end result).
			if (isDownwardCurve)
			{
				if (p0.y < 0.0 && p2.y <= 0.0) continue;
				if (p0.y > 0.0 && p2.y >= 0.0) continue;
			}
			else
			{
				if (p0.y <= 0.0 && p2.y < 0.0) continue;
				if (p0.y >= 0.0 && p2.y > 0.0) continue;
			}

			// Calculate a,b,c of quadratic equation for current bezier curve, and find where the ray intersects it
			vec2 a = p0 - 2.0 * p1 + p2;
			vec2 b = 2.0 * (p1 - p0);
			vec2 c = p0;
			vec2 roots = calculateQuadraticRoots(a.y, b.y, c.y);

			// Calculate the fraction of the ray that passes through the glyph (within the current pixel):
			// A value [0, 1] is calculated based on where the intersection occurs: 0 at the left edge of
			// the pixel, increasing to 1 at the right edge. This value is added to the total coverage
			// value when the ray exits a shape, and subtracted when the ray enters a shape.
			float crossings = crossing(roots.x, a.x, b.x, c.x, invPixelSize) + crossing(roots.y, a.x, b.x, c.x, invPixelSize);
			coverage[ray] += isDownwardCurve ? crossings : -crossings;
		}
	}

	coverage = clamp(coverage, 0.0, 1.0);
	float alpha = (coverage.x + coverage.y + coverage.z) / 3.0;
	gl_FragColor = vec4(v_col.rgb, v_col.a * alpha);
}
