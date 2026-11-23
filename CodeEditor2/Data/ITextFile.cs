using CodeEditor2.CodeEditor;
using CodeEditor2.CodeEditor.CodeComplete;
using CodeEditor2.CodeEditor.Parser;
using CodeEditor2.CodeEditor.PopupHint;
using CodeEditor2.CodeEditor.PopupMenu;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CodeEditor2.Data
{
    public interface ITextFile
    {
        // item
        Data.Item? Parent { get; set; }

        string ID { get; }
        string RelativePath { get; }

        string Name { get; }
        Project Project { get; }

        Item.ItemList Items { get; }

        Item? GetItem(string relativePath);

        TextFile ToTextFile();

        List<Item> FindItems(Func<Item, bool> match, Func<Item, bool> stop);

        //FileStatus? CashedStatus { get; set; }

        void PostStatusCheck();
        void Dispose();

        Task UpdateAsync();
        Task ParseHierarchyAsync(Action<ITextFile> action);

        void PostParse();
//        void PostUIUpdate();

        // NOTE: NavigatePanelNode used to be part of this interface, which made
        // every file implementation depend on Avalonia. The item-to-node
        // mapping now lives in the UI layer
        // (CodeEditor2.NavigatePanel.NavigateNodeFactory), so the language
        // server can implement ITextFile-free file models.
        DocumentParser? CreateDocumentParser(DocumentParser.ParseModeEnum parseMode, System.Threading.CancellationToken? token);


        // textFile
        CodeDocument? CodeDocument { get; }
        Task<CodeEditor.CodeDocument?> GetCodeDocumentAsync();
        bool IsCodeDocumentCashed { get; }

        /// <summary>
        /// The parse result of this file.
        ///
        /// <para>
        /// Typed as <see cref="IParsedDocument"/> rather than the concrete
        /// <see cref="CodeEditor.ParsedDocument"/> so a plugin's parse result
        /// does not have to derive from it (that inheritance tied the parser to
        /// this assembly).
        /// </para>
        /// </summary>
        SystemVerilogCore.Parsing.IParsedDocument? ParsedDocument { get; set; }
        Task AcceptParsedDocumentAsync(CodeEditor.Parser.DocumentParser parser);

        bool ReparseRequested { get; }
        // projectItem

        bool Dirty { get; }

        Task SaveAsync();

        //        void AfterKeyPressed(System.Windows.Forms.KeyPressEventArgs e);
        //        void AfterKeyDown(System.Windows.Forms.KeyEventArgs e);
        //        void BeforeKeyPressed(System.Windows.Forms.KeyPressEventArgs e);
        //        void BeforeKeyDown(System.Windows.Forms.KeyEventArgs e);

        // Returns the PopupItem used for mouse-over hint popup. This is invoked
        // frequently from the UI thread (pointer-move event), so plugins should
        // implement a lightweight lookup here (avoid running heavy parsing).
        PopupItem? GetPopupItem(ulong Version, int index);

        /// <summary>
        /// Autocomplete candidates for the caret position, or null.
        ///
        /// <para>
        /// Typed as the UI-free completion contract: a plugin's completion
        /// context is a plain data object now, so a plugin no longer has to
        /// derive from this assembly's completion type to be consumed here. The
        /// editor's <c>CodeComplete.CompletionContext</c> derives from the same
        /// contract, so existing editor code is unaffected.
        /// </para>
        /// </summary>
        SystemVerilogCore.Documents.VerilogCompletionContext? GetAutoCompleteItems(int index);
        List<ToolItem>? GetToolItems(int index);


        CodeDrawStyle DrawStyle { get; }
    }
}
