using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace FormatUSB;

public class ComboBoxDisplayConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length > 0 && values[0] != null)
        {
            if (values[0] is UsbDriveInfo usb)
                return usb.DisplayName;
            if (values[0] is ComboBoxItem cbi)
                return cbi.Content?.ToString() ?? "";
            return values[0].ToString() ?? "";
        }
        if (values.Length > 1 && values[1] != null)
            return values[1].ToString() ?? "";
        return "";
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
