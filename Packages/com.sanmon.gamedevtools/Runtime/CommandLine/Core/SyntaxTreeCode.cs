namespace RedSaw.CommandLineInterface
{
    /// <summary> syntax tree code, tell VirualMachine how to execute given node. </summary>
    public enum SyntaxTreeCode
    {
        FactorString = 0,
        FactorFloat = 1,
        FactorTrue = 2,
        FactorFalse = 3,
        FactorNull = 4,
        FactorInt = 5,
        FactorId = 6,
        FactorInput = 7,
        FactorParams = 8,
        SetElement = 9,
        SetField = 10,
        Loadvar = 11,
        Assign = 12,
        Index = 13,
        Call = 14,
        Cvt = 15,
        Dot = 16,
    }
}
