namespace VindurMarine.Nmea0183;

/// <summary>A parsed NMEA 0183 sentence, excluding its checksum and optional line ending.</summary>
/// <param name="Prefix">The '$' or '!' sentence prefix.</param>
/// <param name="Talker">The two-character talker identifier.</param>
/// <param name="Type">The sentence type identifier.</param>
/// <param name="Delimiter">The field delimiter, currently ','.</param>
/// <param name="Fields">Sentence fields, including empty fields.</param>
public sealed record NmeaSentence(
    char Prefix,
    string Talker,
    string Type,
    char Delimiter,
    IReadOnlyList<string> Fields);
