using Syncfusion.Maui.Toolkit.Chips;

namespace VACalculatorApp;

public partial class MainPage : ContentPage
{
    private CalculationViewModel _viewModel;
    public MainPage()
    {
        InitializeComponent();
        
        _viewModel = new CalculationViewModel();
        BindingContext = _viewModel;
    }
    
    private void SfChip_OnCloseButtonClicked(object? sender, EventArgs e)
    {
        if (sender is SfChip chip && chip.BindingContext is Percentages percent)
        {
            _viewModel.RemovePercentage(percent);
        }
    }

    private void SfChip_OnClicked(object? sender, EventArgs e)
    {
        if (sender is SfChip chip && chip.BindingContext is Percentages percent)
        {
            _viewModel.ToggleBilateral(percent);
        }
    }

    private void InfoButton_OnClicked(object? sender, EventArgs e)
    {
        // The help text is longer than a small screen. Size the popup to the page so its text scrolls
        // and the Close button stays on screen at any font size.
        VaMathPopup.WidthRequest = Width * 0.94;
        VaMathPopup.HeightRequest = Height * 0.9;
        VaMathPopup.Show();
    }

    private async void GoToKnightTour_OnClicked(object? sender, EventArgs e)
    {
        
        try
        {
            await Shell.Current.GoToAsync("knighttour");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation failed", ex.ToString(), "OK");
        }
    }


    private void VADisclaimerButton_OnClicked(object? sender, EventArgs e)
    {
        DisclaimerPopup.Show();
    }
    
    private async void ButtonBase_OnClicked(object? sender, EventArgs e)
    {
        try
        {
            await Launcher.OpenAsync(new Uri("https://www.va.gov"));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", "Could not open VA.gov website", "OK");
        }
    }
}