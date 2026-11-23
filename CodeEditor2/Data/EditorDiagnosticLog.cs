using SystemVerilogCore.Parsing;

namespace CodeEditor2.Data
{
    /// <summary>
    /// Feeds the parser's informational log lines into the editor's log view.
    ///
    /// <para>
    /// The parser reports these through
    /// <see cref="IVerilogDiagnosticLog"/> instead of calling
    /// <see cref="Controller.AppendLog"/> itself. That keeps the parser free of
    /// the editor's static singletons - the language server has no log view and
    /// used to be left calling a UI method that could not exist there - while
    /// the editor keeps exactly the behaviour it had (same text, same colour,
    /// same background-thread marshalling, which
    /// <see cref="Controller.AppendLog(string, Avalonia.Media.Color)"/> already
    /// performs).
    /// </para>
    ///
    /// <para>
    /// Both methods must be safe from a background parse thread, so all work is
    /// delegated to the controller, which marshals to the UI thread itself.
    /// </para>
    /// </summary>
    internal sealed class EditorDiagnosticLog : IVerilogDiagnosticLog
    {
        /// <summary>Writes a plain informational line.</summary>
        public void WriteLine(string message) => Controller.AppendLog(message);

        /// <summary>
        /// Writes a line the parser recovered from (an unresolved instantiation
        /// it will retry). Shown in the same orange the parser used before this
        /// indirection existed.
        /// </summary>
        public void WriteWarning(string message) =>
            Controller.AppendLog(message, Avalonia.Media.Colors.Orange);
    }
}
