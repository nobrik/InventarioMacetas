namespace Macetas.Converters;
using System.Globalization;
using Microsoft.Maui.Graphics;

public class StockColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int stock)
        {
            return stock > 3 ? Colors.Green : Colors.Red;
        }

        return Colors.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // No necesitamos esto porque solo convertimos de Número a Color, no al revés
        throw new NotImplementedException();
    }
}