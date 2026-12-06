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

            Check(InjectionOperations.BuildWitCopyArgs("/tmp/TempBase", "/tmp/game.iso")
                == "copy \"/tmp/TempBase\" --DEST \"/tmp/game.iso\" -ovv --links --iso", "wit copy args wrong.");
            Check(InjectionOperations.BuildWitExtractArgs("/tmp/game.iso", "/tmp/TIKTMD")
                == "extract \"/tmp/game.iso\" --psel data --files +tmd.bin --files +ticket.bin --DEST \"/tmp/TIKTMD\" -vv1", "wit extract args wrong.");

            Check(InjectionOperations.BuildWstrtPatchArgs("sys/main.dol", new[] { "a.gct", "b.gct" })
                == "patch \"sys/main.dol\" --add-section \"a.gct\" --add-section \"b.gct\"", "wstrt patch args wrong.");
        }
    }
}
