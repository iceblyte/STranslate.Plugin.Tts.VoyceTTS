using System.IO;
using System.Windows;

namespace STranslate.Plugin.Tts.VoyceTTS;

internal sealed class Localization : IDisposable
{
    internal const string Prefix = "STranslate_Plugin_Tts_VoyceTTS_";

    private readonly Application? _application = Application.Current;
    private readonly ResourceDictionary? _english;

    internal Localization(string pluginDirectory)
    {
        var file = Path.Combine(pluginDirectory, "Languages", "en.xaml");
        if (_application is null || !File.Exists(file))
            return;

        _english = _application.Dispatcher.Invoke(() =>
        {
            // STranslate 2.0.12 loads only the active language for plugins installed after startup.
            // Keep English available underneath the dictionaries managed by the host.
            var dictionary = new ResourceDictionary { Source = new Uri(file, UriKind.Absolute) };
            _application.Resources.MergedDictionaries.Insert(0, dictionary);
            return dictionary;
        });
    }

    public void Dispose()
    {
        if (_english is null || _application is null || _application.Dispatcher.HasShutdownStarted)
            return;

        _application.Dispatcher.Invoke(() => _application.Resources.MergedDictionaries.Remove(_english));
    }
}
