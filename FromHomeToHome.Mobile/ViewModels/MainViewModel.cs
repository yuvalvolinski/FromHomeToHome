using System.Windows.Input;
using FromHomeToHome.Mobile.Views;

namespace FromHomeToHome.Mobile.ViewModels;

public class MainViewModel
{
    public ICommand GoToRegisterCommand { get; } // קישור הפקודה לפונקציה
    public ICommand GoToLoginCommand { get; } // קישור הפקודה לפונקציה  

    public MainViewModel()
    {
        // קישור הפקודה לפונקציה
        GoToRegisterCommand = new Command(OnGoToRegister);
        GoToLoginCommand = new Command(OnGoToLogin);
    }

    private async void OnGoToRegister()
    {
        // ניווט אסינכרוני דרך לרישום
        await Shell.Current.GoToAsync($"///{nameof(RegisterPage)}");
    }

    private async void OnGoToLogin()
    {
        // ניווט אסינכרוני למסך התחברות
        await Shell.Current.GoToAsync(nameof(LoginPage));
    }
}