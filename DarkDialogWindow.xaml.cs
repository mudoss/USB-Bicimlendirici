using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FormatUSB;

public partial class DarkDialogWindow : Window
{
    public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

    private DarkDialogWindow(string title, string message, MessageBoxButton buttons, MessageBoxImage icon)
    {
        InitializeComponent();
        TxtTitle.Text = title;
        TxtMessage.Text = message;
        ConfigureIcon(icon);
        ConfigureButtons(buttons);
    }

    public static MessageBoxResult ShowDialog(Window? owner, string message, string title,
        MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage icon = MessageBoxImage.None)
    {
        var dialog = new DarkDialogWindow(title, message, buttons, icon);
        if (owner != null && owner.IsLoaded)
        {
            dialog.Owner = owner;
        }
        else if (Application.Current?.MainWindow != null && Application.Current.MainWindow.IsLoaded)
        {
            dialog.Owner = Application.Current.MainWindow;
        }

        dialog.ShowDialog();
        return dialog.Result == MessageBoxResult.None ? MessageBoxResult.Cancel : dialog.Result;
    }

    private void ConfigureIcon(MessageBoxImage icon)
    {
        switch (icon)
        {
            case MessageBoxImage.Warning:
                TxtIconGlyph.Text = "!";
                TxtIconGlyph.Foreground = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
                break;
            case MessageBoxImage.Error:
                TxtIconGlyph.Text = "✕";
                TxtIconGlyph.Foreground = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44));
                break;
            case MessageBoxImage.Information:
                TxtIconGlyph.Text = "i";
                TxtIconGlyph.Foreground = (Brush)Application.Current.Resources["AccentBrush"];
                break;
            default:
                IconBadge.Visibility = Visibility.Collapsed;
                break;
        }
    }

    private void ConfigureButtons(MessageBoxButton buttons)
    {
        ButtonsPanel.Children.Clear();
        if (buttons == MessageBoxButton.YesNo)
        {
            Result = MessageBoxResult.No;
            ButtonsPanel.Children.Add(CreateActionButton("Evet", MessageBoxResult.Yes, isPrimary: true, marginRight: 8));
            ButtonsPanel.Children.Add(CreateActionButton("Hayır", MessageBoxResult.No, isPrimary: false, marginRight: 0));
        }
        else
        {
            Result = MessageBoxResult.OK;
            ButtonsPanel.Children.Add(CreateActionButton("Tamam", MessageBoxResult.OK, isPrimary: true, marginRight: 0));
        }
    }

    private Button CreateActionButton(string text, MessageBoxResult targetResult, bool isPrimary, double marginRight)
    {
        var btn = new Button
        {
            Content = text,
            Width = 96,
            Height = 34,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, marginRight, 0),
            Cursor = Cursors.Hand
        };

        if (isPrimary)
        {
            btn.Background = (Brush)Application.Current.Resources["AccentBrush"];
            btn.Foreground = Brushes.White;
            btn.BorderThickness = new Thickness(0);
        }

        btn.Click += (_, _) =>
        {
            Result = targetResult;
            DialogResult = true;
            Close();
        };
        return btn;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
