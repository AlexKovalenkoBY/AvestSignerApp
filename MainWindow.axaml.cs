using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

namespace AvestSignerApp;

public partial class MainWindow : Window
{
    private string? _selectedFilePath;

    public MainWindow()
    {
        Avalonia.Markup.Xaml.AvaloniaXamlLoader.Load(this);
        
        // Ручная подписка на события кнопок
        var openBtn = this.FindControl<Button>("OpenBtn");
        var signBtn = this.FindControl<Button>("SignBtn");
        
        if (openBtn != null) openBtn.Click += OnOpenFileClick;
        if (signBtn != null) signBtn.Click += OnSignClick;
        
        LoadCertificates();
    }

    private void LoadCertificates()
    {
        var certList = this.FindControl<ListBox>("CertListBox");
        if (certList == null) return;

        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly);
        // Загружаем все сертификаты из личного хранилища
        certList.ItemsSource = store.Certificates.Cast<X509Certificate2>().ToList();
    }

    private async void OnOpenFileClick(object? sender, RoutedEventArgs e)
    {
        var storage = this.StorageProvider;
        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false });
        
        if (files != null && files.Count > 0)
        {
            _selectedFilePath = files[0].Path.LocalPath;
            var pathBox = this.FindControl<TextBox>("PathBox");
            if (pathBox != null) pathBox.Text = _selectedFilePath;
        }
    }

    private void OnSignClick(object? sender, RoutedEventArgs e)
    {
        var certList = this.FindControl<ListBox>("CertListBox");
        var statusLabel = this.FindControl<TextBlock>("StatusLabel");
        var cert = certList?.SelectedItem as X509Certificate2;

        if (cert == null || string.IsNullOrEmpty(_selectedFilePath)) return;

        try {
            byte[] data = File.ReadAllBytes(_selectedFilePath);
            ContentInfo ci = new ContentInfo(data);
            SignedCms sc = new SignedCms(ci, false); // false = присоединенная подпись
            sc.ComputeSignature(new CmsSigner(cert));
            
            byte[] signature = sc.Encode();
            File.WriteAllBytes(_selectedFilePath + ".p7s", signature);
            
            if (statusLabel != null) statusLabel.Text = "Успешно! Создан файл .p7s";
        } catch (Exception ex) {
            if (statusLabel != null) statusLabel.Text = "Ошибка: " + ex.Message;
        }
    }
}
