using VindurMarine.YachtDevices;

namespace VindurMarine.YachtDevices.Tests;

public class RawCodecTests
{
    [Theory]
    [InlineData("19F51323 01", 0x19F51323u, new byte[] { 0x01 })]
    [InlineData("01:03:04.005 R 19F51323 01 02", 0x19F51323u, new byte[] { 0x01, 0x02 })]
    [InlineData("23:59:59.999 T 1fFfFFFF FF 7f", 0x1FFFFFFFu, new byte[] { 0xFF, 0x7F })]
    public void Parses_raw_records(string line, uint expectedCanId, byte[] expectedData)
    {
        var parsed = RawCodec.TryParse(line, out var record);

        parsed.Should().BeTrue();
        record.CanId.Should().Be(expectedCanId);
        record.Data.Should().Equal(expectedData);
    }

    [Fact]
    public void Preserves_timestamp_and_direction_and_accepts_final_crlf()
    {
        RawCodec.TryParse("01:03:04.005 R 19F51323 01 02\r\n", out var record).Should().BeTrue();

        record.Timestamp.Should().Be("01:03:04.005");
        record.Direction.Should().Be('R');
    }

    [Fact]
    public void Preserves_transmit_records_instead_of_filtering_echoes()
    {
        RawCodec.TryParse("01:03:04.005 T 19F51323 01", out var record).Should().BeTrue();

        record.Direction.Should().Be('T');
        record.Data.Should().Equal(0x01);
    }

    [Fact]
    public void Accepts_repeated_spaces_between_fields()
    {
        RawCodec.TryParse("01:03:04.005   R  19F51323   01  02", out var record).Should().BeTrue();

        record.CanId.Should().Be(0x19F51323u);
        record.Data.Should().Equal(0x01, 0x02);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("garbage 19F51323 01")]
    [InlineData("19F51323")]
    [InlineData("19F5132 01")]
    [InlineData("019F513230 01")]
    [InlineData("20000000 01")]
    [InlineData("19F5132G 01")]
    [InlineData("01:03:04.005 19F51323 01")]
    [InlineData("01:03:04.005 r 19F51323 01")]
    [InlineData("24:03:04.005 R 19F51323 01")]
    [InlineData("01:60:04.005 R 19F51323 01")]
    [InlineData("01:03:04.5 R 19F51323 01")]
    [InlineData("01:03:04.005 RR 19F51323 01")]
    [InlineData("19F51323 0")]
    [InlineData("19F51323 0G")]
    [InlineData("19F51323 0x01")]
    [InlineData("19F51323 01 02 03 04 05 06 07 08 09")]
    [InlineData("19F51323 01 trailing")]
    [InlineData("19F51323 01\n")]
    [InlineData("19F51323 01\r")]
    [InlineData("19F51323 01\0")]
    [InlineData("19F51323 0\0")]
    [InlineData("19F5132\0 01")]
    [InlineData(" 19F51323 01")]
    [InlineData("19F51323 01 ")]
    public void Rejects_malformed_or_noncanonical_records(string? line)
        => RawCodec.TryParse(line, out _).Should().BeFalse();

    [Fact]
    public void Rejects_lines_longer_than_max_length()
    {
        var line = "19F51323" + new string(' ', RawCodec.MaxLength) + " 01";

        RawCodec.TryParse(line, out _).Should().BeFalse();
    }

    [Fact]
    public void Accepts_a_line_exactly_at_max_length()
    {
        var line = "19F51323" + new string(' ', RawCodec.MaxLength - 10) + "01";

        RawCodec.TryParse(line, out var record).Should().BeTrue();
        record.Data.Should().Equal(0x01);
    }

    [Fact]
    public void Formats_commands_with_uppercase_padded_id_and_bytes()
    {
        var line = RawCodec.FormatCommand(0x19F51323, [0x01, 0xAB]);

        line.Should().Be("19F51323 01 AB");
        line.Should().NotContain("\r").And.NotContain("\n");
    }

    [Fact]
    public void Formats_reports_with_utc_milliseconds_and_direction()
    {
        var timestamp = new DateTimeOffset(2026, 5, 12, 3, 3, 4, 5, TimeSpan.FromHours(2));

        var line = RawCodec.FormatReport(0x19F51323, [0x01, 0x02], timestamp, 'R');

        line.Should().Be("01:03:04.005 R 19F51323 01 02");
        line.Should().NotContain("\r").And.NotContain("\n");
    }

    [Fact]
    public void Command_and_report_formats_round_trip_through_parser()
    {
        var data = new byte[] { 0x00, 0x5A, 0xFF };

        var command = RawCodec.FormatCommand(0x09F8017F, data);
        var report = RawCodec.FormatReport(0x09F8017F, data, DateTimeOffset.UnixEpoch, 'T');

        RawCodec.TryParse(command, out var parsedCommand).Should().BeTrue();
        RawCodec.TryParse(report, out var parsedReport).Should().BeTrue();
        parsedCommand.CanId.Should().Be(parsedReport.CanId);
        parsedCommand.Data.Should().Equal(parsedReport.Data);
        parsedReport.Timestamp.Should().Be("00:00:00.000");
        parsedReport.Direction.Should().Be('T');
    }

    [Theory]
    [InlineData(0x20000000u, new byte[] { 0x01 })]
    [InlineData(0x19F51323u, new byte[] { })]
    [InlineData(0x19F51323u, new byte[] { 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09 })]
    public void Format_command_rejects_invalid_can_id_or_data(uint canId, byte[] data)
        => FluentActions.Invoking(() => RawCodec.FormatCommand(canId, data))
            .Should().Throw<ArgumentOutOfRangeException>();

    [Fact]
    public void Format_report_rejects_invalid_direction()
        => FluentActions.Invoking(() => RawCodec.FormatReport(0x19F51323, [0x01], DateTimeOffset.UnixEpoch, 'r'))
            .Should().Throw<ArgumentOutOfRangeException>();
}
