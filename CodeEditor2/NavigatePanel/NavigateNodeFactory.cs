using CodeEditor2.Data;
using System;
using System.Collections.Generic;

namespace CodeEditor2.NavigatePanel
{
    /// <summary>
    /// Creates and caches the <see cref="NavigatePanelNode"/> for a
    /// <see cref="Item"/>.
    ///
    /// <para>
    /// This used to live on <see cref="Item"/> itself
    /// (<c>Item.NavigatePanelNode</c>), which forced the data layer to
    /// reference Avalonia and to marshal onto the UI thread with
    /// <c>Dispatcher.UIThread.Invoke</c>. A data item is a plain piece of the
    /// project model: only the editor has a tree view, so the item-to-node
    /// mapping belongs here, in the UI layer.
    /// </para>
    ///
    /// <para>
    /// The language server never calls this. It has no node tree; it renders
    /// the hierarchy from the item model directly (see
    /// <c>InMemorySystemVerilogCore</c>) and reacts to
    /// <see cref="Item.PresentationChanged"/> by telling the client to
    /// re-fetch.
    /// </para>
    ///
    /// <para>
    /// Keys are held weakly so a discarded item does not keep its node (and
    /// through it a whole subtree) alive.
    /// </para>
    /// </summary>
    public static class NavigateNodeFactory
    {
        private static readonly Dictionary<Item, WeakReference<NavigatePanelNode>> nodes = new();

        /// <summary>Guards <see cref="nodes"/> and <see cref="creators"/>.</summary>
        private static readonly object nodesLock = new();

        /// <summary>
        /// Per-item-type node creators registered by plugins, keyed by the item
        /// type. Plugins own their node types (VerilogFileNode,
        /// ImportedPackageNode, ...), so this assembly cannot hard-code them.
        /// The most derived registered type wins.
        /// </summary>
        private static readonly Dictionary<Type, Func<Item, NavigatePanelNode>> creators = new();

        /// <summary>
        /// Registers a node creator for <typeparamref name="TItem"/>.
        ///
        /// <para>
        /// Plugins call this from their <c>Register()</c> to supply their own
        /// node type, replacing the previous <c>CreateNode()</c> override on
        /// the item class. Registering the same type twice replaces the
        /// previous creator (idempotent across reloads).
        /// </para>
        /// </summary>
        public static void Register<TItem>(Func<TItem, NavigatePanelNode> creator)
            where TItem : Item
        {
            if (creator == null) throw new ArgumentNullException(nameof(creator));
            lock (nodesLock)
            {
                creators[typeof(TItem)] = item => creator((TItem)item);
            }
        }

        /// <summary>
        /// Returns the node for <paramref name="item"/>, creating it on first
        /// use. Must be called on the UI thread: node construction touches
        /// Avalonia controls.
        /// </summary>
        public static NavigatePanelNode GetNode(Item item)
        {
            lock (nodesLock)
            {
                if (nodes.TryGetValue(item, out WeakReference<NavigatePanelNode>? weak)
                    && weak.TryGetTarget(out NavigatePanelNode? cached)
                    && cached != null)
                {
                    return cached;
                }

                NavigatePanelNode node = Create(item);
                nodes[item] = new WeakReference<NavigatePanelNode>(node);
                return node;
            }
        }

        /// <summary>
        /// Drops the cached node for <paramref name="item"/>. Called when an
        /// item is removed from the project so the map does not grow without
        /// bound.
        /// </summary>
        public static void Forget(Item item)
        {
            lock (nodesLock)
            {
                nodes.Remove(item);
            }
        }

        /// <summary>
        /// Creates the concrete node for <paramref name="item"/>. The mapping
        /// used to be an overridable <c>CreateNode()</c> on each item type; it
        /// is a single switch here because the item types are all known to this
        /// assembly.
        /// </summary>
        private static NavigatePanelNode Create(Item item)
        {
            // A plugin-registered creator for the exact type wins, then the
            // nearest registered base type (walk up the hierarchy so a creator
            // registered for TextFile also serves VerilogFile unless the plugin
            // registered VerilogFile explicitly).
            for (Type? type = item.GetType(); type != null; type = type.BaseType)
            {
                Func<Item, NavigatePanelNode>? creator;
                lock (nodesLock)
                {
                    creators.TryGetValue(type, out creator);
                }
                if (creator != null) return creator(item);
            }

            return item switch
            {
                Project project => new ProjectNode(project),
                Folder folder => new FolderNode(folder),
                // TextFile derives from File, so it must be matched first:
                // a plain FileNode would not show the editor-specific state
                // (dirty badge, diagnostics).
                TextFile textFile => new TextFileNode(textFile),
                File file => new FileNode(file),
                _ => throw new NotSupportedException(
                    $"no navigate node is defined for {item.GetType().FullName}"),
            };
        }
    }
}
