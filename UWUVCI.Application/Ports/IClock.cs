using System;

namespace UWUVCI.Application.Ports
{
    public interface IClock
    {
        DateTime UtcNow { get; }
    }
}
