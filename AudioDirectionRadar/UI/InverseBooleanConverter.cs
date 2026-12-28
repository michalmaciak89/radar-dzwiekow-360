// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Windows.Data;

namespace AudioDirectionRadar.UI;

/// <summary>Returns the logical negation of a bound boolean, for paired controls.</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : false;

    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : false;
}
