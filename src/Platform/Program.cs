using System;
using DLS.DigitalLogicSimEvoMod;
using DLS.DigitalLogicSimEvoMod.Main;
using DLS.Engine;

namespace DLS.Platform
{
	static class Program
	{
		const string Usage = """
		                     Digital Logic Sim Evo Mod

		                     Options:
		                       --data-path <folder>   Use the given folder for save data (instead of the default location)
		                       --project <name>       Open (or create) a project on startup
		                       --chip <name>          Chip to open on startup (requires --project)
		                       --help                 Show this message
		                     """;

		[STAThread]
		static int Main(string[] args)
		{
			string project = null;
			string chip = null;

			for (int i = 0; i < args.Length; i++)
			{
				bool hasValue = i + 1 < args.Length;

				switch (args[i])
				{
					case "--data-path" when hasValue:
						AppInfo.DataPathOverride = args[++i];
						break;
					case "--project" when hasValue:
						project = args[++i];
						break;
					case "--chip" when hasValue:
						chip = args[++i];
						break;
					case "--help":
						Console.WriteLine(Usage);
						return 0;
					default:
						Console.Error.WriteLine("Unknown or incomplete option: " + args[i]);
						Console.Error.WriteLine(Usage);
						return 1;
				}
			}

			Sdl.Init();
			using DigitalLogicSimEvoModHost digitalLogicSimEvoMod = new(project, chip);
			digitalLogicSimEvoMod.Run();
			return 0;
		}
	}
}
