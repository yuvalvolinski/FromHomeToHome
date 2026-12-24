using FromHomeToHome.Core.Models;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using MauiLocation = Microsoft.Maui.Devices.Sensors.Location;
using MauiMap = Microsoft.Maui.Controls.Maps.Map;
using MauiMapSpan = Microsoft.Maui.Maps.MapSpan;
using MauiMapType = Microsoft.Maui.Maps.MapType;
using MauiDistance = Microsoft.Maui.Maps.Distance;

namespace FromHomeToHome.Mobile.Views;

public partial class MapModalPage : ContentPage
{
    private readonly MauiMap _map;
    private Pin? _selectedPin;

    public MapModalPage(Level level)
    {
        InitializeComponent();

        Title = "Map";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#0F172A");

        _map = NativeMap;
        _map.MapType = MauiMapType.Street;
        _map.IsShowingUser = false;
        _map.MoveToRegion(MauiMapSpan.FromCenterAndRadius(
            new MauiLocation(level.MapLatitude, level.MapLongitude),
            MauiDistance.FromKilometers(level.MapRadiusKilometers)));
        _map.MapClicked += OnMapClicked;
    }

    private async void OnCloseClicked(object sender, EventArgs e) //e-event
    {
        await Navigation.PopModalAsync();
    }

    private async void OnMapClicked(object? sender, MapClickedEventArgs e) // טיפול באירוע לחיצה על המפה
    {
        if (_selectedPin != null)
        {
            _map.Pins.Remove(_selectedPin);
        }

        _selectedPin = new Pin
        {
            Label = "הנקודה שנבחרה",
            Location = e.Location
        };

        _map.Pins.Add(_selectedPin);

        await DisplayAlert(
            "קואורדינטות נבחרו",
            $"Latitude: {e.Location.Latitude:F6}\nLongitude: {e.Location.Longitude:F6}",
            "OK");
    }
}