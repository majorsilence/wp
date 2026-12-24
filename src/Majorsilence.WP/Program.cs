using Majorsilence.Forms;

namespace Majorsilence.WP;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var form = new MainForm();
        form.Shown += (_, _) =>
        {
            // With files to open there is no start page, but unsaved documents are still offered.
            if (args.Length == 0) form.Welcome();
            else
            {
                form.OfferRecovery();
                foreach (var path in args) form.OpenPath(Path.GetFullPath(path));
            }
        };
        Application.Run(form);
    }
}
