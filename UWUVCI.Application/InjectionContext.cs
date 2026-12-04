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
            Ports.IEnvironment environment)
        {
            FileSystem = fileSystem;
            ToolRunner = toolRunner;
            DialogService = dialogService;
            Downloader = downloader;
            Clock = clock;
            Environment = environment;
        }

        public Ports.IFileSystem FileSystem { get; }
        public Ports.IToolRunner ToolRunner { get; }
        public Ports.IDialogService DialogService { get; }
        public Ports.IDownloader Downloader { get; }
        public Ports.IClock Clock { get; }
        public Ports.IEnvironment Environment { get; }
    }
}
