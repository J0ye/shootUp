using UnityEngine;

/// <summary>
/// Puts the screen into this scene's orientation: rotates the device on mobile,
/// resizes the window on desktop.
/// </summary>
public class ScreenOrientationSetup : MonoBehaviour
{
    public bool landscape;
    [Tooltip("Desktop window size for the long side; the short side follows 16:9.")]
    public int windowLongSide = 960;

    void Awake()
    {
        if (Application.isMobilePlatform)
        {
            Screen.orientation = landscape ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait;
        }
        else if (!Application.isEditor && Screen.fullScreenMode == FullScreenMode.Windowed)
        {
            int shortSide = Mathf.RoundToInt(windowLongSide * 9f / 16f);
            if (landscape) Screen.SetResolution(windowLongSide, shortSide, FullScreenMode.Windowed);
            else Screen.SetResolution(shortSide, windowLongSide, FullScreenMode.Windowed);
        }
    }
}
