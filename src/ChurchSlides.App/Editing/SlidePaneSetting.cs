using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The Show Editor's Slide pane, open or closed, kept in this computer's settings (C11.3 decision 9, LIB-008): every
/// Show Editor, Show Copy editors included, opens the way the last one was left.
/// </summary>
public sealed class SlidePaneSetting(ILocalSettingsStore store)
{
    public bool IsOpen => store.Load().SlidePaneOpen;

    public void Remember(bool open) => store.Save(store.Load() with { SlidePaneOpen = open });
}
