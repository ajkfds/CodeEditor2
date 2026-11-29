using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using CodeEditor2.Data;
using CodeEditor2.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace CodeEditor2.NavigatePanel
{
    public class NavigatePanelNode : AjkAvaloniaLibs.Controls.TreeControls.TreeNode
    {
        protected NavigatePanelNode()
        {
            setImage();
        }

        private void setImage()
        {
            Image = AjkAvaloniaLibs.Libs.Icons.GetSvgBitmap(
                "CodeEditor2/Assets/Icons/document.svg",
                Avalonia.Media.Color.FromArgb(255, 120, 120, 120)
                );
        }


        public NavigatePanelNode(Item item)
        {
            itemRef = new WeakReference<Item>(item);
            // Subscribe to the data layer's change notification. The data layer
            // only announces "this item changed"; marshalling to the UI thread
            // and repainting is this node's job (that is why Item no longer
            // holds a Dispatcher.UIThread.Invoke).
            item.PresentationChanged += OnItemPresentationChanged;
            // Hierarchy refresh after a hierarchy parse is a host hook too: the
            // data layer no longer walks this node tree itself.
            if (item is Data.TextFile textFile)
            {
                textFile.HierarchicalRefreshRequested += OnHierarchicalRefreshRequested;
            }
            if (NavigatePanelNodeCreated != null) NavigatePanelNodeCreated(this);
        }

        /// <summary>
        /// Creates a node over a UI-free tree item
        /// (<see cref="SystemVerilogCore.Data.VerilogItem"/>) instead of an
        /// editor <see cref="Item"/>.
        ///
        /// <para>
        /// <b>Why both kinds exist.</b> A file is an editor <see cref="Item"/>
        /// (it owns the buffer, the dirty state and the save / reload cycle), but
        /// an instance does not have to be: everything the hierarchy needs from
        /// it - its name, its parse result, its children, its instantiation - is
        /// on <see cref="SystemVerilogCore.Data.VerilogItem"/>, which the
        /// language server already builds. Letting a node hold either one is what
        /// lets the instance nodes stop being editor items without changing how
        /// a file node works.
        /// </para>
        ///
        /// <para>
        /// The two are unrelated types (C# has single inheritance and
        /// <c>Item</c> already derives from nothing this assembly controls), so
        /// a node holds exactly one of them and
        /// <see cref="Item"/> / <see cref="VerilogItem"/> answer which.
        /// </para>
        /// </summary>
        public NavigatePanelNode(SystemVerilogCore.Data.VerilogItem item)
        {
            verilogItemRef = new WeakReference<SystemVerilogCore.Data.VerilogItem>(item);
            // Same split as the Item path: the data layer only announces the
            // change; marshalling to the UI thread is this node's job.
            item.PresentationChanged += OnVerilogItemPresentationChanged;
        }

        /// <summary>
        /// Handles <see cref="SystemVerilogCore.Data.VerilogItem.PresentationChanged"/>:
        /// repaints this node on the UI thread. Uses Post (not Invoke) so a
        /// background parse thread is never blocked on the UI thread.
        /// </summary>
        private void OnVerilogItemPresentationChanged(SystemVerilogCore.Data.VerilogItem item)
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                UpdateVisual();
            }
            else
            {
                Dispatcher.UIThread.Post(UpdateVisual);
            }
        }

        /// <summary>
        /// Handles <see cref="Data.TextFile.HierarchicalRefreshRequested"/>:
        /// refreshes the visible part of the node tree on the UI thread.
        /// </summary>
        private void OnHierarchicalRefreshRequested(Data.ITextFile file)
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                _ = HierarchicalVisibleUpdateAsync();
            }
            else
            {
                Dispatcher.UIThread.Post(() => _ = HierarchicalVisibleUpdateAsync());
            }
        }

        /// <summary>
        /// Handles <see cref="Item.PresentationChanged"/>: repaints this node on
        /// the UI thread. Uses Post (not Invoke) so a background parse thread is
        /// never blocked on the UI thread.
        /// </summary>
        private void OnItemPresentationChanged(Item item)
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                UpdateVisual();
            }
            else
            {
                Dispatcher.UIThread.Post(UpdateVisual);
            }
        }



        // Data.Item へのback referenceはweak referenceで持つ
        private WeakReference<Item>? itemRef;
        public Item? Item
        {
            get
            {
                Item? ret;
                if (itemRef == null) return null;
                if (!itemRef.TryGetTarget(out ret)) return null;
                return ret;
            }
        }

        /// <summary>
        /// The UI-free tree item this node stands for, when the node was built
        /// over one instead of an editor <see cref="Item"/>.
        ///
        /// <para>
        /// Held weakly for the same reason as <see cref="Item"/>: a removed
        /// subtree must not be kept alive by a node that is no longer shown.
        /// </para>
        ///
        /// <para>
        /// A node has exactly one of <see cref="Item"/> / <see cref="VerilogItem"/>:
        /// a file is an editor item, an instance is a
        /// <see cref="SystemVerilogCore.Data.VerilogInstanceItem"/>.
        /// </para>
        /// </summary>
        private WeakReference<SystemVerilogCore.Data.VerilogItem>? verilogItemRef;
        public SystemVerilogCore.Data.VerilogItem? VerilogItem
        {
            get
            {
                SystemVerilogCore.Data.VerilogItem? ret;
                if (verilogItemRef == null) return null;
                if (!verilogItemRef.TryGetTarget(out ret)) return null;
                return ret;
            }
        }

        /// <summary>
        /// True once the data item behind this node is gone or removed, so the
        /// caller can drop the node. Answers for whichever kind the node holds.
        /// </summary>
        public bool IsDataItemGone =>
            Item?.IsDeleted ?? (VerilogItem == null || VerilogItem.IsDeleted);

        public static Action<NavigatePanelNode>? NavigatePanelNodeCreated;


        // fire and forget方式でUIのupdateを予約する.

        public virtual void PostUpdate()
        {
            _ = UpdateBackGroundAsync();
        }

        private async Task UpdateBackGroundAsync()
        {
            try
            {
                await UpdateAsync();
            }
            catch (Exception ex)
            {
                Controller.AppendLog(ex);
            }
        }

        /// <summary>
        /// update this node and children
        /// </summary>
        public virtual async Task UpdateAsync()
        {
            return;
        }

        /// <summary>
        /// Rebuilds this node's children from its item's parse result.
        ///
        /// <para>
        /// <b>Why this lives on the node.</b> The tree's CONTENT is decided by
        /// <see cref="SystemVerilogCore.Tree.VerilogTreeBuilder"/> (which children
        /// a file has, which instantiation becomes which node, when an existing
        /// node can be reused), but <b>applying</b> it is a presentation concern:
        /// the nodes are UI objects, they hold expansion / selection state, and
        /// they only exist on the UI thread. The data layer therefore only
        /// <b>announces</b> that an item changed
        /// (<see cref="Item.PresentationChanged"/>), and this method is what turns
        /// that announcement into a rebuilt subtree - the same split the language
        /// server uses when it answers <c>rtl/hierarchy</c> from
        /// <see cref="SystemVerilogCore.Data.VerilogItem"/>.
        /// </para>
        ///
        /// <para>
        /// It used to be <c>VerilogCommon.Updater</c>, which wrote straight into
        /// <c>Item.Items</c> from the data layer - the reverse direction, and the
        /// reason <c>Item.Items</c> ended up holding both the item tree and the
        /// instance hierarchy.
        /// </para>
        /// </summary>
        /// <param name="nodes">The children the builder produced, in display order.</param>
        public virtual void ReplaceChildNodes(IEnumerable<NavigatePanelNode> nodes)
        {
            List<NavigatePanelNode> previous = Nodes.OfType<NavigatePanelNode>().ToList();
            Nodes.Clear();
            foreach (NavigatePanelNode node in nodes)
            {
                if (node == null) continue;
                Nodes.Add(node);
            }

            // The replaced nodes are presentation objects; releasing them detaches
            // their data-layer subscriptions so a discarded subtree cannot keep
            // repainting itself.
            foreach (NavigatePanelNode node in previous)
            {
                if (Nodes.Contains(node)) continue;
                node.Dispose();
            }
        }

        public virtual void UpdateVisual()
        {
        }

        public virtual void Dispose()
        {
            // Detach from the data layer so a long-lived item does not keep a
            // discarded node alive through the event list.
            Item? item = Item;
            if (item != null)
            {
                item.PresentationChanged -= OnItemPresentationChanged;
                if (item is Data.TextFile textFile)
                {
                    textFile.HierarchicalRefreshRequested -= OnHierarchicalRefreshRequested;
                }
            }

            // Same for the UI-free tree item: an instance node holds one of
            // these instead of an editor Item.
            SystemVerilogCore.Data.VerilogItem? verilogItem = VerilogItem;
            if (verilogItem != null)
            {
                verilogItem.PresentationChanged -= OnVerilogItemPresentationChanged;
            }
        }

        /// <summary>
        /// update all nodes under this node
        /// </summary>
        public virtual async Task HierarchicalUpdateAsync()
        {
            await HierarchicalUpdateAsync(0);
        }

        public virtual async Task HierarchicalUpdateAsync(int depth)
        {
            await UpdateAsync();
            if (depth > 100) return;
            foreach (NavigatePanelNode node in Nodes)
            {
                await node.HierarchicalUpdateAsync(depth + 1);
            }
        }
        public override void OnExpand()
        {
            _ = OnExpandBackgroundAsync();
        }

        private async Task OnExpandBackgroundAsync()
        {
            try
            {
                await HierarchicalVisibleUpdateAsync();
            }
            catch (Exception ex)
            {
                if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
                Controller.AppendLog("** error : NavigatePanelNode.OnExpand", Avalonia.Media.Colors.Red);
                Controller.AppendLog(ex.Message, Avalonia.Media.Colors.Red);
            }
        }

        public override void OnCollapse()
        {
            _ = OnCollapseBackGroundAsync();
        }

        private async Task OnCollapseBackGroundAsync()
        {
            try
            {
                await HierarchicalVisibleUpdateAsync();
            }
            catch (Exception ex)
            {
                if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
                Controller.AppendLog("** error : NavigatePanelNode.OnCollapse", Avalonia.Media.Colors.Red);
                Controller.AppendLog(ex.Message, Avalonia.Media.Colors.Red);
            }
        }

        public async virtual Task HierarchicalVisibleUpdateAsync()
        {
            await HierarchicalVisibleUpdateAsync(0, IsExpanded);
        }

        public async virtual Task HierarchicalVisibleUpdateAsync(int depth, bool expanded)
        {
            await UpdateAsync();

            if (depth > 100) return;
            if (!expanded) return;
            await Dispatcher.UIThread.InvokeAsync(
                async () =>
                {
                    foreach (NavigatePanelNode node in Nodes.ToList())
                    {
                        await node.HierarchicalVisibleUpdateAsync(depth + 1, node.IsExpanded);
                    }
                }
            );
        }



        public virtual void ShowPropertyForm()
        {

        }

        public NavigatePanelNode GetRootNode()
        {
            NavigatePanelNode? parent = Parent as NavigatePanelNode;
            if (parent == null) return this;
            return parent.GetRootNode();
        }
        public override void OnSelected()
        {
            // A node holds an editor Item (a file / folder) or a UI-free tree
            // item (an instance); either being gone means the node is stale.
            if (IsDataItemGone)
            {
                Controller.NavigatePanel.RemoveNodePost(this);
                return;
            }

            createContextMenu();
        }

        //public Project GetProject()
        //{
        //    Item? item = Item;


        //    //Project? project = null;
        //    //NavigatePanelNode rootNode = GetRootNode();
        //    //if (rootNode is ProjectNode)
        //    //{
        //    //    ProjectNode? projectNode = rootNode as ProjectNode;
        //    //    if (projectNode == null) throw new System.Exception();
        //    //    project = projectNode.Project;
        //    //}
        //    //if (project == null) throw new System.Exception();
        //    //return project;
        //}


        public static Action<ContextMenu>? CustomizeNavigateNodeContextMenu;
        public static Action<ContextMenu>? CustomizeSpecificNodeContextMenu;

        /// <summary>
        /// Builds the whole context menu for a node, replacing the built-in rows.
        ///
        /// <para>
        /// A language plugin installs this once (see
        /// <c>pluginVerilog.NavigatePanel.NavigateNodeMenuRenderer</c>) so its menu
        /// is driven by a single catalog instead of the inline rows below plus the
        /// <see cref="CustomizeNavigateNodeContextMenu"/> subscriptions. Both the
        /// desktop menu and the VS Code node menu then come from the same
        /// declaration, which is what stops the two from drifting apart.
        /// </para>
        ///
        /// <para>
        /// It lives here (rather than the plugin calling into this class) because
        /// CodeEditor2 must not depend on a plugin: the dependency runs the other
        /// way. When nothing is installed the built-in rows below are used
        /// unchanged, so a host without the Verilog plugin behaves as before.
        /// </para>
        /// </summary>
        public static Action<ContextMenu, NavigatePanelNode>? CreateContextMenuRows;

        protected virtual Action<ContextMenu>? customizeSpecificNodeContextMenu => CustomizeSpecificNodeContextMenu;
        // Context Menu
        //public virtual void CustomizeContextMenu(ContextMenu contextMenu)
        //{

        //}
        private void createContextMenu()
        {
            // re-generate context menu
            ContextMenu contextMenu = Controller.NavigatePanel.GetContextMenu();
            contextMenu.Items.Clear();

            Action<ContextMenu, NavigatePanelNode>? rows = CreateContextMenuRows;
            if (rows != null)
            {
                rows(contextMenu, this);
                return;
            }

            {
                MenuItem menuItem_Add = CodeEditor2.Global.CreateMenuItem(
                    "Add", "MenuItem_Add"
                    //"CodeEditor2/Assets/Icons/plus.svg",
                    //Avalonia.Media.Color.FromArgb(100, 100, 150, 255)
                    );
                contextMenu.Items.Add(menuItem_Add);
                {
                    MenuItem menuItem_AddFolder = CodeEditor2.Global.CreateMenuItem(
                    "Folder",
                    "MenuItem_AddFolder",
                    "CodeEditor2/Assets/Icons/folder.svg",
                    Avalonia.Media.Color.FromArgb(100, 100, 150, 255)
                    );
                    menuItem_AddFolder.Click += MenuItem_AddFolder_Click;
                    menuItem_Add.Items.Add(menuItem_AddFolder);

                    MenuItem menuItem_AddBlankFile = CodeEditor2.Global.CreateMenuItem(
                    "Blank File",
                    "MenuItem_AddBlankFile",
                    "CodeEditor2/Assets/Icons/paper2.svg",
                    Avalonia.Media.Color.FromArgb(100, 100, 100, 255)
                    );
                    menuItem_AddBlankFile.Click += MenuItem_AddBlankFile_Click;
                    menuItem_Add.Items.Add(menuItem_AddBlankFile);
                }
            }
            {
                MenuItem menuItem_Delete = CodeEditor2.Global.CreateMenuItem("Delete", "MenuItem_Delete");
                menuItem_Delete.Click += MenuItem_Delete_Click;
                contextMenu.Items.Add(menuItem_Delete);
            }
            contextMenu.Items.Add(new Separator());

            customizeSpecificNodeContextMenu?.Invoke(contextMenu);
            CustomizeNavigateNodeContextMenu?.Invoke(contextMenu);
            {
                MenuItem menuItem_OpenInExplorer = CodeEditor2.Global.CreateMenuItem(
                    "Open in Explorer",
                    "MenuItem_OpenInExplorer",
                    "CodeEditor2/Assets/Icons/search.svg",
                    Avalonia.Media.Color.FromArgb(100, 200, 200, 255)
                    );
                menuItem_OpenInExplorer.Click += menuItem_OpenInExplorer_Click;
                contextMenu.Items.Add(menuItem_OpenInExplorer);
            }

            {
                MenuItem menuItem_CopyPath = CodeEditor2.Global.CreateMenuItem(
                    "CopyPath",
                    "CopyPath_Property",
                    "CodeEditor2/Assets/Icons/gear.svg",
                    Avalonia.Media.Color.FromArgb(100, 200, 200, 255)
                    );
                menuItem_CopyPath.Click += MenuItem_CopyPath_Click;
                contextMenu.Items.Add(menuItem_CopyPath);
            }

            {
                MenuItem menuItem_OpenProperty = CodeEditor2.Global.CreateMenuItem(
                    "Property",
                    "MenuItem_Property",
                    "CodeEditor2/Assets/Icons/gear.svg",
                    Avalonia.Media.Color.FromArgb(100, 200, 200, 255)
                    );
                menuItem_OpenProperty.Click += menuItem_OpenProperty_Click;
                contextMenu.Items.Add(menuItem_OpenProperty);
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "<event handler with try-catch>")]
        public async void MenuItem_CopyPath_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            string? path = Item?.RelativePath;
            if (path == null) return;
            try
            {
                var topLevel = TopLevel.GetTopLevel(Global.mainWindow);

                if (topLevel?.Clipboard is { } clipboard)
                {
                    await clipboard.SetTextAsync(path);
                }
            }
            catch (Exception ex)
            {
                Controller.AppendLog(ex.Message, Avalonia.Media.Colors.Red);
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "<event handler with try-catch>")]
        public async void menuItem_OpenProperty_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            try
            {
                Tools.ItemPropertyForm form = new Tools.ItemPropertyForm(this);
                form.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                await Controller.ShowDialogAsync(form);
            }
            catch (Exception ex)
            {
                Controller.AppendLog(ex.Message, Avalonia.Media.Colors.Red);
            }
        }

        public virtual void InitializePropertyForm(ItemPropertyForm form)
        {
            Item? item = Item;
            if (item == null) return;

            Project project = item.Project;
            if (this is ProjectNode)
            {
                new Tools.EncryptedFileCachePropertyTab(form, project);
            }

            foreach (var property in project.ProjectProperties.Values)
            {
                // call item property customization
                property.InitializePropertyForm(form, this, project);
            }
        }
        public virtual void UpdatePropertyForm(Tools.ItemPropertyForm form)
        {

        }
        public async Task UpdateFolderAsync(NavigatePanelNode node)
        {
            FileNode? fileNode = node as FileNode;
            if (fileNode != null)
            {
                NavigatePanelNode? parentNode = fileNode.Parent as NavigatePanelNode;
                if (parentNode == null) throw new System.Exception();
                await UpdateFolderAsync(parentNode);
            }

            FolderNode? folderNode = node as FolderNode;
            if (folderNode != null)
            {
                await folderNode.UpdateAsync();
            }
        }

        private string getRelativeFolderPath(NavigatePanelNode node)
        {
            FileNode? fileNode = node as FileNode;
            if (fileNode != null)
            {
                NavigatePanelNode? parentNode = fileNode.Parent as NavigatePanelNode;
                if (parentNode == null) throw new System.Exception();
                return getRelativeFolderPath(parentNode);
            }

            FolderNode? folderNode = node as FolderNode;
            if (folderNode != null && folderNode.Folder != null)
            {
                return folderNode.Folder.RelativePath;
            }
            return "";
        }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "<event handler with try-catch>")]
        private async void MenuItem_AddFolder_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            NavigatePanelNode? node = Controller.NavigatePanel.GetSelectedNode();
            if (node == null) return;
            Item? item = node.Item;
            if (item == null) return;

            Project project = item.Project;

            string relativePath = getRelativeFolderPath(node);
            if (!relativePath.EndsWith(System.IO.Path.DirectorySeparatorChar) && relativePath!="") relativePath += System.IO.Path.DirectorySeparatorChar;

            Tools.InputWindow window = new Tools.InputWindow("Create New Folder", "new Folder Name");
            await Controller.ShowDialogAsync(window);

            if (window.Cancel) return;
            string folderName = window.InputText.Trim();

            System.IO.Directory.CreateDirectory(project.GetAbsolutePath(relativePath + folderName));

            await UpdateFolderAsync(node);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "<event handler with try-catch>")]

        private async void MenuItem_AddBlankFile_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            NavigatePanelNode? node = Controller.NavigatePanel.GetSelectedNode();
            if (node == null) return;
            Item? item = Item;
            if (item == null) return;
            Project project = item.Project;

            string relativePath = getRelativeFolderPath(node);
            if (!relativePath.EndsWith(System.IO.Path.DirectorySeparatorChar)) relativePath += System.IO.Path.DirectorySeparatorChar;

            Tools.InputWindow window = new Tools.InputWindow("Create Blank File", "new File Name");
            await Controller.ShowDialogAsync(window);

            if (window.Cancel) return;
            string fileName = window.InputText.Trim();
            string path = project.GetAbsolutePath(relativePath + fileName);

            if (System.IO.File.Exists(path))
            {
                CodeEditor2.Controller.AppendLog("! already exist " + path, Avalonia.Media.Colors.Red);
            }
            else
            {
                try
                {
                    using (System.IO.StreamWriter sw = new System.IO.StreamWriter(path))
                    {
                    }
                }
                catch (Exception ex)
                {
                    Controller.AppendLog("** error : NavigatePanelMenu.addBlankFile", Avalonia.Media.Colors.Red);
                    Controller.AppendLog(ex.Message, Avalonia.Media.Colors.Red);
                }
            }

            await CodeEditor2.Controller.NavigatePanel.UpdateFolderAsync(node);
        }

        private async void MenuItem_Delete_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            NavigatePanelNode? node = Controller.NavigatePanel.GetSelectedNode();
            if (node == null) return;
            Item? item = Item;
            if (item == null) return;

            Project project = item.Project;

            if (node is ProjectNode) return;

            if (node is FileNode)
            {
                FileNode fileNode = (FileNode)node;
                if (fileNode.FileItem == null) return;
                string relativePath = fileNode.FileItem.RelativePath;

                Tools.YesNoWindow window = new Tools.YesNoWindow("Delete File", "delete " + relativePath + " ?");
                await Controller.ShowDialogAsync(window);

                if (!window.Yes) return;

                try
                {
                    System.IO.File.Delete(project.GetAbsolutePath(relativePath));
                }
                catch (System.Exception ex)
                {
                    CodeEditor2.Controller.AppendLog("failed to delete " + relativePath + ":" + ex.Message);
                }
                await UpdateFolderAsync(node);
                return;
            }

            if (node is FolderNode)
            {
                FolderNode folderNode = (FolderNode)node;
                if (folderNode.Folder == null) return;
                string relativePath = folderNode.Folder.RelativePath;

                Tools.YesNoWindow window = new Tools.YesNoWindow("Delete File", "delete " + relativePath + " ?");
                await Controller.ShowDialogAsync(window);

                if (!window.Yes) return;

                try
                {
                    System.IO.Directory.Delete(project.GetAbsolutePath(relativePath));
                }
                catch (System.Exception ex)
                {
                    CodeEditor2.Controller.AppendLog("failed to delete " + relativePath + ":" + ex.Message);
                }

                NavigatePanelNode? parentNode = node.Parent as NavigatePanelNode;
                if (parentNode != null)
                {
                    await UpdateFolderAsync(parentNode);
                }

                return;
            }


        }


        private void menuItem_OpenInExplorer_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            NavigatePanelNode? node = Controller.NavigatePanel.GetSelectedNode();
            if (node == null) return;

            if (Controller.NavigatePanel.OpenInExploererClicked != null) Controller.NavigatePanel.OpenInExploererClicked(node);
        }

    }
}
