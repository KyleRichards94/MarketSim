namespace MarketSimApi.Application.Features.Sessions.Definitions.Backplate;

// What counts as acceptable backplate art. Type is decided by MAGIC BYTES, never the client's
// file name or Content-Type header — those are caller-supplied claims, the bytes are the truth.
public static class BackplateRules
{
    public const int MaxBytes = 2 * 1024 * 1024; // 2 MB — card art, not photography.

    // Sniffs the image format from its signature; null when it isn't a supported format.
    // Returns the canonical extension the store saves under.
    public static string? SniffExtension(byte[] bytes)
    {
        if (bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            return "png";

        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "jpg";

        // WebP: "RIFF" .... "WEBP"
        if (bytes.Length >= 12
            && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
            && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
            return "webp";

        return null;
    }

    // The served Content-Type for a stored ref, from its extension.
    public static string ContentTypeFor(string imageRef)
        => imageRef.EndsWith(".png", StringComparison.Ordinal) ? "image/png"
            : imageRef.EndsWith(".jpg", StringComparison.Ordinal) ? "image/jpeg"
            : imageRef.EndsWith(".webp", StringComparison.Ordinal) ? "image/webp"
            : "application/octet-stream";
}
