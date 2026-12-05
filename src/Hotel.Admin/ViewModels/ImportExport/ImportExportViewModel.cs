using System.IO;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Enums;
using Hotel.Core.Models.ImportExport;

namespace Hotel.Admin.ViewModels.ImportExport;

public sealed class ImportExportViewModel : ViewModelBase
{
    private readonly IImportExportService _importExportService;
    private ExportDataset _selectedDataset = ExportDataset.Customers;
    private ExportFormat _selectedFormat = ExportFormat.Csv;
    private string _filePath = string.Empty;
    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private ImportResult? _report;

    public ImportExportViewModel(IImportExportService importExportService)
    {
        _importExportService = importExportService;
        ExportCommand = new AsyncRelayCommand(ExportAsync);
        ImportCommand = new AsyncRelayCommand(ImportAsync);
        CancelCommand = new RelayCommand(Cancel);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public ExportDataset SelectedDataset
    {
        get => _selectedDataset;
        set => SetProperty(ref _selectedDataset, value);
    }

    public ExportFormat SelectedFormat
    {
        get => _selectedFormat;
        set => SetProperty(ref _selectedFormat, value);
    }

    public string FilePath
    {
        get => _filePath;
        set => SetProperty(ref _filePath, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public ImportResult? Report
    {
        get => _report;
        set => SetProperty(ref _report, value);
    }

    public ICommand ExportCommand { get; }
    public ICommand ImportCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RefreshCommand { get; }

    private async Task ExportAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            byte[] bytes = await _importExportService.ExportAsync(SelectedDataset, SelectedFormat);
            string extension = SelectedFormat == ExportFormat.Excel ? "xlsx" : "csv";
            string path = string.IsNullOrWhiteSpace(FilePath)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{SelectedDataset}.{extension}")
                : FilePath;
            await File.WriteAllBytesAsync(path, bytes);
            FilePath = path;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ImportAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            if (string.IsNullOrWhiteSpace(FilePath))
            {
                ErrorMessage = "Veuillez sélectionner un fichier.";
                return;
            }

            if (!File.Exists(FilePath))
            {
                ErrorMessage = "Fichier introuvable.";
                return;
            }

            if (SelectedDataset is not (ExportDataset.Customers or ExportDataset.Rooms))
            {
                ErrorMessage = "Ce jeu de données ne peut pas être importé.";
                return;
            }

            ImportDataset dataset = SelectedDataset == ExportDataset.Customers
                ? ImportDataset.Customers
                : ImportDataset.Rooms;

            await using FileStream stream = File.OpenRead(FilePath);
            Report = await _importExportService.ImportAsync(dataset, SelectedFormat, stream);
            if (Report.Errors.Count > 0)
            {
                ErrorMessage = "L'import s'est terminé avec des erreurs.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Cancel()
    {
        ErrorMessage = string.Empty;
    }

    private void Refresh()
    {
        ErrorMessage = string.Empty;
        Report = null;
    }
}
