using Macetas.Data;
using Macetas.Models.Bases;

namespace Macetas;

public partial class BasesCategorias : ContentPage
{
    private readonly DataBaseService _dbService;

    public BasesCategorias()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
    }

    private async void OnTipoSeleccionado(object sender, EventArgs e)
    {
        await CargarLista();
    }

    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        if (TipoPicker.SelectedIndex == -1 || TipoPicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Aviso", "Selecciona una característica primero (Color, Tamaño, Medida o Material).", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            await DisplayAlertAsync("Aviso", "El nombre no puede estar vacío.", "OK");
            return;
        }

        string nombre = NombreEntry.Text.Trim();
        string seleccion = TipoPicker.SelectedItem.ToString()!;

        switch (seleccion)
        {
            case "Color":
                var coloresActuales = await _dbService.ObtenerTodosAsync<ColorBase>();
                if (coloresActuales.Any(c => c.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlertAsync("Duplicado", "Ya existe un Color de base con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new ColorBase { Nombre = nombre });
                break;

            case "Tamaño":
                var tamanosActuales = await _dbService.ObtenerTodosAsync<TamañoBase>();
                if (tamanosActuales.Any(t => t.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlertAsync("Duplicado", "Ya existe un Tamaño de base con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new TamañoBase { Nombre = nombre });
                break;

            case "Medida":
                var medidasActuales = await _dbService.ObtenerTodosAsync<MedidaBase>();
                if (medidasActuales.Any(m => m.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlertAsync("Duplicado", "Ya existe una Medida de base con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new MedidaBase { Nombre = nombre });
                break;

            case "Material":
                var materialesActuales = await _dbService.ObtenerTodosAsync<MaterialBase>();
                if (materialesActuales.Any(m => m.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlertAsync("Duplicado", "Ya existe un Material de base con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new MaterialBase { Nombre = nombre });
                break;
        }

        NombreEntry.Text = string.Empty;
        await CargarLista();
        await DisplayAlertAsync("¡Éxito!", $"{seleccion} de base guardado correctamente.", "Genial");
    }

    private async Task CargarLista()
    {
        if (TipoPicker.SelectedIndex == -1 || TipoPicker.SelectedItem == null) return;

        string seleccion = TipoPicker.SelectedItem.ToString()!;
        ListaTituloLabel.Text = seleccion switch
        {
            "Medida" => "Lista de Medidas:",
            "Material" => "Lista de Materiales:",
            _ => $"Lista de {seleccion}s:"
        };

        switch (seleccion)
        {
            case "Color":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<ColorBase>();
                break;
            case "Tamaño":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<TamañoBase>();
                break;
            case "Medida":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<MedidaBase>();
                break;
            case "Material":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<MaterialBase>();
                break;
        }
    }

    private async void OnEliminarClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var itemSeleccionado = boton?.CommandParameter;
        if (itemSeleccionado == null || TipoPicker.SelectedItem == null) return;

        bool confirmacion = await DisplayAlertAsync("Confirmar", "¿Seguro que deseas eliminar esta característica?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        string seleccion = TipoPicker.SelectedItem.ToString()!;

        switch (seleccion)
        {
            case "Color":
                await _dbService.BorrarItemAsync((ColorBase)itemSeleccionado);
                break;
            case "Tamaño":
                await _dbService.BorrarItemAsync((TamañoBase)itemSeleccionado);
                break;
            case "Medida":
                await _dbService.BorrarItemAsync((MedidaBase)itemSeleccionado);
                break;
            case "Material":
                await _dbService.BorrarItemAsync((MaterialBase)itemSeleccionado);
                break;
        }

        await CargarLista();
    }

    private async void OnEditarClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var itemSeleccionado = boton?.CommandParameter;
        if (itemSeleccionado == null || TipoPicker.SelectedItem == null) return;

        string nombreActual = itemSeleccionado switch
        {
            ColorBase c => c.Nombre,
            TamañoBase t => t.Nombre,
            MedidaBase m => m.Nombre,
            MaterialBase mat => mat.Nombre,
            _ => string.Empty
        };

        string? nuevoNombre = await DisplayPromptAsync("Editar", "Ingresa el nuevo nombre:", initialValue: nombreActual);

        if (string.IsNullOrWhiteSpace(nuevoNombre) || nuevoNombre.Trim() == nombreActual) return;

        string nombreLimpio = nuevoNombre.Trim();
        string seleccion = TipoPicker.SelectedItem.ToString()!;

        switch (seleccion)
        {
            case "Color":
                var colorEdit = (ColorBase)itemSeleccionado;
                colorEdit.Nombre = nombreLimpio;
                await _dbService.ActualizarItemAsync(colorEdit);
                break;
            case "Tamaño":
                var tamanoEdit = (TamañoBase)itemSeleccionado;
                tamanoEdit.Nombre = nombreLimpio;
                await _dbService.ActualizarItemAsync(tamanoEdit);
                break;
            case "Medida":
                var medidaEdit = (MedidaBase)itemSeleccionado;
                medidaEdit.Nombre = nombreLimpio;
                await _dbService.ActualizarItemAsync(medidaEdit);
                break;
            case "Material":
                var materialEdit = (MaterialBase)itemSeleccionado;
                materialEdit.Nombre = nombreLimpio;
                await _dbService.ActualizarItemAsync(materialEdit);
                break;
        }

        await CargarLista();
    }
}