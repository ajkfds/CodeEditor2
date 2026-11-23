using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace CodeEditor2.CodeEditor.Parser
{
    public class DocumentParser : IDisposable
    {
        [SetsRequiredMembers]
        public DocumentParser(Data.TextFile textFile, ParseModeEnum parseMode, System.Threading.CancellationToken? token)
        {
            Document = new CodeDocument(textFile);
            Document.CopyTextOnlyFrom(textFile.CodeDocument);
            ParseMode = parseMode;
            TextFile = textFile;
        }

        public void Dispose()
        {
            //            Document = null;
        }

        public required Data.TextFile TextFile { get; init; }
        public required ParseModeEnum ParseMode { get; init; }
        public required CodeDocument Document
        {
            get;
            set;
        }

        /// <summary>
        /// Why a document is being parsed.
        ///
        /// <para>
        /// Aliased to <see cref="SystemVerilogCore.Parsing.VerilogParseMode"/> so
        /// the parser and this assembly share one definition: the parser no
        /// longer has to reference this type to know the mode.
        /// </para>
        /// </summary>
        /// <summary>
        /// Why a document is being parsed.
        ///
        /// <para>
        /// This is the shared contract enum, not a separate alias: an alias
        /// cannot be accepted where the contract is expected, which forced every
        /// parser call site to name this assembly just to pass a parse mode.
        /// Editor call sites still write <c>DocumentParser.ParseModeEnum.X</c>
        /// because the name is kept as a using-alias.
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
