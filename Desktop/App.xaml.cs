using System.Windows;

namespace SolitaireCollection.Desktop;

public partial class App : Application
{
    private Mutex? instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instance = new Mutex(true, @"Local\SolitaireCollection.Desktop", out bool first);
        if (!first)
        {
            try { EventWaitHandle.OpenExisting(@"Local\SolitaireCollection.Show").Set(); }
            catch (WaitHandleCannotBeOpenedException) { }
            Shutdown();
            return;
        }
        Resources = new ResourceDictionary { Source = new Uri("/SolitaireCollection;component/Styles.xaml", UriKind.Relative) };
        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
