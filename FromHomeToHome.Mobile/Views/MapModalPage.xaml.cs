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
    private readonly Action<double, double> _onLocationSelected; // פעולה שמוחזרת לדף הקודם עם הקואורדינטות שנבחרו
    private Pin? _selectedPin;

    public MapModalPage(Level level, Action<double, double> onLocationSelected)
    {
        InitializeComponent();

        _onLocationSelected = onLocationSelected ?? throw new ArgumentNullException(nameof(onLocationSelected));

        _map = NativeMap;
        _map.MapType = MauiMapType.Street;
        _map.IsShowingUser = false;
        _map.MoveToRegion(MauiMapSpan.FromCenterAndRadius(
            new MauiLocation(level.MapLatitude, level.MapLongitude),
            MauiDistance.FromKilometers(level.MapRadiusKilometers)));
        _map.MapClicked += OnMapClicked;
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        // סגירת המפה ללא שמירת בחירה
        await Navigation.PopModalAsync();
    }

    private void OnMapClicked(object? sender, MapClickedEventArgs e)
    {
        // הסרת הסיכה הקודמת אם השחקן כבר לחץ על המפה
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

        // הפעלת כפתור האישור לאחר בחירת נקודה
        HintLabel.Text = "ניתן להזיז את הסיכה בלחיצה נוספת או לאשר";
        ConfirmButton.IsEnabled = true;
        ConfirmButton.BackgroundColor = Color.FromArgb("#22C55E");
    }

    private async void OnConfirmClicked(object sender, EventArgs e)
    {
        if (_selectedPin == null)
        {
            return;
        }

        // מניעת לחיצה כפולה בזמן סגירת החלון
        ConfirmButton.IsEnabled = false;

        var location = _selectedPin.Location;
        _onLocationSelected.Invoke(location.Latitude, location.Longitude);
        await Navigation.PopModalAsync();
    }
}