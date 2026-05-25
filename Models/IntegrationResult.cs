namespace NumericalIntegrationLab.Models;

public sealed class IntegrationResult
{
    public IntegrationResult(string method, string value, string parameters, string formula)
    {
        Method = method;
        Value = value;
        Parameters = parameters;
        Formula = formula;
    }

    public string Method { get; }

    public string Value { get; }

    public string Parameters { get; }

    public string Formula { get; }
}
