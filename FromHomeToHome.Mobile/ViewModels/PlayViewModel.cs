using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FromHomeToHome.Core.DTOs;
using FromHomeToHome.Mobile.Services;

namespace FromHomeToHome.Mobile.ViewModels;

public class PlayViewModel : INotifyPropertyChanged
{
    private readonly IPlaceImageService _placeImageService;
    private readonly IGameService _gameService;
    private readonly IUserSessionService _sessionService;

    private int _currentLocationId;
    private int _currentLevelId = 1; // שלב ברירת המחדל (ישראל)
    private string _challengeImageUrl = string.Empty;
    private string _statusMessage = "טוען תמונה אקראית...";
    private bool _isLoading;
    private double? _selectedLatitude;
    private double? _selectedLongitude;
    private bool _hasSubmittedGuess;
    private bool _hasResult;
    private string _resultDistanceText = string.Empty;
    private string _resultScoreText = string.Empty;
    private string _resultTotalScoreText = string.Empty;
    private string _resultInfoStory = string.Empty;
    // קואורדינטות אמת ומרחק לשמירה עבור הצגת התוצאה במפה
    public double? TrueLatitude => _trueLatitude;
    public double? TrueLongitude => _trueLongitude;
    public double ResultDistanceKm => _resultDistanceKm;

    // טקסט כפתור המפה משתנה לאחר שליחת הניחוש
    public string MapButtonText => HasResult ? "הצג על המפה" : "הצג מפה";
    private double? _trueLatitude;
    private double? _trueLongitude;
    private double _resultDistanceKm;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string ChallengeImageUrl
    {
        get => _challengeImageUrl;
        set
        {
            if (_challengeImageUrl != value)
            {
                _challengeImageUrl = value;
                OnPropertyChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading != value)
            {
                _isLoading = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanSubmitGuess));
            }
        }
    }

    // קו הרוחב שנבחר על המפה
    public double? SelectedLatitude
    {
        get => _selectedLatitude;
        private set
        {
            if (_selectedLatitude != value)
            {
                _selectedLatitude = value;
                OnPropertyChanged();
            }
        }
    }

    // קו האורך שנבחר על המפה
    public double? SelectedLongitude
    {
        get => _selectedLongitude;
        private set
        {
            if (_selectedLongitude != value)
            {
                _selectedLongitude = value;
                OnPropertyChanged();
            }
        }
    }

    // האם השחקן כבר בחר נקודה על המפה
    public bool HasSelectedLocation => SelectedLatitude.HasValue && SelectedLongitude.HasValue;

    // האם מותר לשלוח ניחוש כרגע
    public bool CanSubmitGuess => _currentLocationId > 0 && HasSelectedLocation && !_hasSubmittedGuess && !IsLoading;

    // טקסט להצגת המיקום שנבחר במסך המשחק
    public string SelectedLocationText => HasSelectedLocation
        ? $"מיקום נבחר: {SelectedLatitude:F5}, {SelectedLongitude:F5}"
        : "עדיין לא נבחר מיקום על המפה";

    public bool HasResult
    {
        get => _hasResult;
        private set
        {
            if (_hasResult != value)
            {
                _hasResult = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(MapButtonText));
            }
        }
    }

    public string ResultDistanceText
    {
        get => _resultDistanceText;
        private set
        {
            if (_resultDistanceText != value)
            {
                _resultDistanceText = value;
                OnPropertyChanged();
            }
        }
    }

    public string ResultScoreText
    {
        get => _resultScoreText;
        private set
        {
            if (_resultScoreText != value)
            {
                _resultScoreText = value;
                OnPropertyChanged();
            }
        }
    }

    public string ResultTotalScoreText
    {
        get => _resultTotalScoreText;
        private set
        {
            if (_resultTotalScoreText != value)
            {
                _resultTotalScoreText = value;
                OnPropertyChanged();
            }
        }
    }

    public string ResultInfoStory
    {
        get => _resultInfoStory;
        private set
        {
            if (_resultInfoStory != value)
            {
                _resultInfoStory = value;
                OnPropertyChanged();
            }
        }
    }

    public ICommand LoadRandomImageCommand { get; }
    public ICommand SubmitGuessCommand { get; }

    public PlayViewModel() : this(GetPlaceImageService(), GetGameService(), GetUserSessionService())
    {
    }

    public PlayViewModel(
        IPlaceImageService placeImageService,
        IGameService gameService,
        IUserSessionService sessionService)
    {
        _placeImageService = placeImageService ?? throw new ArgumentNullException(nameof(placeImageService));
        _gameService = gameService ?? throw new ArgumentNullException(nameof(gameService));
        _sessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));

        LoadRandomImageCommand = new AsyncRelayCommand(LoadRandomImageAsync);
        SubmitGuessCommand = new AsyncRelayCommand(SubmitGuessAsync);
    }

    public async Task InitializeAsync()
    {
        if (!string.IsNullOrWhiteSpace(ChallengeImageUrl))
        {
            return;
        }

        await LoadRandomImageAsync();
    }

    // שמירת הקואורדינטות שהגיעו ממסך המפה
    public void SetSelectedLocation(double latitude, double longitude)
    {
        SelectedLatitude = latitude;
        SelectedLongitude = longitude;
        OnPropertyChanged(nameof(HasSelectedLocation));
        OnPropertyChanged(nameof(SelectedLocationText));
        OnPropertyChanged(nameof(CanSubmitGuess));
    }

    // איפוס המיקום שנבחר בעת טעינת תמונה חדשה
    private void ClearSelectedLocation()
    {
        SelectedLatitude = null;
        SelectedLongitude = null;
        OnPropertyChanged(nameof(HasSelectedLocation));
        OnPropertyChanged(nameof(SelectedLocationText));
        OnPropertyChanged(nameof(CanSubmitGuess));
    }

    // איפוס כרטיס התוצאה של הסיבוב הקודם
    private void ClearResult()
    {
        HasResult = false;
        ResultDistanceText = string.Empty;
        ResultScoreText = string.Empty;
        ResultTotalScoreText = string.Empty;
        ResultInfoStory = string.Empty;
        _trueLatitude = null;
        _trueLongitude = null;
        _resultDistanceKm = 0;
    }

    private async Task LoadRandomImageAsync()
    {
        var currentUser = _sessionService.CurrentUser;
        if (currentUser == null)
        {
            ChallengeImageUrl = string.Empty;
            StatusMessage = "יש להתחבר לפני תחילת משחק.";
            return;
        }

        try
        {
            IsLoading = true;
            _currentLocationId = 0;
            _hasSubmittedGuess = false;
            ClearSelectedLocation();
            ClearResult();
            StatusMessage = "טוען תמונה אקראית מהשרת...";

            var image = await _placeImageService.GetRandomImageAsync(currentUser.UserId, _currentLevelId);
            if (image == null)
            {
                ChallengeImageUrl = string.Empty;
                StatusMessage = "לא התקבלה תמונה מהשרת.";
                return;
            }

            _currentLocationId = image.LocationId;
            if (image.LevelId > 0)
            {
                _currentLevelId = image.LevelId;
            }

            ChallengeImageUrl = image.ImageUrl;
            StatusMessage = "בחר מיקום על המפה ושלח ניחוש.";
            OnPropertyChanged(nameof(CanSubmitGuess));
        }
        catch (InvalidOperationException ex)
        {
            // הודעה מסודרת כאשר השחקן סיים את כל המיקומים בשלב
            ChallengeImageUrl = string.Empty;
            StatusMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ChallengeImageUrl = string.Empty;
            StatusMessage = $"שגיאה בטעינת התמונה: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    // שליחת הניחוש של השחקן לשרת והצגת התוצאה
    private async Task SubmitGuessAsync()
    {
        if (!CanSubmitGuess)
        {
            return;
        }

        var currentUser = _sessionService.CurrentUser;
        if (currentUser == null)
        {
            StatusMessage = "יש להתחבר לפני שליחת ניחוש.";
            return;
        }

        try
        {
            IsLoading = true;
            StatusMessage = "שולח ניחוש לשרת...";

            var guessDto = new SubmitGuessDto
            {
                UserId = currentUser.UserId,
                LocationId = _currentLocationId,
                GuessedLat = SelectedLatitude!.Value,
                GuessedLng = SelectedLongitude!.Value,
                GuessedAt = DateTime.UtcNow
            };

            var result = await _gameService.SubmitGuessAsync(guessDto);
            if (result == null)
            {
                StatusMessage = "שגיאה בשליחת הניחוש. נסה שוב.";
                return;
            }

            // הצגת המרחק במטרים אם הוא קטן מקילומטר אחד, אחרת בקילומטרים
            string distanceFormatted = result.DistanceKm < 1.0
                ? $"{result.DistanceKm * 1000:F0} מ׳"
                : $"{result.DistanceKm:F2} ק״מ";

            ResultDistanceText = $"מרחק מהמיקום האמיתי: {distanceFormatted}";
            ResultScoreText = $"ניקוד בסיבוב: {result.ScoreEarned:N0}";
            ResultTotalScoreText = $"ניקוד כולל: {result.TotalScore:N0}";
            ResultInfoStory = string.IsNullOrWhiteSpace(result.InfoStory)
                ? "אין מידע נוסף על המיקום."
                : result.InfoStory;

            _trueLatitude = result.TrueLatitude;
            _trueLongitude = result.TrueLongitude;
            _resultDistanceKm = result.DistanceKm;

            _hasSubmittedGuess = true;
            HasResult = true;
            StatusMessage = "הניחוש נשלח בהצלחה!";
            OnPropertyChanged(nameof(CanSubmitGuess));
        }
        catch (Exception ex)
        {
            StatusMessage = $"שגיאה בשליחת הניחוש: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static IPlaceImageService GetPlaceImageService()
    {
        return IPlatformApplication.Current?.Services.GetService<IPlaceImageService>() ?? new PlaceImageService();
    }

    private static IGameService GetGameService()
    {
        return IPlatformApplication.Current?.Services.GetService<IGameService>() ?? new GameService();
    }

    private static IUserSessionService GetUserSessionService()
    {
        return IPlatformApplication.Current?.Services.GetService<IUserSessionService>() ?? new UserSessionService();
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}