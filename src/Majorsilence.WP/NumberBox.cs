using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>A number with up and down buttons that Tab stops at.</summary>
internal sealed class NumberBox : NumericUpDown
{
    // The framework's NumericUpDown is a container that neither says it can be selected nor asks for Tab.
    public NumberBox()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
    }
}
