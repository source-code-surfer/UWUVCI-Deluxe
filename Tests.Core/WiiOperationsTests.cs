using System;
using UWUVCI.Application;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private static void TestBuildNfs2Iso2NfsArgs()
        {
            Check(InjectionOperations.BuildNfs2Iso2NfsArgs(new WiiNfsConfig { PassThrough = false, InputIndex = 0, LR = false })
                == "-enc -homebrew -iso game.iso", "default nfs2iso2nfs args wrong.");
            Check(InjectionOperations.BuildNfs2Iso2NfsArgs(new WiiNfsConfig { PassThrough = true, InputIndex = 0, LR = false })
                == "-enc -homebrew -passthrough -iso game.iso", "passthrough flag not emitted.");
            Check(InjectionOperations.BuildNfs2Iso2NfsArgs(new WiiNfsConfig { PassThrough = false, InputIndex = 2, LR = false })
                == "-enc -homebrew -horizontal -iso game.iso", "horizontal index flag not emitted.");
            Check(InjectionOperations.BuildNfs2Iso2NfsArgs(new WiiNfsConfig { PassThrough = false, InputIndex = 0, LR = true })
                == "-enc -homebrew -lrpatch -iso game.iso", "lrpatch flag not emitted.");
        }
    }
}
