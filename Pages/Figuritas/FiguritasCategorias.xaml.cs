using Macetas.Data;
using Macetas.Models.Figuritas;

namespace Macetas;

public partial class FiguritasCategorias : ContentPage
{
    private readonly DataBaseService _dbService;

    public FiguritasCategorias()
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
            await DisplayAlertAsync("Aviso", "Selecciona una característica primero (Material o Diseño).", "OK");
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
            case "Material":
                var materialesActuales = await _dbService.ObtenerTodosAsync<FiguritasMaterial>();
                if (materialesActuales.Any(m => m.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlertAsync("Duplicado", "Ya existe un Material de figurita con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new FiguritasMaterial { Nombre = nombre });
                break;

            case "Diseño":
                var disenosActuales = await _dbService.ObtenerTodosAsync<FiguritasDiseño>();
                if (disenosActuales.Any(d => d.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlertAsync("Duplicado", "Ya existe un Diseño de figurita con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new FiguritasDiseño { Nombre = nombre });
                break;
        }

        NombreEntry.Text = string.Empty;
        await CargarLista();
        await DisplayAlertAsync("¡Éxito!", $"{seleccion} de figurita guardado correctamente.", "Genial");
    }

    private async Task CargarLista()
    {
        if (TipoPicker.SelectedIndex == -1 || TipoPicker.SelectedItem == null) return;

        string seleccion = TipoPicker.SelectedItem.ToString()!;
        ListaTituloLabel.Text = seleccion == "Material"
            ? "Lista de Materiales:"
            : "Lista de Diseños:";

        switch (seleccion)
        {
            case "Material":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<FiguritasMaterial>();
                break;
            case "Diseño":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<FiguritasDiseño>();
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
            case "Material":
                await _dbService.BorrarItemAsync((FiguritasMaterial)itemSeleccionado);
                break;
            case "Diseño":
                await _dbService.BorrarItemAsync((FiguritasDiseño)itemSeleccionado);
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
            FiguritasMaterial mat => mat.Nombre,
            FiguritasDiseño dis => dis.Nombre,
            _ => string.Empty
        };

        string? nuevoNombre = await DisplayPromptAsync("Editar", "Ingresa el nuevo nombre:", initialValue: nombreActual);

        if (string.IsNullOrWhiteSpace(nuevoNombre) || nuevoNombre.Trim() == nombreActual) return;

        string nombreLimpio = nuevoNombre.Trim();
        string seleccion = TipoPicker.SelectedItem.ToString()!;

        switch (seleccion)
        {
            case "Material":
                var materialEdit = (FiguritasMaterial)itemSeleccionado;
                materialEdit.Nombre = nombreLimpio;
                await _dbService.ActualizarItemAsync(materialEdit);
                break;
            case "Diseño":
                var disenoEdit = (FiguritasDiseño)itemSeleccionado;
                disenoEdit.Nombre = nombreLimpio;
                await _dbService.ActualizarItemAsync(disenoEdit);
                break;
        }

        await CargarLista();
    }
}