using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Yohuke.DanmuNeo.I18n;
using Yohuke.DanmuNeo.Services;

namespace Yohuke.DanmuNeo.Views.Components;

public partial class ForwardingPanelView
{
    private bool isExporting;

    private static FilePickerFileType ForwardRulesFileType => new(Localization.Get("UI.ForwardingPanelView.RulesFileType"))
    {
        Patterns = ["*.json"],
        MimeTypes = ["application/json"],
        AppleUniformTypeIdentifiers = ["public.json"]
    };

    private async void ExportForwardRules_OnClick(object? sender, RoutedEventArgs e)
    {
        var selection = Context.CaptureSelection();

        if (isExporting || isPanelDisposed || !Context.IsCurrent(selection) ||
            TopLevel.GetTopLevel(this) is not { } topLevel)
        {
            return;
        }

        var rules = selection!.Room.ForwardRules.Where(selectedRules.Contains).ToArray();
        var states = (rules.Length == 0 ? selection.Room.ForwardRules.ToArray() : rules)
            .Select(rule => rule.State).ToArray();

        if (states.Length == 0)
        {
            return;
        }

        isExporting = true;
        ForwardExportButton.IsEnabled = false;

        try
        {
            var entries = Context.Application.ExportForwardRules(states);
            _ = DanmuForwardRuleShareService.Serialize(entries);
            using var file = await topLevel.StorageProvider.SaveFilePickerAsync(new()
            {
                Title = Localization.Get("UI.ForwardingPanelView.ExportRules"),
                SuggestedFileName = "forwarding-rules.json",
                DefaultExtension = "json",
                ShowOverwritePrompt = true,
                FileTypeChoices = [ForwardRulesFileType]
            });

            if (file is null || isPanelDisposed || !Context.IsCurrent(selection))
            {
                return;
            }

            await using (var stream = await file.OpenWriteAsync())
            {
                await DanmuForwardRuleFileService.ExportAsync(entries, stream);
            }

            if (!isPanelDisposed && Context.IsCurrent(selection))
            {
                ShowClipboardStatus("UI.ForwardingPanelView.RulesExported", false, states.Length);
            }
        }
        catch (Exception exception)
        {
            Context.Application.LogErrorOnce(Localization.Format("UI.ForwardingPanelView.LogSource", selection.RoomId),
                Localization.Get("UI.ForwardingPanelView.ExportLogFailed"), exception);
            if (!isPanelDisposed && Context.IsCurrent(selection))
            {
                ShowClipboardStatus("UI.ForwardingPanelView.ExportFailed", true,
                    new Func<string>(() => LocalizedExceptionText.Get(exception)));
            }
        }
        finally
        {
            isExporting = false;
            if (!isPanelDisposed)
            {
                RefreshSelectionVisuals();
            }
        }
    }

    private async void ImportForwardRules_OnClick(object? sender, RoutedEventArgs e)
    {
        var selection = Context.CaptureSelection();

        if (isPasting || isPanelDisposed || !Context.IsCurrent(selection) ||
            TopLevel.GetTopLevel(this) is not { } topLevel)
        {
            return;
        }

        isPasting = true;
        ForwardPasteButton.IsEnabled = false;
        ForwardImportButton.IsEnabled = false;

        try
        {
            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new()
            {
                Title = Localization.Get("UI.ForwardingPanelView.ImportRules"),
                AllowMultiple = false,
                FileTypeFilter = [ForwardRulesFileType]
            });
            using var file = files.FirstOrDefault();

            if (file is null || isPanelDisposed || !Context.IsCurrent(selection))
            {
                return;
            }

            await using var stream = await file.OpenReadAsync();
            var states = await DanmuForwardRuleFileService.ImportAsync(stream);

            if (isPanelDisposed || !Context.IsCurrent(selection))
            {
                return;
            }

            var added = await Context.Application.ImportForwardRulesAsync(selection!.Room, states);

            if (!isPanelDisposed && Context.IsCurrent(selection))
            {
                ShowClipboardStatus("UI.ForwardingPanelView.RulesImported", false, added);
            }
        }
        catch (Exception exception)
        {
            Context.Application.LogErrorOnce(Localization.Format("UI.ForwardingPanelView.LogSource", selection!.RoomId),
                Localization.Get("UI.ForwardingPanelView.ImportLogFailed"), exception);
            if (!isPanelDisposed && Context.IsCurrent(selection))
            {
                ShowClipboardStatus("UI.ForwardingPanelView.ImportFailed", true,
                    new Func<string>(() => LocalizedExceptionText.Get(exception)));
            }
        }
        finally
        {
            isPasting = false;
            if (!isPanelDisposed)
            {
                ForwardPasteButton.IsEnabled = true;
                ForwardImportButton.IsEnabled = true;
            }
        }
    }
}
