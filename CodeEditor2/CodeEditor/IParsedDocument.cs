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

        /// <summary>
        /// Documents held during the parse. The editor inspects this to know
        /// which buffers a parse locked.
        /// </summary>
        System.Collections.Generic.List<CodeDocument> LockedDocument { get; }
    }
}
