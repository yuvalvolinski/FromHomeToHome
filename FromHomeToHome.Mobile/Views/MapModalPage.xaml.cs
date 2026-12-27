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
    private readonly Action<double, double>? _onLocationSelected; // פעולה שמוחזרת לדף הקודם במצב בחירה
    private Pin? _selectedPin;

    // בנאי למצב בחירת מיקום לפני שליחת הניחוש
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

    // בנאי למצב תוצאה: הצגת הניחוש, המיקום האמיתי והקו ביניהם
    public MapModalPage(
        double guessedLat,
        double guessedLng,
        double trueLat,
        double trueLng,
        double distanceKm,
        string infoStory)
    {
        InitializeComponent();

        Title = "תוצאה במפה";
        _map = NativeMap;
        _map.MapType = MauiMapType.Street;
        _map.IsShowingUser = false;

        var guessLocation = new MauiLocation(guessedLat, guessedLng);
        var trueLocation = new MauiLocation(trueLat, trueLng);

        // הוספת סיכת הניחוש של השחקן
        _map.Pins.Add(new Pin
        {
            Label = "הניחוש שלך",
            Type = PinType.Place,
            Location = guessLocation
        });

        // הוספת סיכת המיקום האמיתי
        _map.Pins.Add(new Pin
        {
            Label = "המיקום האמיתי",
            Address = infoStory,
            Type = PinType.SavedPin,
            Location = trueLocation
        });

        // ציור קו אדום שמחבר בין הניחוש למיקום האמיתי
        var line = new Polyline
        {
            StrokeColor = Color.FromArgb("#EF4444"),
            StrokeWidth = 6
        };
        line.Geopath.Add(guessLocation);
        line.Geopath.Add(trueLocation);
        _map.MapElements.Add(line);

        // מרכוז וזום של המפה כך ששתי הנקודות ייראו בנוחות
        double centerLat = (guessedLat + trueLat) / 2.0;
        double centerLng = (guessedLng + trueLng) / 2.0;
        double radiusKm = Math.Max(distanceKm * 0.85, 1.0); // מינימום קילומטר כדי למנוע זום קרוב מדי

        _map.MoveToRegion(MauiMapSpan.FromCenterAndRadius(
            new MauiLocation(centerLat, centerLng),
            MauiDistance.FromKilometers(radiusKm)));

        // במצב תוצאה מסתירים את כפתור האישור ומציגים סיכום קצר
        ConfirmButton.IsVisible = false;

        string distanceText = distanceKm < 1.0
            ? $"{distanceKm * 1000:F0} מ׳"
            : $"{distanceKm:F2} ק״מ";

        HintLabel.Text = string.IsNullOrWhiteSpace(infoStory)
            ? $"מרחק מהמיקום האמיתי: {distanceText}"
            : $"{infoStory} | מרחק: {distanceText}";
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        // סגירת חלון המפה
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
        if (_selectedPin == null || _onLocationSelected == null)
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