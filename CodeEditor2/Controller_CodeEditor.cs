using System;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using CodeEditor2.CodeEditor.PopupMenu;
using CodeEditor2.Views;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CodeEditor2
{
    public static partial class Controller
    {
        public static class CodeEditor
        {
            public static async Task SetTextFileAsync(Data.TextFile? textFile)
            {
                await SetTextFileAsync(textFile, true);
            }
            public static async Task SetTextFileAsync(Data.TextFile? textFile, bool parseEntry)
            {
                if (!Dispatcher.UIThread.CheckAccess())
                {
                    await Dispatcher.UIThread.InvokeAsync(async () =>
                    {
                        await SetTextFileAsync(textFile, parseEntry);
                    });
                    return;
                }

                if (textFile == null)
                {
                    await Global.codeView.SetTextFileAsync(null, false);
                }
                else
                {
                    await Global.codeView.SetTextFileAsync(textFile, parseEntry);
                }
            }

            /// <summary>
            /// Copies text to the clipboard through the editor view, which owns
            /// the TopLevel. A plugin cannot reach the main window directly, so
            /// it goes through this helper (used by the navigate-node menu's
            /// "Copy Path" / "Copy Instance Path" rows).
            /// </summary>
            public static async Task SetClipboardTextAsync(string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                if (!Dispatcher.UIThread.CheckAccess())
                {
                    await Dispatcher.UIThread.InvokeAsync(async () => await SetClipboardTextAsync(text));
                    return;
                }

                var topLevel = TopLevel.GetTopLevel(Global.mainWindow);
                if (topLevel?.Clipboard is { } clipboard)
                {
                    await clipboard.SetTextAsync(text);
                }
            }

            public static ContextMenu ContextMenu
            {
                get
                {
                    if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                    return Global.codeView.contextMenu;
                }
            }
            // Open the input-time hint popup (caret-anchored Popup control).
            // Note: this is independent from the ToolTip-based mouse-over popup
            // handled by PopupHandler, so both popups can be shown at the same
            // time.
            public static void OpenPopup(List<SystemVerilogCore.Documents.IVerilogPopupItem> popupItems)
            {
                // The parser writes UI-free label items (text + palette indices);
                // turning them into PopupItems is this host's job because only
                // the editor knows the concrete palette.
                List<CodeEditor2.CodeEditor.PopupHint.PopupItem> items = new();
                foreach (SystemVerilogCore.Documents.IVerilogPopupItem item in popupItems)
                {
                    items.Add(ToPopupItem(item));
                }
                Global.codeView.codeViewHintPopup.OpenPopup(items);
            }

            /// <summary>
            /// Turns a parser hint item into an editor <c>PopupItem</c>.
            ///
            /// <para>
            /// The parser only knows palette indices (it must stay UI-free), so
            /// the concrete colours are resolved here. A label item
            /// (<see cref="SystemVerilogCore.Documents.VerilogLabel"/>) is mapped
            /// run by run through the draw style; any other implementation is
            /// shown with its plain text, so a host-side item can never make the
            /// hint disappear.
            /// </para>
            /// </summary>
            private static CodeEditor2.CodeEditor.PopupHint.PopupItem ToPopupItem(
                SystemVerilogCore.Documents.IVerilogPopupItem item)
            {
                Avalonia.Media.Color[] palette = Global.DefaultDrawStyle.ColorPallet;
                if (item is SystemVerilogCore.Documents.VerilogLabel label)
                {
                    return new CodeEditor2.CodeEditor.PopupHint.PopupItem(
                        label,
                        // The contract's palette index is the same slot number
                        // the editor's palette uses (VerilogColorType was
                        // defined from it), so it indexes ColorPallet directly.
                        colorType => palette[(byte)colorType]);
                }
                return new CodeEditor2.CodeEditor.PopupHint.PopupItem(
                    item.CreateString(), palette[0]);
            }

            public static void ClosePopup()
            {
                Global.codeView.codeViewHintPopup.ClosePopup();
            }
            public static void SetCaretPosition(int index)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                Global.codeView.SetCaretPosition(index);
            }

            public static int? GetCaretPosition()
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                return Global.codeView.GetCaretPosition();
            }

            public static void SetSelection(int startIndex, int lastIndex)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                Global.codeView.SetSelection(startIndex, lastIndex);
            }

            public static void GetSelection(out int startIndex, out int lastIndex)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                CodeEditor2.CodeEditor.CodeDocument? codeDocument = Global.codeView.CodeDocument;
                if (codeDocument == null)
                {
                    startIndex = -1;
                    lastIndex = -1;
                    return;
                }
                startIndex = codeDocument._selectionStart;
                lastIndex = codeDocument.selectionLast;
            }
            public static async Task SaveAsync()
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                if (Global.codeView.CodeDocument == null) return;

                // Save the file currently being edited.
                //
                // CodeDocument.TextFile is a weak reference to the TextFile that
                // *created* the CodeDocument. Instance files (e.g. a Verilog module
                // instance shown in the NavigatePanel) share the source file's
                // CodeDocument, so that reference points at the source file, not at
                // the instance the user is editing. Saving through the source file
                // then refreshes only the source file's own navigate node, which
                // left the instance node's dirty badge (shine) stale until the node
                // was re-selected.
                //
                // Prefer codeView.TextFile (the item actually being edited, instance
                // or not) and fall back to the CodeDocument owner.
                Data.TextFile? textFile = Global.codeView.TextFile;
                if (textFile == null) textFile = Global.codeView.CodeDocument.TextFile;
                if (textFile == null) return;
                await textFile.SaveAsync();
            }

            public static bool IsPopupMenuOpened
            {
                get
                {
                    if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                    return Global.codeView.codeViewPopupMenu.IsOpened;
                }
            }

            public static void ForceOpenCustomSelection(List<ToolItem> candidates)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                Global.codeView.OpenCustomSelection(candidates);
            }
            public static async Task ForceOpenCustomSelectionAsync(List<ToolItem> candidates)
            {
                await Dispatcher.UIThread.InvokeAsync(
                    () =>
                    {
                        ForceOpenCustomSelection(candidates);
                    }
                );

            }
            public static PopupMenuView? OpenAutoComplete(List<ToolItem> candidates)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                return Global.codeView.codeViewPopupMenu.OpenAutoComplete(candidates);
            }

            public static void UpdateAutoComplete(List<ToolItem> candidates)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                Global.codeView.codeViewPopupMenu.UpdateAutoComplete(candidates);
            }

            public static void RequestReparsePost()
            {
                if (!Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        RequestReparsePost();
                    });
                    return;
                }
                Global.codeView.RequestReparse();
            }

            public static async Task<Data.TextFile?> GetTextFileAsync()
            {
                // Headless host (LSP server / unit tests): there is no code view
                // and no dispatcher loop running, so InvokeAsync would never
                // complete and the caller would hang forever. Report "no file
                // open" instead.
                if (Global.codeView == null) return null;

                if (!Dispatcher.UIThread.CheckAccess())
                {
                    await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        return Global.codeView.TextFile;
                    });
                }
                return Global.codeView.TextFile;
            }

            internal static void StartInteractiveSnippet(Snippets.InteractiveSnippet interactiveSnippet)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                Global.codeView.StartInteractiveSnippet(interactiveSnippet);
            }

            public static void AbortInteractiveSnippet()
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                Global.codeView.AbortInteractiveSnippet();
            }
            public static async Task AbortInteractiveSnippetAsync()
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    AbortInteractiveSnippet();
                });
            }

            public static void AppendHighlight(int highlightStart, int highlightLast)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                if (Global.codeView.CodeDocument == null) return;
                Global.codeView.CodeDocument.HighLights.AppendHighlight(highlightStart, highlightLast);
            }

            public static void GetHighlightPosition(int highlightIndex, out int highlightStart, out int highlightLast)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                if (Global.codeView.CodeDocument == null)
                {
                    highlightStart = -1;
                    highlightLast = -1;
                    return;
                }
                Global.codeView.CodeDocument.HighLights.GetHighlightPosition(highlightIndex, out highlightStart, out highlightLast);
            }


            public static void SelectHighlight(int highLightIndex)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                if (Global.codeView.CodeDocument == null) return;
                Global.codeView.CodeDocument.HighLights.SelectHighlight(highLightIndex);
            }
            public static async Task SelectHighlightAsync(int highLightIndex)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    SelectHighlight(highLightIndex);
                });
            }

            public static int GetHighlightIndex(int index)
            {
                if (!Dispatcher.UIThread.CheckAccess()) System.Diagnostics.Debugger.Break();
                if (Global.codeView.CodeDocument == null) return -1;
                return Global.codeView.CodeDocument.HighLights.GetHighlightIndex(index);
            }
            public static async Task<int> GetHighlightIndexAsync(int index)
            {
                return await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    return GetHighlightIndex(index);
                });
            }

            public static void PostClearHighlight()
            {
                if (!Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        PostClearHighlight();
                    });
                    return;
                }
                if (Global.codeView.CodeDocument == null) return;
                Global.codeView.CodeDocument.HighLights.ClearHighlight();
            }
            public static async Task ClearHighlightAsync()
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    PostClearHighlight();
                });
            }

            public static void EntryParse()
            {
                Dispatcher.UIThread.Invoke(Global.codeView.codeViewParser.EntryParse);
            }
            // Coalescing: parse completion (EditParse) can fire many times in a row
            // while typing. Coalesce consecutive PostRefresh calls into one actual
            // refresh per small time window to reduce redraw frequency.
            //private const int RefreshCoalesceMilliseconds = 15;
            //private static bool refreshPending = false;

            //public static void PostRefresh()
            //{
            //    if (!Dispatcher.UIThread.CheckAccess())
            //    {
            //        Dispatcher.UIThread.Post(() => { PostRefresh(); });
            //        return;
            //    }

            //    if (refreshPending) return;
            //    refreshPending = true;

            //    DispatcherTimer timer = new DispatcherTimer(
            //        TimeSpan.FromMilliseconds(RefreshCoalesceMilliseconds),
            //        DispatcherPriority.Background,
            //        (sender, e) =>
            //        {
            //            ((DispatcherTimer)sender).Stop();
            //            refreshPending = false;
            //            DoRefresh();
            //        });
            //    timer.Start();
            //}
            private const int RefreshCoalesceMilliseconds = 15;
            private static readonly object lockObject = new object();
            private static DispatcherTimer refreshTimer;
            public static void PostRefresh()
            {
                // UIスレッド以外から呼ばれた場合はUIスレッドへ委譲
                if (!Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Post(PostRefresh);
                    return;
                }
                DoRefresh();
//                return;
                // --- ここからは常に UI スレッド上で実行されます ---

                // 排他制御（マルチスレッドからの一斉呼び出し時の整合性を担保）
                lock (lockObject)
                {
                    if (refreshTimer == null)
                    {
                        // 初回呼び出し時にタイマーを生成（インスタンスの再利用）
                        refreshTimer = new DispatcherTimer(
                            TimeSpan.FromMilliseconds(RefreshCoalesceMilliseconds),
                            DispatcherPriority.Background,
                            (sender, e) =>
                            {
                                lock (lockObject)
                                {
                                    refreshTimer.Stop();
                                }
                                DoRefresh();
                            });
                    }
                    else
                    {
                        // すでに動いているタイマーを停止（15msのカウントダウンをリセット）
                        refreshTimer.Stop();
                    }

                    // 15ms のカウントダウンを再スタート
                    refreshTimer.Start();
                }
            }
            private static void DoRefresh()
            {
                Global.codeView._textEditor.TextArea.TextView.Redraw();
                //Global.codeView.Redraw();
                Global.codeView.UpdateMarks();
                Global.codeView.UpdateFoldings();
            }

            public static void PostScrollToCaret()
            {
                if (!Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Post(() => { PostScrollToCaret(); });
                    return;
                }
                Global.codeView.ScrollToCaret();
            }

            public static double FontSize
            {
                get
                {
                    return Global.codeView._textEditor.FontSize;
                }
            }

            public static void AutoCompleteHandled()
            {
                Global.codeView.codeViewPopupMenu.AfterAutoCompleteHandled();
            }

        }

    }
}
