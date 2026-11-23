using System;

namespace CodeEditor2.CodeEditor
{
    /// <summary>
    /// The minimum a parse result must expose so a <c>TextFile</c> can hold it.
    ///
    /// <para>
    /// <see cref="ParsedDocument"/> used to be the only allowed type, which
    /// forced every plugin's parse result to derive from it - and that
    /// inheritance is what tied the SystemVerilog parser to this assembly.
    /// Plugins now implement this interface instead, so their parse result can
    /// be a plain class.
    /// </para>
    /// </summary>
    public interface IParsedDocument : IDisposable
    {
        /// <summary>Cache key of this parse result.</summary>
        string Key { get; }

        /// <summary>Document version this result was produced from.</summary>
        ulong Version { get; }

        // NOTE: `List<CodeDocument> LockedDocument` used to be required here.
        //
        // It was written by the parser (VerilogParser.ParseAsync and
        // WordScanner.returnHierarchy appended the buffer being scanned) but
        // nothing ever read it - not the editor, not the language server. Its
        // only effect was to force every parse result to reference the editor's
        // concrete CodeDocument type, which is exactly the coupling this
        // contract exists to remove. It was deleted rather than abstracted.
    }
}
