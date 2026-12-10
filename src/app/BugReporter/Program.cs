using System.Text;
using BugReporter.Serialization;
using GitUI;
using Microsoft.VisualStudio.Threading;

namespace BugReporter;

internal static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // This form created to obtain UI synchronization context only
        using (new Form())
        {
            // Store the shared JoinableTaskContext
            ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        }

        // If an error happens before we had a chance to init the environment information
        // the call to GetInformation() from BugReporter.ShowNBug() will fail.
        // There's no perf hit calling Initialise() multiple times.
        UserEnvironmentInformation.Initialise(ThisAssembly.Git.Sha, ThisAssembly.Git.IsDirty);

        SerializableException? exception = null;

        string[] args = Environment.GetCommandLineArgs();

        // Skip the first argument (the path to the BugReporter executable), which is
        // never a base64-encoded error payload (refer to https://github.com/gitextensions/gitextensions/issues/13505).
        foreach (string arg in args.Skip(1))
        {
            string xml;
            try
            {
                xml = Base64Decode(arg);
            }
            catch (Exception ex)
            {
                exception = new(new Exception($"Failed to decode the error payload\r\n{arg}", ex));
                continue;
            }

            try
            {
                exception = SerializableException.FromXmlString(xml);
            }
            catch (Exception ex)
            {
                exception = new(new Exception($"Failed to decode/parse error payload\r\n{xml}", ex));
            }
        }

        // No specific info extracted from these exceptions
        string exceptionInfo = "";
        exception ??= new(new Exception("Missing error payload"));

        new BugReportForm().ShowDialog(owner: null, exception, exceptionInfo, UserEnvironmentInformation.GetInformation(), canIgnore: true, showIgnore: false, focusDetails: false);
    }

    private static string Base64Decode(string base64EncodedData)
    {
        // Trim any surrounding whitespace (e.g. a trailing newline) before decoding
        // so that a valid payload is not rejected because of extra characters.
        string normalized = base64EncodedData.Trim();

        if (normalized.Length == 0)
        {
            throw new ArgumentException("The base64-encoded error payload is empty", nameof(base64EncodedData));
        }

        // Convert.FromBase64String throws a FormatException for invalid input (e.g. a
        // file path); Main() catches it and reports a clear message instead of crashing
        // (refer to https://github.com/gitextensions/gitextensions/issues/13505).
        byte[] base64EncodedBytes = Convert.FromBase64String(normalized);
        return Encoding.UTF8.GetString(base64EncodedBytes);
    }

    internal static TestAccessor GetTestAccessor() => new();

    internal readonly struct TestAccessor
    {
        public string Base64Decode(string base64EncodedData) => Program.Base64Decode(base64EncodedData);
    }
}
