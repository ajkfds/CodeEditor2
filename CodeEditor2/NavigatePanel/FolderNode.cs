using Avalonia.Controls;
using Avalonia.Threading;
using CodeEditor2.Data;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CodeEditor2.NavigatePanel
{
    public class FolderNode : NavigatePanelNode
    {
        protected FolderNode() { }

        public FolderNode(Folder folder) : base(folder)
        {
            UpdateVisual();
            if (FolderNodeCreated != null) FolderNodeCreated(this);
        }
        public static Action<FolderNode>? FolderNodeCreated;

        //        private System.WeakReference<Data.Folder> folderRef;
        public virtual Folder? Folder
        {
            get
            {
                return Item as Folder;
            }
        }

        public override void UpdateVisual()
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => { UpdateVisual(); });
                return;
            }

            List<AjkAvaloniaLibs.Libs.Icons.OverrideIcon> overrideIcons = new List<AjkAvaloniaLibs.Libs.Icons.OverrideIcon>();

            if (Folder != null && Folder.Link)
            {
                overrideIcons.Add(new AjkAvaloniaLibs.Libs.Icons.OverrideIcon()
                {
                    SvgPath = "CodeEditor2/Assets/Icons/share.svg",
                    Color = Global.Color_Gray,
                    OverridePosition = AjkAvaloniaLibs.Libs.Icons.OverridePosition.Fill
                });
            }

            Image = AjkAvaloniaLibs.Libs.Icons.GetSvgBitmap(
                    "CodeEditor2/Assets/Icons/folder.svg",
                    Global.Color_Folder,
                    overrideIcons
                    );
            string text = "null";
            Folder? folder = Folder;
            if (folder != null) text = folder.Name;
            Text = text;
        }

        public override void OnSelected()
        {
            base.OnSelected();

            try
            {
                Task.Run(UpdateAsync);
            }
            catch
            {
                if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
            }
        }

        public override async Task UpdateAsync()
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Post(
                        new Action(async () =>
                        {
                            try
                            {
                                await updateFolderAsync();
                            }
                            catch (Exception ex)
                            {
                                CodeEditor2.Controller.AppendLog("#Exception " + ex.Message, Avalonia.Media.Colors.Red);
                            }
                        })
                    );
                return;
            }
            await updateFolderAsync();
            return;
        }


        private async Task updateFolderAsync()
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
            }

            Folder? folder = Folder;
            if (folder == null)
            {
                Image = AjkAvaloniaLibs.Libs.Icons.GetSvgBitmap(
                    "CodeEditor2/Assets/Icons/questionDocument.svg",
                    Avalonia.Media.Color.FromArgb(255, 120, 120, 120),
                    "CodeEditor2/Assets/Icons/questionDocument.svg",
                    Avalonia.Media.Color.FromArgb(255, 120, 120, 120)
                    );
                Nodes.Clear();
                return;
            }

            await folder.UpdateAsync();

            List<Item> addItems = new List<Item>();
            foreach (Item item in folder.Items)
            {
                addItems.Add(item);
            }

            List<NavigatePanelNode> removeNodes = new List<NavigatePanelNode>();
            foreach (NavigatePanelNode node in Nodes)
            {
                removeNodes.Add(node);
            }

            foreach (Item item in folder.Items)
            {
                NavigatePanelNode itemNode = NavigateNodeFactory.GetNode(item);
                if (removeNodes.Contains(itemNode))
                {
                    removeNodes.Remove(itemNode);
                }
                if (Nodes.Contains(itemNode))
                {
                    addItems.Remove(item);
                }
            }

            foreach (NavigatePanelNode nodes in removeNodes)
            {
                Nodes.Remove(nodes);
            }

            foreach (Item item in addItems)
            {
                if (item == null) continue;
                Nodes.Add(NavigateNodeFactory.GetNode(item));
            }

        }

        public static new Action<ContextMenu>? CustomizeSpecificNodeContextMenu;
        protected override Action<ContextMenu>? customizeSpecificNodeContextMenu => CustomizeSpecificNodeContextMenu;


    }
}
