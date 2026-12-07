namespace Macetas.Converters;
using System.Globalization;
using Microsoft.Maui.Graphics;

public class StockColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // Verificamos que el valor que llega sea realmente un número entero
        if (value is int stock)
        {
            // Si el stock es mayor a 3, verde. Si es 3 o menos, rojo.
            return stock > 3 ? Colors.Green : Colors.Red;
        }

        // Color por defecto por si algo falla
        return Colors.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // No necesitamos esto porque solo convertimos de Número a Color, no al revés
        throw new NotImplementedException();
    }
}