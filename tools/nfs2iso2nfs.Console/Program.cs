using System;
using System.Threading.Tasks;

namespace nfs2iso2nfs.Console
{
    internal static class Program
    {
        private static async Task<int> Main(string[] args)
        {
            await new nfs2iso2nfs.Pack().Convert(args);
            return 0;
        }
    }
}
