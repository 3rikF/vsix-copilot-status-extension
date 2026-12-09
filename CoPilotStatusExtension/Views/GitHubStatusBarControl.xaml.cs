
using System.Windows.Controls;

using CoPilotStatusExtension.GitHubApiModels;
using CoPilotStatusExtension.Models;
using CoPilotStatusExtension.ViewModels;
using CoPilotStatusExtension.Views.ThemeManagers;

//-----------------------------------------------------------------------------------------------------------------------------------------
namespace CoPilotStatusExtension.Views;

//-----------------------------------------------------------------------------------------------------------------------------------------
public partial class GitHubStatusBarControl : UserControl
{
	//-----------------------------------------------------------------------------------------------------------------
	#region Fields

	private readonly GitHubStatusBarViewModel	_viewModel;
	private readonly IThemeManager				_themeManager;

	#endregion Fields

	//-----------------------------------------------------------------------------------------------------------------
	#region Construction

	public GitHubStatusBarControl()
		: this(EFreeQuotaIndicator.Chat)
	{
	}

	internal GitHubStatusBarControl(EFreeQuotaIndicator freeQuotaIndicator, IThemeManager? themeManager = null)
	{
		_viewModel = new (freeQuotaIndicator);
		_themeManager = themeManager ?? new ThemeManager();

		InitializeComponent();
		DataContext = _viewModel;
		_themeManager.Initialize();
		Unloaded += (_, _) => _themeManager.Cleanup();
	}

	#endregion Construction

	//-----------------------------------------------------------------------------------------------------------------
	#region Methods

	public void SetData(CopilotUserInfo? copilotUserInfo, CopilotBillingUsage? billingUsage, CopilotQuotaResponse? personalQuota, RateLimitInfo? apiRateLimit)
		=> _viewModel.SetData(copilotUserInfo, billingUsage, personalQuota, apiRateLimit);

	#endregion Methods

	private void ctrlBarItem_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
	{
		ctrlStatusPopup.IsOpen = true;
		e.Handled = true;
	}
}
