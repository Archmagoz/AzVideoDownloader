using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AzVideoDownloader
{
    public partial class MainWindow
    {
        #region Fields

        private const int TimestampDigitCount = 6;

        private const int MaxTimestampHours = 99;

        private static readonly TimeSpan MaxTimestamp = new(MaxTimestampHours, 59, 59);

        #endregion

        #region Private Methods

        private void DownloadTimestampTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is not TextBox textBox)
                return;

            textBox.Tag = GetTimestampDigits(textBox);
            textBox.CaretIndex = textBox.Text.Length;
        }

        private void DownloadTimestampTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = true;

            if (sender is not TextBox textBox)
                return;

            string digits = new(e.Text.Where(char.IsDigit).ToArray());

            if (digits.Length > 0)
                SetTimestampDigits(textBox, GetTimestampDigits(textBox) + digits);
        }

        private void DownloadTimestampTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox textBox || e.Key is not (Key.Back or Key.Delete))
                return;

            SetTimestampDigits(textBox, "0" + GetTimestampDigits(textBox)[..(TimestampDigitCount - 1)]);
            e.Handled = true;
        }

        private void DownloadTimestampTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (sender is not TextBox textBox ||
                !e.SourceDataObject.GetDataPresent(DataFormats.Text))
            {
                return;
            }

            string value = e.SourceDataObject.GetData(DataFormats.Text) as string ?? string.Empty;
            string digits = new(value.Where(char.IsDigit).ToArray());

            if (digits.Length > 0)
                SetTimestampDigits(textBox, digits);

            e.CancelCommand();
        }

        private static void SetTimestampTextBoxValue(TextBox textBox, TimeSpan value)
        {
            if (value < TimeSpan.Zero)
                value = TimeSpan.Zero;
            else if (value > MaxTimestamp)
                value = MaxTimestamp;

            // Truncate (not round) to whole seconds so the value never exceeds the real duration.
            int totalSeconds = (int)value.TotalSeconds;
            int hours = totalSeconds / 3600;
            int minutes = totalSeconds % 3600 / 60;
            int seconds = totalSeconds % 60;

            SetTimestampDigits(textBox, $"{hours:00}{minutes:00}{seconds:00}");
        }

        private static string GetTimestampDigits(TextBox textBox)
        {
            if (textBox.Tag is string digits &&
                digits.Length == TimestampDigitCount &&
                digits.All(char.IsDigit))
            {
                return digits;
            }

            return new string(textBox.Text.Where(char.IsDigit).ToArray())
                .PadLeft(TimestampDigitCount, '0')[^TimestampDigitCount..];
        }

        private static void SetTimestampDigits(TextBox textBox, string digits)
        {
            digits = new string(digits.Where(char.IsDigit).TakeLast(TimestampDigitCount).ToArray())
                .PadLeft(TimestampDigitCount, '0');

            textBox.Tag = digits;
            textBox.Text = $"{digits[..2]}:{digits[2..4]}:{digits[4..6]}";
            textBox.CaretIndex = textBox.Text.Length;
        }

        // Long videos can exceed 23 hours.
        private static bool TryParseTimestamp(string? value, out double seconds)
        {
            seconds = 0;

            string[]? parts = value?.Split(':');

            if (parts is not { Length: 3 })
                return false;

            if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int hours) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int secs))
            {
                return false;
            }

            if (minutes > 59 || secs > 59)
                return false;

            seconds = hours * 3600 + minutes * 60 + secs;
            return true;
        }

        private bool TryGetDownloadRange(out double startSeconds, out double endSeconds)
        {
            endSeconds = 0;

            return TryParseTimestamp(DownloadStartTextBox.Text, out startSeconds)
                && TryParseTimestamp(DownloadEndTextBox.Text, out endSeconds)
                && endSeconds > startSeconds
                && !(_currentVideoDurationSeconds is double duration && endSeconds > duration);
        }

        #endregion
    }
}
