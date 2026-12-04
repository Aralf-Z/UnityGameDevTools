namespace RedSaw.CommandLineInterface
{
    /// <summary> token type of lexer. </summary>
    public enum TokenType
    {
        None = 0,
        Eof = 1,
        Var = 2,
        Input = 3,
        String = 4,
        True = 5,
        False = 6,
        Null = 7, // null
        Int = 8,
        Float = 9,
        Assign = 10,
        Dot = 11,
        Comma = 12,
        Colon = 13,
        LBracket = 14,
        RBracket = 15,
        LParen = 16,
        RParen = 17,
    }
}
