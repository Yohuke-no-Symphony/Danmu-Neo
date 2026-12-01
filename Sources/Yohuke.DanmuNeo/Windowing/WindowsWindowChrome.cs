using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Yohuke.DanmuNeo.I18n;

namespace Yohuke.DanmuNeo.Windowing;

[SupportedOSPlatform("windows")]
internal sealed class WindowsWindowChrome : IWindowChrome
{
    private readonly Window window;
    private readonly IWindowTitleBar titleBar;
    private readonly nint handle;
    private readonly WindowContentSizing contentSizing;
    private readonly Win32Properties.CustomWndProcHookCallback callback;
    private bool disposed;
    private bool refreshQueued;
    private Size? deferredClientSize;
    private bool inputMethodRecoveryQueued;
    private TextBox? invalidatedCompositionInput;
    private TextBox? deferredCompositionInput;

    internal WindowsWindowChrome(Window window, IWindowTitleBar titleBar)
    {
        this.window = window;
        this.titleBar = titleBar;
        if (window.TryGetPlatformHandle() is not { HandleDescriptor: "HWND", Handle: not 0 } platform)
        {
            throw new ArgumentException(Localization.Get("Window.Chrome.InvalidWindowsHandle"), nameof(window));
        }

        handle = platform.Handle;
        WindowChrome.ConfigureWindowsTitleBar(window, titleBar);
        contentSizing = new(window, QueueRefresh, ResizeClient, () => window.ClientSize);
        callback = OnInputMessage;
        Win32Properties.AddWndProcHookCallback(window, callback);
        window.Opened += OnOpened;
        window.Closed += OnClosed;
        window.Resized += OnResized;
        window.LayoutUpdated += OnLayoutUpdated;
        window.ScalingChanged += OnScalingChanged;
        window.PropertyChanged += OnWindowPropertyChanged;
        window.Activated += OnActivated;
        window.AddHandler(InputElement.GotFocusEvent, OnInputGotFocus, RoutingStrategies.Bubble);
        InputMethod.AddTextInputMethodClientRequeryRequestedHandler(window, OnInputMethodRequeryRequested);
        window.AddHandler(WorkbenchTextInput.NativeContextInvalidatedEvent, OnNativeInputContextInvalidated, RoutingStrategies.Bubble);
        RefreshCaptionInsets();
    }

    /// <inheritdoc />
    public void ResizeClient(Size size)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        WindowChrome.ValidateClientSize(size);
        if (window.WindowState != WindowState.Normal)
        {
            deferredClientSize = size;
            return;
        }

        window.Width = size.Width;
        window.Height = size.Height;
        window.UpdateLayout();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        Win32Properties.RemoveWndProcHookCallback(window, callback);
        window.Opened -= OnOpened;
        window.Closed -= OnClosed;
        window.Resized -= OnResized;
        window.LayoutUpdated -= OnLayoutUpdated;
        window.ScalingChanged -= OnScalingChanged;
        window.PropertyChanged -= OnWindowPropertyChanged;
        window.Activated -= OnActivated;
        window.RemoveHandler(InputElement.GotFocusEvent, OnInputGotFocus);
        InputMethod.RemoveTextInputMethodClientRequeryRequestedHandler(window, OnInputMethodRequeryRequested);
        window.RemoveHandler(WorkbenchTextInput.NativeContextInvalidatedEvent, OnNativeInputContextInvalidated);
        invalidatedCompositionInput = null;
        deferredCompositionInput = null;
        contentSizing.Dispose();
    }

    private nint OnInputMessage(nint nativeWindow, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == WindowsNativeMethods.WM_SETFOCUS)
        {
            QueueInputMethodRecovery();
        }
        else if (message == WindowsNativeMethods.WM_IME_ENDCOMPOSITION && deferredCompositionInput is not null)
        {
            deferredCompositionInput = null;
            QueueInputMethodRecovery();
        }

        return 0;
    }

    private void RefreshCaptionInsets()
    {
        var bounds = default(WindowsRect);
        var measured = window.WindowState != WindowState.FullScreen &&
            WindowsNativeMethods.DwmGetWindowAttribute(handle, WindowsNativeMethods.DWMWA_CAPTION_BUTTON_BOUNDS,
                out bounds, (uint)Marshal.SizeOf<WindowsRect>()) == 0;
        titleBar.CaptionInsets = WindowsCaptionGeometry.GetInsets(window.WindowState, window.CanMinimize,
            window.CanMaximize, window.RenderScaling, measured ? bounds : default);
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        RefreshCaptionInsets();
        window.UpdateLayout();
        contentSizing.FitToContent();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        Dispose();
    }

    private void OnResized(object? sender, WindowResizedEventArgs e)
    {
        contentSizing.OnResized(e.ClientSize, e.Reason);
    }

    private void OnScalingChanged(object? sender, EventArgs e)
    {
        contentSizing.InvalidateMeasure();
        QueueRefresh();
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (contentSizing.NeedsResize)
        {
            QueueRefresh();
        }
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Window.WindowStateProperty || e.Property == Window.WindowDecorationMarginProperty ||
            e.Property == Window.CanMinimizeProperty || e.Property == Window.CanMaximizeProperty ||
            e.Property == Window.CanResizeProperty)
        {
            QueueRefresh();
        }
    }

    private void QueueRefresh()
    {
        if (disposed || refreshQueued)
        {
            return;
        }

        refreshQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            refreshQueued = false;
            if (disposed)
            {
                return;
            }

            if (deferredClientSize is { } size && window.WindowState == WindowState.Normal)
            {
                deferredClientSize = null;
                ResizeClient(size);
            }

            RefreshCaptionInsets();
            contentSizing.FitToContent();
        }, DispatcherPriority.Loaded);
    }

    private void OnActivated(object? sender, EventArgs e)
    {
        QueueInputMethodRecovery();
    }

    private void OnInputGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.Source is TextBox)
        {
            QueueInputMethodRecovery();
        }
    }

    private void OnInputMethodRequeryRequested(object? sender, RoutedEventArgs e)
    {
        QueueInputMethodRecovery();
    }

    private void OnNativeInputContextInvalidated(object? sender, RoutedEventArgs e)
    {
        if (window.FocusManager?.GetFocusedElement() is TextBox input &&
            ReferenceEquals(TopLevel.GetTopLevel(input), window) && WorkbenchTextInput.IsComposing(input))
        {
            invalidatedCompositionInput = input;
        }

        QueueInputMethodRecovery();
    }

    private void QueueInputMethodRecovery()
    {
        if (disposed || inputMethodRecoveryQueued)
        {
            return;
        }

        inputMethodRecoveryQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            inputMethodRecoveryQueued = false;
            if (!disposed)
            {
                var focused = window.FocusManager?.GetFocusedElement();
                var cancelComposition = invalidatedCompositionInput is not null &&
                                        ReferenceEquals(invalidatedCompositionInput, focused);
                deferredCompositionInput = !cancelComposition && WorkbenchTextInput.IsComposing(focused)
                    ? focused as TextBox
                    : null;
                if (WorkbenchTextInput.RestoreInputMethod(window, () => RestoreNativeInputWindow(cancelComposition), cancelComposition) ||
                    !ReferenceEquals(invalidatedCompositionInput, focused))
                {
                    invalidatedCompositionInput = null;
                }
            }
        }, DispatcherPriority.Background);
    }

    private bool RestoreNativeInputWindow(bool cancelComposition)
    {
        if (WindowsNativeMethods.GetActiveWindow() != handle || WindowsNativeMethods.GetFocus() != handle)
        {
            return false;
        }

        var keyboardLayout = WindowsNativeMethods.GetKeyboardLayout(0);
        if (keyboardLayout == 0)
        {
            return false;
        }

        if (cancelComposition && !CancelNativeComposition())
        {
            return false;
        }

        WindowsNativeMethods.SendMessage(handle, WindowsNativeMethods.WM_INPUTLANGCHANGE, 0, keyboardLayout);
        return true;
    }

    private bool CancelNativeComposition()
    {
        var context = WindowsNativeMethods.ImmGetContext(handle);
        if (context == 0)
        {
            return true;
        }

        try
        {
            var length = WindowsNativeMethods.ImmGetCompositionString(context, WindowsNativeMethods.GCS_COMPSTR, 0, 0);
            return WindowsNativeMethods.ImmNotifyIME(context, WindowsNativeMethods.NI_COMPOSITIONSTR, WindowsNativeMethods.CPS_CANCEL, 0) != 0 ||
                   length is 0 or WindowsNativeMethods.IMM_ERROR_NODATA;
        }
        finally
        {
            WindowsNativeMethods.ImmReleaseContext(handle, context);
        }
    }
}
