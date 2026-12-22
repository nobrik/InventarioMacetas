using Macetas.ModelsDTO;
using Macetas.Services;

namespace Macetas;

public partial class BasesSubirDatos : ContentPage
{
    private readonly BaseImportService _importService;
    private List<BaseImportDto> _elementosValidados = new();

    public BasesSubirDatos(BaseImportService importService)
    {
        InitializeComponent();
        _importService = importService;
    }

    private async void OnSeleccionarArchivoClicked(object sender, EventArgs e)
    {
        try
        {
            var archivo = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona el catálogo de bases (.json)"
            });

            if (archivo is null)
                return;

            var resultado = await _importService.ValidarJsonAsync(archivo);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                EstadoLabel.Text = archivo.FileName;
                DetalleLabel.Text = resultado.Mensaje;
                DetalleLabel.TextColor = resultado.EsValido ? Colors.DarkGreen : Colors.Firebrick;
            });

            if (resultado.EsValido)
            {
                _elementosValidados = resultado.Elementos;
                ImportarBtn.IsEnabled = true;
            }
            else
            {
                _elementosValidados = new();
                ImportarBtn.IsEnabled = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al seleccionar/validar JSON de bases: {ex}");
            await DisplayAlertAsync("Error", $"No se pudo procesar el archivo: {ex.Message}", "OK");
        }
    }

    private async void OnImportarClicked(object sender, EventArgs e)
    {
        if (_elementosValidados.Count == 0)
            return;

        try
        {
            SeleccionarBtn.IsEnabled = false;
            ImportarBtn.IsEnabled = false;
            DetalleLabel.Text = "Guardando bases y catálogos en SQLite...";
            DetalleLabel.TextColor = Colors.Gray;

            var resultadoImportacion = await _importService.ImportarAsync(_elementosValidados);

            DetalleLabel.Text = resultadoImportacion.Mensaje;
            DetalleLabel.TextColor = resultadoImportacion.Exitoso ? Colors.DarkGreen : Colors.Firebrick;

            if (resultadoImportacion.Exitoso)
            {
                _elementosValidados = new();
                await DisplayAlertAsync("Importación completada", resultadoImportacion.Mensaje, "OK");
            }
            else
            {
                ImportarBtn.IsEnabled = true;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al importar bases a SQLite: {ex}");
            DetalleLabel.Text = "Ocurrió un error al guardar en la base de datos.";
            DetalleLabel.TextColor = Colors.Firebrick;
            ImportarBtn.IsEnabled = true;
            await DisplayAlertAsync("Error", $"No se pudo completar la importación: {ex.Message}", "OK");
        }
        finally
        {
            SeleccionarBtn.IsEnabled = true;
        }
    }
}