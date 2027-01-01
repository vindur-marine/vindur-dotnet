// Adapted for Vindur. Copyright 2026–2027 the original contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea0183;

namespace VindurMarine.Nmea0183.Tests;

public sealed class Nmea0183CodecTests
{
    [Theory]
    [InlineData("A", "41")]
    [InlineData("PAPB", "03")]
    [InlineData("GPGGA,123519,4807.038,N,01131.000,E,1,08,0.9,545.4,M,46.9,M,,", "47")]
    public void Checksum_is_uppercase_two_digit_xor(string body, string expected)
    {
        Nmea0183Codec.Checksum(body).Should().Be(expected);
    }

    [Fact]
    public void Sentence_composes_fields_and_checksum_without_crlf()
    {
        Nmea0183Codec.Sentence("II", "RMC", "123519", "A")
            .Should().Be("$IIRMC,123519,A*10");
    }

    [Fact]
    public void Sentence_renders_null_fields_as_empty()
    {
        Nmea0183Codec.Sentence("II", "DPT", "12.3", null)
            .Should().StartWith("$IIDPT,12.3,*");
    }

    [Theory]
    [InlineData("$GPGGA,123519,4807.038,N,01131.000,E,1,08,0.9,545.4,M,46.9,M,,*47")]
    [InlineData("$GPGLL,4916.45,N,12311.12,W,225444,A*31")]
    public void TryParse_reads_standard_sentence_and_preserves_empty_fields(string line)
    {
        Nmea0183Codec.TryParse(line, out var sentence).Should().BeTrue();
        sentence.Should().NotBeNull();
        sentence!.Prefix.Should().Be('$');
        sentence.Talker.Should().Be(line[1..3]);
        sentence.Type.Should().Be(line[3..6]);
        sentence.Delimiter.Should().Be(',');
        Nmea0183Codec.Sentence(sentence).Should().Be(line);
    }

    [Fact]
    public void TryParse_accepts_lowercase_checksum_and_optional_crlf()
    {
        const string line = "$GPRMC*4b\r\n";

        Nmea0183Codec.TryParse(line, out var sentence).Should().BeTrue();
        sentence!.Talker.Should().Be("GP");
        sentence.Type.Should().Be("RMC");
        Nmea0183Codec.Sentence(sentence).Should().Be("$GPRMC*4B");
    }

    [Fact]
    public void TryParse_accepts_bang_prefix_and_round_trips_it()
    {
        const string line = "!AIVDM,1,1,,A*16";

        Nmea0183Codec.TryParse(line, out var sentence).Should().BeTrue();
        sentence!.Prefix.Should().Be('!');
        sentence.Talker.Should().Be("AI");
        sentence.Type.Should().Be("VDM");
        sentence.Fields.Should().Equal("1", "1", "", "A");
        Nmea0183Codec.Sentence(sentence).Should().Be(line);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("$GPRMC,123519,A")]
    [InlineData("$GPRMC,123519,A*4")]
    [InlineData("$GPRMC,123519,A*4B7")]
    [InlineData("$GPRMC,123519,A*4G")]
    [InlineData("$GPRMC,123519,A*00")]
    [InlineData("$GPRMC,123519,A*4B\r")]
    [InlineData("$GPRMC,123519,A*4B\n")]
    [InlineData("$GPRMC,123519,A*4B\r\nextra")]
    [InlineData("$GPRMC,12\n3519,A*4B")]
    [InlineData("$GPRMC,123519,A*4B*00")]
    [InlineData("$GPRMC,123519,A,,*00,extra")]
    [InlineData("$GPRMC,123519,A*4B\r\n\r\n")]
    [InlineData("$GPRMC,123519,A*4B ")]
    [InlineData("$GP,123519,A*00")]
    [InlineData("$1PRMC,123519,A*00")]
    [InlineData("$GＰRMC,123519,A*00")]
    [InlineData("#GPRMC,123519,A*00")]
    public void TryParse_rejects_malformed_or_non_ascii_sentences(string? line)
    {
        Nmea0183Codec.TryParse(line, out var sentence).Should().BeFalse();
        sentence.Should().BeNull();
    }

    [Fact]
    public void TryParse_rejects_invalid_addresses_even_with_a_valid_checksum()
    {
        foreach (var address in new[] { "GP", "GPX", "GPRMCX", "1PRMC", "GＰRMC", "GP/RMC", "GP RMC" })
        {
            var line = $"${address}*{Nmea0183Codec.Checksum(address)}";
            Nmea0183Codec.TryParse(line, out var sentence).Should().BeFalse(address);
            sentence.Should().BeNull();
        }
    }

    [Fact]
    public void Fields_cannot_embed_a_new_record_or_an_extra_field()
    {
        foreach (var field in new[] { "A\r\n$GPRMC", "A*00", "1,2", "Å" })
        {
            var compose = () => Nmea0183Codec.Sentence("II", "RMC", field);
            compose.Should().Throw<ArgumentException>();
        }
    }

    [Fact]
    public void TryParse_rejects_ascii_control_characters_even_with_a_valid_checksum()
    {
        const string body = "GPRMC,12\u00013519,A";
        var line = $"${body}*{Nmea0183Codec.Checksum(body)}";

        Nmea0183Codec.TryParse(line, out var sentence).Should().BeFalse();
        sentence.Should().BeNull();
    }

    [Fact]
    public void Sentence_with_prefix_can_compose_bang_prefixed_message()
    {
        var line = Nmea0183Codec.Sentence('!', "AI", "VDM", "1", "1", "", "A");

        Nmea0183Codec.TryParse(line, out var sentence).Should().BeTrue();
        sentence!.Prefix.Should().Be('!');
        sentence.Fields.Should().Equal("1", "1", "", "A");
    }

    [Fact]
    public void Size_limit_reserves_two_bytes_for_the_transport_terminator()
    {
        var field = new string('A', 70);
        var full = Nmea0183Codec.Sentence("II", "TXT", field);
        full.Should().HaveLength(80);
        Nmea0183Codec.TryParse(full + "\r\n", out _).Should().BeTrue();

        var body = "IITXT," + field + "A";
        var oversized = $"${body}*{Nmea0183Codec.Checksum(body)}";
        Nmea0183Codec.TryParse(oversized, out _).Should().BeFalse();
        Nmea0183Codec.TryParse(oversized + "\r\n", out _).Should().BeFalse();
        var compose = () => Nmea0183Codec.Sentence("II", "TXT", field + "A");
        compose.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(90.1)]
    [InlineData(-90.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Latitude_rejects_values_outside_the_globe(double invalid)
    {
        var format = () => Nmea0183Codec.Latitude(invalid);
        format.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(180.1)]
    [InlineData(-180.1)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    public void Longitude_rejects_values_outside_the_globe(double invalid)
    {
        var format = () => Nmea0183Codec.Longitude(invalid);
        format.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Coordinate_limits_are_valid()
    {
        Nmea0183Codec.Latitude(-90).Should().Be(("9000.000", "S"));
        Nmea0183Codec.Longitude(180).Should().Be(("18000.000", "E"));
    }

    [Fact]
    public void Latitude_formats_degrees_minutes_and_hemisphere()
    {
        Nmea0183Codec.Latitude(48.1173).Should().Be(("4807.038", "N"));
        Nmea0183Codec.Latitude(-33.8688).Should().Be(("3352.128", "S"));
    }

    [Fact]
    public void Longitude_formats_degrees_minutes_and_hemisphere()
    {
        Nmea0183Codec.Longitude(11.516667).Should().Be(("01131.000", "E"));
        Nmea0183Codec.Longitude(-123.1856).Should().Be(("12311.136", "W"));
    }

    [Fact]
    public void Coordinates_carry_rounded_minutes_into_degrees()
    {
        Nmea0183Codec.Latitude(12.9999999).field.Should().Be("1300.000");
        Nmea0183Codec.Longitude(123.9999999).field.Should().Be("12400.000");
    }

    [Fact]
    public void Time_and_date_format_as_utc()
    {
        var local = new DateTimeOffset(2021, 6, 1, 14, 35, 19, 123, TimeSpan.FromHours(2));

        Nmea0183Codec.Time(local).Should().Be("123519.12");
        Nmea0183Codec.Date(local).Should().Be("010621");
    }

    [Fact]
    public void Fixed_formats_invariant_fixed_decimals()
    {
        Nmea0183Codec.Fixed(22.44, 1).Should().Be("22.4");
        Nmea0183Codec.Fixed(5.0, 2).Should().Be("5.00");
    }
}
