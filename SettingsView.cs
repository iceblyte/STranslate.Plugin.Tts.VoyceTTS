using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace STranslate.Plugin.Tts.VoyceTTS;

internal sealed class SettingsView : UserControl, IDisposable
{
    private static readonly DependencyProperty StatusFormatProperty = DependencyProperty.Register(
        "StatusFormat", typeof(string), typeof(SettingsView),
        new PropertyMetadata(string.Empty, (view, _) => ((SettingsView)view).UpdateStatusText()));

    private readonly Main _main;
    private readonly ComboBox _mode = new();
    private readonly ComboBox _endpointPreset = new();
    private readonly TextBox _baseUrl = new();
    private readonly TextBox _apiKey = new();
    private readonly TextBox _voice = new();
    private readonly ComboBox _style = new();
    private readonly TextBox _speed = new();
    private readonly TextBox _volume = new();
    private readonly TextBox _pitch = new();
    private readonly TextBox _timeout = new();
    private readonly CheckBox _fallback = new();
    private readonly ComboBox _sapiVoice = new();
    private readonly TextBox _sapiRate = new();
    private readonly TextBox _sapiVolume = new();
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private object? _statusArgument;
    private bool _syncingPreset;

    public SettingsView(Main main)
    {
        _main = main;
        var settings = main.CurrentSettings;

        foreach (var mode in Enum.GetValues<TtsMode>())
            _mode.Items.Add(CreateLocalizedOption(mode, mode.ToString()));
        _mode.SelectedValuePath = nameof(Tag);
        _mode.SelectedValue = settings.Mode;

        foreach (var option in VoyceTtsProtocol.EndpointOptions)
        {
            _endpointPreset.Items.Add(option.Value == TtsEndpointPreset.Custom
                ? CreateLocalizedOption(option, "Custom")
                : new ComboBoxItem { Tag = option, Content = option.Label });
        }
        _endpointPreset.SelectedValuePath = nameof(Tag) + "." + nameof(VoyceEndpointOption.Value);
        _baseUrl.Text = settings.BaseUrl;
        var inferredPreset = VoyceTtsProtocol.GetPresetForUrl(settings.BaseUrl);
        _endpointPreset.SelectedValue = inferredPreset == TtsEndpointPreset.Custom ? settings.EndpointPreset : inferredPreset;
        _apiKey.Text = !string.IsNullOrWhiteSpace(settings.ApiKey)
            ? settings.ApiKey
            : _endpointPreset.SelectedValue is TtsEndpointPreset.Okraworks
                ? VoyceTtsProtocol.DefaultApiKey
                : string.Empty;
        _voice.Text = settings.Voice;

        foreach (var style in VoyceTtsProtocol.StyleOptions)
            _style.Items.Add(CreateLocalizedOption(style, "Style_" + style));
        _style.SelectedValuePath = nameof(Tag);
        _style.SelectedValue = string.IsNullOrWhiteSpace(settings.Style) ? VoyceTtsProtocol.DefaultStyle : settings.Style;
        _speed.Text = settings.Speed.ToString(CultureInfo.InvariantCulture);
        _volume.Text = settings.Volume.ToString(CultureInfo.InvariantCulture);
        _pitch.Text = settings.Pitch.ToString(CultureInfo.InvariantCulture);
        _timeout.Text = settings.TimeoutSeconds.ToString(CultureInfo.InvariantCulture);
        _fallback.IsChecked = settings.FallbackToSapi;
        _sapiRate.Text = settings.SapiRate.ToString(CultureInfo.InvariantCulture);
        _sapiVolume.Text = settings.SapiVolume.ToString(CultureInfo.InvariantCulture);
        RefreshVoices();
        if (!string.IsNullOrWhiteSpace(settings.SapiVoice)) _sapiVoice.SelectedItem = settings.SapiVoice;

        var root = new StackPanel { Margin = new Thickness(16), MaxWidth = 620 };

        root.Children.Add(new TextBlock { Text = "VoyceTTS", FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) });

        AddField(root, "Mode", _mode);
        AddField(root, "EndpointPreset", _endpointPreset);
        AddField(root, "BaseUrl", _baseUrl);
        AddField(root, "ApiKey", _apiKey);
        AddField(root, "Voice", _voice);
        AddField(root, "Style", _style);
        AddField(root, "Speed", _speed);
        AddField(root, "Volume", _volume);
        AddField(root, "Pitch", _pitch);
        AddField(root, "Timeout", _timeout);

        var fallbackLabel = new TextBlock { TextWrapping = TextWrapping.Wrap };
        fallbackLabel.SetResourceReference(TextBlock.TextProperty, Localization.Prefix + "Fallback");
        _fallback.Content = fallbackLabel;
        _fallback.Margin = new Thickness(150, 5, 0, 8);
        root.Children.Add(_fallback);

        AddField(root, "SapiVoice", _sapiVoice);
        AddField(root, "SapiRate", _sapiRate);
        AddField(root, "SapiVolume", _sapiVolume);

        var buttons = new WrapPanel { Margin = new Thickness(142, 8, 0, 0) };
        buttons.Children.Add(CreateButton("RefreshVoices", (_, _) => RefreshVoices()));
        buttons.Children.Add(CreateButton("TestOnline", async (_, _) => await TestAsync(true)));
        buttons.Children.Add(CreateButton("TestOffline", async (_, _) => await TestAsync(false)));
        root.Children.Add(buttons);

        var hint = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.72,
            Margin = new Thickness(0, 12, 0, 4)
        };
        hint.SetResourceReference(TextBlock.TextProperty, Localization.Prefix + "EndpointHint");
        root.Children.Add(hint);

        _status.Margin = new Thickness(0, 6, 0, 0);
        root.Children.Add(_status);
        Content = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        HookAutoSave();
        Unloaded += (_, _) => Persist();
    }

    private static void AddField(Panel parent, string resourceKey, Control control)
    {
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var text = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            TextWrapping = TextWrapping.Wrap
        };

        text.SetResourceReference(TextBlock.TextProperty, Localization.Prefix + resourceKey);

        Grid.SetColumn(control, 1);
        grid.Children.Add(text);
        grid.Children.Add(control);
        parent.Children.Add(grid);
    }

    private static Button CreateButton(string resourceKey, RoutedEventHandler handler)
    {
        var button = new Button
        {
            Margin = new Thickness(0, 0, 8, 4),
            Padding = new Thickness(10, 5, 10, 5)
        };

        button.SetResourceReference(ContentControl.ContentProperty, Localization.Prefix + resourceKey);
        button.Click += handler;
        return button;
    }

    private static ComboBoxItem CreateLocalizedOption(object value, string resourceKey)
    {
        var key = Localization.Prefix + resourceKey;
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetResourceReference(TextBlock.TextProperty, key);
        var item = new ComboBoxItem
        {
            Tag = value,
            Content = value,
            ContentTemplate = new DataTemplate { VisualTree = text }
        };
        item.SetResourceReference(TextSearch.TextProperty, key);
        return item;
    }

    private void HookAutoSave()
    {
        _mode.SelectionChanged += (_, _) => Persist();
        _endpointPreset.SelectionChanged += (_, _) => ApplyPresetSelection();
        _sapiVoice.SelectionChanged += (_, _) => Persist();
        _style.SelectionChanged += (_, _) => Persist();
        _fallback.Checked += (_, _) => Persist();
        _fallback.Unchecked += (_, _) => Persist();
        foreach (var box in new[] { _baseUrl, _apiKey, _voice, _speed, _volume, _pitch, _timeout, _sapiRate, _sapiVolume }) box.LostFocus += (_, _) => Persist();
        _baseUrl.TextChanged += (_, _) => SyncPresetFromUrl();
    }

    private void ApplyPresetSelection()
    {
        if (_syncingPreset) return;
        _syncingPreset = true;
        try
        {
            if (_endpointPreset.SelectedItem is ComboBoxItem { Tag: VoyceEndpointOption option }
                && option.Value != TtsEndpointPreset.Custom)
            {
                _baseUrl.Text = option.Url;
                _apiKey.Text = option.ApiKey;
            }
        }
        finally
        {
            _syncingPreset = false;
        }
        Persist();
    }

    private void SyncPresetFromUrl()
    {
        if (_syncingPreset) return;
        _syncingPreset = true;
        try
        {
            var preset = VoyceTtsProtocol.GetPresetForUrl(_baseUrl.Text);
            _endpointPreset.SelectedValue = preset;
            if (_endpointPreset.SelectedItem is ComboBoxItem { Tag: VoyceEndpointOption option }
                && preset != TtsEndpointPreset.Custom)
                _apiKey.Text = option.ApiKey;
        }
        finally
        {
            _syncingPreset = false;
        }
    }

    private void RefreshVoices()
    {
        try
        {
            var voices = _main.GetSapiVoices();
            _sapiVoice.ItemsSource = voices;

            if (_sapiVoice.SelectedItem is null && voices.Count > 0)
                _sapiVoice.SelectedIndex = 0;

            if (voices.Count == 0)
                SetStatus("NoVoices");
            else
                SetStatus("VoicesDetected", voices.Count);
        }
        catch (Exception ex)
        {
            SetStatus("VoicesFailed", ex.Message);
        }
    }

    private async Task TestAsync(bool online)
    {
        Persist();

        try
        {
            SetStatus(online ? "TestingOnline" : "TestingOffline");

            if (online)
                await _main.PlayOnlineAsync(_main.Translate("OnlineTestText"), CancellationToken.None);
            else
                await _main.PlaySapiAsync(_main.Translate("OfflineTestText"), CancellationToken.None);

            SetStatus(online ? "OnlineSuccess" : "OfflineSuccess");
        }
        catch (Exception ex)
        {
            SetStatus(online ? "OnlineFailed" : "OfflineFailed", ex.Message);
        }
    }

    private void SetStatus(string resourceKey, object? argument = null)
    {
        _statusArgument = argument;
        SetResourceReference(StatusFormatProperty, Localization.Prefix + resourceKey);
        UpdateStatusText();
    }

    private void UpdateStatusText()
    {
        var format = (string)GetValue(StatusFormatProperty);
        _status.Text = _statusArgument is null
            ? format
            : string.Format(CultureInfo.CurrentCulture, format, _statusArgument);
    }

    private void Persist()
    {
        var settings = _main.CurrentSettings;
        settings.Mode = _mode.SelectedValue is TtsMode mode ? mode : TtsMode.Auto;
        settings.EndpointPreset = _endpointPreset.SelectedValue is TtsEndpointPreset preset ? preset : TtsEndpointPreset.Custom;
        settings.BaseUrl = string.IsNullOrWhiteSpace(_baseUrl.Text) ? VoyceTtsProtocol.GetPresetUrl(settings.EndpointPreset) : _baseUrl.Text.Trim();
        settings.ApiKey = _apiKey.Text.Trim();
        settings.Voice = string.IsNullOrWhiteSpace(_voice.Text) ? VoyceTtsProtocol.DefaultVoice : _voice.Text.Trim();
        settings.Style = _style.SelectedValue as string ?? VoyceTtsProtocol.DefaultStyle;
        settings.Speed = ParseDouble(_speed.Text, 1, 0.5, 2);
        settings.Volume = ParseRawDouble(_volume.Text, 0);
        settings.Pitch = ParseInt(_pitch.Text, 0, -50, 50);
        settings.TimeoutSeconds = ParseInt(_timeout.Text, 30, 5, 300);
        settings.FallbackToSapi = _fallback.IsChecked == true;
        settings.SapiVoice = _sapiVoice.SelectedItem as string ?? "";
        settings.SapiRate = ParseInt(_sapiRate.Text, 0, -10, 10);
        settings.SapiVolume = ParseInt(_sapiVolume.Text, 100, 0, 100);
        _main.Save();
    }

    private static int ParseInt(string text, int fallback, int min, int max) => int.TryParse(text, out var value) ? Math.Clamp(value, min, max) : fallback;
    private static double ParseDouble(string text, double fallback, double min, double max) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? Math.Clamp(value, min, max) : fallback;
    private static double ParseRawDouble(string text, double fallback) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    public void Dispose() => Persist();
}
