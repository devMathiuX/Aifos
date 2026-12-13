using Aifos.Core.Manifest;
using Aifos.Core.Services;
using Aifos.Core.State;

namespace Aifos.App;

/// <summary>Formulario "Agregar link": URL directa https, nombre, extraer sí/no y SHA-256 opcional.</summary>
internal sealed class AddLinkForm : Form
{
    private readonly AifosController _controller;
    private readonly TextBox _url = new() { Width = 420, PlaceholderText = "https://..." };
    private readonly TextBox _name = new();
    private readonly CheckBox _extract = new() { Text = "Extraer (.zip / .7z)", AutoSize = true };
    private readonly TextBox _sha = new() { PlaceholderText = "Opcional: 64 caracteres hexadecimales" };
    private readonly Label _errors = new() { ForeColor = Color.Firebrick, AutoSize = true, MaximumSize = new Size(560, 0) };
    private bool _extractTouched;

    public AddLinkForm(AifosController controller)
    {
        _controller = controller;
        FormLayout.SetupDialog(this, "Agregar link", 620);

        var table = FormLayout.CreateTable();
        FormLayout.AddRow(table, "URL directa:", _url);
        FormLayout.AddRow(table, "Nombre:", _name);
        FormLayout.AddRow(table, string.Empty, _extract);
        FormLayout.AddRow(table, "SHA-256:", _sha);
        FormLayout.AddRow(table, string.Empty, _errors);

        var buttons = FormLayout.Buttons(this, "Agregar");
        ((Button)AcceptButton!).Click += (_, _) => Save();
        Controls.Add(table);
        Controls.Add(buttons);

        _url.TextChanged += (_, _) => OnUrlChanged();
        _extract.Click += (_, _) => _extractTouched = true;
    }

    private void OnUrlChanged()
    {
        var url = _url.Text.Trim();
        if (!_extractTouched)
        {
            _extract.Checked = UserLinkFactory.SuggestExtract(url);
        }

        if (string.IsNullOrWhiteSpace(_name.Text) && Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            _name.PlaceholderText = Uri.UnescapeDataString(uri.Segments[^1]);
        }
    }

    private void Save()
    {
        var url = _url.Text.Trim();
        if (!ManifestRules.IsValidHttpsUrl(url))
        {
            _errors.Text = "La URL tiene que empezar con https:// y ser un link directo al archivo.";
            return;
        }

        var name = string.IsNullOrWhiteSpace(_name.Text) ? _name.PlaceholderText : _name.Text;
        if (string.IsNullOrWhiteSpace(name))
        {
            _errors.Text = "Poné un nombre.";
            return;
        }

        var errors = _controller.AddUserLink(url, name, _extract.Checked, _sha.Text);
        if (errors.Count > 0)
        {
            _errors.Text = string.Join(Environment.NewLine, errors);
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
