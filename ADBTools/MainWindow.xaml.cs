﻿using ADBTools.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace ADBTools
{
    public partial class MainWindow : HandyControl.Controls.Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.TargetPassword = ((PasswordBox)sender).Password;
            }
        }
    }
}
