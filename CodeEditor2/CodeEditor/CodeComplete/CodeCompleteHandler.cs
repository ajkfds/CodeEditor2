using Avalonia.Input;
using CodeEditor2.Views;
//using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;

namespace CodeEditor2.CodeEditor.CodeComplete
{
    public class CodeCompleteHandler
    {
        public CodeCompleteHandler(CodeView codeView)
        {
            this.codeView = codeView;
        }

        private CodeView codeView;
        //        private AutoCompleteWindow? _completionWindow;
        private PopupMenuView? popupMenuView = null;
        private bool working = false;
        private bool hintWorking = false;

        public void Close()
        {
            CloseHint();

            if (popupMenuView == null) return;
            popupMenuView.Cancel();

            working = false;
        }

       public void CloseHint()
       {
           hintWorking = false;
           Controller.CodeEditor.ClosePopup();
       }

       // Called when the caret position changes (e.g. mouse click, delete).
       // The caret-anchored hint popup becomes stale when the caret moves, so
       // close it (TextEntered re-opens it on the next typed character).
       public void OnCaretPositionChanged()
       {
           if (hintWorking) CloseHint();
       }

        public void KeyDown(object? sender, KeyEventArgs e)
        {
            if (hintWorking)
            {
                if(e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Left || e.Key == Key.Right)
                {
                    CloseHint();
                }
            }

            if (!working)
            {
                work(false, true);
                return;
            }
            if (codeView.TextFile == null) return;
            if (codeView.CodeDocument == null) return;
            if (popupMenuView == null) return;

            if (e.Key == Key.Up)
            {
                popupMenuView.SelectUp();
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                popupMenuView.SelectDown();
                e.Handled = true;
            }
            else if (e.Key == Key.OemComma)
            {
                if (hintWorking) CloseHint();
                Apply();
                Close();
                return;
            }
            else if (e.Key == Key.Enter)
            {
                if (hintWorking) CloseHint();
                Apply();
                Close();
                e.Handled = true;
                return;
            }
            else if (e.Key == Key.Tab)
            {
                if (hintWorking)
                {
                    CloseHint();
                    work(false, true);
                }
                Apply();
                Close();
                e.Handled = true;
                return;
            }
            else if (e.Key == Key.Space)
            {
                if (hintWorking)
                {
                    CloseHint();
                    work(false, true);
                }
                Apply();
                Close();
                return;
            }
            else if (e.Key == Key.Escape)
            {
                Close();
                if (hintWorking) CloseHint();
                return;
            } else if(e.Key == Key.Left || e.Key == Key.Right)
            {
                work(false, true);
            }
        }

        private void handlePopup()
        {

        }

        public void Apply()
        {
            Controller.CodeEditor.ClosePopup();
            if (codeView.TextFile == null) return;
            if (codeView.CodeDocument == null) return;
            if (popupMenuView == null) return;

            PopupMenu.PopupMenuItem? popupMenuItem = popupMenuView.GetSlectedItem();
            if (popupMenuItem == null) return;
            popupMenuItem.OnSelected();
        }

        public void TextEntered(object? sender, TextInputEventArgs e)
        {
            work(true, true);
        }
        public void work(bool activatAutoComplete, bool activatePopUp)
        {
            if (codeView.TextFile == null) return;
            if (codeView.CodeDocument == null) return;

            char? prevChar = null;  // character before caret
            int prevIndex = codeView._textEditor.CaretOffset;
            if (prevIndex != 0)
            {
                prevIndex--;
                prevChar = codeView.CodeDocument.GetCharAt(prevIndex);
            }

            // The contract type: a plugin's completion context is plain data now.
            SystemVerilogCore.Documents.VerilogCompletionContext? completionContext =
                codeView.TextFile.GetAutoCompleteItems(codeView._textEditor.CaretOffset);
            if(completionContext== null)
            {
                Close();
                return;
            }



            // Input-time hint popup (anchored to the caret).
            // Show the carlet popup when there is at least one popup item and the
            // popup-menu (auto-complete) is not currently working, so that the hint
            // does not collide with the auto-complete dropdown.
            if(activatePopUp)
            {
                if (completionContext.CarletPopupItems.Count == 0)
                {
                    if (!working) CloseHint();
                }
                else
                {
                    Controller.CodeEditor.OpenPopup(completionContext.CarletPopupItems);
                    hintWorking = true;
                }
            }

            if (!activatAutoComplete) return;
            List<SystemVerilogCore.Documents.IVerilogAutocompleteItem>? items = completionContext.AutoCompleteItems;
            if (items == null || completionContext.CandidateWord == null)
            {
                Close();
                return;
            }
            if (completionContext.CandidateWord == "" & prevChar != '.')
            {
                Close();
                return;
            }

            // The parser produces UI-free candidates; turning each into a popup
            // row (and applying it) is this host's job. A candidate that is
            // already a ToolItem (an interactive snippet) is used as-is so its
            // own ApplyAsync keeps driving the popup / key handling.
            List<PopupMenu.ToolItem> toolItems = new List<PopupMenu.ToolItem>();
            foreach (SystemVerilogCore.Documents.IVerilogAutocompleteItem aItem in items)
            {
                if (aItem == null) continue;
                string label = aItem.Label;
                if (completionContext.CandidateWord.Length >= 1 &&
                    !label.StartsWith(completionContext.CandidateWord))
                {
                    continue;
                }

                PopupMenu.ToolItem toolItem = aItem as PopupMenu.ToolItem
                    ?? new ContractAutocompleteToolItem(aItem, codeView.CodeDocument);
                toolItem.Assign(codeView.CodeDocument);
                toolItems.Add(toolItem);
            }

            if (toolItems.Count == 0)
            {
                Close();
                return;
            }

            if (!working)
            {
                popupMenuView = Controller.CodeEditor.OpenAutoComplete(toolItems);
                if (popupMenuView == null)
                {
                    Close();
                    working = false;
                    return;
                }
                popupMenuView.SelectDown();
                working = true;
            }
            else
            {
                if (popupMenuView == null)
                {
                    Close();
                    return;
                }
                Controller.CodeEditor.UpdateAutoComplete(toolItems);
                popupMenuView.SelectDown();
                working = true;
            }
        }

        public void UpdateMenu()
        {

        }



        public void ForceOpenAutoComplete(List<AutocompleteItem> autocompleteItems)
        {
        }


    }
}
