using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

using ScreenFrame;
using ScreenFrame.Painter;

namespace Monitorian.Core.Views;

/// <summary>
/// Non-activating brightness OSD shown above the notification area while the mouse
/// wheel is rotated over the tray icon. Built in code (no XAML) to keep the payload small.
/// </summary>
internal sealed class BrightnessOsdWindow : Window
{
	#region Win32

	private const int GWL_EXSTYLE = -20;
	private const int WS_EX_TRANSPARENT = 0x00000020;
	private const int WS_EX_TOOLWINDOW = 0x00000080;
	private const int WS_EX_NOACTIVATE = 0x08000000;

	private const uint SWP_NOSIZE = 0x0001;
	private const uint SWP_NOACTIVATE = 0x0010;
	private const uint SWP_SHOWWINDOW = 0x0040;
	private static readonly IntPtr HWND_TOPMOST = new(-1);

	[DllImport("User32.dll", SetLastError = true)]
	private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

	[DllImport("User32.dll", SetLastError = true)]
	private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

	[DllImport("User32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetWindowPos(
		IntPtr hWnd,
		IntPtr hWndInsertAfter,
		int x,
		int y,
		int cx,
		int cy,
		uint uFlags);

	#endregion

	// Geometry is shared with the main panel: 12px radius, 4px rail, tabular numerals.
	private const double CardWidth = 236;
	private const double ShadowMargin = 12;
	private const double BarWidth = 122;
	private const double BarHeight = 4;

	private readonly Border _card;
	private readonly TextBlock _nameText;
	private readonly TextBlock _iconText;
	private readonly Border _barTrack;
	private readonly Border _barFill;
	private readonly TextBlock _valueText;
	private readonly DispatcherTimer _hideTimer;
	private bool _isClosingFade;

	public bool IsClosed { get; private set; }

	public BrightnessOsdWindow()
	{
		WindowStyle = WindowStyle.None;
		AllowsTransparency = true;
		Background = Brushes.Transparent;
		ResizeMode = ResizeMode.NoResize;
		SizeToContent = SizeToContent.WidthAndHeight;
		Topmost = true;
		ShowActivated = false;
		ShowInTaskbar = false;
		Focusable = false;
		IsHitTestVisible = false;
		SnapsToDevicePixels = true;
		UseLayoutRounding = true;
		TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

		_nameText = new TextBlock
		{
			FontFamily = new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI, Segoe UI"),
			FontSize = 11,
			Margin = new Thickness(2, 0, 2, 5),
			TextTrimming = TextTrimming.CharacterEllipsis,
			Visibility = Visibility.Collapsed
		};

		_iconText = new TextBlock
		{
			// Same Fluent sun as the tray icon; falls back to Segoe MDL2 Assets on Windows 10.
			Text = "\uE706",
			FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 16,
			Width = 22,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Center
		};

		_barFill = new Border
		{
			Height = BarHeight,
			Width = 0,
			CornerRadius = new CornerRadius(BarHeight / 2),
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center
		};

		_barTrack = new Border
		{
			Width = BarWidth,
			Height = BarHeight,
			CornerRadius = new CornerRadius(BarHeight / 2),
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10, 0, 12, 0),
			Child = _barFill
		};

		_valueText = new TextBlock
		{
			FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"),
			FontSize = 15,
			FontWeight = FontWeights.SemiBold,
			Width = 36,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Right,
			TextAlignment = TextAlignment.Right
		};
		// Keep digits from shifting while the value counts up and down.
		Typography.SetNumeralAlignment(_valueText, FontNumeralAlignment.Tabular);

		var row = new Grid();
		row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

		Grid.SetColumn(_iconText, 0);
		Grid.SetColumn(_barTrack, 1);
		Grid.SetColumn(_valueText, 2);
		row.Children.Add(_iconText);
		row.Children.Add(_barTrack);
		row.Children.Add(_valueText);

		var stack = new StackPanel { Orientation = Orientation.Vertical };
		stack.Children.Add(_nameText);
		stack.Children.Add(row);

		_card = new Border
		{
			Width = CardWidth,
			CornerRadius = new CornerRadius(12),
			BorderThickness = new Thickness(1),
			Padding = new Thickness(14, 12, 14, 12),
			Margin = new Thickness(ShadowMargin),
			Child = stack,
			Effect = new DropShadowEffect
			{
				BlurRadius = 16,
				ShadowDepth = 2,
				Direction = 270,
				Opacity = 0.32,
				Color = Colors.Black
			}
		};

		Content = _card;

		_hideTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(1500)
		};
		_hideTimer.Tick += OnHideTimerTick;

		ApplyPalette(ColorTheme.Dark);
	}

	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);

		if (PresentationSource.FromVisual(this) is HwndSource source &&
			source.CompositionTarget is HwndTarget target)
		{
			// Software rendering on this tiny layered window avoids D3D9/DWM layered-surface
			// freezes after sleep resume or HDR <-> SDR switching on some GPU drivers.
			target.RenderMode = RenderMode.SoftwareOnly;
		}

		var hwnd = new WindowInteropHelper(this).Handle;
		if (hwnd != IntPtr.Zero)
		{
			var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
			SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW);
		}
	}

	protected override void OnClosed(EventArgs e)
	{
		_hideTimer.Stop();
		_isClosingFade = false;
		IsClosed = true;
		base.OnClosed(e);
	}

	public void ShowBrightness(string monitorName, int brightness, bool showMonitorName, Rect iconRect, ColorTheme theme)
	{
		if (IsClosed)
			return;

		var clamped = Math.Max(0, Math.Min(100, brightness));

		ApplyPalette(theme);

		if (showMonitorName && !string.IsNullOrWhiteSpace(monitorName))
		{
			_nameText.Text = monitorName;
			_nameText.Visibility = Visibility.Visible;
		}
		else
		{
			_nameText.Visibility = Visibility.Collapsed;
		}

		_valueText.Text = clamped.ToString();
		_barFill.Width = BarWidth * clamped / 100.0;

		_isClosingFade = false;
		BeginAnimation(OpacityProperty, null);
		Opacity = 1.0;

		if (!IsVisible)
		{
			Visibility = Visibility.Visible;
			Show();
		}

		UpdateLayout();
		PositionAboveIcon(iconRect);
		InvalidateVisual();

		_hideTimer.Stop();
		_hideTimer.Start();
	}

	public void HideImmediate()
	{
		_hideTimer.Stop();
		_isClosingFade = false;

		if (!IsClosed)
		{
			BeginAnimation(OpacityProperty, null);
			Close();
		}
	}

	private void OnHideTimerTick(object sender, EventArgs e)
	{
		_hideTimer.Stop();
		if (IsClosed)
			return;

		_isClosingFade = true;
		var animation = new DoubleAnimation(Opacity, 0.0, new Duration(TimeSpan.FromMilliseconds(180)))
		{
			FillBehavior = FillBehavior.Stop
		};
		animation.Completed += (_, _) =>
		{
			if (_isClosingFade && !IsClosed)
			{
				_isClosingFade = false;
				Close();
			}
		};
		BeginAnimation(OpacityProperty, animation);
	}

	/// <summary>
	/// Pulls the OSD palette from the same design tokens as the main panel, so theme and
	/// accent changes need no duplicated color table here.
	/// </summary>
	private void ApplyPalette(ColorTheme theme)
	{
		var isLight = theme == ColorTheme.Light;

		_card.Background = FindBrush("App.Background.Plain", isLight ? FromRgb(0xFB, 0xFB, 0xFD) : FromRgb(0x1E, 0x1E, 0x23));
		_card.BorderBrush = FindBrush("App.Window.Border", isLight ? Color.FromArgb(0x1A, 0, 0, 0) : Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF));
		_iconText.Foreground = FindBrush("App.Foreground", isLight ? FromRgb(0x1A, 0x1A, 0x1E) : FromRgb(0xF2, 0xF2, 0xF5));
		_valueText.Foreground = FindBrush("App.Foreground", isLight ? FromRgb(0x1A, 0x1A, 0x1E) : FromRgb(0xF2, 0xF2, 0xF5));
		_nameText.Foreground = FindBrush("App.Foreground.Dusk", isLight ? FromRgb(0x5C, 0x5C, 0x66) : FromRgb(0x8E, 0x8E, 0x9B));
		_barTrack.Background = FindBrush("App.Rail", isLight ? FromRgb(0xDC, 0xDC, 0xE3) : FromRgb(0x3B, 0x3B, 0x45));
		_barFill.Background = FindBrush("App.Background.Accent.Static", isLight ? FromRgb(0x00, 0x67, 0xC0) : FromRgb(0x4C, 0xC2, 0xFF));
	}

	private static Color FromRgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

	private static Brush FindBrush(string key, Color fallback)
	{
		if (Application.Current?.TryFindResource(key) is Brush brush)
			return brush;

		var solid = new SolidColorBrush(fallback);
		solid.Freeze();
		return solid;
	}

	private void PositionAboveIcon(Rect iconRect)
	{
		var hwnd = new WindowInteropHelper(this).Handle;
		if (hwnd == IntPtr.Zero)
			return;

		var dpi = VisualTreeHelper.GetDpi(this);
		double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
		double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

		double winW = ActualWidth * scaleX;
		double winH = ActualHeight * scaleY;
		if (winW <= 0 || winH <= 0)
			return;

		Rect workRect;
		if (!iconRect.IsEmpty && WindowHelper.TryGetMonitorRect(iconRect, out _, out Rect wr))
		{
			workRect = wr;
		}
		else
		{
			workRect = new Rect(
				SystemParameters.WorkArea.Left * scaleX,
				SystemParameters.WorkArea.Top * scaleY,
				SystemParameters.WorkArea.Width * scaleX,
				SystemParameters.WorkArea.Height * scaleY);
		}

		double shadowX = ShadowMargin * scaleX;
		double shadowY = ShadowMargin * scaleY;
		double edgeGapX = 12 * scaleX;
		double edgeGapY = 12 * scaleY;

		double x, y;
		if (!iconRect.IsEmpty)
		{
			x = iconRect.Left + (iconRect.Width - winW) / 2.0;

			// Icon anchored to the top edge (taskbar on top) -> show below, otherwise above.
			if (iconRect.Bottom <= workRect.Top + (4 * scaleY))
			{
				y = workRect.Top + edgeGapY - shadowY;
			}
			else
			{
				y = workRect.Bottom - winH - edgeGapY + shadowY;
			}
		}
		else
		{
			x = workRect.Right - winW - edgeGapX + shadowX;
			y = workRect.Bottom - winH - edgeGapY + shadowY;
		}

		double minX = workRect.Left + edgeGapX - shadowX;
		double maxX = workRect.Right - winW - edgeGapX + shadowX;
		double minY = workRect.Top + edgeGapY - shadowY;
		double maxY = workRect.Bottom - winH - edgeGapY + shadowY;

		if (maxX >= minX) x = Math.Max(minX, Math.Min(maxX, x));
		if (maxY >= minY) y = Math.Max(minY, Math.Min(maxY, y));

		SetWindowPos(
			hwnd,
			HWND_TOPMOST,
			(int)Math.Round(x),
			(int)Math.Round(y),
			0,
			0,
			SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
	}
}
