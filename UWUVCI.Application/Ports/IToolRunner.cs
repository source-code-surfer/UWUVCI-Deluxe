using System.Collections.Generic;

namespace UWUVCI.Application.Ports
{
    public sealed class ToolInvocation
    {
        public string ToolId { get; set; }
        public string Executable { get; set; }
        public IReadOnlyList<string> Arguments { get; set; }
        public string WorkingDirectory { get; set; }
    }

    public sealed class ToolResult
    {
        public int ExitCode { get; set; }
        public string StandardOutput { get; set; }
        public string StandardError { get; set; }
        public bool TimedOut { get; set; }
    }

    public interface IToolRunner
    {
        ToolResult Run(ToolInvocation invocation, int timeoutMs);
    }
}
