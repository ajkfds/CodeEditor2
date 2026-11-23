using Avalonia.Input;
using CodeEditor2.CodeEditor.PopupMenu;
using System;
using System.Threading.Tasks;

namespace CodeEditor2.Snippets
{
    public class InteractiveSnippet : ToolItem, SystemVerilogCore.Documents.IVerilogAutocompleteItem
    {
        public InteractiveSnippet(string text) : base(text)
        {

        }

        // ---- IVerilogAutocompleteItem -------------------------------------
        // A snippet is also offered as an autocomplete candidate (a module name
        // expands to a whole instantiation). Exposing it through the UI-free
        // contract lets a host list and insert it without referencing this
        // assembly; accepting it still runs the interactive ApplyAsync below,
        // which only the editor can do.

        string SystemVerilogCore.Documents.IVerilogAutocompleteItem.Label => Text;

        /// <summary>
        /// Text to insert on accept. The interactive snippet inserts through its
        /// own ApplyAsync (it drives the popup / key handling), so the plain
        /// text is reported here for hosts that only need the label.
        /// </summary>
        string SystemVerilogCore.Documents.IVerilogAutocompleteItem.InsertText => Text;

        byte SystemVerilogCore.Documents.IVerilogAutocompleteItem.ColorIndex => 0;

        string? SystemVerilogCore.Documents.IVerilogAutocompleteItem.IconPath => null;

        SystemVerilogCore.Documents.SystemVerilogAutocompleteItemKind
            SystemVerilogCore.Documents.IVerilogAutocompleteItem.Kind =>
                SystemVerilogCore.Documents.SystemVerilogAutocompleteItemKind.Snippet;

        public override async Task ApplyAsync()
        {
            Data.TextFile? file = await CodeEditor2.Controller.CodeEditor.GetTextFileAsync();
            if (file == null) return;

            document = file.CodeDocument;
            Controller.CodeEditor.StartInteractiveSnippet(this);
            Controller.CodeEditor.PostRefresh();
        }
        CodeEditor.CodeDocument document;

        public virtual void Aborted()
        {
            document = null;
        }
        public virtual void Cancel()
        {
        }
        public virtual void KeyDown(object? sender, KeyEventArgs e, Views.PopupMenuView popupMenuView)
        {

        }
        public virtual void BeforeKeyDown(object? sender, TextInputEventArgs e, Views.PopupMenuView popupMenuView)
        {

        }
        public virtual void AfterAutoCompleteHandled(Views.PopupMenuView popupMenuView)
        {

        }
        public virtual void AfterKeyDown(object? sender, TextInputEventArgs e, Views.PopupMenuView popupMenuView)
        {

        }

        public virtual void Caret_PositionChanged(object? sender, EventArgs e)
        {

        }


    }
}
