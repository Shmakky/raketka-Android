using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;

namespace Raketka;

[Activity(
    Label = "Raketka",
    MainLauncher = true,
    AlwaysRetainTaskState = true,
    LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout)]
public class Activity1 : AndroidGameActivity
{
    private Game1? game;

    protected override void OnCreate(Bundle? bundle)
    {
        base.OnCreate(bundle);
        game = new Game1();
        SetContentView((View)game.Services.GetService(typeof(View))!);
        game.Run();
    }
}
