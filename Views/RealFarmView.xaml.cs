using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace QuailFarm.Views
{
    public partial class RealFarmView : UserControl
    {
        public RealFarmView()
        {
            InitializeComponent();
            ApplyTheme(true);
        }

        public void ApplyTheme(bool isDark)
        {
            var winBg = Pick(isDark, 11, 19, 43, 241, 245, 249);
            var cardBg = Pick(isDark, 28, 37, 65, 255, 255, 255);
            var subtleBg = Pick(isDark, 15, 23, 42, 248, 250, 252);
            var inputBg = Pick(isDark, 30, 41, 59, 255, 255, 255);
            var border = Pick(isDark, 58, 80, 107, 203, 213, 225);
            var inputBorder = Pick(isDark, 51, 65, 85, 203, 213, 225);
            var textPrimary = Pick(isDark, 248, 250, 252, 15, 23, 42);
            var textSecondary = Pick(isDark, 148, 163, 184, 100, 116, 139);
            var textMuted = Pick(isDark, 203, 213, 225, 71, 85, 105);
            var gridLine = Pick(isDark, 51, 65, 85, 226, 232, 240);
            var altRow = Pick(isDark, 26, 38, 69, 241, 245, 249);
            var selected = Pick(isDark, 30, 58, 95, 219, 234, 254);
            var popupBg = Pick(isDark, 30, 41, 59, 255, 255, 255);

            Background = winBg;
            TextElement.SetForeground(this, textPrimary);

            SetCard(PanelKpi, cardBg, border, textPrimary);
            SetCard(PanelForm, cardBg, border, textPrimary);
            SetCard(PanelTable, cardBg, border, textPrimary);

            SetCard(KpiRecords, subtleBg, inputBorder, textPrimary);
            SetCard(KpiEggs, subtleBg, inputBorder, textPrimary);
            SetCard(KpiLaying, subtleBg, inputBorder, textPrimary);
            SetCard(KpiFeed, subtleBg, inputBorder, textPrimary);
            SetCard(KpiWater, subtleBg, inputBorder, textPrimary);

            LblFormTitle.Foreground = textPrimary;
            LblJournalTitle.Foreground = textPrimary;
            LblFilter.Foreground = textSecondary;

            foreach (var lbl in new[]
                     {
                         LblDate, LblTime, LblTemp, LblHeat, LblLux, LblLampHours,
                         LblFeed, LblWater, LblFemales, LblMales, LblEggs, LblEggTime, LblNotes
                     })
            {
                lbl.Foreground = textMuted;
            }

            BtnCancel.Background = inputBg;
            BtnCancel.Foreground = textPrimary;
            BtnCancel.BorderBrush = inputBorder;

            ApplyInputStyles(inputBg, textPrimary, inputBorder);
            ApplyComboTheme(SourceFilterCombo, inputBg, textPrimary, inputBorder, popupBg, selected);
            ApplyGridTheme(RecordsGrid, subtleBg, textPrimary, altRow, gridLine, inputBg, textSecondary, selected, inputBorder);
        }

        private static void SetCard(Border card, Brush bg, Brush borderBrush, Brush fg)
        {
            card.Background = bg;
            card.BorderBrush = borderBrush;
            TextElement.SetForeground(card, fg);
        }

        private void ApplyInputStyles(Brush inputBg, Brush textPrimary, Brush inputBorder)
        {
            var tbStyle = new Style(typeof(TextBox));
            tbStyle.Setters.Add(new Setter(BackgroundProperty, inputBg));
            tbStyle.Setters.Add(new Setter(ForegroundProperty, textPrimary));
            tbStyle.Setters.Add(new Setter(TextBox.CaretBrushProperty, textPrimary));
            tbStyle.Setters.Add(new Setter(BorderBrushProperty, inputBorder));
            tbStyle.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
            tbStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(4, 2, 4, 2)));
            tbStyle.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
            Resources[typeof(TextBox)] = tbStyle;

            var dpStyle = new Style(typeof(DatePicker));
            dpStyle.Setters.Add(new Setter(BackgroundProperty, inputBg));
            dpStyle.Setters.Add(new Setter(ForegroundProperty, textPrimary));
            dpStyle.Setters.Add(new Setter(BorderBrushProperty, inputBorder));
            dpStyle.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
            Resources[typeof(DatePicker)] = dpStyle;

            var dptStyle = new Style(typeof(DatePickerTextBox));
            dptStyle.Setters.Add(new Setter(BackgroundProperty, inputBg));
            dptStyle.Setters.Add(new Setter(ForegroundProperty, textPrimary));
            dptStyle.Setters.Add(new Setter(TextBox.CaretBrushProperty, textPrimary));
            dptStyle.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(0)));
            Resources[typeof(DatePickerTextBox)] = dptStyle;
        }

        private static void ApplyComboTheme(
            ComboBox combo, Brush inputBg, Brush textPrimary, Brush inputBorder, Brush popupBg, Brush selectedBg)
        {

            combo.Resources[SystemColors.WindowBrushKey] = popupBg;
            combo.Resources[SystemColors.WindowTextBrushKey] = textPrimary;
            combo.Resources[SystemColors.HighlightBrushKey] = selectedBg;
            combo.Resources[SystemColors.HighlightTextBrushKey] = textPrimary;
            combo.Resources[SystemColors.ControlBrushKey] = inputBg;
            combo.Resources[SystemColors.ControlTextBrushKey] = textPrimary;

            combo.Background = inputBg;
            combo.Foreground = textPrimary;
            combo.BorderBrush = inputBorder;
            combo.BorderThickness = new Thickness(1);

            var itemStyle = new Style(typeof(ComboBoxItem));
            itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, popupBg));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty, textPrimary));
            itemStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 4, 8, 4)));

            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Control.BackgroundProperty, selectedBg));
            hover.Setters.Add(new Setter(Control.ForegroundProperty, textPrimary));
            itemStyle.Triggers.Add(hover);

            var sel = new Trigger { Property = Selector.IsSelectedProperty, Value = true };
            sel.Setters.Add(new Setter(Control.BackgroundProperty, selectedBg));
            sel.Setters.Add(new Setter(Control.ForegroundProperty, textPrimary));
            itemStyle.Triggers.Add(sel);

            combo.ItemContainerStyle = itemStyle;
        }

        private static void ApplyGridTheme(
            DataGrid grid, Brush bg, Brush textPrimary, Brush altRow, Brush gridLine,
            Brush headerBg, Brush headerFg, Brush selected, Brush border)
        {
            grid.Background = bg;
            grid.Foreground = textPrimary;
            grid.RowBackground = bg;
            grid.AlternatingRowBackground = altRow;
            grid.HorizontalGridLinesBrush = gridLine;
            grid.BorderBrush = border;

            var headerStyle = new Style(typeof(DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, headerBg));
            headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, headerFg));
            headerStyle.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            headerStyle.Setters.Add(new Setter(Control.FontSizeProperty, 11.0));
            headerStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(6, 4, 6, 4)));
            headerStyle.Setters.Add(new Setter(Control.BorderBrushProperty, border));
            headerStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 1, 1)));
            grid.ColumnHeaderStyle = headerStyle;

            var cellStyle = new Style(typeof(DataGridCell));
            cellStyle.Setters.Add(new Setter(Control.ForegroundProperty, textPrimary));
            cellStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
            cellStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(4, 2, 4, 2)));
            var sel = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
            sel.Setters.Add(new Setter(Control.BackgroundProperty, selected));
            sel.Setters.Add(new Setter(Control.ForegroundProperty, textPrimary));
            cellStyle.Triggers.Add(sel);
            grid.CellStyle = cellStyle;
        }

        private static SolidColorBrush Pick(bool isDark, byte dr, byte dg, byte db, byte lr, byte lg, byte lb)
        {
            var brush = new SolidColorBrush(isDark ? Color.FromRgb(dr, dg, db) : Color.FromRgb(lr, lg, lb));
            brush.Freeze();
            return brush;
        }
    }
}
