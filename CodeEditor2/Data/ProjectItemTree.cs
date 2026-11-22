using System;
using System.Collections.Generic;

namespace CodeEditor2.Data
{
    /// <summary>
    /// Adapts a <see cref="Project"/>'s item tree to the parser-facing
    /// <see cref="SystemVerilogCore.Projects.IVerilogItemTree"/> surface.
    ///
    /// <para>
    /// The parser resolves <c>`include</c> targets by asking two questions:
    /// "is there a file at this project-relative path" and "is there a file
    /// with this name anywhere". Both are answered here over the item tree the
    /// editor already builds (<c>Item.Items</c>), so the parser does not need
    /// the editor's <see cref="Project"/> type.
    /// </para>
    /// </summary>
    internal sealed class ProjectItemTree : SystemVerilogCore.Projects.IVerilogItemTree
    {
        private readonly Project project;

        public ProjectItemTree(Project project)
        {
            this.project = project;
        }

        /// <summary>
        /// Returns the file at <paramref name="relativePath"/>, or null.
        /// Paths are compared '/'-normalised and case-insensitively, matching
        /// the include resolution the parser used to do inline.
        /// </summary>
        public SystemVerilogCore.Projects.IVerilogItem? FindByRelativePath(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;

            string target = Normalize(relativePath);
            List<Item> matches = project.FindItems(
                item => item is TextFile file && Normalize(file.RelativePath) == target,
                _ => false);
            return matches.Count > 0 ? matches[0] as TextFile : null;
        }

        /// <summary>
        /// Returns a file whose name matches <paramref name="fileName"/>, or
        /// null. Used as the include fallback when the include path carries a
        /// directory prefix that does not match a registered relative path.
        /// </summary>
        public SystemVerilogCore.Projects.IVerilogItem? FindByName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;

            // Strip any directory prefix: the caller may pass
            // "include_directory/defs.sv" while the tree stores "defs.sv".
            string name = fileName;
            int slash = name.LastIndexOf('/');
            if (slash >= 0) name = name.Substring(slash + 1);

            File? found = project.SearchFile(f =>
                string.Equals(f.Name, fileName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
            return found as TextFile;
        }

        private static string Normalize(string? path) =>
            (path ?? "").Replace('\\', '/');
    }
}
