using FromHomeToHome.Core.Models;
using FromHomeToHome.Mobile.ViewModels;

namespace FromHomeToHome.Mobile.Views;

public partial class PlayPage : ContentPage
{
    private static readonly Level CurrentLevel = new()
    {
        LevelNumber = 1,
        Name = "Israel",
        MapLatitude = 31.5,
        MapLongitude = 34.9,
        MapRadiusKilometers = 180
    };
    private readonly PlayViewModel _viewModel;

    public PlayPage()
    {
        InitializeComponent();
        _viewModel = IPlatformApplication.Current?.Services.GetService<PlayViewModel>() ?? new PlayViewModel();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }

    private async void OnBackToGameClicked(object sender, EventArgs e)
    {
        await Shell.Current.Navigation.PopAsync();
    }

    private async void OnShowMapClicked(object sender, EventArgs e)
    {
        // לאחר שליחת ניחוש נפתחת המפה במצב תוצאה עם הנקודה האמיתית והקו
        if (_viewModel.HasResult &&
            _viewModel.SelectedLatitude.HasValue &&
            _viewModel.SelectedLongitude.HasValue &&
            _viewModel.TrueLatitude.HasValue &&
            _viewModel.TrueLongitude.HasValue)
        {
            await Navigation.PushModalAsync(new MapModalPage(
                _viewModel.SelectedLatitude.Value,
                _viewModel.SelectedLongitude.Value,
                _viewModel.TrueLatitude.Value,
                _viewModel.TrueLongitude.Value,
                _viewModel.ResultDistanceKm,
                _viewModel.ResultInfoStory));
            return;
        }

        // לפני שליחת הניחוש נפתחת המפה לבחירת מיקום
        await Navigation.PushModalAsync(new MapModalPage(CurrentLevel, _viewModel.SetSelectedLocation));
    }
}
