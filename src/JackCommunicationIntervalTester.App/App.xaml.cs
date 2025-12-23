using Prism.Ioc;
using Prism.DryIoc;
using System.Windows;
using JackCommunicationIntervalTester.App.ViewModels;

namespace JackCommunicationIntervalTester.App
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : PrismApplication
    {
        protected override Window CreateShell()
        {
            return Container.Resolve<MainWindow>();
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            // ViewModelの登録
            containerRegistry.Register<MainWindowViewModel>();
        }
    }
}
