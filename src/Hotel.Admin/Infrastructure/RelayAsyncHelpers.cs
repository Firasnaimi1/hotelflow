namespace Hotel.Admin.Infrastructure;

public static class RelayAsyncHelpers
{
    public static async Task RunAsync(Func<Task> action, Action<Exception> onError)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            onError(exception);
        }
    }
}
