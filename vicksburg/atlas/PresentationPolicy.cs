using System;

internal static class PresentationPolicy
{
    // Screen coordinates are the inverse of camera roll. +90 degrees at the
    // camera therefore displays a clockwise quarter turn of the battlefield.
    internal static float CameraRoll(bool clockwise) => clockwise ? 90f : 0f;
    internal static (double x, double y) ToScreen(double x, double y, bool clockwise) =>
        clockwise ? (y, -x) : (x, y);

    internal static float PrintedScale(float native) =>
        float.IsNaN(native) || float.IsInfinity(native) || native == 0f ? 1.45f : Math.Abs(native) * 1.45f;

    internal static bool RestoreInfo(bool nativeVisible,bool fogHidden,bool alive) =>
        nativeVisible && !fogHidden && alive;

}
