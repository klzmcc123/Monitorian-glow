using System.Collections.Generic;
using System.Linq;

namespace Monitorian.Core.Views;

public static class ViewManager
{
	/// <summary>
	/// Factor for mouse wheel (percentage points per notch)
	/// </summary>
	public static int WheelFactor { get; set; } = 2;

	internal static ScrollInput InvertsScrollDirection
	{
		set
		{
			InvertsMouseVerticalWheel = value.HasFlag(ScrollInput.MouseVerticalWheel);
			InvertsMouseHorizontalWheel = value.HasFlag(ScrollInput.MouseHorizontalWheel);
			InvertsTouchpadVerticalSwipe = value.HasFlag(ScrollInput.TouchpadVerticalSwipe);
			InvertsTouchpadHorizontalSwipe = value.HasFlag(ScrollInput.TouchpadHorizontalSwipe);
		}
	}

	public static bool InvertsMouseVerticalWheel { get; private set; }
	public static bool InvertsMouseHorizontalWheel { get; private set; }
	public static bool InvertsTouchpadVerticalSwipe { get; private set; }
	public static bool InvertsTouchpadHorizontalSwipe { get; private set; }

	public static IReadOnlyCollection<string> Options => (new[] { IconWheelOption, NoIconWheelOption })
		.Concat(WindowPainter.Options)
		.ToArray();

	private const string IconWheelOption = "/iconwheel"; // Legacy switch, now the default.
	private const string NoIconWheelOption = "/noiconwheel";

	// Enabled by default; pass /noiconwheel to opt out.
	public static bool IsIconWheelEnabled()
	{
		return !AppKeeper.StandardArguments.Any(x => string.Equals(x, NoIconWheelOption, System.StringComparison.OrdinalIgnoreCase));
	}
}