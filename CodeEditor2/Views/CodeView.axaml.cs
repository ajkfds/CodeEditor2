using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Folding;
using CodeEditor2.CodeEditor;
using CodeEditor2.CodeEditor.CodeComplete;
using CodeEditor2.CodeEditor.Parser;
using CodeEditor2.CodeEditor.PopupHint;
using CodeEditor2.CodeEditor.PopupMenu;
using CodeEditor2.CodeEditor.TextDecollation;
using CodeEditor2.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YamlDotNet.Core;

namespace CodeEditor2.Views
{
    public partial class CodeView : UserControl
    {
        internal readonly TextEditor _textEditor = null!;

        //        private readonly TextMate.Installation? _textMateInstallation;
        //        internal AutoCompleteWindow? _completionWindow;
        //        private OverloadInsightWindow? _insightWindow;
        //        private TextMateSharp.Grammars.RegistryOptions? _registryOptions;

        //        private int _currentTheme = (int)ThemeName.DarkPlus;

        public CodeView()
        {
            InitializeComponent();
            if (Design.IsDesignMode) return;

            Global.codeView = this;
            _textEditor = Editor;


            //            if (Design.IsDesignMode) return;


            codeViewPopup = new PopupHandler(this);
            codeViewHintPopup = new HintPopupHandler(this);
            codeViewParser = new CodeViewParser(this);
            codeViewPopupMenu = new PopupMenuHandler(this);
            codeViewAutoComplete = new CodeCompleteHandler(this);


            // initialize
            _textEditor.HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Visible;
            _textEditor.Background = Brushes.Transparent;
            _textEditor.ShowLineNumbers = true;
            _textEditor.Background = new SolidColorBrush(Color.FromRgb(10, 10, 10));
            _textEditor.Options.ShowSpaces = true;
            _textEditor.Options.EnableImeSupport = true;
            _textEditor.Options.ShowEndOfLine = true;
            _textEditor.TextArea.Background = this.Background;

            if (Global.ReducedRendering)
            {
                Avalonia.Media.RenderOptions.SetTextRenderingMode(_textEditor, TextRenderingMode.Alias);
                var customFont = new FontFamily(Global.ReducedRenderingCodeFontFamily);
                _textEditor.FontFamily = customFont;
            }
            AttachedToVisualTree += (s, e) =>
            {
                if (Global.ReducedRendering)
                {

                    double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
                    _textEditor.FontSize = Math.Truncate((float)Global.ReducedRenderingFontSize / scale);
                }
            };


            _textEditor.Options.ShowBoxForControlCharacters = true;
            _textEditor.Options.ColumnRulerPositions = new List<int>() { 80, 100 };

            // default context menu
            _textEditor.ContextMenu = new ContextMenu
            {
                ItemsSource = new List<MenuItem>
                {
                    new MenuItem { Header = "Copy", InputGesture = new KeyGesture(Key.C, KeyModifiers.Control) },
                    new MenuItem { Header = "Paste", InputGesture = new KeyGesture(Key.V, KeyModifiers.Control) },
                    new MenuItem { Header = "Cut", InputGesture = new KeyGesture(Key.X, KeyModifiers.Control) }
                }
            };
            _textEditor.ContextRequested += TextEditor_ContextRequested;

            _textEditor.Options.ShowTabs = true;
            _textEditor.Options.IndentationSize = 1;

            // event setup
            _textEditor.TextArea.TextEntered += textEditor_TextArea_TextEntered;
            _textEditor.TextArea.TextEntering += textEditor_TextArea_TextEntering;
            _textEditor.TextArea.KeyUp += TextArea_KeyUp;
            _textEditor.TextArea.DocumentChanged += TextArea_DocumentChanged;
            _textEditor.TextArea.PointerMoved += TextArea_PointerMoved;
            _textEditor.Options.HighlightCurrentLine = true;
            _textEditor.TextArea.Caret.PositionChanged += Caret_PositionChanged;
            _textEditor.TextArea.SelectionChanged += TextArea_SelectionChanged;
            _textEditor.TextArea.RightClickMovesCaret = true;
            _textEditor.TextArea.TextView.PointerPressed += TextView_PointerPressed;

            // KeyDown Event tunneled to avoid cursor and tab event elemination
            //_textEditor.TextArea.KeyDown += TextArea_KeyDown;
            this.AddHandler(InputElement.KeyDownEvent, TextArea_KeyDown, RoutingStrategies.Tunnel);

            _highlightRenderer = new HighlightRenderer(new SolidColorBrush(Color.FromArgb(255, 100, 100, 100)));
            _textEditor.TextArea.TextView.BackgroundRenderers.Add(_highlightRenderer);

            _markerRenderer = new MarkerRenderer();
            _textEditor.TextArea.TextView.BackgroundRenderers.Add(_markerRenderer);



            PopupMenu.Selected += PopupMenu_Selected;

            // textmate
            //            _textEditor.TextArea.TextView.ElementGenerators.Add(_generator);
            //_registryOptions = new TextMateSharp.Grammars.RegistryOptions(
            //    (ThemeName)_currentTheme);

            //            _textMateInstallation = _textEditor.InstallTextMate(_registryOptions);

            //            Language csharpLanguage = _registryOptions.GetLanguageByExtension(".cs");

            //            _syntaxModeCombo = this.FindControl<ComboBox>("syntaxModeCombo");
            //            _syntaxModeCombo.ItemsSource = _registryOptions.GetAvailableLanguages();
            //            _syntaxModeCombo.SelectedItem = csharpLanguage;
            //            _syntaxModeCombo.SelectionChanged += SyntaxModeCombo_SelectionChanged;

            //            string scopeName = _registryOptions.GetScopeByLanguageId(csharpLanguage.Id);
            //            _textMateInstallation.SetGrammar(_registryOptions.GetScopeByLanguageId(csharpLanguage.Id));

            // initial document
            _textEditor.Document = new TextDocument(
                "// Press Ctrl + Space to force open auto-complete" + Environment.NewLine +
                "// Press Shit + Space to open quick tool menu" + Environment.NewLine);

            _textEditor.TextArea.TextView.LineTransformers.Add(new CodeDocumentColorTransformer());
            _foldingManager = FoldingManager.Install(_textEditor.TextArea);

            // Wheel Scroll Implementation
            this.AddHandler(PointerWheelChangedEvent, (o, i) =>
            {
                if (i.KeyModifiers != KeyModifiers.Control) return;
                if (i.Delta.Y > 0)
                {
                    _textEditor.FontSize = (int)_textEditor.FontSize + 1;
                }
                else
                {
                    _textEditor.FontSize = _textEditor.FontSize > 1 ? (int)_textEditor.FontSize - 1 : 1;
                }

                PopupTextBlock.FontSize = _textEditor.FontSize;
                PopupMenu.FontSize = _textEditor.FontSize;
                hintPopupTextBlock.FontSize = _textEditor.FontSize;


            }, RoutingStrategies.Bubble, true);

            //timer.Interval = new TimeSpan(0, 0, 0, 0, 10);
            //timer.Tick += Timer_Tick;
            //timer.Start();


            contextMenu.Padding = new Avalonia.Thickness(10, 0, 10, 0);
            Editor.ContextMenu = contextMenu;

            // Create the dedicated hint popup (input-time hint popup).
            // The TextEditor does not accept child elements in XAML, so the
            // popup is created here and anchored to the editor control.
            hintPopupTextBlock = new TextBlock
            {
                FontSize = 10,
                FontWeight = FontWeight.Normal,
                FontFamily = new FontFamily("Cascadia Mono,Consolas,Menlo,Monospace"),
                TextWrapping = TextWrapping.NoWrap
            };
            Border hintPopupBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xFA, 0x20, 0x20, 0x20)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x40, 0x40, 0x40)),
                BorderThickness = new Avalonia.Thickness(1),
                Padding = new Avalonia.Thickness(2),
                Child = hintPopupTextBlock
            };
            hintPopup = new Popup
            {
                PlacementTarget = _textEditor,
                Placement = PlacementMode.AnchorAndGravity,
PlacementAnchor = Avalonia.Controls.Primitives.PopupPositioning.PopupAnchor.TopLeft,
PlacementGravity = Avalonia.Controls.Primitives.PopupPositioning.PopupGravity.BottomRight,
                IsLightDismissEnabled = true,
                Child = hintPopupBorder
            };

        }

        internal ContextMenu contextMenu = new ContextMenu();
        //        internal DispatcherTimer timer = new DispatcherTimer();
        internal HighlightRenderer _highlightRenderer = null!;
        internal MarkerRenderer _markerRenderer = null!;
        internal FoldingManager _foldingManager = null!;
       internal PopupHandler codeViewPopup = null!;
       internal HintPopupHandler codeViewHintPopup = null!;
       internal CodeViewParser codeViewParser = null!;
       internal PopupMenuHandler codeViewPopupMenu = null!;
       internal CodeCompleteHandler codeViewAutoComplete = null!;

       // Popup control dedicated to the input-time hint popup
       // (HintPopupHandler). Created in the constructor because the
       // TextEditor control does not accept child elements in XAML.
       internal Popup hintPopup = null!;
       internal TextBlock hintPopupTextBlock = null!;

       // Popup for the input-time hint popup (caret-anchored).
       internal Popup HintPopup => hintPopup;

       // TextBlock rendered inside the hint popup.
       internal TextBlock HintPopupTextBlock => hintPopupTextBlock;

       // -----------------------------------------------------------
       // Sub information pane (right side of the editor)
       // The pane is shown only while the current TextFile provides
       // sub pane content (see Data.TextFile.GetSubPaneContent).
       // Plugins (e.g. live markdown preview) set content for their
       // own file types; unused files keep the pane hidden.

       // Saved width of the sub pane column so it can be restored when the
        // pane becomes visible again. Default = 1* (about half of the code
        // view, matching the star-sized editor column).
        private GridLength subPaneWidth = new GridLength(1, GridUnitType.Star);
        private bool subPaneVisible = false;

        /// <summary>
        /// Sets the content of the sub information pane and shows it.
        /// Pass null to hide the pane.
        /// </summary>
        public void SetSubPaneContent(Control? content)
       {
           if (content == null)
           {
               HideSubPane();
               return;
           }
           if (SubPaneHost.Content != content)
           {
               SubPaneHost.Content = content;
           }
           if (!subPaneVisible)
            {
                RootGrid.ColumnDefinitions[2].Width = subPaneWidth;
                subPaneVisible = true;
            }
            SubPaneHost.IsVisible = true;
           SubPaneSplitter.IsVisible = true;
       }

       /// <summary>
       /// Hides the sub information pane (content is kept for reuse).
       /// </summary>
       public void HideSubPane()
       {
           if (subPaneVisible)
            {
                // Remember the current (possibly user-resized) width.
                subPaneWidth = RootGrid.ColumnDefinitions[2].Width;
                subPaneVisible = false;
            }
            RootGrid.ColumnDefinitions[2].Width = new GridLength(0);
            SubPaneHost.IsVisible = false;
            SubPaneSplitter.IsVisible = false;
       }

       /// <summary>
       /// Updates the sub pane according to the current TextFile.
       /// Files that do not provide sub pane content hide the pane.
       /// </summary>
       public void UpdateSubPane()
       {
           Control? content = null;
           try
           {
               content = TextFile?.GetSubPaneContent();
           }
           catch (Exception)
           {
               content = null;
           }
           if (content == null)
           {
               HideSubPane();
           }
           else
           {
               SetSubPaneContent(content);
           }
       }

        // properties

        private Data.TextFile? textFile;
        public Data.TextFile? TextFile
        {
            get
            {
                return textFile;
            }
            set
            {
                textFile = value;
                if (CodeDocument == null)
                {

                }
                else
                {
                    _textEditor.Document = CodeDocument.TextDocument;
                }
            }
        }

        public CodeEditor.CodeDocument? CodeDocument
        {
            get
            {
                if (TextFile == null) return null;
                return TextFile.CodeDocument;
            }
        }


        // Event Handler
        private void TextArea_KeyUp(object? sender, KeyEventArgs e)
        {
        }

        private void TextArea_PointerMoved(object? sender, PointerEventArgs e)
        {
            if (skipEvents) return;
            codeViewPopup.TextArea_PointerMoved(sender, e);
        }

        private bool clicked = false;
        private void TextView_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            clicked = true;
        }

        private async Task addPositionHistory()
        {
            int? index = _textEditor.TextArea.Caret.Offset;
            if (index == null) return;
            ITextFile? textFile = await Controller.CodeEditor.GetTextFileAsync();
            if (textFile == null) return;
            Controller.AddSelectHistory(new TextReference(textFile, (int)index, 0));
        }

        /// <summary>
        /// Called from textEditor
        /// </summary>
        int prevCaretLine = 0;
        ulong prevVersion = 0;
        private async void Caret_PositionChanged(object? sender, EventArgs e)
        {
            try
            {
                await Caret_PositionChangedAsync(sender, e);
            }
            catch (Exception ex)
            {
                CodeEditor2.Controller.AppendLog(ex.Message, Avalonia.Media.Colors.Red);
            }
        }

        private async Task Caret_PositionChangedAsync(object? sender, EventArgs e)
        {
            if (skipEvents || CodeDocument == null)
            {
                clicked = false;
                return;
            }

            if (clicked && CodeDocument._caretIndex != _textEditor.TextArea.Caret.Offset)
            {
                await addPositionHistory();
            }
            clicked = false;

            // update caret position in CodeDocument
            // ( all code CodeDocument must have it's unique caret position
            //   to recover its caret position when th document selected after deselect )
            CodeDocument._caretIndex = _textEditor.TextArea.Caret.Offset;

            // entry code parse if caret line changed
            int caretLine = _textEditor.TextArea.Caret.Line;
            ulong version = CodeDocument.Version;
            if (prevVersion != version && caretLine != prevCaretLine)
            {
                prevVersion = version;
                if (!Global.StopParse) codeViewParser.EntryParse();
            }


            // store caretLine
            prevCaretLine = caretLine;

            codeViewPopupMenu.Caret_PositionChanged(sender, e);
            codeViewAutoComplete.OnCaretPositionChanged();
        }


        private void TextArea_SelectionChanged(object? sender, EventArgs e)
        {
            if (skipEvents) return;
            if (CodeDocument == null) return;
            if (_textEditor.TextArea.Selection.Segments.Count() < 1) return;

            // mirror selection properties to CodeDocument
            SelectionSegment segment;
            segment = _textEditor.TextArea.Selection.Segments.First();

            CodeDocument._selectionStart = segment.StartOffset;
            int offset;
            offset = segment.EndOffset;
            if (offset != 0) offset--;
            CodeDocument.selectionLast = offset;
        }

        public void SetCaretPosition(int index)
        {
            if (CodeDocument == null) return;
            if (_textEditor.CaretOffset == index && CodeDocument._caretIndex == index) return;
            if (_textEditor.CaretOffset > _textEditor.Document.TextLength) return;
            _textEditor.CaretOffset = index;
            CodeDocument._caretIndex = index;
        }

        public int? GetCaretPosition()
        {
            if (CodeDocument == null) return null;
            return CodeDocument._caretIndex;
        }
        public void SetSelection(int selectionStart, int selectionLast)
        {
            if (skipEvents) return;
            if (CodeDocument != CodeDocument) return;

            _textEditor.TextArea.Selection = Selection.Create(_textEditor.TextArea, selectionStart, selectionLast);
            //            _textEditor.TextArea.Selection = Selection.Create(_textEditor.TextArea, selectionStart, selectionLast + 1);
        }

        private void TextArea_DocumentChanged(object? sender, DocumentChangedEventArgs e)
        {
            if (skipEvents) return;
        }

        //private void Timer_Tick(object? sender, EventArgs e)
        //{
        //    // Get background parser Result
        //    codeViewParser.Timer_Tick(sender, e);
        //    if (Global.Abort) timer.Stop();
        //}


        public void Redraw()
        {
            // Partial redraw: if the document recorded the minimal changed region
            // (colors and/or localized mark changes), rebuild only the visual
            // lines overlapping that region. If the copy ran and nothing changed,
            // skip the rebuild entirely.
            CodeDocument? codeDocument = CodeDocument;
            if (codeDocument != null)
            {
                CodeDocument.ChangedRegionState state = codeDocument.GetChangedRegion(out int start, out int length);
                codeDocument.ClearChangedRegion();
                switch (state)
                {
                    case CodeDocument.ChangedRegionState.None:
                        // CopyColorMarkFrom ran and verified that colors, marks and
                        // foldings are all unchanged: nothing to repaint.
                        return;

                    case CodeDocument.ChangedRegionState.Partial:
                        _textEditor.TextArea.TextView.Redraw(start, length);
                        return;
                }
                // Unknown or Full -> full redraw.
                // (Unknown means Redraw() was invoked without a preceding copy,
                // e.g. renderer data was replaced directly.)
            }
            _textEditor.TextArea.TextView.Redraw();
        }

        public void UpdateMarks()
        {
            // copy mark fro CodeDocument to Renderer
            _markerRenderer.ClearMark();

            if (CodeDocument == null) return;
            _markerRenderer.SetMarks(CodeDocument.Marks.marks);
        }

        public void UpdateFoldings()
        {
            if (CodeDocument == null) return;
            // AvaloniaEdit requires the foldings ordered by start offset
            // ("newFoldings must be sorted by start offset"). The parser records
            // them in the order it walks the source, which is not necessarily
            // sorted once a second pass (or an instance parse) has appended to the
            // list, so order a copy here instead of trusting the caller.
            List<NewFolding> foldings = new List<NewFolding>(CodeDocument.Foldings.Foldings);
            foldings.Sort((x, y) => x.StartOffset.CompareTo(y.StartOffset));
            _foldingManager.UpdateFoldings(foldings, -1);
        }

        private bool skipEvents = false;

        public async Task SetTextFileAsync(Data.TextFile? textFile, bool parseEntry)
        {
            if (Dispatcher.UIThread.CheckAccess() == false)
            {
                await Dispatcher.UIThread.InvokeAsync(
                    async () => { await SetTextFileAsync(textFile, parseEntry); }
                    );
                return;
            }


            skipEvents = true;
            { // remove current CodeDocument event and folding
                // store current scroll position
                if (TextFile != null)
                {
                    // Save current editor CodeDocument content to TextFile.CodeDocument before switching
                    //if (editorCodeDocument != null && TextFile.CodeDocument != null)
                    //{
                    //    TextFile.CodeDocument.CopyTextOnlyFrom(editorCodeDocument);
                    //}
                    TextFile.StoredVerticalScrollPosition = _textEditor.VerticalOffset;
                }

                if (codeViewPopupMenu.Snippet != null) codeViewPopupMenu.AbortInteractiveSnippet();
                if (codeViewPopupMenu.IsOpened) codeViewPopupMenu.HidePopupMenu();

                if (CodeDocument != null) CodeDocument.Changing = null;
                FoldingManager.Uninstall(_foldingManager);
            }

            if (textFile == null || textFile.CodeDocument == null)
            {
                TextFile = null;
                //                editorCodeDocument = null;
                skipEvents = false;
                return;
            }

            { // set new CodeDocument and event
                TextFile = textFile;
                if (CodeDocument != null) prevVersion = CodeDocument.Version;

                // Clone the TextFile's CodeDocument for editor use
                //                editorCodeDocument = textFile.CodeDocument.Clone();
                //                _textEditor.Document = editorCodeDocument.TextDocument;

                // Restore caret and vertical scroll positions.
                //
                // The TextFile setter above reassigns _textEditor.Document to
                // the new CodeDocument's TextDocument, which resets both the
                // caret offset and the vertical scroll offset to 0. We must
                // restore them from the per-file saved values:
                //   - caret  : CodeDocument.CaretIndex (kept in sync by the
                //     Caret_PositionChanged handler so every CodeDocument
                //     remembers its own caret position)
                //   - scroll : TextFile.StoredVerticalScrollPosition (saved at
                //     the top of this method when the previous file is
                //     detached)
                //
                // NOTE: the caret restore line had been commented out since the
                // old editorCodeDocument field was removed (commit 11b37db);
                // the CodeDocument that is now used directly carries the same
                // CaretIndex value.
                if (TextFile.CodeDocument != null)
                {
                    _textEditor.CaretOffset = TextFile.CodeDocument.CaretIndex;
                }
                _textEditor.ScrollToVerticalOffset(TextFile.StoredVerticalScrollPosition);

                if (parseEntry && !Global.StopParse) codeViewParser.EntryParse();
                attachToCodeDocument();
                updateEditorContextMenu();
            }

            Controller.AddSelectHistory(new TextReference(textFile, _textEditor.CaretOffset, 0));
            Controller.Tabs.SelectTab(Global.mainView.EditorTabItem);
            //            Controller.CodeEditor.Refresh();

            // update ParseDocument Result to current Text
            if (textFile.ParsedDocument == null)
            {
                textFile.ReparseRequested = true;
            }
            //else
            //{
            //    await textFile.AcceptParsedDocumentAsync(textFile.ParsedDocument);
            //}
            skipEvents = false;
            UpdateSubPane();
            Controller.CodeEditor.PostRefresh();
        }
        private void TextEditor_ContextRequested(object? sender, ContextRequestedEventArgs e)
        {
            updateEditorContextMenu();
        }

        private void updateEditorContextMenu()
        {
            contextMenu.Items.Clear();
            if (TextFile != null) TextFile.CustomizeEditorContextMenu(contextMenu);

            MenuItem editor_Copy = Global.CreateMenuItem("Copy", "Copy");
            editor_Copy.InputGesture = new KeyGesture(Key.C, KeyModifiers.Control);
            editor_Copy.Click += (s, e) =>
            {
                Editor.Copy();
            };
            contextMenu.Items.Add(editor_Copy);

            MenuItem editor_Paste = Global.CreateMenuItem("Paste", "Paste");
            editor_Paste.InputGesture = new KeyGesture(Key.V, KeyModifiers.Control);
            editor_Paste.Click += (s, e) =>
            {
                Editor.Paste();
            };
            contextMenu.Items.Add(editor_Paste);

            MenuItem editor_Cut = Global.CreateMenuItem("Cut", "Cut");
            editor_Cut.InputGesture = new KeyGesture(Key.X, KeyModifiers.Control);
            editor_Cut.Click += (s, e) =>
            {
                Editor.Cut();
            };
            contextMenu.Items.Add(editor_Cut);

            if (TextFile != null) TextFile.ModifyEditorContextMenu(contextMenu);
        }

        private void attachToCodeDocument()
        {
            _markerRenderer.ClearMark();

            if (CodeDocument == null) return;
            _markerRenderer.SetMarks(CodeDocument.Marks.marks);

            if (CodeDocument != null) CodeDocument.Changing += CodeDocument_Changing;
            _foldingManager = FoldingManager.Install(_textEditor.TextArea);
            // Re-apply existing Foldings onto the newly installed folding manager so
            // that fold markers are visible immediately after a file switch.
            UpdateFoldings();
        }

        public void ScrollToCaret()
        {
            if (CodeDocument == null) return;
            _textEditor.ScrollToLine(CodeDocument.GetLineAt(_textEditor.CaretOffset));
        }



        // -----------------------------------------------------------
        // Entry Edit Parse
        public void RequestReparse()
        {
            codeViewParser.EntryParse();
        }

        // -----------------------------------------------------------

        private void CodeDocument_Changing(object? sender, DocumentChangeEventArgs e)
        {
            // fix mark position on text edit
            _markerRenderer.OnTextEdit(e);
        }

        private void TextArea_KeyDown(object? sender, KeyEventArgs e)
        {
            // TextArea.Keydown will not assert @ cursor key
            if (e.KeyModifiers == KeyModifiers.Control)
            {
                if (e.Key == Key.S)
                {
                    Dispatcher.UIThread.Post(
                        async () => { await Controller.CodeEditor.SaveAsync(); }
                        );

                    e.Handled = true;
                    return;
                }

            }
            else if (e.Key == Key.Space && e.KeyModifiers == KeyModifiers.Shift)
            {
                e.Handled = true;
                codeViewPopupMenu.ShowToolSelectionPopupMenu();
            }
            codeViewPopupMenu.TextArea_KeyDown(sender, e);
            codeViewAutoComplete.KeyDown(sender, e);
        }

        // tool selection form /////////////////////////////////////////////////////////////////////////

        public void OpenCustomSelection(List<ToolItem> candidates)
        {
            codeViewPopupMenu.OpenCustomSelection(candidates);
        }

        public void HidePopupMenu()
        {
            codeViewPopupMenu.HidePopupMenu();
        }

        public void PopupMenu_Selected(PopupMenuItem? popUpMenuItem)
        {
            if (popUpMenuItem == null) return;
            codeViewPopupMenu.PopupMenu_Selected(popUpMenuItem);
        }

        public void StartInteractiveSnippet(Snippets.InteractiveSnippet interactiveSnippet)
        {
            codeViewPopupMenu.StartInteractiveSnippet(interactiveSnippet);
        }

        public void AbortInteractiveSnippet()
        {
            codeViewPopupMenu.AbortInteractiveSnippet();
        }



        private void textEditor_TextArea_TextEntering(object? sender, TextInputEventArgs e)
        {
            if (skipEvents) return;
            codeViewPopupMenu.TextEntering(sender, e);

            TextFile?.TextEntering(e);
        }


        private void textEditor_TextArea_TextEntered(object? sender, TextInputEventArgs e)
        {
            if (skipEvents) return;
            codeViewPopupMenu.TextEntered(sender, e);
            codeViewAutoComplete.TextEntered(sender, e);
            TextFile?.TextEntered(e);
        }

        public void ForceOpenAutoComplete(List<AutocompleteItem> autocompleteItems)
        {
            if (skipEvents) return;
            codeViewAutoComplete.ForceOpenAutoComplete(autocompleteItems);
        }


    }
}
