namespace UWUVCI.Application
{
    public sealed class InjectionContext
    {
        public InjectionContext(
            Ports.IFileSystem fileSystem,
            Ports.IToolRunner toolRunner,
            Ports.IDialogService dialogService,
            Ports.IDownloader downloader,
            Ports.IClock clock,
            Ports.IEnvironment environment,
            Ports.ISettingsProvider settingsProvider,
            Ports.IDecryptRunner decryptRunner,
            Ports.IProgressReporter progressReporter,
            Ports.IPackageRunner packageRunner,
            Ports.IDownloadProvider downloadProvider,
            Ports.IArchive archive,
            Ports.IJsonConfigStore jsonConfigStore,
            Ports.IInjectionConfigReader injectionConfigReader,
            Ports.IXmlConfigStore xmlConfigStore)
        {
            FileSystem = fileSystem;
            ToolRunner = toolRunner;
            DialogService = dialogService;
            Downloader = downloader;
            Clock = clock;
            Environment = environment;
            Settings = settingsProvider;
            DecryptRunner = decryptRunner;
            ProgressReporter = progressReporter;
            PackageRunner = packageRunner;
            DownloadProvider = downloadProvider;
            Archive = archive;
            JsonConfigStore = jsonConfigStore;
            InjectionConfig = injectionConfigReader;
            XmlConfigStore = xmlConfigStore;
        }

        public Ports.IFileSystem FileSystem { get; }
        public Ports.IToolRunner ToolRunner { get; }
        public Ports.IDialogService DialogService { get; }
        public Ports.IDownloader Downloader { get; }
        public Ports.IClock Clock { get; }
        public Ports.IEnvironment Environment { get; }
        public Ports.ISettingsProvider Settings { get; }
        public Ports.IDecryptRunner DecryptRunner { get; }
        public Ports.IProgressReporter ProgressReporter { get; }
        public Ports.IPackageRunner PackageRunner { get; }
        public Ports.IDownloadProvider DownloadProvider { get; }
        public Ports.IArchive Archive { get; }
        public Ports.IJsonConfigStore JsonConfigStore { get; }
        public Ports.IInjectionConfigReader InjectionConfig { get; }
        public Ports.IXmlConfigStore XmlConfigStore { get; }
    }
}
