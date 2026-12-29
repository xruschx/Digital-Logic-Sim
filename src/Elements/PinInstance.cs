using System;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Interaction.Interfaces;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Graphics;
using DigitalLogicSimEvoMod.Graphics.World;
using DigitalLogicSimEvoMod.Simulation;
using DigitalLogicSimEvoMod.Simulation.Electrical;

namespace DigitalLogicSimEvoMod.Elements
{
	public class PinInstance : IInteractable
	{
		public readonly PinAddress Address;

		public readonly PinBitCount bitCount;
		public readonly bool IsBusPin;
		public readonly bool IsSourcePin;

		// Pins of electrical components can be used as either end of a wire
		public readonly bool IsBidirectional;

		// Pin may be attached to a chip or a devPin as its parent
		public readonly IMoveable parent;
		public uint State; // sim state
		public uint PlayerInputState; // dev input pins only
		public PinColour Colour;
		bool faceRight;
		readonly bool isTransistorPin; // transistor pins have fixed positions, given by the circuit symbol
		public readonly bool IsLcdPin; // pins of the LCD module have fixed positions along the top of its circuit board
		public float LocalPosY;
		public string Name;


		public PinInstance(PinDescription desc, PinAddress address, IMoveable parent, bool isSourcePin)
		{
			this.parent = parent;
			bitCount = desc.BitCount;
			Name = desc.Name;
			Address = address;
			IsSourcePin = isSourcePin;
			Colour = desc.Colour;

			IsBusPin = parent is SubChipInstance { IsBus: true };
			IsBidirectional = parent is SubChipInstance subChip && ElectricalState.IsElectricalType(subChip.ChipType);
			isTransistorPin = parent is SubChipInstance { ChipType: ChipType.BC547 };
			IsLcdPin = parent is SubChipInstance { ChipType: ChipType.LCD_16x2 };
			faceRight = isSourcePin;
			PinState.SetAllDisconnected(ref State);
		}

		public Vector2 ForwardDir
		{
			get
			{
				if (isTransistorPin) return TransistorSymbol.GetPinLayout(Address.PinID).forwardDir;
				Vector2 dir = faceRight ? Vector2.right : Vector2.left;
				if (parent is not SubChipInstance subchip) return dir;
				if (PowerSymbol.IsPowerType(subchip.ChipType)) dir = PowerSymbol.PinDir(subchip.ChipType);
				if (IsLcdPin) dir = Vector2.up;
				return subchip.ApplyRotation(dir);
			}
		}


		public Vector2 GetWorldPos()
		{
			switch (parent)
			{
				case DevPinInstance devPin:
					return devPin.PinPosition;
				case SubChipInstance transistor when isTransistorPin:
					return transistor.Position + TransistorSymbol.GetPinLayout(Address.PinID).pos;
				case SubChipInstance lcd when IsLcdPin:
					return lcd.Position + lcd.ApplyRotation(LcdModule.GetPinPos(Address.PinID));
				case SubChipInstance power when PowerSymbol.IsPowerType(power.ChipType):
					return power.Position + power.ApplyRotation(PowerSymbol.PinPos(power.ChipType));
				case SubChipInstance subchip:
					{
						Vector2 chipSize = subchip.Description.Size; // size before rotation
						Vector2 chipPos = subchip.Position;

						float xLocal = (chipSize.x / 2 + DrawSettings.ChipOutlineWidth / 2 - DrawSettings.SubChipPinInset) * (faceRight ? 1 : -1);
						return chipPos + subchip.ApplyRotation(new Vector2(xLocal, LocalPosY));
					}
				default:
					throw new NotSupportedException("Parent type not supported");
			}
		}

		public void SetBusFlip(bool flipped)
		{
			faceRight = IsSourcePin ^ flipped;
		}

		public Color GetColLow() => DrawSettings.ActiveTheme.StateLowCol[(int)Colour];
		public Color GetColHigh() => DrawSettings.ActiveTheme.StateHighCol[(int)Colour];

		public Color GetStateCol(int bitIndex, bool hover = false, bool canUsePlayerState = true)
		{
			uint pinState = (IsSourcePin && canUsePlayerState) ? PlayerInputState : State; // dev input pin uses player state (so it updates even when sim is paused)
			uint state = PinState.GetBitTristatedValue(pinState, bitIndex);

			if (state == PinState.LogicDisconnected) return DrawSettings.ActiveTheme.StateDisconnectedCol;
			return DrawSettings.GetStateColour(state == PinState.LogicHigh, (uint)Colour, hover);

		}
	}
}