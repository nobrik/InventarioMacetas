using Macetas.Data;
using Macetas.Models;
using Macetas.ModelsDTO;
using Macetas.Services;
using SQLite;
using System.Text.Json;

namespace Macetas;

public partial class SubirDatos : ContentPage
{
    private readonly MacetaImportService _importService;
    private List<MacetaImportDto> _elementosValidados = new();

    public SubirDatos(MacetaImportService importService)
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
                PickerTitle = "Selecciona el catálogo de macetas (.json)"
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

            _elementosValidados = resultado.EsValido ? resultado.Elementos : new();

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
            System.Diagnostics.Debug.WriteLine($"Error al seleccionar/validar JSON: {ex}");
            await DisplayAlert("Error", $"No se pudo procesar el archivo: {ex.Message}", "OK");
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
            DetalleLabel.Text = "Guardando macetas y catálogos en SQLite...";
            DetalleLabel.TextColor = Colors.Gray;

            var resultadoImportacion = await _importService.ImportarAsync(_elementosValidados);

            DetalleLabel.Text = resultadoImportacion.Mensaje;
            DetalleLabel.TextColor = resultadoImportacion.Exitoso ? Colors.DarkGreen : Colors.Firebrick;

            if (resultadoImportacion.Exitoso)
            {
                _elementosValidados = new();
                await DisplayAlert("Importación completada", resultadoImportacion.Mensaje, "OK");
            }
            else
            {
                ImportarBtn.IsEnabled = true;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al importar a SQLite: {ex}");
            DetalleLabel.Text = "Ocurrió un error al guardar en la base de datos.";
            DetalleLabel.TextColor = Colors.Firebrick;
            ImportarBtn.IsEnabled = true;
            await DisplayAlert("Error", $"No se pudo completar la importación: {ex.Message}", "OK");
        }
        finally
        {
            SeleccionarBtn.IsEnabled = true;
        }
    }
}
