namespace MoneyManager.Shared;

public class ResponseData
{
    public List<string> Errors { get; } = [];
    public List<string> Warnings { get; } = [];
    public List<string> InformationMessages { get; } = [];
    public bool Success => Errors.Count == 0;

    public static ResponseData Failure(string message) => new() { Errors = { message } };
}

public sealed class ResponseData<T> : ResponseData
{
    public T? Data { get; init; }

    internal static ResponseData<T> Required(T? value, string error) =>
        value is null ? new() { Errors = { error } } : new() { Data = value };
}