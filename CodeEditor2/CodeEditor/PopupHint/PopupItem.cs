using AjkAvaloniaLibs.Controls;
using Avalonia.Media;
using System;

namespace CodeEditor2.CodeEditor.PopupHint
{
    public class PopupItem : ColorLabel
    {
        public PopupItem() { }

        public PopupItem(string text, Color color)
        {
            AppendText(text, color);
        }

        public PopupItem(AjkAvaloniaLibs.Controls.ColorLabel colorLabel)
        {
            AppendLabel(colorLabel);
        }

        /// <summary>
        /// Builds the hint from the parser's UI-free label.
        ///
        /// <para>
        /// The parser produces <see cref="SystemVerilogCore.Documents.VerilogLabel"/>
        /// (coloured text runs keyed by palette index) so it does not reference
        /// this assembly. This constructor maps those runs back onto the
        /// ColorLabel spans, which is where the concrete colours come from.
        /// </para>
        /// </summary>
        public PopupItem(
            SystemVerilogCore.Documents.VerilogLabel label,
            Func<SystemVerilogCore.Documents.VerilogColorType, Color> resolveColor)
        {
            if (label == null) return;
            foreach (SystemVerilogCore.Documents.VerilogLabelRun run in label.Runs)
            {
                if (run.ColorType is SystemVerilogCore.Documents.VerilogColorType colorType)
                {
                    AppendText(run.Text, resolveColor(colorType));
                }
                else
                {
                    AppendText(run.Text);
                }
            }
        }
    }

}
