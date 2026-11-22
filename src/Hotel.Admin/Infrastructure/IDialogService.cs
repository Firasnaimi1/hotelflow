namespace Hotel.Admin.Infrastructure;

public interface IDialogService
{
    Task<bool> ConfirmAsync(string message);

    void ShowInfo(string message);

    void ShowError(string message);

    Task<bool?> ShowDialogAsync<TViewModel>(TViewModel viewModel);
}
