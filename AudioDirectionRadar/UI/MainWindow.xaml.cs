// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Windows;

namespace AudioDirectionRadar.UI;

/// <summary>
/// The control/dashboard window. Hosts <see cref="MainViewModel"/> and starts the
/// pipeline once loaded. Closing it shuts the whole application down.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        Loaded += (_, _) => _viewModel.Initialize();
        Closed += (_, _) => Application.Current.Shutdown();
    }
}
