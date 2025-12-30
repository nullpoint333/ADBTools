﻿using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;

namespace ADBTools;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public App()
    {
        this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        LogException(e.Exception);
        e.Handled = true;
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogException(ex);
        }
    }

    private void LogException(Exception ex)
    {
        // Suppress benign cancellation errors often seen in async tasks
        if (ex is TaskCanceledException || ex is OperationCanceledException) return;

        string logFile = "error.log";
        string message = $"[{DateTime.Now}] {ex.Message}\n{ex.StackTrace}\n\n";
        try 
        {
            File.AppendAllText(logFile, message);
            // HandyControl might not be initialized yet if error is very early, but we can try standard messagebox
            MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch { /* Ignore logging errors */ }
    }
}
