namespace Battleship.Core.Game;

/// <summary>
/// A cell on the 10x10 board. Rows and columns are zero based in code and shown
/// as 1-10 and A-J, so column 2 row 6 is "C7".
/// </summary>
public readonly record struct Coordinate
{
    /// <summary>Number of rows and of columns on a board.</summary>
    public const int BoardSize = 10;

    public Coordinate(int row, int column)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, BoardSize);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, BoardSize);

        Row = row;
        Column = column;
    }

    /// <summary>Row index, 0-9.</summary>
    public int Row { get; }

    /// <summary>Column index, 0-9.</summary>
    public int Column { get; }

    /// <summary>Label letter of the column, A-J.</summary>
    public char ColumnLetter => (char)('A' + Column);

    /// <summary>Combined label used on screen, such as "C7".</summary>
    public string Label => $"{ColumnLetter}{Row + 1}";

    /// <summary>
    /// Reads a label such as "C7" or "j10": one letter A-J in either case followed by
    /// a number from 1 to 10. Anything else is rejected.
    /// </summary>
    public static bool TryParse(string? text, out Coordinate coordinate)
    {
        coordinate = default;

        if (text is not { Length: 2 or 3 })
        {
            return false;
        }

        int column = char.ToUpperInvariant(text[0]) - 'A';
        if (column is < 0 or >= BoardSize)
        {
            return false;
        }

        string digits = text[1..];
        int row = digits.Length == 1
            ? digits[0] - '1'
            : digits[0] == '1' && digits[1] == '0' ? 9 : -1;

        if (row is < 0 or >= BoardSize)
        {
            return false;
        }

        coordinate = new Coordinate(row, column);
        return true;
    }

    /// <summary>Reads a label such as "C7" and throws when it is not a valid cell.</summary>
    /// <exception cref="FormatException">The text is not a label from A1 to J10.</exception>
    public static Coordinate Parse(string text)
    {
        return TryParse(text, out Coordinate coordinate)
            ? coordinate
            : throw new FormatException($"'{text}' is not a board cell label.");
    }

    public override string ToString()
    {
        return Label;
    }
}
