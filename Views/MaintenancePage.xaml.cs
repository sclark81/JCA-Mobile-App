namespace JCA.Mobile.Views;

public partial class MaintenancePage : ContentPage
{
	private readonly ViewModels.MaintenanceViewModel _viewModel;

	public MaintenancePage(ViewModels.MaintenanceViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	/// <summary>
	/// Reload whenever the list comes back into view, so new or edited tickets show up
	/// after returning from the create / detail pages.
	/// </summary>
	protected override void OnAppearing()
	{
		base.OnAppearing();
		_viewModel.LoadTicketsCommand.Execute(null);
	}
}
