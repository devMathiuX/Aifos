namespace Aifos.App;

/// <summary>Ayudas para armar formularios simples de dos columnas (etiqueta + control).</summary>
internal static class FormLayout
{
    public static TableLayoutPanel CreateTable()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(12),
            AutoSize = true,
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return table;
    }

    /// <summary>Agrega una fila. Los TextBox van dentro de un <see cref="InputFrame"/> (borde redondeado en el tema rosa).</summary>
    public static void AddRow(TableLayoutPanel table, string label, Control control)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 8, 3) }, 0, row);
        var cell = control is TextBox text ? Field(text) : control;
        cell.Dock = DockStyle.Fill;
        table.Controls.Add(cell, 1, row);
    }

    /// <summary>Envuelve un TextBox en su marco temático.</summary>
    public static Control Field(TextBox text) => new InputFrame(text) { Margin = new Padding(3, 4, 3, 4) };

    /// <summary>Etiqueta para mensajes de error (se pinta con el color de error del tema).</summary>
    public static Label ErrorLabel(int maxWidth = 0)
    {
        var label = new Label
        {
            AutoSize = true,
            Tag = ThemeApplier.ErrorTag,
            ForeColor = Theme.ErrorText,
            MaximumSize = new Size(maxWidth, 0),
            Visible = false,
        };

        // Solo ocupa lugar cuando hay un error para mostrar.
        label.TextChanged += (_, _) => label.Visible = label.Text.Length > 0;
        return label;
    }

    public static FlowLayoutPanel Buttons(Form form, string okText)
    {
        var ok = new RoundedButton(okText) { DialogResult = DialogResult.None, Margin = new Padding(6, 3, 3, 3) };
        var cancel = new RoundedButton("Cancelar", primary: false) { DialogResult = DialogResult.Cancel, Margin = new Padding(6, 3, 3, 3) };
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        var panel = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8, 4, 12, 12) };
        panel.Controls.Add(cancel);
        panel.Controls.Add(ok);
        return panel;
    }

    public static void SetupDialog(Form form, string title, int width)
    {
        form.Text = title;
        form.Width = width;
        form.FormBorderStyle = FormBorderStyle.FixedDialog;
        form.MaximizeBox = false;
        form.MinimizeBox = false;
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.CenterParent;
        form.AutoSize = true;
        form.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        form.Icon = AppIcon.Get();
    }

    /// <summary>
    /// Último paso al armar un diálogo: en el tema rosa le pone un título con florcita arriba,
    /// y aplica los colores del tema a todo.
    /// </summary>
    public static void Finish(Form form, string heading)
    {
        if (Theme.IsPink)
        {
            form.Controls.Add(new Label
            {
                Text = $"✿ {heading}",
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = Theme.Title,
                ForeColor = Theme.PrimaryPressed,
                Padding = new Padding(14, 14, 12, 0),
            });
        }

        ThemeApplier.Apply(form);
    }
}
