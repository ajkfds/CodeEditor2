using CodeEditor2.CodeEditor;
using CodeEditor2.MessageView;
using System;
using System.Collections.Generic;

namespace CodeEditor2.Views
{
    /// <summary>
    /// Builds the message-pane row for a parse message.
    ///
    /// <para>
    /// The editor's Messages pane (this assembly) renders rows, but it cannot
    /// know how to describe a plugin's diagnostics: those are the plugin's own
    /// types. This used to work by a plugin overriding
    /// <c>ParsedDocument.Message.CreateMessageNode()</c>, which required the
    /// plugin's message type to derive from the editor's
    /// <see cref="ParsedDocument.Message"/> - and that inheritance is exactly
    /// what tied the parser to this assembly.
    /// </para>
    ///
    /// <para>
    /// Now the plugin registers a factory instead, so the plugin's message type
    /// stays its own and this assembly only needs to know the shape of a row.
    /// </para>
    /// </summary>
    public static class MessageNodeFactory
    {
        /// <summary>
        /// Registered row builders, keyed by the message type they handle.
        /// </summary>
        private static readonly Dictionary<Type, Func<object, MessageNode?>> factories = new();

        /// <summary>Guards <see cref="factories"/>.</summary>
        private static readonly object factoriesLock = new();

        /// <summary>
        /// Registers a row builder for <typeparamref name="TMessage"/>.
        /// Registering the same type twice replaces the previous builder, so a
        /// plugin reload is idempotent.
        ///
        /// <para>
        /// <typeparamref name="TMessage"/> is deliberately unconstrained: a
        /// plugin's message type is its own (it no longer derives from
        /// <see cref="ParsedDocument.Message"/>), and constraining it to the
        /// editor's type would re-introduce exactly the inheritance this
        /// factory exists to avoid.
        /// </para>
        /// </summary>
        public static void Register<TMessage>(Func<TMessage, MessageNode?> factory)
            where TMessage : notnull
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            lock (factoriesLock)
            {
                factories[typeof(TMessage)] = message => factory((TMessage)message);
            }
        }

        /// <summary>
        /// Builds the row for <paramref name="message"/>, or returns null when
        /// no plugin handles that message type. Null means "no row", which the
        /// caller skips rather than dereferencing.
        ///
        /// <para>
        /// Walks the runtime type's base classes so a builder registered for a
        /// base message type also serves its derived types.
        /// </para>
        /// </summary>
        public static MessageNode? Create(object? message)
        {
            if (message == null) return null;

            for (Type? type = message.GetType(); type != null; type = type.BaseType)
            {
                Func<object, MessageNode?>? factory;
                lock (factoriesLock)
                {
                    factories.TryGetValue(type, out factory);
                }
                if (factory != null) return factory(message);
            }
            return null;
        }
    }
}
