using System.Windows;
using System.Windows.Threading;

namespace MetronomeApp.Tests.Views;

/// <summary>The app's resources on one UI thread for all view tests; WPF allows a single Application per process.</summary>
internal static class TestApp
{
    private static readonly Lazy<App> Instance = new(StartThread);

    /// <summary>Runs the test on the UI thread and rethrows its exceptions.</summary>
    public static void Run(Action<App> test) => Instance.Value.Dispatcher.Invoke(() => test(Instance.Value));

    private static App StartThread()
    {
        var started = new TaskCompletionSource<App>();
        var thread = new Thread(() =>
        {
            try
            {
                started.SetResult(CreateApp());
            }
            catch (Exception exception)
            {
                started.SetException(exception);
                return;
            }

            Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return started.Task.GetAwaiter().GetResult();
    }

    // The constructor queues OnStartup, which would open the audio device and the user's files. Cancel it.
    private static App CreateApp()
    {
        static void Abort(object sender, DispatcherHookEventArgs e) => e.Operation.Abort();

        var hooks = Dispatcher.CurrentDispatcher.Hooks;
        hooks.OperationPosted += Abort;
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        hooks.OperationPosted -= Abort;
        app.InitializeComponent();
        return app;
    }
}
