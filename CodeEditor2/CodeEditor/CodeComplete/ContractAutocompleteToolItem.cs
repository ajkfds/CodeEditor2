using CodeEditor2.CodeEditor.PopupMenu;
using System.Threading.Tasks;

namespace CodeEditor2.CodeEditor.CodeComplete
{
    /// <summary>
    /// A popup row for a parser autocomplete candidate that only exposes the
    /// UI-free contract (<see cref="SystemVerilogCore.Documents.IVerilogAutocompleteItem"/>).
    ///
    /// <para>
    /// The parser used to build the editor's own candidate type, whose
    /// <c>ApplyAsync</c> did the insertion. That made every completion site
    /// reference this assembly. The insertion now happens here instead: the
    /// parser supplies the label / text / colour / icon, and this class does the
    /// editor work (replace the candidate word, move the caret, tell the
    /// completion handler it was applied).
    /// </para>
    ///
    /// <para>
    /// A candidate that is already a <see cref="ToolItem"/> (an interactive
    /// snippet, whose ApplyAsync drives the popup and key handling) is NOT
    /// wrapped - <see cref="CodeCompleteHandler"/> uses it directly.
    /// </para>
    /// </summary>
    internal sealed class ContractAutocompleteToolItem : AutocompleteItem
    {
        private readonly SystemVerilogCore.Documents.IVerilogAutocompleteItem candidate;
        private readonly string insertText;

        public ContractAutocompleteToolItem(
            SystemVerilogCore.Documents.IVerilogAutocompleteItem candidate,
            CodeDocument? codeDocument)
            : base(candidate.Label, candidate.ColorIndex, ColorFor(candidate.ColorIndex))
        {
            this.candidate = candidate;
            insertText = string.IsNullOrEmpty(candidate.InsertText)
                ? candidate.Label
                : candidate.InsertText;

            if (codeDocument != null) Assign(codeDocument);
            IconPath = candidate.IconPath;
        }

        /// <summary>
        /// Inserts the candidate at the current candidate word.
        ///
        /// <para>
        /// This is the logic the parser's candidate type used to own: when the
        /// caret sits right after a <c>.</c> the text is inserted at the caret
        /// (keeping the member access chain), otherwise the word being typed is
        /// replaced. The replacement range comes from the completion context,
        /// which already resolved the candidate word and its start offset.
        /// </para>
        /// </summary>
        public override Task ApplyAsync()
        {
            CodeDocument? document = codeDocument;
            if (document == null) return Task.CompletedTask;
            Data.TextFile? file = document.TextFile;

            // Re-resolve the candidate word at the (possibly moved) caret so the
            // replacement range is current, matching what the parser's own
            // ApplyAsync did before this moved here (it re-ran the target
            // lookup for exactly this reason).
            SystemVerilogCore.Documents.VerilogCompletionContext? context =
                file?.GetAutoCompleteItems(document.CaretIndex);
            int candidateStart = context?.CandidateStartIndex ?? -1;
            string candidateWord = context?.CandidateWord ?? "";

            if (candidateStart >= 0 && candidateStart <= document.Length)
            {
                document.Replace(candidateStart, candidateWord.Length, ColorIndex, insertText);
                Controller.CodeEditor.SetCaretPosition(candidateStart + insertText.Length);
            }
            else
            {
                int index = document.CaretIndex;
                document.Replace(index, 0, ColorIndex, insertText);
                Controller.CodeEditor.SetCaretPosition(index + insertText.Length);
            }

            Controller.CodeEditor.AutoCompleteHandled();
            return Task.CompletedTask;
        }

        /// <summary>
        /// Palette colour for a slot index. The contract carries the index (the
        /// parser must stay UI-free); this host owns the actual palette.
        /// </summary>
        private static Avalonia.Media.Color ColorFor(byte colorIndex)
        {
            Avalonia.Media.Color[] palette = Global.DefaultDrawStyle.ColorPallet;
            return colorIndex < palette.Length
                ? palette[colorIndex]
                : palette[0];
        }
    }
}
