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
            Ports.IProgressReporter progressReporter)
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
    }
}
