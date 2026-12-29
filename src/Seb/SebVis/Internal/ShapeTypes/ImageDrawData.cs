using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.ShapeTypes
{
	public readonly struct ImageDrawData
	{
		public readonly ImageType image;
		public readonly Vector2 centre;
		public readonly float height;

		public ImageDrawData(ImageType image, Vector2 centre, float height)
		{
			this.image = image;
			this.centre = centre;
			this.height = height;
		}
	}
}
