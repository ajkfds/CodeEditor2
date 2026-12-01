using Avalonia.Threading;
using CodeEditor2.Tools;

//using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace CodeEditor2.Data
{
    /// <summary>
    /// Project item object. 
    /// It is associated with a specific folder and treats the files/folders under that folder as project items. 
    /// It maintains the setup for each project and has the functionality to save the project's setup to a JSON file.
    /// </summary>
    public class Project : Folder, SystemVerilogCore.Projects.IVerilogProject
    {
        [SetsRequiredMembers]
        protected Project(string name, string rootPath, string relativePath) : base()
        {
            Name = name;
            RootPath = rootPath;
            RelativePath = relativePath;
            Project = this;
            FileClassify = new FileClassify(this);
            ParseRuleDefinition = new ParseRuleDefinition(this);
            ParseRule = new ParseRule(this);
        }

        public Dictionary<string, ProjectProperty> ProjectProperties = new Dictionary<string, ProjectProperty>();

        // ---- SystemVerilogCore.Projects.IVerilogProject -------------------
        // The parser works against this UI-free view of a project so it does
        // not have to reference this assembly. A project is "the root of an
        // item tree plus its settings" from the parser's point of view.

        /// <summary>
        /// The project's parser settings, or null when the parser plugin has not
        /// registered any for this project.
        ///
        /// <para>
        /// Resolved by asking each registered property whether it is the parser
        /// settings, rather than by looking up the plugin's id: this assembly
        /// must not reference the plugin (the dependency runs the other way).
        /// </para>
        /// </summary>
        SystemVerilogCore.Projects.IVerilogProjectSettings?
            SystemVerilogCore.Projects.IVerilogProject.Settings
        {
            get
            {
                foreach (ProjectProperty property in ProjectProperties.Values)
                {
                    if (property is SystemVerilogCore.Projects.IVerilogProjectSettings settings)
                    {
                        return settings;
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// The root of this project's item tree.
        /// </summary>
        SystemVerilogCore.Projects.IVerilogItemTree
            SystemVerilogCore.Projects.IVerilogProject.Items => ProjectItemTreeInstance;

        private ProjectItemTree? projectItemTree;

        /// <summary>
        /// Resolves a project by name for <c>// @project &lt;name&gt;</c>
        /// references. Looks in the editor's process-wide project registry.
        /// </summary>
        SystemVerilogCore.Projects.IVerilogProject?
            SystemVerilogCore.Projects.IVerilogProject.ResolveProject(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return Global.Projects.TryGetValue(name, out Project? found) ? found : null;
        }

        /// <summary>
        /// Forwards the parser's informational log lines to the editor's log
        /// view. The parser only sees the contract, so it no longer has to call
        /// <see cref="Controller.AppendLog"/> (which does not exist in a
        /// headless host).
        /// </summary>
        SystemVerilogCore.Parsing.IVerilogDiagnosticLog?
            SystemVerilogCore.Projects.IVerilogProject.Log => LogSink;

        /// <summary>
        /// The factory that creates include instances for the parser.
        ///
        /// <para>
        /// The include wrapper is a plugin concept (the Verilog plugin's
        /// <c>VerilogHeaderInstance</c>), so this assembly cannot create one: the
        /// dependency runs the other way. The plugin installs a factory here
        /// through <see cref="IncludeFileFactoryFactory"/>, which is the same
        /// pattern as <see cref="MessageNodeFactory"/>.
        /// </para>
        /// </summary>
        SystemVerilogCore.Documents.IVerilogIncludeFileFactory?
            SystemVerilogCore.Projects.IVerilogProject.IncludeFileFactory =>
            IncludeFileFactoryFactory?.Invoke(this);

        /// <summary>
        /// Installs the include-instance factory. Set by the parser plugin at
        /// registration time; null when no parser plugin is loaded, in which case
        /// the parser reports includes as unresolved.
        /// </summary>
        public static Func<Project, SystemVerilogCore.Documents.IVerilogIncludeFileFactory?>?
            IncludeFileFactoryFactory { get; set; }

        private EditorDiagnosticLog? logSink;

        private EditorDiagnosticLog LogSink => logSink ??= new EditorDiagnosticLog();

        /// <summary>
        /// Adapts this project's item tree to the parser-facing search
        /// surface. Created on first use.
        /// </summary>
        private SystemVerilogCore.Projects.IVerilogItemTree ProjectItemTreeInstance =>
            projectItemTree ??= new ProjectItemTree(this);

        /// <summary>
        /// The UI-free item tree of this project: the tree the parser and the
        /// hierarchy rules operate on.
        ///
        /// <para>
        /// <b>Why the editor needs one.</b> The hierarchy's CONTENT - which
        /// children a file has, which instantiation becomes which node, when an
        /// existing node can be reused - is decided by
        /// <see cref="SystemVerilogCore.Data.VerilogTreeBuilder"/> and applied by
        /// <see cref="SystemVerilogCore.Data.VerilogTreeUpdater"/>, both of which
        /// work on <see cref="SystemVerilogCore.Data.VerilogItem"/>. The editor's
        /// own <see cref="Item"/> tree cannot serve as that input (it is a
        /// different type), so the project keeps the UI-free tree and each file
        /// mirrors its children into its own <see cref="Item.Items"/> for the
        /// UI (see <c>VerilogFile.UpdateAsync</c>).
        /// </para>
        ///
        /// <para>
        /// This is the same tree the language server builds, so both hosts now
        /// walk one structure instead of two implementations of the same rules.
        /// </para>
        /// </summary>
        public SystemVerilogCore.Data.VerilogItemProject VerilogTree { get; } = new();

        /// <summary>
        /// Points <see cref="VerilogTree"/> at this project, so the parser and
        /// the include resolution find the same settings and root the editor
        /// uses. Called once the root path is known.
        /// </summary>
        public void SyncVerilogTree()
        {
            VerilogTree.Name = Name;
            VerilogTree.RootPath = RootPath;
            foreach (ProjectProperty property in ProjectProperties.Values)
            {
                if (property is SystemVerilogCore.Projects.IVerilogProjectSettings settings)
                {
                    VerilogTree.Settings = settings;
                    break;
                }
            }
            VerilogTree.ProjectResolver = name =>
                Global.Projects.TryGetValue(name, out Project? found) ? found.VerilogTree : null;
            VerilogTree.Log = LogSink;
            VerilogTree.IncludeFileFactory = IncludeFileFactoryFactory?.Invoke(this);
        }
        /// <summary>
        /// Root folder the project's relative paths are resolved against.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Settable (not init-only) because a headless host learns the root
        /// AFTER the project object exists: the LSP server creates its project
        /// before <c>initialize</c> delivers the workspace folders, so an
        /// init-only value stayed at a placeholder and every
        /// <see cref="GetAbsolutePath"/> / <see cref="GetRelativePath"/> call
        /// produced a path under the wrong directory.
        /// </para>
        /// <para>
        /// Changing the root re-reads <c>.fileClassify</c>: the file is resolved
        /// against the root, so the one loaded at construction time (against the
        /// placeholder) is the wrong file, or none at all. Without this the
        /// classification was silently empty in the LSP host, and a file that
        /// should be parsed as, say, a Verilog header was parsed as a plain
        /// Verilog file.
        /// </para>
        /// </remarks>
        public required string RootPath
        {
            get => rootPath;
            set
            {
                if (string.Equals(rootPath, value, StringComparison.OrdinalIgnoreCase)) return;
                rootPath = value;
                FileClassify?.Refresh();
            }
        }

        private string rootPath = string.Empty;

        public bool LocalFileCasheEnable { get; set; } = false;
        public string LocalFileCashePath { get; set; } = @"c:\temp";
        public string PasswordHash { get; set; } = "";

        public Setup CreateSetup()
        {
            Setup setup = new Setup(this);
            return setup;
        }

        /// <summary>
        /// Writes every project's settings to <c>.setup.yaml</c> in its root.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <c>.setup.yaml</c> is the primary form of the settings: the file lives
        /// with the sources, so a workspace opened in the editor and the same
        /// workspace opened in VS Code parse identically. The solution file keeps
        /// its own copy for the editor's history / bookkeeping, but this is what a
        /// checkout carries.
        /// </para>
        /// <para>
        /// A project whose root is unknown (not yet loaded from disk) is skipped:
        /// there is nowhere to write.
        /// </para>
        /// </remarks>
        public static void SaveSetupFiles()
        {
            foreach (Project project in Global.Projects.Values)
            {
                if (string.IsNullOrEmpty(project.RootPath)) continue;
                if (!System.IO.Directory.Exists(project.RootPath)) continue;

                foreach (ProjectProperty property in project.ProjectProperties.Values)
                {
                    if (property is not SystemVerilogCore.Projects.IVerilogSetupFileSettings settings) continue;

                    settings.SaveSetupFile(project.RootPath, out string? errorMessage);
                    if (errorMessage != null)
                    {
                        project.LogSink?.WriteWarning(
                            "setup: " + SystemVerilogCore.Verilog.VerilogProjectSettings.SetupFileName
                            + ": " + errorMessage);
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// Reads <c>.setup.yaml</c> from this project's root into its settings.
        /// </summary>
        /// <remarks>
        /// Called once the root is known (at load), before the files are parsed, so
        /// the first parse already uses the workspace's configuration.
        /// </remarks>
        public void LoadSetupFile()
        {
            if (string.IsNullOrEmpty(RootPath)) return;

            foreach (ProjectProperty property in ProjectProperties.Values)
            {
                if (property is not SystemVerilogCore.Projects.IVerilogSetupFileSettings settings) continue;

                settings.LoadSetupFile(RootPath, out string? errorMessage);
                if (errorMessage != null)
                {
                    LogSink?.WriteWarning(
                        "setup: " + SystemVerilogCore.Verilog.VerilogProjectSettings.SetupFileName
                        + ": " + errorMessage);
                }
                break;
            }
        }

        public FileClassify FileClassify { get; set; }
        public ParseRuleDefinition ParseRuleDefinition { get; set; }
        public ParseRule ParseRule { get; set; }

        /// <summary>
        /// 指定されたファイルに適用されるParseRuleを取得
        /// </summary>
        /// <param name="relativePath">ファイルの相対パス</param>
        /// <param name="defaultRule">デフォルトのRule名</param>
        /// <returns>適用するParseRuleDefinition.Rule（見つからない場合はnull）</returns>
        public ParseRuleDefinition.Rule? GetParseRule(string relativePath, string? defaultRule = null)
        {
            // .parseRuleファイルからRule名を取得
            string? ruleName = null;
            if (ParseRule.HasDefinition())
            {
                ruleName = ParseRule.GetParseRule(relativePath, defaultRule);
            }

            // Rule名が取得できなかった場合はデフォルトを使用
            if (string.IsNullOrEmpty(ruleName))
            {
                ruleName = defaultRule;
            }

            // Rule名が取得できれば、定義からオプションを取得
            if (!string.IsNullOrEmpty(ruleName) && ParseRuleDefinition.HasDefinition())
            {
                return ParseRuleDefinition.GetRule(ruleName);
            }

            return null;
        }

        // setup object to convert project to json file
        public class Setup
        {
            [JsonConstructor]
            public Setup() { }

            [SetsRequiredMembers]
            public Setup(Project project)
            {
                this.RootPath = project.RootPath;
                this.Name = project.Name;
                this.LocalFileCasheEnable = project.LocalFileCasheEnable;
                this.LocalFileCashePath = project.LocalFileCashePath;
                this.ProjectProperties.Clear();
                foreach (var projectProperty in project.ProjectProperties)
                {
                    // Settings that live in .setup.yaml are NOT written here as
                    // well: one value in two files is how they drift apart. The
                    // file sits next to the sources, so it is what a checkout
                    // carries and what the VS Code host (which has no solution
                    // file) reads.
                    //
                    // Properties without a .setup.yaml form (another plugin's own
                    // settings) are still written here, so nothing loses its
                    // storage.
                    if (projectProperty.Value is SystemVerilogCore.Projects.IVerilogSetupFileSettings) continue;

                    this.ProjectProperties.Add(projectProperty.Key, projectProperty.Value.CreateSetup());
                }
            }

            [JsonInclude]
            public required string Name;
            [JsonInclude]
            public required string RootPath;
            [JsonInclude]
            public bool LocalFileCasheEnable = false;
            [JsonInclude]
            public string LocalFileCashePath = "";


            [JsonInclude]
            public Dictionary<string, ProjectProperty.Setup> ProjectProperties = new Dictionary<string, ProjectProperty.Setup>();
        }

        public static async Task<Project> CreateAsync(string rootPath)
        {
            string path;
            if (rootPath.EndsWith(System.IO.Path.DirectorySeparatorChar))
            {
                path = rootPath;
            }
            else
            {
                path = rootPath + System.IO.Path.DirectorySeparatorChar;
            }
            string? actualPath = System.IO.Path.GetDirectoryName(path);
            if (actualPath == null) throw new Exception();
            if (!System.IO.Directory.Exists(actualPath))
            {
                throw new Exception();
            }

            string name;
            if (actualPath.Contains(Path.DirectorySeparatorChar))
            {
                name = actualPath.Substring(actualPath.LastIndexOf(Path.DirectorySeparatorChar) + 1);
            }
            else
            {
                name = actualPath;
            }

            Project project = new Project(name, actualPath, "");

            await initProjectAsync(project, null);
            return project;
        }

        public static async Task<Project> CreateAsync(Setup setup)
        {
            Project? project = null;
            //if (System.IO.File.Exists(cashePath))
            //{
            //    project = Deserialize(cashePath) as Project;
            //}

            if (project == null)
            {
                project = new Project(setup.Name, setup.RootPath, "");
            }

            project.LocalFileCasheEnable = setup.LocalFileCasheEnable;
            project.LocalFileCashePath = setup.LocalFileCashePath;
            await initProjectAsync(project, setup);
            return project;
        }

        public FileTypes.FileType? GetFileType(string relativePath)
        {
            // check registered filetype
            string? fileTypeKey = null;
            foreach (var fileType in Global.FileTypes)
            {
                if (fileType.Value.IsThisFileType(relativePath, this))
                {
                    fileTypeKey = fileType.Key;
                }
            }

            if (FileClassify.HasDefinition())
            {
                fileTypeKey = FileClassify.GetFileType(relativePath, fileTypeKey);
            }

            if (fileTypeKey != null && Global.FileTypes.ContainsKey(fileTypeKey))
            {
                FileTypes.FileType fileType = Global.FileTypes[fileTypeKey];
                return fileType;
            }
            return null;
        }

        public static Action<Project, Setup?>? Created;
        private static async Task initProjectAsync(Project project, Setup? setup)
        {
            if (Created != null) Created(project, setup);
            //            project.startFileSystemWatcher();

            // .setup.yaml is the primary form of the settings: read it before the
            // first parse so the workspace's configuration applies from the start.
            // A solution-file setup (the editor's history) has already been applied
            // by ProjectProperty's constructor; the file wins because it is what a
            // checkout carries.
            project.LoadSetupFile();

            await project.UpdateAsync();
//            await DataAccess.UpdateFieSystemInfoAsync(project);
        }

        public async Task InitializeSubItemsAsync()
        {
            var node = await FileIO.GetFileTree(GetAbsolutePath(RelativePath));

        }

        public override void Dispose()
        {
            stopFileSystemWatcher();
            base.Dispose();
        }

        private void stopFileSystemWatcher()
        {
            if (fileSystemWatcher == null) return;
            fileSystemWatcher.EnableRaisingEvents = false;
            fileSystemWatcher.Dispose();
            fileSystemWatcher = null;
        }


        public List<string> ignoreList = new List<string>();



        // path control
        public string GetAbsolutePath(string relativePath)
        {
            string basePath = RootPath;
            if (!basePath.EndsWith(Path.DirectorySeparatorChar)) basePath += Path.DirectorySeparatorChar;
            string filePath = relativePath;

            basePath = basePath.Replace("%", "%25");
            filePath = filePath.Replace("%", "%25");

            Uri u1 = new Uri(basePath);
            Uri u2 = new Uri(u1, filePath);
            string absolutePath = u2.LocalPath;
            absolutePath = absolutePath.Replace("%25", "%");

            return absolutePath;
        }

        public string GetCahsePath(string relativePath)
        {
            string basePath = LocalFileCashePath;
            if (!basePath.EndsWith(Path.DirectorySeparatorChar)) basePath += Path.DirectorySeparatorChar;
            basePath += Name + Path.DirectorySeparatorChar;

            string filePath = relativePath;

            basePath = basePath.Replace("%", "%25");
            filePath = filePath.Replace("%", "%25");

            Uri u1 = new Uri(basePath);
            Uri u2 = new Uri(u1, filePath);
            string cashePath = u2.LocalPath;
            cashePath = cashePath.Replace("%25", "%");

            return cashePath;
        }
        public string GetRelativePathFromCashePath(string cashePath)
        {
            string basePath = LocalFileCashePath;
            if (!basePath.EndsWith(Path.DirectorySeparatorChar)) basePath += Path.DirectorySeparatorChar;
            basePath += Name + Path.DirectorySeparatorChar;

            Uri u1 = new Uri(basePath);
            Uri u2 = new Uri(cashePath);
            Uri relativeUri = u1.MakeRelativeUri(u2);
            string relativePath = Uri.UnescapeDataString(relativeUri.ToString());

            relativePath = relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar);
            return relativePath;
        }

        public string GetRelativePath(string fullPath)
        {
            string basePath = RootPath;
            if (!basePath.EndsWith(Path.DirectorySeparatorChar)) basePath += Path.DirectorySeparatorChar;
            Uri u1 = new Uri(basePath);
            Uri u2 = new Uri(fullPath);
            Uri relativeUri = u1.MakeRelativeUri(u2);
            string relativePath = Uri.UnescapeDataString(relativeUri.ToString());

            relativePath = relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar);
            return relativePath;
        }

        /// <summary>
        /// パスを分解してItems経路を辿り、対象のファイル/フォルダを取得する。
        /// </summary>
        /// <param name="relativePath">relative path from the project root</param>
        /// <returns>the item at the path, or null if not found</returns>
        public Item? GetItemHierarchy(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return this;

            // Split on both separators and drop empty segments (handles "a//b", leading/trailing separators)
            string[] segments = relativePath.Split(
                new char[] { '/', '\\', System.IO.Path.DirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);

            Item current = this;
            foreach (string segment in segments)
            {
                // "." means the current item, nothing to move
                if (segment == ".") continue;
                // climbing above the project root is not supported
                if (segment == "..") return null;

                if (!current.Items.TryGetValue(segment, out Item? item)) return null;
                if (item == null) return null;
                current = item;
            }
            return current;
        }


        // file system watcher ////////////////////////////////////////////////////////////////////////////
        // detect file change and raise events

        #region FileSystemWatcher

        private readonly int _debounceMilliseconds = 500;
        private readonly ConcurrentDictionary<string, System.Threading.Timer> _timers = new();

        private System.Threading.Timer? changeDebounceTimer;
        protected FileSystemWatcher? fileSystemWatcher;
        protected void startFileSystemWatcher()
        {
            return;
            fileSystemWatcher = new FileSystemWatcher();
            fileSystemWatcher.Path = RootPath;
            if (System.OperatingSystem.IsWindows())
            {
                fileSystemWatcher.NotifyFilter =
                    NotifyFilters.LastWrite
                    | NotifyFilters.FileName
                    | NotifyFilters.DirectoryName;
            }
            fileSystemWatcher.Filter = "";
            fileSystemWatcher.IncludeSubdirectories = true;

            //            fileSystemWatcher.Created += FileSystemWatcher_Created;
            fileSystemWatcher.Changed += FileSystemWatcher_Changed;
            fileSystemWatcher.Renamed += FileSystemWatcher_Renamed;
            fileSystemWatcher.Deleted += FileSystemWatcher_Changed;

            fileSystemWatcher.EnableRaisingEvents = true;
            changeDebounceTimer = new System.Threading.Timer(FileChanged, null, Timeout.Infinite, Timeout.Infinite);
        }


        private void FileSystemWatcher_Changed(object sender, FileSystemEventArgs e)
        {
            if (e.FullPath.Contains(System.IO.Path.DirectorySeparatorChar + ".git" + System.IO.Path.DirectorySeparatorChar)) return;
            if (e.FullPath.Contains(System.IO.Path.DirectorySeparatorChar + ".cashe" + System.IO.Path.DirectorySeparatorChar)) return;

            string filePath = e.FullPath;

            // パスをキーにしてタイマーを取得または新規作成
            _timers.AddOrUpdate(
                filePath,
                // 新規作成時：タイマーをセット
                path => new System.Threading.Timer(FileChanged, path, _debounceMilliseconds, Timeout.Infinite),
                // 既存時：時間をリセット（デバウンス）
                (path, existingTimer) =>
                {
                    existingTimer.Change(_debounceMilliseconds, Timeout.Infinite);
                    return existingTimer;
                }
            );
        }

        private void FileSystemWatcher_Renamed(object sender, RenamedEventArgs e)
        {
        }

        /// <summary>
        /// True when <paramref name="path"/> is a project settings file
        /// (<c>.setup.yaml</c>).
        /// </summary>
        /// <remarks>
        /// Matched by name rather than by path: the settings file lives at the
        /// project root, but the watcher also sees nested files and the check is
        /// only ever asked about a change the watcher reported.
        /// </remarks>
        private static bool IsSetupFilePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            return string.Equals(
                System.IO.Path.GetFileName(path),
                SystemVerilogCore.Verilog.VerilogProjectSettings.SetupFileName,
                StringComparison.OrdinalIgnoreCase);
        }


        private void FileChanged(object? state)
        {
            string? filePath = state as string;
            if (string.IsNullOrEmpty(filePath)) return;

            try
            {
                // The settings file is not a source file: it changes what the next
                // parse means (severities, system task tables), so it is re-read
                // here instead of being handed to PostStatusCheck.
                if (IsSetupFilePath(filePath))
                {
                    Controller.AppendLog(filePath + " changed");
                    LoadSetupFile();
                    return;
                }

                Controller.AppendLog(filePath + " changed");
                string relativePath = GetRelativePath(filePath);
                Data.File? file = GetItem(relativePath) as Data.File;
                if (file == null) return;
                Data.ITextFile? textFile = file as Data.ITextFile;
                if (textFile == null) return;
                Dispatcher.UIThread.Post(() => textFile.PostStatusCheck());
            }
            catch
            {
                if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
            }
        }
        //private async Task fileChaned(Data.ITextFile textFile)
        //{
        //    await textFile.UpdateAsync();
        //}

        //private void FileDeleted(object sender, FileSystemEventArgs e)
        //{
        //    Controller.AppendLog(e.Name + " deleted");
        //    string relativePath = GetRelativePath(e.FullPath);
        //    Data.File? file = GetItem(relativePath) as Data.File;
        //    if (file == null) return;
        //    file.IsDeleted = true;
        //    Data.ITextFile? textFile = file as Data.ITextFile;
        //    if (textFile == null) return;
        //    Dispatcher.UIThread.Post(() => fileChaned(textFile));
        //}
        #endregion


    }
}
