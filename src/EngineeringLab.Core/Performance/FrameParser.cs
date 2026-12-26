using System.Globalization;

namespace EngineeringLab.Core.Performance;

public static class FrameParser
{
    // Frame format: sequence|bytes. Both fields are unsigned decimal Int32 values.
    public static bool TryParseSplit(string frame, out (int Sequence, int Bytes) value)
    {
        string[] fields = frame.Split('|');
        value = default;
        return fields.Length == 2 && TryParseFields(fields[0], fields[1], out value);
    }

    public static bool TryParseSpan(ReadOnlySpan<char> frame, out (int Sequence, int Bytes) value)
    {
        int separator = frame.IndexOf('|');
        value = default;
        return separator >= 0
            && TryParseFields(frame[..separator], frame[(separator + 1)..], out value);
    }

    private static bool TryParseFields(
        ReadOnlySpan<char> sequenceField,
        ReadOnlySpan<char> bytesField,
        out (int Sequence, int Bytes) value)
    {
        value = default;
        // Numeric parsing can accept trailing NULs; the framing protocol accepts digits only.
        if (sequenceField.IsEmpty || bytesField.IsEmpty
            || sequenceField.ContainsAnyExceptInRange('0', '9')
            || bytesField.ContainsAnyExceptInRange('0', '9')
            || !int.TryParse(sequenceField, NumberStyles.None, CultureInfo.InvariantCulture, out int sequence)
            || !int.TryParse(bytesField, NumberStyles.None, CultureInfo.InvariantCulture, out int bytes))
        {
            return false;
        }

        value = (sequence, bytes);
        return true;
    }
}
