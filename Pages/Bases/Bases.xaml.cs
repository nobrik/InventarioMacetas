using Macetas.Data;
using Macetas.Models.Bases;
using System.Globalization;

namespace Macetas;

public partial class RegistrarBasePage : ContentPage
{
    private readonly DataBaseService _dbService;
    private string? _rutaImagenSeleccionada;

    public RegistrarBasePage()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarCatalogosBaseAsync();
    }

    private async Task CargarCatalogosBaseAsync()
    {
        TamanoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<TamañoBase>();
        ColorPicker.ItemsSource = await _dbService.ObtenerTodosAsync<ColorBase>();
        MedidaPicker.ItemsSource = await _dbService.ObtenerTodosAsync<MedidaBase>();
        MaterialPicker.ItemsSource = await _dbService.ObtenerTodosAsync<MaterialBase>();
    }

    private async void OnSeleccionarImagenClicked(object sender, EventArgs e)
    {
        try
        {
            var opciones = new MediaPickerOptions
            {
                Title = "Selecciona una foto de la base",
                SelectionLimit = 1
            };

            var fotos = await MediaPicker.Default.PickPhotosAsync(opciones);
            var foto = fotos?.FirstOrDefault();

            if (foto != null)
            {
                string extension = Path.GetExtension(foto.FileName);
                string nombreUnico = $"base_{Guid.NewGuid()}{extension}";
                string rutaLocal = Path.Combine(FileSystem.AppDataDirectory, nombreUnico);

                using Stream sourceStream = await foto.OpenReadAsync();
                using FileStream localFileStream = File.OpenWrite(rutaLocal);
                await sourceStream.CopyToAsync(localFileStream);

                if (!string.IsNullOrEmpty(_rutaImagenSeleccionada) && File.Exists(_rutaImagenSeleccionada))
                {
                    File.Delete(_rutaImagenSeleccionada);
                }

                _rutaImagenSeleccionada = rutaLocal;
                ImagenPrevia.Source = ImageSource.FromFile(rutaLocal);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"No se pudo cargar la imagen: {ex.Message}", "OK");
        }
    }

    private async void OnGuardarBaseClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NombreEntry.Text) ||
            string.IsNullOrWhiteSpace(PrecioEntry.Text) ||
            string.IsNullOrWhiteSpace(StockEntry.Text) ||
            TamanoPicker.SelectedItem == null ||
            ColorPicker.SelectedItem == null ||
            MedidaPicker.SelectedItem == null ||
            MaterialPicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Aviso", "Completa el nombre, precio, stock, tamaño, color, medida y material.", "OK");
            return;
        }

        bool precioOk = decimal.TryParse(PrecioEntry.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out decimal precioValido)
                     || decimal.TryParse(PrecioEntry.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out precioValido);

        if (!precioOk || precioValido < 0)
        {
            await DisplayAlertAsync("Error", "Ingresa un precio válido mayor o igual a 0.", "OK");
            return;
        }

        if (!int.TryParse(StockEntry.Text.Trim(), out int stockValido) || stockValido < 0)
        {
            await DisplayAlertAsync("Error", "Ingresa un stock válido mayor o igual a 0.", "OK");
            return;
        }

        string nombreLimpio = NombreEntry.Text.Trim();

        var tamanoSel = (TamañoBase)TamanoPicker.SelectedItem;
        var colorSel = (ColorBase)ColorPicker.SelectedItem;
        var medidaSel = (MedidaBase)MedidaPicker.SelectedItem;
        var materialSel = (MaterialBase)MaterialPicker.SelectedItem;

        var basesExistentes = await _dbService.ObtenerTodosAsync<BaseMaceta>();
        bool duplicada = basesExistentes.Any(b =>
            !string.IsNullOrWhiteSpace(b.Nombre) &&
            b.Nombre.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase) &&
            b.Id_MedidaBase == medidaSel.Id_MedidaBase &&
            b.Id_MaterialBase == materialSel.Id_MaterialBase);

        if (duplicada)
        {
            await DisplayAlertAsync("Duplicado", "Ya existe una base con ese mismo nombre, medida y material.", "Entendido");
            return;
        }

        var nuevaBase = new BaseMaceta
        {
            Nombre = nombreLimpio,
            Precio = precioValido,
            Stock = stockValido,
            Id_TamañoBase = tamanoSel.Id_TamañoBase,
            Id_ColorBase = colorSel.Id_ColorBase,
            Id_MedidaBase = medidaSel.Id_MedidaBase,
            Id_MaterialBase = materialSel.Id_MaterialBase,
            ImagenPathBase = _rutaImagenSeleccionada
        };

        await _dbService.AgregarItemAsync(nuevaBase);

        LimpiarFormulario();
        await DisplayAlertAsync("¡Éxito!", "Base guardada correctamente.", "Genial");
    }

    private void LimpiarFormulario()
    {
        NombreEntry.Text = string.Empty;
        PrecioEntry.Text = string.Empty;
        StockEntry.Text = string.Empty;
        TamanoPicker.SelectedIndex = -1;
        ColorPicker.SelectedIndex = -1;
        MedidaPicker.SelectedIndex = -1;
        MaterialPicker.SelectedIndex = -1;
        ImagenPrevia.Source = null;
        _rutaImagenSeleccionada = null;
    }
}