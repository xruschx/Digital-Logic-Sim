using System;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
{
	// DC model of the BC547 transistor (Ebers-Moll, with ohmic emitter resistance), at an ambient temperature of 25 °C.
	// Values are taken from the Philips BC546/BC547 datasheet (2004 Nov 25). Typical values are used, and where these are only
	// specified per gain group (hFE), those of the BC547B.
	public static class BC547Model
	{
		// ---- Limiting values ----
		public const double MaxCollectorCurrent = 0.1; // IC (DC)
		public const double MaxBaseCurrent = 0.2; // IBM
		public const double MaxPower = 0.5; // Ptot

		// ---- Characteristics ----
		public const double ThermalVoltage = 0.02569; // kT/q
		const double VBE = 0.66; // at IC = 2 mA
		const double SaturationCurrentReference = 2e-3;

		// Fitted to VBEsat (700 mV at 10 mA, 900 mV at 100 mA) and VCEsat (90 mV at 10 mA, 200 mV at 100 mA), with IB = IC / 20
		public const double EmitterResistance = 1.2;
		const double ReverseGain = 1.2;

		// Leakage of the junctions (well below the specified maximum of ICBO = 15 nA)
		public const double LeakageConductance = 1e-10;

		static readonly double saturationCurrent = SaturationCurrentReference / Math.Exp(VBE / ThermalVoltage);
		static readonly double criticalVoltage = ThermalVoltage * Math.Log(ThermalVoltage / (Math.Sqrt(2) * saturationCurrent));

		// DC current gain for different collector currents: table of characteristics (10 uA, 2 mA), and from there on the shape of Fig.3
		static readonly double[] gainLogCurrent = Array.ConvertAll([1e-5, 2e-3, 1e-2, 2e-2, 5e-2, 1e-1, 2e-1], Math.Log);
		static readonly double[] gainValues = [150, 290, 278, 271, 235, 128, 38];

		// Currents flowing into the base and collector, along with their derivatives with respect to the junction voltages
		public struct OperatingPoint
		{
			public double BaseCurrent, CollectorCurrent;
			public double BaseByVbe, BaseByVbc;
			public double CollectorByVbe, CollectorByVbc;
		}

		public static OperatingPoint Evaluate(double vbe, double vbc)
		{
			double expForward = saturationCurrent * Math.Exp(vbe / ThermalVoltage);
			double expReverse = saturationCurrent * Math.Exp(vbc / ThermalVoltage);
			double forward = expForward - saturationCurrent;
			double reverse = expReverse - saturationCurrent;
			double forwardByVbe = expForward / ThermalVoltage;
			double reverseByVbc = expReverse / ThermalVoltage;

			(double gain, double gainSlope) = CurrentGain(expForward);

			return new OperatingPoint
			{
				BaseCurrent = forward / gain + reverse / ReverseGain + LeakageConductance * (vbe + vbc),
				BaseByVbe = forwardByVbe * (1 / gain - gainSlope / (gain * gain)) + LeakageConductance,
				BaseByVbc = reverseByVbc / ReverseGain + LeakageConductance,
				CollectorCurrent = forward - reverse - reverse / ReverseGain - LeakageConductance * vbc,
				CollectorByVbe = forwardByVbe,
				CollectorByVbc = -reverseByVbc * (1 + 1 / ReverseGain) - LeakageConductance
			};
		}

		// DC current gain (hFE) and its derivative with respect to the logarithm of the current
		public static (double gain, double slope) CurrentGain(double collectorCurrent)
		{
			double logCurrent = Math.Log(Math.Max(collectorCurrent, 1e-30));
			if (logCurrent <= gainLogCurrent[0]) return (gainValues[0], 0);

			for (int i = 1; i < gainValues.Length; i++)
			{
				if (logCurrent > gainLogCurrent[i]) continue;

				double slope = (gainValues[i] - gainValues[i - 1]) / (gainLogCurrent[i] - gainLogCurrent[i - 1]);
				return (gainValues[i - 1] + slope * (logCurrent - gainLogCurrent[i - 1]), slope);
			}

			return (gainValues[^1], 0);
		}

		public static double Power(double vbe, double vce, double baseCurrent, double collectorCurrent) => baseCurrent * vbe + collectorCurrent * vce;

		// Restrict the change of a junction voltage between two iterations. (Because of the exponential characteristic of the
		// junction, the iteration would otherwise overshoot by orders of magnitude)
		public static double LimitJunctionVoltage(double vNew, double vOld, ref bool limited)
		{
			if (vNew <= criticalVoltage || Math.Abs(vNew - vOld) <= 2 * ThermalVoltage) return vNew;

			limited = true;
			if (vOld <= 0) return criticalVoltage;

			double arg = 1 + (vNew - vOld) / ThermalVoltage;
			return arg > 0 ? vOld + ThermalVoltage * Math.Log(arg) : criticalVoltage;
		}
	}
}
