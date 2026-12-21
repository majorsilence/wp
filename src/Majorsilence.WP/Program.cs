using Majorsilence.Forms;

namespace Majorsilence.WP;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var form = new MainForm();
        form.Shown += (_, _) => form.OfferRecovery();
        Application.Run(form);
    }
}
