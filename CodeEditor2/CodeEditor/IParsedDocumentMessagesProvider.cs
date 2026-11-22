using System.Collections.Generic;

namespace CodeEditor2.CodeEditor
{
    /// <summary>
    /// Lets a parse result expose its diagnostics without deriving from
    /// <see cref="ParsedDocument"/>.
    ///
    /// <para>
    /// The editor's Messages pane renders rows for whatever messages a document
    /// reports. A plugin's parse result used to be a
    /// <see cref="ParsedDocument"/> subclass, so the pane could read
    /// <c>ParsedDocument.Messages</c> directly. The parser no longer derives
    /// from that type (that inheritance tied it to this assembly), so it
    /// implements this interface instead and the pane asks for the messages
    /// through it.
    /// </para>
    ///
    /// <para>
    /// The messages are returned as <see cref="object"/> on purpose: the
    /// plugin's message type is the plugin's own, and this assembly only needs
    /// to hand it to <c>MessageNodeFactory</c>, which the plugin also supplies.
    /// </para>
    /// </summary>
    public interface IParsedDocumentMessagesProvider
    {
        /// <summary>
        /// Diagnostics produced by the last parse, in the order they were
        /// reported.
        /// </summary>
        IReadOnlyList<object> Messages { get; }
    }
}
