using System.Text;
using BugReporter;

namespace BugReporterTests;

[TestFixture]
public sealed class ProgramTests
{
    private static string Encode(string plainText)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText));

    [Test]
    [TestCase("SGVsbG8=", "Hello")]
    [TestCase("SGVsbG8gd29ybGQ=", "Hello world")]
    public void Base64Decode_decodes_a_valid_payload(string encoded, string expected)
    {
        Program.GetTestAccessor().Base64Decode(encoded).Should().Be(expected);
    }

    [Test]
    public void Base64Decode_trims_surrounding_whitespace()
    {
        string encoded = Encode("Hello");

        Program.GetTestAccessor().Base64Decode($"  {encoded}\r\n").Should().Be("Hello");
    }

    [Test]
    public void Base64Decode_throws_when_the_input_is_not_valid_base64()
    {
        // The executable path (args[0]) is never a valid base64 payload (issue #13505).
        string exePath = @"E:\PortableApps\PortableApps\GitExtensions-Portable-x64-7.2.1.7\BugReporter.dll";

        Action act = () => Program.GetTestAccessor().Base64Decode(exePath);

        act.Should().Throw<FormatException>();
    }

    [Test]
    public void Base64Decode_throws_when_the_input_is_empty()
    {
        Action act = () => Program.GetTestAccessor().Base64Decode("   ");

        act.Should().Throw<ArgumentException>();
    }
}
