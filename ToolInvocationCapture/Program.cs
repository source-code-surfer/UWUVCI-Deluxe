using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace UWUVCI.Tools.Capture
{
    // Captures the invocation contract of an external tool so it can be replayed/compared when porting (M4).
    // Usage: ToolInvocationCapture <tool-id> <executable> [arguments...]
    // Output: <tool-id>.invocation.json in the current directory.
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("Usage: ToolInvocationCapture <tool-id> <executable> [arguments...]");
                return 2;
            }

            string id = args[0];
            string executable = args[1];
            var arguments = args.Skip(2).ToArray();
            string cwd = Directory.GetCurrentDirectory();

            var startInfo = new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = cwd,
                CreateNoWindow = true
            };
            foreach (string a in arguments)
                startInfo.ArgumentList.Add(a);

            var env = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
                env[(string)entry.Key] = (string)entry.Value;

            var contract = new InvocationContract
            {
                id = id,
                executable = executable,
                arguments = arguments,
                workingDirectory = cwd,
                environment = env,
                capturedAtUtc = DateTime.UtcNow.ToString("o")
            };

            var sw = Stopwatch.StartNew();
            using (var process = new Process { StartInfo = startInfo })
            {
                try
                {
                    if (!process.Start())
                    {
                        contract.outcome = "start_failed";
                        Write(contract);
                        return 1;
                    }
                }
                catch (Exception ex)
                {
                    contract.outcome = "start_exception";
                    contract.error = ex.ToString();
                    Write(contract);
                    return 1;
                }

                string stdout = process.StandardOutput.ReadToEnd();
                string stderr = process.StandardError.ReadToEnd();
                process.WaitForExit();
                sw.Stop();

                contract.exitCode = process.ExitCode;
                contract.stdout = stdout;
                contract.stderr = stderr;
                contract.elapsedMs = sw.ElapsedMilliseconds;
                contract.outcome = process.ExitCode == 0 ? "success" : "non_zero_exit";
            }

            Write(contract);
            return contract.exitCode;
        }

        private static void Write(InvocationContract contract)
        {
            string path = contract.id + ".invocation.json";
            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(contract, options));
            Console.Error.WriteLine($"Wrote {path}");
        }
    }

    internal sealed class InvocationContract
    {
        public string id { get; set; }
        public string executable { get; set; }
        public string[] arguments { get; set; }
        public string workingDirectory { get; set; }
        public SortedDictionary<string, string> environment { get; set; }
        public string capturedAtUtc { get; set; }
        public int exitCode { get; set; }
        public string stdout { get; set; }
        public string stderr { get; set; }
        public long elapsedMs { get; set; }
        public string outcome { get; set; }
        public string error { get; set; }
    }
}
