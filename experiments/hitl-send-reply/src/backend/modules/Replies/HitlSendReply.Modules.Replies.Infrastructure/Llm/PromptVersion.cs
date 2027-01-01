using System.Security.Cryptography;
using System.Text;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// A fingerprint of the instructions given to the models: the first 12 hex digits of the SHA-256 of
/// each text, in order. Nobody has to remember to raise a number: editing an instruction changes it.
/// Line endings are normalized, so the same source gives the same version on every machine.
/// </summary>
public static class PromptVersion
{
    public static string Of(params string[] instructions)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        foreach (var text in instructions)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(text.ReplaceLineEndings("\n")));

            // A separator no instruction contains: ("ab", "c") and ("a", "bc") are different prompts.
            hash.AppendData([0]);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset())[..12];
    }
}
