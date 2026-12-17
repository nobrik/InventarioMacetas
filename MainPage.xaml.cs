using Macetas.Data;
using Macetas.Models.Macetas;
using System.Globalization;

namespace Macetas;

public partial class MainPage : ContentPage
{
    private readonly DataBaseService _dbService;
    private string? _rutaImagenTemporal;

    public MainPage(DataBaseService dbService)
    {
        InitializeComponent();
        _dbService = dbService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarCatalogosAsync();
    }

    private async Task CargarCatalogosAsync()
    {
        ColorPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Colores>();
        DisenoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Diseño>();
        ModeloPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Modelos>();
        TamanoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Tamaño>();
    }

    private async void OnSeleccionarImagenClicked(object sender, EventArgs e)
    {
        try
        {
            var opciones = new MediaPickerOptions
            {
                Title = "Selecciona una foto de la maceta",
                SelectionLimit = 1
            };

            var fotos = await MediaPicker.Default.PickPhotosAsync(opciones);
            var foto = fotos?.FirstOrDefault();

            if (foto != null)
            {
                string extension = Path.GetExtension(foto.FileName);
                string nombreUnico = $"maceta_{Guid.NewGuid()}{extension}";
                string rutaLocal = Path.Combine(FileSystem.AppDataDirectory, nombreUnico);

                using Stream sourceStream = await foto.OpenReadAsync();
                using FileStream localFileStream = File.OpenWrite(rutaLocal);
                await sourceStream.CopyToAsync(localFileStream);

                _rutaImagenTemporal = rutaLocal;
                ImagenPrevia.Source = ImageSource.FromFile(rutaLocal);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"No se pudo cargar la imagen: {ex.Message}", "OK");
        }
    }

    private async void OnGuardarMacetaClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NombreEntry.Text) ||
            string.IsNullOrWhiteSpace(StockEntry.Text) ||
            string.IsNullOrWhiteSpace(PrecioEntry.Text) ||
            ColorPicker.SelectedItem == null ||
            DisenoPicker.SelectedItem == null ||
            ModeloPicker.SelectedItem == null ||
            TamanoPicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Aviso", "Por favor llena todos los campos y selecciona las características.", "OK");
            return;
        }

        if (!int.TryParse(StockEntry.Text.Trim(), out int stockValido) || stockValido < 0)
        {
            await DisplayAlertAsync("Error", "El Stock debe ser un número entero válido igual o mayor a 0.", "OK");
            return;
        }

        bool precioOk = decimal.TryParse(PrecioEntry.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out decimal precioValido)
                     || decimal.TryParse(PrecioEntry.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out precioValido);

        if (!precioOk || precioValido < 0)
        {
            await DisplayAlertAsync("Error", "El Precio debe ser un número válido igual o mayor a 0.", "OK");
            return;
        }

        string nombreLimpio = NombreEntry.Text.Trim();
        var colorSel = (Colores)ColorPicker.SelectedItem;
        var disenoSel = (Diseño)DisenoPicker.SelectedItem;
        var modeloSel = (Modelos)ModeloPicker.SelectedItem;
        var tamanoSel = (Tamaño)TamanoPicker.SelectedItem;

        var macetasActuales = await _dbService.ObtenerTodosAsync<Maceta>();
        bool nombreDuplicado = macetasActuales.Any(m =>
            m.Nombre.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase));

        if (nombreDuplicado)
        {
            await DisplayAlertAsync("Nombre Repetido", "Ya tienes una maceta registrada con ese mismo nombre. Intenta con uno distinto.", "Entendido");
            return;
        }

        BtnGuardar.IsEnabled = false;

        try
        {
            var nuevaMaceta = new Maceta
            {
                Nombre = nombreLimpio,
                Stock = stockValido,
                Precio = precioValido,
                Colores = colorSel.Id_Colores,
                Diseño = disenoSel.Id_Diseño,
                Modelos = modeloSel.Id_Modelos,
                Tamaños = tamanoSel.Id_Tamaño,
                ImagenPath = _rutaImagenTemporal
            };

            await _dbService.AgregarItemAsync(nuevaMaceta);
            await DisplayAlertAsync("¡Éxito!", "Maceta agregada al inventario.", "OK");

            LimpiarFormulario();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"No se pudo guardar la maceta: {ex.Message}", "OK");
        }
        finally
        {
            BtnGuardar.IsEnabled = true;
        }
    }

    private void LimpiarFormulario()
    {
        NombreEntry.Text = string.Empty;
        StockEntry.Text = string.Empty;
        PrecioEntry.Text = string.Empty;
        ColorPicker.SelectedItem = null;
        DisenoPicker.SelectedItem = null;
        ModeloPicker.SelectedItem = null;
        TamanoPicker.SelectedItem = null;
        _rutaImagenTemporal = null;
        ImagenPrevia.Source = null;
    }
}