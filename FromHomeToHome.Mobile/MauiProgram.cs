using Microsoft.Extensions.Logging;
using FromHomeToHome.Mobile.Services;
using FromHomeToHome.Mobile.ViewModels;

namespace FromHomeToHome.Mobile
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiMaps()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Register Services
            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<IUserSessionService, UserSessionService>();
            builder.Services.AddSingleton<IPlaceImageService, PlaceImageService>();
            builder.Services.AddSingleton<IGameService, GameService>(); // רישום שירות המשחק ב-DI


            // Register ViewModels
            builder.Services.AddSingleton<RegisterViewModel>();
            builder.Services.AddSingleton<LoginViewModel>();
            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddSingleton<PlayViewModel>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

#if ANDROID
            // צביעת סיכת המיקום האמיתי (SavedPin) בירוק במפות אנדרואיד
            Microsoft.Maui.Maps.Handlers.MapPinHandler.Mapper.AppendToMapping("ResultPinColor", (handler, mapPin) =>
            {
                if (mapPin is Microsoft.Maui.Controls.Maps.Pin pin &&
                    pin.Type == Microsoft.Maui.Controls.Maps.PinType.SavedPin)
                {
                    handler.PlatformView.SetIcon(
                        Android.Gms.Maps.Model.BitmapDescriptorFactory.DefaultMarker(
                            Android.Gms.Maps.Model.BitmapDescriptorFactory.HueGreen));
                }
            });
#endif

            return builder.Build();
        }
    }
}
