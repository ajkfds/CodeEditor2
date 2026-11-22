using CodeEditor2.CodeEditor;
using CodeEditor2.CodeEditor.Parser;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;

namespace CodeEditor2.Parser
{
    public class YamlParser : DocumentParser
    {
        [SetsRequiredMembers]
        public YamlParser(Data.YamlFile file, DocumentParser.ParseModeEnum parseMode, System.Threading.CancellationToken? token) : base(file, parseMode, token)
        {
            this.Document = new CodeEditor2.CodeEditor.CodeDocument(file); // use verilog codeDocument
            CodeDocument? document = file.CodeDocument;
            this.Document.CopyTextOnlyFrom(document);
            this.ParseMode = parseMode;
            this.TextFile = file as CodeEditor2.Data.TextFile;

            ParsedDocument = new YamlParsedDocument(file, file.RelativePath, file.CodeDocument.Version, parseMode);
        }
        public static class Style
        {
            public enum Color : byte
            {
                Normal = 0,
                Header = 5,
                Register = 3,
                Net = 9,
                Paramater = 7,
                Keyword = 4,
                Identifier = 6,
                Number = 8
            }
        }

        public static Action<YamlParser>? ParseCustomYaml;
        public override async Task ParseAsync()
        {

            //for (int line = 1; line < Document.Lines; line++)
            //{
            //    string lineText = Document.CreateString(Document.GetLineStartIndex(line), Document.GetLineLength(line));
            //    if (lineText.StartsWith("#"))
            //    {
            //        ColorLine(Style.Color.Header, line);
            //    }
            //}
            if (ParseCustomYaml != null) ParseCustomYaml.Invoke(this);
        }

        public void ColorLine(Style.Color color, int line)
        {
            int start = Document.GetLineStartIndex(line);
            int end = start + Document.GetLineLength(line);
            for (int i = start; i < end; i++)
            {
                Document.TextColors.SetColorAt(i, (byte)color);
            }
        }
        public void Color(Style.Color color, int start, int length)
        {
            for (int i = start; i < start+length; i++)
            {
                Document.TextColors.SetColorAt(i, (byte)color);
            }
        }

        public void AddError(int index, int length, string message)
        {
            int lineNo = Document.GetLineAt(index);
            if (ParsedDocument == null) return;
            // add mark
            Document.Marks.SetMarkAt(index, length, 0);


            // The parser contract has no Messages/Project: this file's own parse
            // result is always the editor's ParsedDocument, so narrow it here.
            if (ParsedDocument is not CodeEditor2.CodeEditor.ParsedDocument ownDocument) return;
            ownDocument.Messages.Add(new CodeEditor2.CodeEditor.ParsedDocument.Message() { Index = index, Project = ownDocument.Project, Text = message, Length = length });

        }


    }
}
