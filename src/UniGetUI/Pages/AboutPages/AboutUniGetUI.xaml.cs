using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UniGetUI.Core.SettingsEngine;
using UniGetUI.Core.Data;
using UniGetUI.Core.Tools;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace UniGetUI.Interface.Pages.AboutPages
{

    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class AboutUniGetUI : Page
    {
        public AboutUniGetUI()
        {
            InitializeComponent();
            VersionText.Text = CoreTools.Translate("You have installed WingetUI Version {0}", CoreData.VersionName);
            DisclaimerBanner.Title = CoreTools.Translate("Disclaimer");
            DisclaimerBanner.Message = CoreTools.Translate("UniGetUI is not related to any of the compatible package managers. UniGetUI is an independent project.");
        }

        private void OpenIssues_Click(object sender, RoutedEventArgs e)
            => CoreTools.Launch(ProjectRepository.GetUri("issues/new/choose").AbsoluteUri);

        private void OpenRepository_Click(object sender, RoutedEventArgs e)
            => CoreTools.Launch(ProjectRepository.GetUri().AbsoluteUri);
    }
}
