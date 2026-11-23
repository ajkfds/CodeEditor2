using System;
using System.Collections.Generic;
using System.Text;

namespace CodeEditor2.CodeEditor.CodeComplete
{
    public class CompletionContext
    {

        public string CandidateWord = "";
        public int CandidateStartIndex;

        // Autocomplete candidates for the current word, used to show the
        // autocomplete popup menu.
        //
        // Typed as the UI-free contract. The parser builds these during its
        // partial parse and only needs "label + insert text + kind + colour";
        // the editor turns each entry into a popup row and performs the
        // insertion. Before this the list held the editor's ToolItem, so every
        // parser completion site referenced this assembly.
        public List<SystemVerilogCore.Documents.IVerilogAutocompleteItem> AutoCompleteItems =
            new List<SystemVerilogCore.Documents.IVerilogAutocompleteItem>();

        // Hint popup items for the current candidate word: the input-time hint
        // anchored to the caret (port / parameter labels while typing an
        // argument).
        //
        // Typed as the parser's UI-free contract. The parser writes these
        // during its partial parse and only ever needs "text plus palette
        // indices"; the editor converts each entry into a PopupItem (which is
        // what gives it concrete colours) when it opens the popup. Before this
        // the list held PopupItem directly, so every parser hint call site
        // referenced the editor assembly.
        public List<SystemVerilogCore.Documents.IVerilogPopupItem> CarletPopupItems =
            new List<SystemVerilogCore.Documents.IVerilogPopupItem>();

        // NOTE: `MouseOverPopupItems` used to sit here and was never written or
        // read by anything (the mouse-over hint goes through
        // ITextFile.GetPopupItem instead). It was dead code, so it is gone
        // rather than converted.


    }
}
