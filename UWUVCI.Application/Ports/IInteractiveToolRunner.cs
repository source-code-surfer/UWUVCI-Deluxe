using System.Collections.Generic;

namespace UWUVCI.Application.Ports
{
    // An interactive external tool driven by scripted stdin responses (e.g. wii-vmc,
    // GetExtTypePatcher). Each line is written after an optional settle delay, matching
    // the tools' own prompted-input protocol. Headless/non-Windows hosts either drive
    // the same stdin or fail closed — a platform adapter decision.
    public sealed class InteractiveStep
    {
        public string Input { get; set; }
        public int SettleMs { get; set; }
    }

    public interface IInteractiveToolRunner
    {
        ToolResult Run(ToolInvocation invocation, IReadOnlyList<InteractiveStep> steps, int timeoutMs);
    }
}
