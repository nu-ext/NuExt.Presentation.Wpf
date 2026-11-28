using System;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Presentation.Wpf.Serialization;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

using static Windows.Win32.PInvoke;

namespace Presentation.Wpf;

/// <summary>
/// The <see cref="WindowExtensions"/> class provides extension methods for the <see cref="Window"/> class,
/// allowing easier management of window placement (position and state) including serialization to and from JSON.
/// </summary>
public static class WindowExtensions
{
    private const uint WM_SETICON = 0x0080;
    private const nuint ICON_SMALL = 0;
    private const nuint ICON_BIG = 1;
    private const int WS_EX_DLGMODALFRAME = 0x0001;

    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        IgnoreReadOnlyProperties = true,
        WriteIndented = true,
        Converters = 
        {
            new JsonRectangleConverter()
        }
    };

    /// <summary>
    /// Brings the specified window to the front and sets focus on it.
    /// </summary>
    /// <param name="window">The window to bring to the front.</param>
    /// <exception cref="ArgumentNullException">Thrown when the window is null.</exception>
    public static void BringToFront(this Window window)
    {
#if NET7_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(window);
#else
        _ = window ?? throw new ArgumentNullException(nameof(window));
#endif

        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }
        if (window.Visibility != Visibility.Visible)
        {
            window.Show();
        }
        window.Activate();
        window.Topmost = true;
        window.Topmost = false;
        window.Focus();
    }

    /// <summary>
    /// Retrieves the current placement (position and state) of the specified window.
    /// </summary>
    /// <param name="window">The instance of the <see cref="Window"/>.</param>
    /// <returns>An instance of <see cref="WindowPlacement"/> with the current values of the window's placement,
    /// or <see langword="null"/> if the operation fails.</returns>
    public static WindowPlacement? GetPlacement(this Window window)
    {
#if NET7_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(window);
#else
        _ = window ?? throw new ArgumentNullException(nameof(window));
#endif

        var windowPlacement = WindowPlacement.GetPlacement(new WindowInteropHelper(window).Handle);
        if (windowPlacement != null)
        {
            windowPlacement.WindowStyle = window.WindowStyle;
            windowPlacement.ResizeMode = window.ResizeMode;
        }
        return windowPlacement;
    }

    /// <summary>
    /// Retrieves the current placement of the specified window and returns it as a JSON string.
    /// </summary>
    /// <param name="window">The instance of the <see cref="Window"/>.</param>
    /// <returns>A JSON string representing the current placement of the window, or <see langword="null"/> if the operation fails.</returns>
    public static string? GetPlacementAsJson(this Window window)
    {
        var windowPlacement = window.GetPlacement();
        if (windowPlacement is null)
        {
            return null;
        }
        var output = JsonSerializer.Serialize(windowPlacement, SerializerOptions);
        return output;
    }

    /// <summary>
    /// Sets the placement (position and state) of the specified window according to the provided <see cref="WindowPlacement"/> instance.
    /// </summary>
    /// <param name="window">The instance of the <see cref="Window"/>.</param>
    /// <param name="windowPlacement">An instance of <see cref="WindowPlacement"/> specifying the new values for the window's placement.</param>
    /// <returns><see langword="true"/> if the operation is successful, otherwise <see langword="false"/>.</returns>
    public static bool SetPlacement(this Window window, WindowPlacement? windowPlacement)
    {
#if NET7_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(window);
#else
        _ = window ?? throw new ArgumentNullException(nameof(window));
#endif

        if (windowPlacement is null)
        {
            return false;
        }
        if (windowPlacement.NormalPosition.IsEmpty)
        {
            return false;
        }
        window.WindowStyle = windowPlacement.WindowStyle;
        window.ResizeMode = windowPlacement.ResizeMode;
        return WindowPlacement.SetPlacement(new WindowInteropHelper(window).Handle, windowPlacement);
    }

    /// <summary>
    /// Sets the placement (position and state) of the specified window according to the provided JSON string.
    /// </summary>
    /// <param name="window">The instance of the <see cref="Window"/>.</param>
    /// <param name="json">A JSON string representing the desired placement of the window.</param>
    /// <returns><see langword="true"/> if the operation is successful, otherwise <see langword="false"/>.</returns>
    public static bool SetPlacement(this Window window, string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }
        var windowPlacement = JsonSerializer.Deserialize<WindowPlacement>(json!, SerializerOptions);
        return window.SetPlacement(windowPlacement);
    }

    /// <summary>
    /// Removes the icon from the window caption and the space reserved for it.
    /// </summary>
    /// <param name="window">The instance of the <see cref="Window"/>.</param>
    /// <remarks>
    /// <c>WS_EX_DLGMODALFRAME</c> is the dialog frame style without an icon, so the caption starts right
    /// at the title text; clearing the icons removes the application icon inherited from the executable.
    /// The same technique as <c>Form.ShowIcon = false</c> in Windows Forms. Setting <see cref="Window.Icon"/>
    /// does not help: an empty icon still reserves the slot, and WPF restores its default icons after
    /// the source is initialized, so call this from the <see cref="Window.SourceInitialized"/> handler.
    /// </remarks>
    public static void RemoveIcon(this Window window)
    {
#if NET7_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(window);
#else
        _ = window ?? throw new ArgumentNullException(nameof(window));
#endif

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var hwnd = (HWND)handle;
        var extendedStyle = GetWindowLong(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        _ = SetWindowLong(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, extendedStyle | WS_EX_DLGMODALFRAME);

        _ = SendMessage(hwnd, WM_SETICON, (WPARAM)ICON_SMALL, default);
        _ = SendMessage(hwnd, WM_SETICON, (WPARAM)ICON_BIG, default);

        _ = SetWindowPos(hwnd, default, 0, 0, 0, 0,
            SET_WINDOW_POS_FLAGS.SWP_NOMOVE
            | SET_WINDOW_POS_FLAGS.SWP_NOSIZE
            | SET_WINDOW_POS_FLAGS.SWP_NOZORDER
            | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);
    }
}
