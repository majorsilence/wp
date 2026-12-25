using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;

namespace Majorsilence.WP.Tests;

internal static class Pointer
{
    /// <summary>The colour at a place in a screenshot, which is measured in device pixels.</summary>
    public static Color Pixel(this Majorsilence.Forms.Drawing.Bitmap shot, Form form, int x, int y)
        => shot.GetPixel((int)(x * form.Scaling), (int)(y * form.Scaling));

    /// <summary>Clicks a place in a control, at whatever scale the window is drawn.</summary>
    public static void Click(Form form, Control control, Point place, MouseButtons button = MouseButtons.Left)
    {
        // The screen is measured in device pixels, the clicks of the headless window in logical ones.
        var at = control.PointToScreen(place);
        HeadlessRenderer.Click(form, (int)Math.Round((at.X - form.Left) / form.Scaling), (int)Math.Round((at.Y - form.Top) / form.Scaling), button);
    }
}
