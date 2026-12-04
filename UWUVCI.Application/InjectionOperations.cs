using System;
using System.IO;

namespace UWUVCI.Application
{
    public static class InjectionOperations
    {
        public static string ExtractBase(InjectionContext ctx, string inputPath, string consoleName)
        {
            string customBases = Path.Combine(ctx.Settings.BasePath, "CustomBases");
            if (!ctx.FileSystem.DirectoryExists(customBases))
                ctx.FileSystem.CreateDirectory(customBases);

            string outputPath = Path.Combine(customBases, $"[{consoleName}] Custom");
            int i = 0;
            while (ctx.FileSystem.DirectoryExists(outputPath))
            {
                outputPath = Path.Combine(ctx.Settings.BasePath, $"[{consoleName}] Custom_{i}");
                i++;
            }
            ctx.DecryptRunner.Decrypt(ctx.Settings.Ckey, inputPath, outputPath);
            return outputPath;
        }

        public static void CopyBase(InjectionContext ctx, string baseRomPath, string baserom, string customPath)
        {
            if (ctx.FileSystem.DirectoryExists(baseRomPath))
                ctx.FileSystem.DeleteDirectory(baseRomPath, true);

            if (baserom == "Custom")
                FileSystemOperations.CopyDirectory(ctx.FileSystem, customPath, baseRomPath, true);
            else
                FileSystemOperations.CopyDirectory(ctx.FileSystem, Path.Combine(ctx.Settings.BasePath, baserom), baseRomPath, true);
        }
    }
}
