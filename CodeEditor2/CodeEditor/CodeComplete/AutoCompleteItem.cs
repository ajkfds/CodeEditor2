using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using CodeEditor2.CodeEditor.PopupMenu;
using System;
using System.Threading.Tasks;

namespace CodeEditor2.CodeEditor.CodeComplete
{
    public class AutocompleteItem : PopupMenu.ToolItem, SystemVerilogCore.Documents.IVerilogAutocompleteItem
    {
        public AutocompleteItem(string text, byte colorIndex, Color color) : base(text)
        {
            this.Text = text;
            this.colorIndex = colorIndex;
            Color = color;
        }
        public AutocompleteItem(string text, byte colorIndex, Color color, string svgPath) : base(text)
        {
            this.Text = text;
            this.colorIndex = colorIndex;
            Color = color;
            this.svgPath = svgPath;
        }

        // ---- IVerilogAutocompleteItem -------------------------------------
        // The SystemVerilog parser produces candidates as this UI-free shape so
        // it does not have to reference this assembly. These members just
        // expose the fields the constructors above already fill.

        string SystemVerilogCore.Documents.IVerilogAutocompleteItem.Label => Text;

        /// <summary>
        /// Text to insert on accept. The base type has no expansion rule (it is
        /// also used for plain tool-menu rows), so it inserts its own text; the
        /// parser's candidate type overrides this when a label expands to more
        /// than itself.
        /// </summary>
        string SystemVerilogCore.Documents.IVerilogAutocompleteItem.InsertText =>
            InsertText;

        /// <summary>
        /// Text to insert on accept, as the parser-facing contract. Defaults to
        /// <see cref="ToolItem.Text"/>; derived candidates that expand (module
        /// instances, block keywords) override it.
        /// </summary>
        public virtual string InsertText => Text;

        byte SystemVerilogCore.Documents.IVerilogAutocompleteItem.ColorIndex => colorIndex;

        string? SystemVerilogCore.Documents.IVerilogAutocompleteItem.IconPath => svgPath;

        /// <summary>
        /// Kind of candidate. This base type has no notion of kinds (it is also
        /// used for plain tool-menu rows), so the default is
        /// <see cref="SystemVerilogAutocompleteItemKind.Unknown"/>; the parser's
        /// own <c>Data.VerilogCommon.AutoCompleteItem</c> overrides it with the
        /// category it was built for.
        /// </summary>
        SystemVerilogCore.Documents.SystemVerilogAutocompleteItemKind
            SystemVerilogCore.Documents.IVerilogAutocompleteItem.Kind => Kind;

        /// <summary>
        /// Kind of candidate, as the parser-facing contract. This base type has
        /// no notion of kinds (it is also used for plain tool-menu rows), so the
        /// default is <see cref="SystemVerilogAutocompleteItemKind.Unknown"/>.
        /// The parser's own candidate type overrides it with the category it was
        /// built for; the interface implementation above forwards to this member
        /// so the override is seen through the contract.
        /// </summary>
        public virtual SystemVerilogCore.Documents.SystemVerilogAutocompleteItemKind Kind =>
            SystemVerilogCore.Documents.SystemVerilogAutocompleteItemKind.Unknown;

        public void Clean()
        {
        }

        private string? svgPath = null;

        /// <summary>
        /// Icon asset path used by <see cref="CreatePopupMenuItem"/>.
        ///
        /// <para>
        /// Exposed so a row built from the UI-free autocomplete contract
        /// (<c>ContractAutocompleteToolItem</c>) can carry the parser's icon
        /// without this base type knowing about the contract.
        /// </para>
        /// </summary>
        protected string? IconPath
        {
            get { return svgPath; }
            set { svgPath = value; }
        }

        // Use this property if you want to show a fancy UIElement in the list.

        public void Complete(TextArea textArea, ISegment completionSegment,
            EventArgs insertionRequestEventArgs)
        {
            if (codeDocument == null)
            {
                textArea.Document.Replace(completionSegment, Text);
            }
            else
            {
                Apply();
            }
        }


        public byte ColorIndex
        {
            get
            {
                return colorIndex;
            }
        }

        private byte colorIndex;
        private Color Color;

        public override Task ApplyAsync()
        {
            if (codeDocument == null) return Task.CompletedTask;
            int prevIndex = codeDocument.CaretIndex;
            if (codeDocument.GetLineStartIndex(codeDocument.GetLineAt(prevIndex)) != prevIndex && prevIndex != 0)
            {
                prevIndex--;
            }
            int headIndex, length;
            codeDocument.GetWord(prevIndex, out headIndex, out length);
            if (codeDocument.GetCharAt(prevIndex) == '.')
            {
                int index = codeDocument.CaretIndex;
                codeDocument.Replace(index, 0, ColorIndex, Text);
                Controller.CodeEditor.SetCaretPosition(index + Text.Length);

                //if(Global.codeView.CodeDocument == codeDocument)
                //{
                //    Controller.CodeEditor.SetSelection(index, index + Text.Length - 1);
                //}
            }
            else
            {
                // delete after last .
                codeDocument.Replace(headIndex, length, ColorIndex, Text);
                Controller.CodeEditor.SetCaretPosition(headIndex + Text.Length);
            }
            Controller.CodeEditor.AutoCompleteHandled();
            return Task.CompletedTask;
        }

        public override PopupMenuItem CreatePopupMenuItem()
        {
            PopupMenuItem popupMenuItem = new PopupMenuItem(Text);
            if (svgPath != null)
            {
                popupMenuItem.Image = AjkAvaloniaLibs.Libs.Icons.GetSvgBitmap(
                    svgPath,
                    Color
                    );
            }

            popupMenuItem.ForeColor = Color;
            popupMenuItem.Selected += new Action(() => { Apply(); });
            return popupMenuItem;
        }

    }
}
