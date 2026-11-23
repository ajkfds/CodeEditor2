using System;

namespace CodeEditor2.CodeEditor.CodeComplete
{
    /// <summary>
    /// The editor's completion state for one request.
    ///
    /// <para>
    /// This used to declare <c>CandidateWord</c> / <c>CandidateStartIndex</c> /
    /// <c>AutoCompleteItems</c> / <c>CarletPopupItems</c> itself, and the parser
    /// inherited from it - so the parser referenced this assembly just to hold
    /// two values and two lists. The shape now lives in the UI-free contract
    /// (<see cref="SystemVerilogCore.Documents.VerilogCompletionContext"/>) and
    /// this type is the editor's alias for it, which keeps every editor call
    /// site (<c>CodeCompleteHandler</c>, <c>ITextFile.GetAutoCompleteItems</c>,
    /// the plugin's <c>Verilog.CompletionContext</c>) compiling unchanged.
    /// </para>
    ///
    /// <para>
    /// All four members are UI-free types (two plain values and two lists of the
    /// completion / hint contracts), so there is nothing editor-specific left
    /// here to add.
    /// </para>
    /// </summary>
    public class CompletionContext : SystemVerilogCore.Documents.VerilogCompletionContext
    {
    }
}
