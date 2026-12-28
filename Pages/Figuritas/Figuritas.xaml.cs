using Macetas.Data;
using Macetas.Models.Figuritas;
using System.Globalization;

namespace Macetas;

public partial class RegistrarFiguritaPage : ContentPage
{
    private readonly DataBaseService _dbService;
    private string? _rutaImagenSeleccionada;

    public RegistrarFiguritaPage()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarCatalogosFiguritaAsync();
    }

    private async Task CargarCatalogosFiguritaAsync()
    {
        // Ajusta MaterialFigurita / DisenoFigurita (y sus PKs) si tus modelos de catálogo tienen otro nombre
        MaterialPicker.ItemsSource = await _dbService.ObtenerTodosAsync<FiguritasMaterial>();
        DisenoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<FiguritasDiseño>();
    }

    private async void OnSeleccionarImagenClicked(object sender, EventArgs e)
    {
        try
        {
            var opciones = new MediaPickerOptions
            {
                Title = "Selecciona una foto de la figurita",
                SelectionLimit = 1
            };

            var fotos = await MediaPicker.Default.PickPhotosAsync(opciones);
            var foto = fotos?.FirstOrDefault();

            if (foto != null)
            {
                string extension = Path.GetExtension(foto.FileName);
                string nombreUnico = $"figurita_{Guid.NewGuid()}{extension}";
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

    private async void OnGuardarFiguritaClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NombreEntry.Text) ||
            string.IsNullOrWhiteSpace(PrecioEntry.Text) ||
            string.IsNullOrWhiteSpace(StockEntry.Text) ||
            MaterialPicker.SelectedItem == null ||
            DisenoPicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Aviso", "Completa el nombre, precio, stock, material y diseño.", "OK");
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

        var materialSel = (FiguritasMaterial)MaterialPicker.SelectedItem;
        var disenoSel = (FiguritasDiseño)DisenoPicker.SelectedItem;

        var figuritasExistentes = await _dbService.ObtenerTodosAsync<Figuritas>();
        bool duplicada = figuritasExistentes.Any(f =>
            !string.IsNullOrWhiteSpace(f.Nombre) &&
            f.Nombre.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase) &&
            f.Id_Material == materialSel.Id_Material &&
            f.Id_Diseño == disenoSel.Id_Diseño);

        if (duplicada)
        {
            await DisplayAlertAsync("Duplicado", "Ya existe una figurita con ese mismo nombre, material y diseño.", "Entendido");
            return;
        }

        var nuevaFigurita = new Figuritas
        {
            Nombre = nombreLimpio.Length > 100 ? nombreLimpio[..100] : nombreLimpio,
            Precio = precioValido,
            Stock = stockValido,
            Id_Material = materialSel.Id_Material,
            Id_Diseño = disenoSel.Id_Diseño,
            ImagenPathBase = _rutaImagenSeleccionada
        };

        await _dbService.AgregarItemAsync(nuevaFigurita);

        LimpiarFormulario();
        await DisplayAlertAsync("¡Éxito!", "Figurita guardada correctamente.", "Genial");
    }

    private void LimpiarFormulario()
    {
        NombreEntry.Text = string.Empty;
        PrecioEntry.Text = string.Empty;
        StockEntry.Text = string.Empty;
        MaterialPicker.SelectedIndex = -1;
        DisenoPicker.SelectedIndex = -1;
        ImagenPrevia.Source = null;
        _rutaImagenSeleccionada = null;
    }
}