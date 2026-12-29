using System;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
{
	// DC model of a 5 mm LED (diode with a series resistance), at an ambient temperature of 25 °C.
	// The forward voltage is the typical value at 20 mA, from these datasheets (or the middle of the range, if there's no typical value):
	// Lumimax LED5GRE (3.0 to 3.2 V), LED5BLU (3.0 V), LEDDC-5YEL (2.2 V), and Optosupply LED5-R-LC for the red one (1.8 to 2.4 V).
	public sealed class LedModel(double forwardVoltage)
	{
		public static readonly LedModel Red = new(2.1);
		public static readonly LedModel Green = new(3.1);
		public static readonly LedModel Blue = new(3.0);
		public static readonly LedModel Yellow = new(2.2);

		// ---- Limiting values ----
		// (same for all of the Lumimax LEDs above. These are not specified for the red one, so it's assumed to be no different)
		public const double MaxCurrent = 0.03; // IFM (continuous)
		public const double MaxPower = 0.08; // PM

		// ---- Characteristics ----
		public const double TestCurrent = 0.02; // current for which the forward voltage and brightness are specified

		// Fitted to the curve of forward current against forward voltage (only provided for the yellow LED, so using the same shape for all of them)
		const double seriesResistance = 12;
		const double emissionVoltage = 0.077; // thermal voltage multiplied by ideality factor

		// Leakage (well below the specified maximum of 30 uA at a reverse voltage of 5 V)
		const double leakageConductance = 1e-10;

		// A damaged LED no longer conducts, except for a tiny leakage current
		public const double DamagedConductance = 1e-7;

		readonly double saturationCurrent = TestCurrent / Math.Exp((forwardVoltage - TestCurrent * seriesResistance) / emissionVoltage);

		// Current from anode to cathode, along with its derivative with respect to the voltage
		public (double current, double conductance) Evaluate(double voltage)
		{
			double leakage = leakageConductance * voltage;
			double junctionVoltage = CalculateJunctionVoltage(voltage);
			double exp = saturationCurrent * Math.Exp(junctionVoltage / emissionVoltage);
			double junctionConductance = exp / emissionVoltage;

			return (exp - saturationCurrent + leakage, junctionConductance / (1 + junctionConductance * seriesResistance) + leakageConductance);
		}

		// Subtract the voltage drop across the series resistance (which depends on the current, and so has to be found by iteration)
		double CalculateJunctionVoltage(double voltage)
		{
			const int maxIterations = 50;
			if (voltage <= 0) return voltage;

			// Newton's method always converges when starting from above the solution
			double v = Math.Min(voltage, emissionVoltage * Math.Log(1 + voltage / (seriesResistance * saturationCurrent)));
			for (int i = 0; i < maxIterations; i++)
			{
				double drop = seriesResistance * saturationCurrent * Math.Exp(v / emissionVoltage);
				double delta = (v + drop - seriesResistance * saturationCurrent - voltage) / (1 + drop / emissionVoltage);
				v -= delta;
				if (Math.Abs(delta) < 1e-12) break;
			}

			return v;
		}
	}
}
