using Avalonia.Controls;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using AvaloniaEdit.Folding;
//using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;

namespace CodeEditor2.CodeEditor
{
    public class CodeDocument : IDisposable, ICodeDocument, SystemVerilogCore.Documents.IVerilogTextDocument
    {
        public CodeDocument()
        {
            textDocument = new TextDocument();
            initialize();
        }

        public static int tagCount = 0;
        public string tag = "";

        protected readonly System.Threading.ReaderWriterLockSlim docLock = new System.Threading.ReaderWriterLockSlim(System.Threading.LockRecursionPolicy.NoRecursion);

        public CodeDocument(Data.TextFile textFile, bool textOnly) : this()
        {
            docLock.EnterWriteLock();
            try
            {
                textFileRef = new WeakReference<Data.TextFile>(textFile);
                textDocument = new TextDocument();
                initialize();
            }
            finally
            {
                docLock.ExitWriteLock();
            }
        }
        public CodeDocument(Data.TextFile textFile)
        {
            docLock.EnterWriteLock();
            try
            {
            }
            finally
            {
                docLock.ExitWriteLock();
            }
            textFileRef = new WeakReference<Data.TextFile>(textFile);
            textDocument = new TextDocument();
            initialize();
        }

        public CodeDocument(Data.TextFile textFile, string text)
        {
            docLock.EnterWriteLock();
            try
            {
            }
            finally
            {
                docLock.ExitWriteLock();
            }
            textFileRef = new WeakReference<Data.TextFile>(textFile);
            textDocument = new TextDocument();
            textDocument.Text = text;
            initialize();
        }


        [MemberNotNull(nameof(Marks))]
        [MemberNotNull(nameof(TextColors))]
        [MemberNotNull(nameof(HighLights))]
        [MemberNotNull(nameof(Foldings))]
        private void initialize()
        {
            Marks = new MarkHandler(this);
            TextColors = new ColorHandler(this);
            HighLights = new HIghLightHandler(this);
            Foldings = new FoldingHandler(this);
            textDocument.SetOwnerThread(System.Threading.Thread.CurrentThread);
            textDocument.TextChanged += TextDocument_TextChanged;
            textDocument.Changed += TextDocument_Changed;
            textDocument.Changing += TextDocument_Changing;

            tag = "document" + tagCount.ToString();
            if (tagCount == int.MaxValue)
            {
                tagCount = 0;
            }
            else
            {
                tagCount++;
            }
        }

        public MarkHandler Marks;
        public ColorHandler TextColors;
        public HIghLightHandler HighLights;
        public FoldingHandler Foldings;

        public string NewLine = "\n";

        public Action<object?, DocumentChangeEventArgs>? Changing = null;

        #region handle AvaloniaEdit.TextDocument

        protected TextDocument textDocument;
        internal TextDocument TextDocument
        {
            get
            {
                return textDocument;
            }
        }

        public System.WeakReference<Data.TextFile>? textFileRef;
        public Data.TextFile? TextFile
        {
            get
            {
                 docLock.EnterReadLock();
                try
                {
                    return _textFile;
                }
                finally
                {
                    docLock.ExitReadLock();
                }
            }
        }
        internal Data.TextFile? _textFile
        {
            get
            {
                Data.TextFile? ret;
                if (textFileRef == null) return null;
                if (!textFileRef.TryGetTarget(out ret)) return null;
                return ret;
            }
        }


        private void TextDocument_Changing(object? sender, DocumentChangeEventArgs e)
        {
            Version++;
            TextColors.OnTextEdit(e);
            HighLights.OnTextEdit(e);
            Marks.OnTextEdit(e);
            Foldings.OnTextEdit(e);
            if (Changing != null) Changing(sender, e);
        }

        private void TextDocument_Changed(object? sender, DocumentChangeEventArgs e)
        {
        }

        private async void TextDocument_TextChanged(object? sender, EventArgs e)
        {
            //try
            //{
            //    if (!IsDirty)
            //    {
            //        //                    Version++;
            //        NavigatePanel.NavigatePanelNode? node = Controller.NavigatePanel.GetSelectedNode();
            //        await Dispatcher.UIThread.InvokeAsync(
            //            () => { node?.UpdateVisual(); }
            //            );
            //    }
            //    else
            //    {
            //        //                    Version++;
            //    }
            //}
            //catch
            //{
            //    if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
            //}
        }

        #endregion



        private volatile bool _disposed = false;
        public void Dispose()
        {
            _disposed = true;
        }

        public bool IsDisposed
        {
            get
            {
                return _disposed;
            }
        }

        public void Clean()
        {
            _cleanVersion = _version;
        }

        public void ClearHistory()
        {
            textDocument.UndoStack.ClearAll();
        }


        public bool IsDirty
        {
            get
            {
                {
                    if (_cleanVersion == _version) return false;
                    return true;
                }
            }
        }

        public Action<int, int, byte, string>? Replaced = null;

        // Changed-region tracking for partial redraw.
        // Set by CopyColorMarkFrom: the smallest text-offset range in which the
        // color / mark information actually changed since the last copy.
        // hasChangedRegionInfo == false -> Unknown (no copy ran, full redraw),
        // start == -2 -> Full (foldings changed / mark count changed),
        // start > 0 && length > 0 -> Partial, otherwise -> None (skip redraw).
        public enum ChangedRegionState
        {
            // No changed-region information recorded since the last clear.
            Unknown = 0,
            // Copy ran and nothing changed: redraw can be skipped entirely.
            None = 1,
            // Copy ran and a localized region changed: partial redraw.
            Partial = 2,
            // Copy ran and a document-wide change occurred: full redraw.
            Full = 3,
        }

        private volatile int changedRegionStart = -1;
        private volatile int changedRegionLength = 0;
        // True once ComputeChangedRegion has run since the last ClearChangedRegion.
        // Distinguishes "no copy happened yet" (fallback to full redraw) from
        // "copy happened and nothing changed" (safe to skip redraw).
        private volatile bool hasChangedRegionInfo = false;

        public ChangedRegionState GetChangedRegion(out int start, out int length)
        {
            start = changedRegionStart;
            length = changedRegionLength;
            if (!hasChangedRegionInfo) return ChangedRegionState.Unknown;
            if (start == -2) return ChangedRegionState.Full;
            if (start > 0 && length > 0) return ChangedRegionState.Partial;
            return ChangedRegionState.None;
        }

        public void ClearChangedRegion()
        {
            changedRegionStart = -1;
            changedRegionLength = 0;
            hasChangedRegionInfo = false;
        }



        private volatile uint _version = 0;
    
        public uint Version
        {
            get { return _version; }
            set { _version = value; }
        }

        private volatile uint _cleanVersion = 0;
        public uint CleanVersion
        {
            get { return _cleanVersion; }
            set { _cleanVersion = value; }
        }



        public string _tag = "";

        private int _length
        {
            get
            {
                return textDocument.TextLength;
            }
        }
        public int Length
        {
            get
            {
                docLock.EnterReadLock();
                try
                {
                    return _length;
                }
                finally
                {
                    docLock.ExitReadLock();
                }
            }
        }


        // block handling /////////////////////////////


        public void AppendBlock(int startIndex, int endIndex)
        {
            docLock.EnterWriteLock();
            try
            {
                Foldings.AppendBlock(startIndex, endIndex);
                contractFoldRegions.Add(
                    new SystemVerilogCore.Documents.VerilogFoldRegion(startIndex, endIndex, null));
            }
            finally
            {
                docLock.ExitWriteLock();
            }
        }

        public void AppendBlock(int startIndex, int endIndex, string name, bool defaultClose)
        {
            docLock.EnterWriteLock();
            try
            {
                Foldings.AppendBlock(startIndex, endIndex, name, defaultClose);
                contractFoldRegions.Add(
                    new SystemVerilogCore.Documents.VerilogFoldRegion(startIndex, endIndex, name));
            }
            finally
            {
                docLock.ExitWriteLock();
            }
        }

        /////////////////////////////////////////

        internal volatile int _selectionStart;
        public int SelectionStart
        {
            get
            {
                return _selectionStart;
            }
        }

        internal volatile int selectionLast;
        public int SelectionLast
        {
            get
            {
                return selectionLast;
            }
        }

        public void SetSelection(int startIndex, int lastIndex)
        {
            docLock.EnterWriteLock();
            try
            {
                if (Global.codeView.CodeDocument != this) return;
                Global.codeView.SetSelection(startIndex, lastIndex);
            }
            finally
            {
                docLock.ExitWriteLock();
            }
        }

        internal volatile int _caretIndex;
        public int CaretIndex
        {
            get
            {
                return _caretIndex;
            }
        }

        private char getCharAt(int index)
        {
            if (textDocument.TextLength <= index)
            {
                return ' ';
            }
            return textDocument.GetCharAt(index);
        }
        /// <summary>
        /// Records a colour span for the SystemVerilog parser.
        ///
        /// <para>
        /// Part of <see cref="SystemVerilogCore.Documents.IVerilogTextDocument"/>:
        /// the parser paints tokens by palette index without knowing about
        /// Avalonia, so this forwards straight to <see cref="TextColors"/>.
        /// </para>
        /// </summary>
        /// <summary>
        /// The colour spans written into this document, as the contract's flat
        /// list, so a host can publish them without walking the editor's line
        /// table.
        ///
        /// <para>
        /// Recorded as the parser paints, keyed by the palette index it wrote.
        /// The editor itself still draws from <see cref="TextColors"/> (which
        /// holds resolved colours); this list exists so a UI-free host can read
        /// the same spans back.
        /// </para>
        /// </summary>
        IReadOnlyList<SystemVerilogCore.Documents.VerilogColorSpan>
            SystemVerilogCore.Documents.IVerilogTextDocument.GetColorSpans() => contractColorSpans;

        /// <summary>
        /// The fold regions recorded on this document, as the contract's flat
        /// list, so a host can answer <c>textDocument/foldingRange</c> without
        /// the AvaloniaEdit folding manager.
        /// </summary>
        IReadOnlyList<SystemVerilogCore.Documents.VerilogFoldRegion>
            SystemVerilogCore.Documents.IVerilogTextDocument.GetFoldRegions() => contractFoldRegions;

        private readonly List<SystemVerilogCore.Documents.VerilogFoldRegion> contractFoldRegions = new();

        private readonly List<SystemVerilogCore.Documents.VerilogColorSpan> contractColorSpans = new();

        void SystemVerilogCore.Documents.IVerilogTextDocument.SetColorAt(int index, byte colorIndex, int length)
        {
            TextColors.SetColorAt(index, colorIndex, length);
            if (length <= 0) return;
            contractColorSpans.Add(
                new SystemVerilogCore.Documents.VerilogColorSpan(index, length, colorIndex));
        }

        /// <summary>
        /// An independent buffer holding a copy of this document's text
        /// (<see cref="SystemVerilogCore.Documents.IVerilogTextDocument"/>).
        ///
        /// <para>
        /// The parser dives into an <c>include</c> through this, so the colour
        /// spans it writes land in the copy instead of the parent buffer. The
        /// editor's own snapshot is reused so the copy behaves exactly like the
        /// document it came from (line table, newline convention).
        /// </para>
        /// </summary>
        SystemVerilogCore.Documents.IVerilogTextDocument
            SystemVerilogCore.Documents.IVerilogTextDocument.CreateSnapshot()
        {
            // NOTE: `Clone()` cannot be reused here. It takes the write lock and
            // then reads `TextFile`, whose getter takes the read lock - and this
            // document's lock policy is NoRecursion, so that throws
            // LockRecursionException.
            //
            // The owning file is also allowed to be absent: an include snapshot is
            // a buffer the parser only tokenises, and it is created from a header
            // instance whose document has no file of its own. The text-only
            // constructor covers that case, exactly as the plugin's own
            // SnapShotFrom did.
            Data.TextFile? owner = TextFile;

            // The text and version are read under the lock; the colour/mark copy
            // happens outside it. `CopyColorMarkFrom` takes this document's read
            // lock, so calling it while the write lock is held would throw
            // LockRecursionException (this document's policy is NoRecursion).
            string text;
            uint version;
            docLock.EnterWriteLock();
            try
            {
                text = createString();
                version = Version;
            }
            finally
            {
                docLock.ExitWriteLock();
            }

            CodeDocument clone = new CodeDocument(owner!, text);
            clone.CopyColorMarkFrom(this);
            clone.Version = version;
            return clone;
        }

        /// <summary>
        /// Records a diagnostic mark for the parser
        /// (<see cref="SystemVerilogCore.Documents.IVerilogTextDocument"/>).
        /// Forwards to <see cref="Marks"/>.
        /// </summary>
        void SystemVerilogCore.Documents.IVerilogTextDocument.SetMarkAt(int index, int length, byte markIndex)
        {
            Marks.SetMarkAt(index, length, markIndex);
        }

        /// <summary>
        /// The file this document belongs to, as the parser sees it
        /// (<see cref="SystemVerilogCore.Documents.IVerilogTextDocument"/>).
        /// </summary>
        SystemVerilogCore.Documents.IVerilogDocumentFile?
            SystemVerilogCore.Documents.IVerilogTextDocument.File =>
                TextFile == null
                    ? null
                    : new TextFileDocumentFile(TextFile);

        /// <summary>
        /// Zero-based line containing <paramref name="index"/>.
        ///
        /// <para>
        /// The parser contract is 0-based (LSP convention), while
        /// <see cref="GetLineAt"/> is 1-based because it returns AvaloniaEdit's
        /// <c>LineNumber</c>. The conversion lives here so every consumer of the
        /// contract gets one consistent convention.
        /// </para>
        /// </summary>
        int SystemVerilogCore.Documents.IVerilogTextDocument.GetLineAt(int index) =>
            GetLineAt(index) - 1;

        /// <summary>
        /// Start offset of the zero-based <paramref name="line"/>.
        /// </summary>
        int SystemVerilogCore.Documents.IVerilogTextDocument.GetLineStartIndex(int line) =>
            GetLineStartIndex(line + 1);

        /// <summary>
        /// Adapts a <see cref="Data.TextFile"/> to the parser-facing
        /// <see cref="SystemVerilogCore.Documents.IVerilogDocumentFile"/> view.
        ///
        /// <para>
        /// A wrapper rather than an interface on the data type itself: both
        /// <c>ITextFile</c> and <c>IVerilogDocumentFile</c> declare
        /// <c>RelativePath</c> / <c>Name</c>, so having one derive from the
        /// other made every access ambiguous (CS0229). Adapting keeps the two
        /// hierarchies independent.
        /// </para>
        /// </summary>
        private sealed class TextFileDocumentFile : SystemVerilogCore.Documents.IVerilogDocumentFile
        {
            private readonly Data.TextFile file;

            public TextFileDocumentFile(Data.TextFile file)
            {
                this.file = file;
            }

            public string Id => file.ID;

            public string RelativePath => file.RelativePath;

            public string Name => file.Name;
        }

        public char GetCharAt(int index)
        {
            docLock.EnterReadLock();
            try
            {
                return getCharAt(index);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }

        public void SetCharAt(int index, char value)
        {
            textDocument.Replace(index, 1, value.ToString());
        }

        public void CopyColorMarkFrom(CodeDocument document)
        {
            docLock.EnterWriteLock();
            // Lock the source document during the copy to prevent race conditions
            // where the source document is modified while we're copying
            document.EnterReadLock();
            try
            {
                // Capture source version to detect if source changes during copy
                ulong sourceVersion = document.Version;
                // Check if source was modified during lock acquisition
                if (document.Version != sourceVersion)
                {
                    // Source was modified, abort this copy
                    return;
                }
                // Safe to copy - source document is stable

                // capture previous state to compute the changed region
                Dictionary<int, TextDecollation.LineInformation> oldLineInformation = TextColors.LineInformation;
                List<CodeDrawStyle.MarkDetail> oldMarks;
                lock (Marks.marks)
                {
                    oldMarks = new List<CodeDrawStyle.MarkDetail>(Marks.marks);
                }
                List<NewFolding> oldFoldings = new List<NewFolding>(Foldings.Foldings);

                TextColors.LineInformation = document.TextColors.LineInformation;
                List<CodeDrawStyle.MarkDetail> newMarks;
                lock (document.Marks.marks)
                {
                    newMarks = new List<CodeDrawStyle.MarkDetail>(document.Marks.marks);
                    Marks.marks = new List<CodeDrawStyle.MarkDetail>(document.Marks.marks);
                }
                // Sort BOTH sides: the copy below takes the source's order, and
                // the foldings are handed to AvaloniaEdit's FoldingManager, which
                // requires them ordered by start offset ("newFoldings must be
                // sorted by start offset"). Sorting only the source left the
                // destination unsorted, and the view then threw when it attached
                // to the document.
                document.Foldings.Foldings.Sort((x, y) => { return x.StartOffset - y.StartOffset; });
                Foldings.Foldings = new List<NewFolding>(document.Foldings.Foldings);
                Foldings.Foldings.Sort((x, y) => { return x.StartOffset - y.StartOffset; });

                ComputeChangedRegion(oldLineInformation, TextColors.LineInformation, oldMarks, newMarks, oldFoldings, Foldings.Foldings);
            }
            finally
            {
                docLock.ExitWriteLock();
                document.ExitReadLock();
            }

            // Headless host (LSP server / unit tests): there is no code view, and
            // no dispatcher loop to run a posted callback, so the folding markers
            // simply have no target to update.
            if (Global.codeView == null) return;

            if (Dispatcher.UIThread.CheckAccess())
            {
                if (Global.codeView.TextFile != null && Global.codeView.TextFile.CodeDocument == this)
                {
                    Global.codeView.UpdateFoldings();
                }
            }
            else
            {
                // Schedule UpdateFoldings on the UI thread so that fold markers stay in
                // sync even when CopyColorMarkFrom is invoked from a background parser thread.
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    if (Global.codeView.TextFile != null && Global.codeView.TextFile.CodeDocument == this)
                    {
                        Global.codeView.UpdateFoldings();
                    }
                });
            }
        }
        // Compute the minimal changed text-offset region between previous and new
        // color / mark / folding data, for partial redraw.
        // Must be called while the write lock (docLock) is held.
        private void ComputeChangedRegion(
            Dictionary<int, TextDecollation.LineInformation> oldLineInformation,
            Dictionary<int, TextDecollation.LineInformation> newLineInformation,
            List<CodeDrawStyle.MarkDetail> oldMarks,
            List<CodeDrawStyle.MarkDetail> newMarks,
            List<NewFolding> oldFoldings,
            List<NewFolding> newFoldings)
        {
            bool marksChanged = false;
            bool foldingsChanged = false;

            // colors: line-wise comparison, compute the minimal changed line range
            // (declared early: the localized mark branch merges the color region).
            int minLine = int.MaxValue;
            int maxLine = int.MinValue;

            // mark changed-region bounds (text offsets). When marks changed but the
            // change is localized, we can still do a partial redraw over that range.
            int markMinOffset = int.MaxValue;
            int markMaxOffset = int.MinValue;

            // marks: line-unit (sorted) elementwise diff. Sorting both lists by
            // offset makes index-wise comparison meaningful even when the counts
            // differ (added / removed marks shift subsequent entries, which then
            // report as differences covering the shifted span -> conservative).
            List<CodeDrawStyle.MarkDetail> sortedOld = new List<CodeDrawStyle.MarkDetail>(oldMarks);
            List<CodeDrawStyle.MarkDetail> sortedNew = new List<CodeDrawStyle.MarkDetail>(newMarks);
            sortedOld.Sort((a, b) => { int c = a.Offset - b.Offset; return (c != 0) ? c : a.LastOffset - b.LastOffset; });
            sortedNew.Sort((a, b) => { int c = a.Offset - b.Offset; return (c != 0) ? c : a.LastOffset - b.LastOffset; });

            int commonCount = Math.Min(sortedOld.Count, sortedNew.Count);
            for (int i = 0; i < commonCount; i++)
            {
                CodeDrawStyle.MarkDetail o = sortedOld[i];
                CodeDrawStyle.MarkDetail n = sortedNew[i];
                if (o.Offset != n.Offset || o.LastOffset != n.LastOffset ||
                    o.Style != n.Style || o.Color != n.Color ||
                    o.Thickness != n.Thickness || o.ZOrder != n.ZOrder)
                {
                    marksChanged = true;
                    // Record the union of the old and new mark extents so the
                    // affected area can be partially redrawn.
                    int min = Math.Min(Math.Min(o.Offset, n.Offset), Math.Min(o.LastOffset, n.LastOffset));
                    int max = Math.Max(Math.Max(o.Offset, n.Offset), Math.Max(o.LastOffset, n.LastOffset));
                    if (min < markMinOffset) markMinOffset = min;
                    if (max > markMaxOffset) markMaxOffset = max;
                }
            }
            // marks present only in one of the lists (added / removed).
            for (int i = commonCount; i < sortedOld.Count; i++)
            {
                marksChanged = true;
                if (sortedOld[i].Offset < markMinOffset) markMinOffset = sortedOld[i].Offset;
                if (sortedOld[i].LastOffset > markMaxOffset) markMaxOffset = sortedOld[i].LastOffset;
            }
            for (int i = commonCount; i < sortedNew.Count; i++)
            {
                marksChanged = true;
                if (sortedNew[i].Offset < markMinOffset) markMinOffset = sortedNew[i].Offset;
                if (sortedNew[i].LastOffset > markMaxOffset) markMaxOffset = sortedNew[i].LastOffset;
            }

            if (oldFoldings.Count != newFoldings.Count)
            {
                foldingsChanged = true;
            }
            else
            {
                for (int i = 0; i < oldFoldings.Count; i++)
                {
                    if (oldFoldings[i].StartOffset != newFoldings[i].StartOffset ||
                        oldFoldings[i].EndOffset != newFoldings[i].EndOffset ||
                        oldFoldings[i].Name != newFoldings[i].Name)
                    {
                        foldingsChanged = true;
                        break;
                    }
                }
            }

            hasChangedRegionInfo = true;

            if (foldingsChanged)
            {
                // Foldings affect the fold margin across the document; keep full redraw.
                changedRegionStart = -2; // full redraw
                return;
            }
            if (marksChanged)
            {
                if (markMinOffset > markMaxOffset)
                {
                    // no usable bounds -> full redraw
                    changedRegionStart = -2;
                    return;
                }
                // Localized mark changes: partial redraw over the mark extent,
                // expanded to whole lines so visual line rebuilding stays simple.
                int markStartLine = textDocument.GetLineByOffset(Math.Max(0, markMinOffset)).LineNumber;
                int markEndLine = textDocument.GetLineByOffset(Math.Min(textDocument.TextLength - 1, markMaxOffset)).LineNumber;
                int markStartOffset = getLineStartIndex(markStartLine);
                DocumentLine markLastLine = textDocument.GetLineByNumber(markEndLine);
                int markEndOffset = markLastLine.EndOffset;

                // Merge with the color changed region (if any) so a single
                // partial redraw covers both.
                if (minLine <= maxLine)
                {
                    int colorStartOffset = getLineStartIndex(minLine);
                    DocumentLine colorLastLine = textDocument.GetLineByNumber(maxLine);
                    int colorEndOffset = colorLastLine.EndOffset;
                    markStartOffset = Math.Min(markStartOffset, colorStartOffset);
                    markEndOffset = Math.Max(markEndOffset, colorEndOffset);
                }
                changedRegionStart = markStartOffset;
                changedRegionLength = markEndOffset - markStartOffset;
                return;
            }

            foreach (var kvp in newLineInformation)
            {
                TextDecollation.LineInformation? oldInfo;
                if (!oldLineInformation.TryGetValue(kvp.Key, out oldInfo) || !LineInformationEquals(oldInfo, kvp.Value))
                {
                    if (kvp.Key < minLine) minLine = kvp.Key;
                    if (kvp.Key > maxLine) maxLine = kvp.Key;
                }
            }
            foreach (var kvp in oldLineInformation)
            {
                if (!newLineInformation.ContainsKey(kvp.Key))
                {
                    if (kvp.Key < minLine) minLine = kvp.Key;
                    if (kvp.Key > maxLine) maxLine = kvp.Key;
                }
            }

            if (minLine > maxLine)
            {
                // nothing changed
                changedRegionStart = -1;
                return;
            }

            int startOffset = getLineStartIndex(minLine);
            DocumentLine lastLine = textDocument.GetLineByNumber(maxLine);
            int endOffset = lastLine.EndOffset;

            changedRegionStart = startOffset;
            changedRegionLength = endOffset - startOffset;
        }

        private static bool LineInformationEquals(TextDecollation.LineInformation a, TextDecollation.LineInformation b)
        {
            if (a.Colors.Count != b.Colors.Count) return false;
            for (int i = 0; i < a.Colors.Count; i++)
            {
                var ca = a.Colors[i];
                var cb = b.Colors[i];
                if (ca.Offset != cb.Offset || ca.Length != cb.Length || !ca.DrawColor.Equals(cb.DrawColor)) return false;
            }
            return true;
        }

        protected void EnterReadLock()
        {
            docLock.EnterReadLock();
        }
        protected void ExitReadLock()
        {
            docLock.ExitReadLock();
        }

        public void CopyTextOnlyFrom(CodeDocument document)
        {
            docLock.EnterWriteLock();
            document.EnterReadLock();
            try
            {
                if (document == null) return;
                textDocument.Text = document.createString();
                Version = document.Version;
            }
            finally
            {
                docLock.ExitWriteLock();
                document.ExitReadLock();
            }
        }

        public CodeDocument Clone()
        {
            docLock.EnterWriteLock();
            try
            {
                if (this.TextFile == null) throw new Exception("TextFile is null");
                var clone = new CodeDocument(this.TextFile, this.createString());
                clone.CopyColorMarkFrom(this);
                clone._caretIndex = this._caretIndex;
                clone._selectionStart = this._selectionStart;
                clone.selectionLast = this.selectionLast;
                clone.CleanVersion = this.CleanVersion;
                clone.Version = this.Version;
                return clone;
            }
            finally
            {
                docLock.ExitWriteLock();
            }
        }

        public void ClearColorMark()
        {
            docLock.EnterWriteLock();
            try
            {
                TextColors.LineInformation.Clear();
                lock (Marks.marks)
                {
                    Marks.marks.Clear();
                }
            }
            finally
            {
                docLock.ExitWriteLock();
            }
        }


        public void Replace(int index, int replaceLength, byte colorIndex, string text)
        {
            if (docLock.IsWriteLockHeld)
            {
                replace(index, replaceLength, colorIndex, text);
            }

            docLock.EnterWriteLock();
            try
            {
                replace(index, replaceLength,colorIndex, text);
            }
            finally
            {
                docLock.ExitWriteLock();
            }
        }
        private void replace(int index, int replaceLength, byte colorIndex, string text)
        {
            if (textDocument == null) return;
            textDocument.Replace(index, replaceLength, text);
            TextColors.SetColorAt(index, colorIndex, text.Length);
        }

        public int GetLineAt(int index)
        {
            if (docLock.IsReadLockHeld || docLock.IsWriteLockHeld)
            {
                return getLineAt(index);
            }

            docLock.EnterReadLock();
            try
            {
                return getLineAt(index);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }

        private int getLineAt(int index)
        {
            if (textDocument == null) return 0;
            if (index > textDocument.TextLength) return 0;
            return textDocument.GetLineByOffset(index).LineNumber;
        }

        /// <summary>
        /// Length of the zero-based <paramref name="line"/>, excluding the line
        /// terminator. Part of the UI-free document contract
        /// (<c>SystemVerilogCore.Documents.IVerilogTextDocument</c>).
        /// </summary>
        int SystemVerilogCore.Documents.IVerilogTextDocument.GetLineLength(int line) =>
            GetLineLength(line + 1);

        public int GetLineStartIndex(int line)
        {
            if (docLock.IsReadLockHeld || docLock.IsWriteLockHeld)
            {
                return getLineStartIndex(line);
            }

            docLock.EnterReadLock();
            try
            {
                return getLineStartIndex(line);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }

        internal int getLineStartIndex(int line)
        {
            try
            {
                if (textDocument == null) return 0;
                TextLocation location = new TextLocation(line, 0);
                return textDocument.GetOffset(location);
            }
            catch
            {
                return 0;
            }
        }

        public int GetLineLength(int line)
        {
            if (docLock.IsReadLockHeld || docLock.IsWriteLockHeld)
            {
                return getLineLength(line);
            }

            docLock.EnterReadLock();
            try
            {
                return getLineLength(line);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }
        internal int getLineLength(int line)
        {
            try
            {
                if (textDocument == null) return 0;
                return textDocument.GetLineByNumber(line).Length;
            }
            catch
            {
                return 0;
            }
        }

        public int Lines
        {
            get
            {
                if (docLock.IsReadLockHeld || docLock.IsWriteLockHeld)
                {
                    return lines;
                }

                docLock.EnterReadLock();
                try
                {
                    return lines;
                }
                finally
                {
                    docLock.ExitReadLock();
                }
            }
        }
        private int lines
        {
            get
            {
                if (textDocument == null) return 0;
                return textDocument.LineCount;
            }
        }

        public int FindIndexOf(string targetString, int startIndex)
        {
            if (docLock.IsReadLockHeld || docLock.IsWriteLockHeld)
            {
                return findIndexOf(targetString, startIndex);
            }

            docLock.EnterReadLock();
            try
            {
                return findIndexOf(targetString, startIndex);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }
        private int findIndexOf(string targetString, int startIndex)
        {
            if (textDocument == null) return -1;
            if (targetString.Length == 0) return -1;
            for (int i = startIndex; i < _length - targetString.Length; i++)
            {
                if (targetString[0] != textDocument.GetCharAt(i)) continue;
                bool match = true;
                for (int j = 1; j < targetString.Length; j++)
                {
                    if (targetString[j] != textDocument.GetCharAt(i + j))
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return i;
            }
            return -1;
        }

        public int FindPreviousIndexOf(string targetString, int startIndex)
        {
            if (docLock.IsReadLockHeld)
            {
                return findPreviousIndexOf(targetString, startIndex);
            }

            docLock.EnterReadLock();
            try
            {
                return findPreviousIndexOf(targetString, startIndex);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }
        private int findPreviousIndexOf(string targetString, int startIndex)
        {
            if (targetString.Length == 0) return -1;
            if (startIndex > _length - targetString.Length) startIndex = _length - targetString.Length;

            for (int i = startIndex; i >= 0; i--)
            {
                if (targetString[0] != textDocument.GetCharAt(i)) continue;
                bool match = true;
                for (int j = 1; j < targetString.Length; j++)
                {
                    if (targetString[j] != textDocument.GetCharAt(i + j))
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return i;
            }
            return -1;
        }

        public string CreateString()
        {
            if (docLock.IsReadLockHeld)
            {
                return createString();
            }

            docLock.EnterReadLock();
            try
            {
                return createString();
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }
        private string createString()
        {
            try
            {
                return textDocument.GetText(0, textDocument.TextLength);
            }
            catch
            {
                return "";
            }
        }

        public string CreateString(int index, int length)
        {
            if (docLock.IsReadLockHeld)
            {
                return createString(index, length);
            }

            docLock.EnterReadLock();
            try
            {
                return createString(index, length);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }
        private string createString(int index, int length)
        {
            if (System.Diagnostics.Debugger.IsAttached && length < 0) System.Diagnostics.Debugger.Break();
            //if (System.Diagnostics.Debugger.IsAttached && index + length > Length) System.Diagnostics.Debugger.Break();
            try
            {
                return textDocument.GetText(index, length);
            }
            catch
            {
                return "";
            }
        }

        public string CreateLineString(int line)
        {
            docLock.EnterReadLock();
            try
            {
                return createLineString(line);
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }
        private string createLineString(int line)
        {
            try
            {
                return textDocument.GetText(getLineStartIndex(line), getLineLength(line));
            }
            catch
            {
                return "";
            }
        }

        public virtual void GetWord(int index, out int headIndex, out int length)
        {
            docLock.EnterReadLock();
            try
            {
                headIndex = index;
                length = 0;
                char ch = getCharAt(index);
                if (ch == ' ' || ch == '\r' || ch == '\n' || ch == '\t') return;

                while (headIndex > 0)
                {
                    ch = getCharAt(headIndex);
                    if (ch == ' ' || ch == '\r' || ch == '\n' || ch == '\t')
                    {
                        break;
                    }
                    headIndex--;
                }
                headIndex++;

                while (headIndex + length < _length)
                {
                    ch = getCharAt(headIndex + length);
                    if (ch == ' ' || ch == '\r' || ch == '\n' || ch == '\t')
                    {
                        break;
                    }
                    length++;
                }
            }
            finally
            {
                docLock.ExitReadLock();
            }
        }


    }
}
