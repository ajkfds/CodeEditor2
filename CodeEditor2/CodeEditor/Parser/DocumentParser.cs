using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace CodeEditor2.CodeEditor.Parser
{
    public class DocumentParser : IDisposable, SystemVerilogCore.Parsing.IVerilogDocumentParser
    {
        [SetsRequiredMembers]
        public DocumentParser(Data.TextFile textFile, ParseModeEnum parseMode, System.Threading.CancellationToken? token)
        {
            Document = new CodeDocument(textFile);

            // The source buffer can be absent in a host that drives the parse
            // itself: an instance wrapper (VerilogModuleInstance) delegates its
            // CodeDocument to the source file, which the language server fills
            // lazily. Copying from null used to throw a NullReferenceException and
            // took the whole instance parse down; an empty document is enough to
            // start from, because the parser fills it with the text it is given.
            if (textFile.CodeDocument != null)
            {
                Document.CopyTextOnlyFrom(textFile.CodeDocument);
            }
            ParseMode = parseMode;
            TextFile = textFile;
        }

        public void Dispose()
        {
            //            Document = null;
        }

        public required Data.TextFile TextFile { get; init; }
        /// <summary>
        /// Why this document is being parsed.
        ///
        /// <para>
        /// Typed as the shared contract enum (not the editor's alias of it) so
        /// the parser can be driven through
        /// <see cref="SystemVerilogCore.Parsing.IVerilogDocumentParser"/> without
        /// naming this assembly.
        /// </para>
        /// </summary>
        public required ParseModeEnum ParseMode { get; init; }

        /// <summary>
        /// The parse mode as the shared contract enum.
        ///
        /// <para>
        /// Explicit implementation: the editor's call sites keep using
        /// <see cref="ParseModeEnum"/>, while the parser drives this type
        /// through <see cref="SystemVerilogCore.Parsing.IVerilogDocumentParser"/>
        /// without naming this assembly.
        /// </para>
        /// </summary>
        SystemVerilogCore.Parsing.VerilogParseMode SystemVerilogCore.Parsing.IVerilogDocumentParser.ParseMode
            => ToVerilogParseMode(ParseMode);
        public required CodeDocument Document
        {
            get;
            set;
        }

        /// <summary>
        /// Why a document is being parsed (editor-side spelling).
        ///
        /// <para>
        /// This mirrors <see cref="SystemVerilogCore.Parsing.VerilogParseMode"/>
        /// value for value. It is kept as a nested enum only so the existing
        /// editor call sites (<c>DocumentParser.ParseModeEnum.X</c>) compile
        /// unchanged; the parser never names it - it goes through
        /// <see cref="SystemVerilogCore.Parsing.IVerilogDocumentParser"/>, whose
        /// <c>ParseMode</c> is the shared enum.
        /// </para>
        /// </summary>
        public enum ParseModeEnum
        {
            LoadParse = SystemVerilogCore.Parsing.VerilogParseMode.LoadParse,
            BackgroundParse = SystemVerilogCore.Parsing.VerilogParseMode.BackgroundParse,
            EditParse = SystemVerilogCore.Parsing.VerilogParseMode.EditParse,
            SingleHierParse = SystemVerilogCore.Parsing.VerilogParseMode.SingleHierParse,
        }

        /// <summary>Maps the editor's alias onto the shared enum.</summary>
        public static SystemVerilogCore.Parsing.VerilogParseMode ToVerilogParseMode(ParseModeEnum mode) =>
            (SystemVerilogCore.Parsing.VerilogParseMode)(int)mode;

        public virtual async Task ParseAsync()
        {
            await ParseAsync(null);
        }
        public virtual async Task ParseAsync(CancellationToken? cancellationToken)
        {
        }

        /// <summary>
        /// The parse result produced by this parser.
        ///
        /// <para>
        /// Typed as the interface so a plugin's parse result does not have to
        /// derive from <see cref="ParsedDocument"/>; callers that know the
        /// concrete type downcast as before.
        /// </para>
        /// </summary>
        public virtual SystemVerilogCore.Parsing.IParsedDocument? ParsedDocument { get; protected set; } = null;
    }
}
