using DevExpress.XtraEditors;

namespace PoliSense.Desktop;

internal sealed class EditorForm : XtraForm
{
    private readonly TableLayoutPanel fields = new()
    {
        ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(12),
        GrowStyle = TableLayoutPanelGrowStyle.AddRows
    };

    public EditorForm(string title)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        ClientSize = new Size(480, 120);
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67));
        Controls.Add(fields);
    }

    internal void Add(string label, Control editor)
    {
        var row = fields.RowCount++;
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        fields.Controls.Add(new LabelControl { Text = label, Anchor = AnchorStyles.Left }, 0, row);
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        fields.Controls.Add(editor, 1, row);
    }

    internal void OnSave(Action save)
    {
        var saveButton = new SimpleButton { Text = "Kaydet", Width = 90 };
        var cancel = new SimpleButton { Text = "Vazgeç", Width = 90, DialogResult = DialogResult.Cancel };
        saveButton.Click += (_, _) =>
        {
            try
            {
                save();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(this, ex.Message, "Kayıt yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8),
            FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancel);
        Controls.Add(buttons);
        ClientSize = new Size(480, fields.RowCount * 34 + 72);
        AcceptButton = saveButton;
        CancelButton = cancel;
    }
}
