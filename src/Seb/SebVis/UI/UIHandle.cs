using System;

namespace DigitalLogicSimEvoMod.Seb.SebVis.UI
{
	public readonly struct UIHandle : IEquatable<UIHandle>
	{
		public readonly string stringID;
		public readonly int intID;
		readonly int hashCode;

		public UIHandle(string stringID, int intID = 0)
		{
			this.stringID = stringID;
			this.intID = intID;
			hashCode = HashCode.Combine(stringID, intID);
		}

		public bool Equals(UIHandle other) => intID == other.intID && string.Equals(stringID, other.stringID, StringComparison.Ordinal);

		public override bool Equals(object obj) => obj is UIHandle other && Equals(other);

		public override int GetHashCode() => hashCode;

		public static bool operator ==(UIHandle a, UIHandle b) => a.Equals(b);
		public static bool operator !=(UIHandle a, UIHandle b) => !a.Equals(b);
	}
}