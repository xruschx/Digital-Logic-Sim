Overview:

FontParser: creates FontData
FontData: contains info about font -- in particular the Glyph array
Glyph: class containing contours, bounds, etc. for a particular glyph

# Data used for rendering
TextVertex : position, bounds, etc of each glyph, as well as the range of curves which it consists of
GlyphCurveTexture : bezier curves of all glyphs
