using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace UtilityApp.Utils;

public static class MessageBoxHelper
{
    private static readonly SolidColorBrush BackgroundBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x20, 0x20, 0x20));
    private static readonly SolidColorBrush TitleBarBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x00, 0x00));
    private static readonly SolidColorBrush TextBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE0, 0xE0, 0xE0));
    private static readonly SolidColorBrush BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33));

    public static void ShowSuccess(string message, string title = "Success")
    {
        ShowCustomMessageBox(message, title, MessageBoxButton.OK);
    }

    public static void ShowError(string message, string title = "Error")
    {
        ShowCustomMessageBox(message, title, MessageBoxButton.OK);
    }

    public static void ShowWarning(string message, string title = "Warning")
    {
        ShowCustomMessageBox(message, title, MessageBoxButton.OK);
    }

    public static MessageBoxResult ShowQuestion(string message, string title = "Question")
    {
        return ShowCustomMessageBox(message, title, MessageBoxButton.YesNo);
    }

    private static MessageBoxResult ShowCustomMessageBox(string message, string title, MessageBoxButton buttons)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 500,
            SizeToContent = SizeToContent.Height,
            MinHeight = 180,
            MaxHeight = 600,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ResizeMode = ResizeMode.NoResize,
            Background = BackgroundBrush,
            WindowStyle = WindowStyle.None,
            BorderBrush = BorderBrush,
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
        var titleBar = new Grid { Background = TitleBarBrush };
        var titleText = new TextBlock
        {
            Text = title,
            Foreground = TextBrush,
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

        // Content area
        var contentGrid = new Grid { Margin = new Thickness(20) };
        contentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Message text
        var messageText = new TextBlock
        {
            Text = message,
            Foreground = TextBrush,
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 10, 0, 20),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetRow(messageText, 0);
        contentGrid.Children.Add(messageText);

        // Buttons panel
        var buttonPanel = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0),
        };

        if (buttons == MessageBoxButton.YesNo)
        {
            var yesButton = new System.Windows.Controls.Button
            {
                Content = "Yes",
                Width = 80,
                Height = 30,
                Margin = new Thickness(0, 0, 10, 0),
                Style = System.Windows.Application.Current.FindResource("BlueButtonStyle") as Style,
            };
            yesButton.Click += (_, _) =>
            {
                dialog.DialogResult = true;
                dialog.Close();
            };

            var noButton = new System.Windows.Controls.Button
            {
                Content = "No",
                Width = 80,
                Height = 30,
                Style = System.Windows.Application.Current.FindResource("BlueButtonStyle") as Style,
            };
            noButton.Click += (_, _) =>
            {
                dialog.DialogResult = false;
                dialog.Close();
            };

            buttonPanel.Children.Add(yesButton);
            buttonPanel.Children.Add(noButton);
        }
        else
        {
            var okButton = new System.Windows.Controls.Button
            {
                Content = "OK",
                Width = 80,
                Height = 30,
                IsDefault = true,
                Style = System.Windows.Application.Current.FindResource("BlueButtonStyle") as Style,
            };
            okButton.Click += (_, _) =>
            {
                dialog.DialogResult = true;
                dialog.Close();
            };
            buttonPanel.Children.Add(okButton);
        }

        Grid.SetRow(buttonPanel, 1);
        contentGrid.Children.Add(buttonPanel);

        Grid.SetRow(contentGrid, 1);
        mainGrid.Children.Add(contentGrid);

        dialog.Content = mainGrid;

        var result = dialog.ShowDialog();
        return result == true ? MessageBoxResult.Yes : MessageBoxResult.No;
    }
}
