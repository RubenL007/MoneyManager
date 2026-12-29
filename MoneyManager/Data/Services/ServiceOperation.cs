using MoneyManager.Data.Services.Configuration;
using MoneyManager.Shared;
using MongoDB.Driver;

namespace MoneyManager.Data.Services;

public sealed class ServiceOperation(ILogger<ServiceOperation> logger)
{
    internal T Run<T>(Func<T> operation) where T : ResponseData, new()
    {
        try
        {
            return operation();
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            return Failure<T>(ex);
        }
    }

    internal async Task<T> RunAsync<T>(Func<Task<T>> operation) where T : ResponseData, new()
    {
        try
        {
            return await operation();
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            return Failure<T>(ex);
        }
    }

    private static bool IsExpected(Exception ex) =>
        ex is MongoException or TimeoutException or ConfigurationConflictException;

    private T Failure<T>(Exception ex) where T : ResponseData, new()
    {
        logger.LogWarning("Data operation failed ({ErrorType}).", ex.GetType().Name);
        var message = ex switch
        {
            ConfigurationConflictException => ex.Message,
            MongoCommandException { Code: 11000 } => "Duplicate records prevent creation of a unique index. Please request a review.",
            MongoWriteException { WriteError.Category: ServerErrorCategory.DuplicateKey } => "The record already exists.",
            _ => "Could not confirm the database operation. Check the data before retrying."
        };
        return new T { Errors = { message } };
    }
}