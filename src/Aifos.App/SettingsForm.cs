using Aifos.Core.Manifest;
using Aifos.Core.State;

namespace Aifos.App;

/// <summary>Configuración: carpeta base, URL del manifest, intervalo, concurrencia, volúmenes, inicio con Windows y tema.</summary>
internal sealed class SettingsForm : Form
{
    private readonly TextBox _folder = new() { Width = 360 };
    private readonly TextBox _manifestUrl = new();
    private readonly NumericUpDown _interval = new() { Minimum = AppSettings.MinCheckIntervalHours, Maximum = AppSettings.MaxCheckIntervalHours, Width = 70 };
    private readonly NumericUpDown _concurrency = new() { Minimum = AppSettings.MinConcurrency, Maximum = AppSettings.MaxConcurrency, Width = 70 };
    private readonly PillRadio _themePink = new("Rosa ♡");
    private readonly PillRadio _themeClassic = new("Clásico");
    private readonly ToggleSwitch _deleteVolumes = new("Borrar los volúmenes después de extraer");
    private readonly ToggleSwitch _startWithWindows = new("Iniciar Aifos con Windows");
    private readonly Label _errors = FormLayout.ErrorLabel();
    private readonly AppSettings _original;

    public SettingsForm(AppSettings settings)
    {
        _original = settings;
        Result = settings;
        FormLayout.SetupDialog(this, "Configuración", 640);

        _folder.Text = settings.DownloadFolder;
        _manifestUrl.Text = settings.ManifestUrl;
        _interval.Value = settings.CheckIntervalHours;
        _concurrency.Value = settings.Concurrency;
        _deleteVolumes.Checked = settings.DeleteVolumesAfterExtract;
        _startWithWindows.Checked = settings.StartWithWindows;
        _themeClassic.Checked = settings.Theme == UiTheme.Clasico;
        _themePink.Checked = !_themeClassic.Checked;
        var themeRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        themeRow.Controls.Add(_themePink);
        themeRow.Controls.Add(_themeClassic);

        var browse = new RoundedButton("Elegir...", primary: false) { Margin = new Padding(6, 3, 3, 3) };
        browse.Click += (_, _) => ChooseFolder();
        var folderRow = new TableLayoutPanel { ColumnCount = 2, AutoSize = true };
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var folderField = FormLayout.Field(_folder);
        folderField.Dock = DockStyle.Fill;
        folderRow.Controls.Add(folderField, 0, 0);
        folderRow.Controls.Add(browse, 1, 0);

        var table = FormLayout.CreateTable();
        FormLayout.AddRow(table, "Carpeta de descargas:", folderRow);
        FormLayout.AddRow(table, "URL del manifest:", _manifestUrl);
        FormLayout.AddRow(table, "Buscar cada (horas):", Number(_interval));
        FormLayout.AddRow(table, "Descargas simultáneas:", Number(_concurrency));
        FormLayout.AddRow(table, string.Empty, _deleteVolumes);
        FormLayout.AddRow(table, string.Empty, _startWithWindows);
        FormLayout.AddRow(table, "Tema:", WithoutStretch(themeRow));
        FormLayout.AddRow(table, string.Empty, _errors);

        var buttons = FormLayout.Buttons(this, "Guardar");
        ((Button)AcceptButton!).Click += (_, _) => Save();
        Controls.Add(table);
        Controls.Add(buttons);
        FormLayout.Finish(this, "Configuración");

        // Que la carpeta no aparezca toda seleccionada al abrir: cursor al final, se ve el nombre de la carpeta.
        Shown += (_, _) =>
        {
            _folder.SelectionStart = _folder.Text.Length;
            _folder.SelectionLength = 0;
        };
    }

    /// <summary>Tema rosa: contador con botones − y +. Clásico: NumericUpDown estándar.</summary>
    private static Control Number(NumericUpDown number) => Theme.IsPink ? new Stepper(number) : WithoutStretch(number);

    public AppSettings Result { get; private set; }

    private static FlowLayoutPanel WithoutStretch(Control control)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty };
        panel.Controls.Add(control);
        return panel;
    }

    private void ChooseFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Elegí dónde guardar las descargas",
            UseDescriptionForTitle = true,
            InitialDirectory = Directory.Exists(_folder.Text) ? _folder.Text : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _folder.Text = dialog.SelectedPath;
        }
    }

    private void Save()
    {
        var folder = _folder.Text.Trim();
        if (folder.Length == 0 || !Path.IsPathFullyQualified(folder))
        {
            _errors.Text = "Elegí una carpeta de descargas (ruta completa, por ejemplo D:\\Aifos).";
            return;
        }

        if (!ManifestRules.IsValidHttpsUrl(_manifestUrl.Text.Trim()))
        {
            _errors.Text = "La URL del manifest tiene que empezar con https://.";
            return;
        }

        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _errors.Text = $"No se pudo usar esa carpeta: {ex.Message}";
            return;
        }

        Result = _original with
        {
            DownloadFolder = folder,
            ManifestUrl = _manifestUrl.Text.Trim(),
            CheckIntervalHours = (int)_interval.Value,
            Concurrency = (int)_concurrency.Value,
            DeleteVolumesAfterExtract = _deleteVolumes.Checked,
            StartWithWindows = _startWithWindows.Checked,
            Theme = _themeClassic.Checked ? UiTheme.Clasico : UiTheme.Rosa,
        };
        DialogResult = DialogResult.OK;
        Close();
    }
}
