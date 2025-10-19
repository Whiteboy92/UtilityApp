using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UtilityApp.Utils;

public static class InputDialogHelper
{
    public static int? ShowNumberInputDialog(string title, string prompt, int min = 1, int max = 999, string? additionalInfo = null)
    {
        var backgroundColor = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x20, 0x20, 0x20));
        var titleBarColor = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x00, 0x00));
        var textColor = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE0, 0xE0, 0xE0));
        var borderColor = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33));
        var inputBackground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x2D, 0x2D, 0x30));
        
        var dialog = new Window
        {
            Title = title,
            Width = 450,
            Height = additionalInfo != null ? 240 : 210,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ResizeMode = ResizeMode.NoResize,
            Background = backgroundColor,
            WindowStyle = WindowStyle.None,
            BorderBrush = borderColor,
            BorderThickness = new Thickness(2),
        };
        
        // Apply WindowChrome for custom title bar
        var chrome = new System.Windows.Shell.WindowChrome
        {
            CaptionHeight = 32,
            ResizeBorderThickness = new Thickness(0),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
        };
        System.Windows.Shell.WindowChrome.SetWindowChrome(dialog, chrome);

        var mainGrid = new Grid();
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // Custom Title Bar
        var titleBar = new Grid { Background = titleBarColor };
        var titleText = new TextBlock
        {
            Text = title,
            Foreground = textColor,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
        };
        titleBar.Children.Add(titleText);

        // Close button
        var closeButton = new System.Windows.Controls.Button
        {
            Content = "✕",
            Width = 46,
            Height = 32,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            Style = System.Windows.Application.Current.FindResource("TitleBarCloseButtonStyle") as Style,
        };
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(closeButton, true);
        closeButton.Click += (_, _) =>
        {
            dialog.DialogResult = false;
            dialog.Close();
        };
        titleBar.Children.Add(closeButton);
        Grid.SetRow(titleBar, 0);
        mainGrid.Children.Add(titleBar);

        // Content grid
        var grid = new Grid { Margin = new Thickness(20) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Prompt label
        var promptLabel = new TextBlock
        {
            Text = prompt,
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 10),
            TextWrapping = TextWrapping.Wrap,
            Foreground = textColor,
        };
        Grid.SetRow(promptLabel, 0);
        grid.Children.Add(promptLabel);

        // Additional info label (e.g., last song)
        int currentRow = 1;
        if (!string.IsNullOrEmpty(additionalInfo))
        {
            var infoLabel = new TextBlock
            {
                Text = additionalInfo,
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 15),
                TextWrapping = TextWrapping.Wrap,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            };
            Grid.SetRow(infoLabel, 1);
            grid.Children.Add(infoLabel);
            currentRow = 2;
        }

        // Input textbox with placeholder
        var inputBox = new System.Windows.Controls.TextBox
        {
            FontSize = 14,
            Padding = new Thickness(5),
            Margin = new Thickness(0, 0, 0, 10),
            Foreground = textColor,
            Background = inputBackground,
            BorderBrush = borderColor,
            BorderThickness = new Thickness(1),
            CaretBrush = textColor,
        };
        
        // Set placeholder text
        var placeholderText = $"Enter a number from {min} to {max}";
        var placeholderColor = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x80, 0x80, 0x80));
        inputBox.Text = placeholderText;
        inputBox.Foreground = placeholderColor;
        
        // Clear placeholder on focus
        inputBox.GotFocus += (_, _) =>
        {
            if (inputBox.Text == placeholderText)
            {
                inputBox.Text = "";
                inputBox.Foreground = textColor;
            }
        };
        
        // Restore placeholder if empty
        inputBox.LostFocus += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(inputBox.Text))
            {
                inputBox.Text = placeholderText;
                inputBox.Foreground = placeholderColor;
            }
        };
        
        Grid.SetRow(inputBox, currentRow);
        grid.Children.Add(inputBox);

        // Validation label (hidden by default, shown on error)
        var validationLabel = new TextBlock
        {
            Text = "",
            FontSize = 12,
            Foreground = System.Windows.Media.Brushes.Red,
            Margin = new Thickness(0, 0, 0, 10),
            Visibility = Visibility.Collapsed,
        };
        Grid.SetRow(validationLabel, currentRow + 1);
        validationLabel.VerticalAlignment = VerticalAlignment.Top;
        grid.Children.Add(validationLabel);

        // Buttons panel
        var buttonPanel = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
        };

        var okButton = new System.Windows.Controls.Button
        {
            Content = "OK",
            Width = 80,
            Height = 30,
            Margin = new Thickness(0, 0, 10, 0),
            IsDefault = true,
            Style = System.Windows.Application.Current.FindResource("BlueButtonStyle") as Style,
        };

        var cancelButton = new System.Windows.Controls.Button
        {
            Content = "Cancel",
            Width = 80,
            Height = 30,
            IsCancel = true,
            Style = System.Windows.Application.Current.FindResource("BlueButtonStyle") as Style,
        };

        buttonPanel.Children.Add(okButton);
        buttonPanel.Children.Add(cancelButton);
        Grid.SetRow(buttonPanel, currentRow + 2);
        grid.Children.Add(buttonPanel);

        Grid.SetRow(grid, 1);
        mainGrid.Children.Add(grid);

        dialog.Content = mainGrid;

        int? result = null;
        bool isValid = false;

        okButton.Click += (_, _) =>
        {
            var inputText = inputBox.Text == placeholderText ? "" : inputBox.Text;
            
            if (int.TryParse(inputText, out int value) && value >= min && value <= max)
            {
                result = value;
                isValid = true;
                dialog.DialogResult = true;
                dialog.Close();
            }
            else
            {
                validationLabel.Text = $"Invalid input! Please enter a number between {min} and {max}";
                validationLabel.Visibility = Visibility.Visible;
                inputBox.Focus();
                inputBox.SelectAll();
            }
        };

        cancelButton.Click += (_, _) =>
        {
            dialog.DialogResult = false;
            dialog.Close();
        };

        // Allow Enter key to submit
        inputBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                okButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            }
        };

        inputBox.Focus();
        dialog.ShowDialog();

        return isValid ? result : null;
    }
}

