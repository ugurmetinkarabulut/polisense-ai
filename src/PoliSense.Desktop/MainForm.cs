using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using PoliSense.Core;

namespace PoliSense.Desktop;

internal sealed class MainForm : XtraForm
{
    private readonly PolicyBook book;
    private readonly string modelPath;
    private readonly GridControl customerGrid = new() { Dock = DockStyle.Fill };
    private readonly GridControl policyGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView customerView;
    private readonly GridView policyView;
    private readonly ComboBoxEdit filter = new() { Width = 150, Margin = new Padding(8, 8, 4, 4) };
    private readonly LabelControl status = new() { Dock = DockStyle.Bottom, Padding = new Padding(8) };

    public MainForm(PolicyBook book, string modelPath)
    {
        this.book = book;
        this.modelPath = modelPath;
        Text = "PoliSense AI | Poliçe yenileme takibi";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 690);
        MinimumSize = new Size(800, 480);
        customerView = CreateView(customerGrid);
        policyView = CreateView(policyGrid);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var customers = new TabPage("Müşteriler");
        var policies = new TabPage("Poliçeler ve yenilemeler");

        var customerActions = Toolbar();
        customerActions.Controls.Add(Button("Müşteri ekle", () => EditCustomer(null)));
        customerActions.Controls.Add(Button("Düzenle", () => EditCustomer(SelectedCustomer())));
        customerActions.Controls.Add(Button("Sil", DeleteCustomer));
        customers.Controls.Add(customerGrid);
        customers.Controls.Add(customerActions);

        var policyActions = Toolbar();
        policyActions.Controls.Add(Button("Poliçe ekle", () => EditPolicy(null)));
        policyActions.Controls.Add(Button("Düzenle", () => EditPolicy(SelectedPolicy())));
        policyActions.Controls.Add(Button("Sil", DeletePolicy));
        policyActions.Controls.Add(Button("Önceliği göster", Predict));
        filter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        filter.Properties.Items.AddRange(new object[] { "Tümü", "7 gün", "14 gün", "30 gün", "Süresi dolan" });
        filter.SelectedIndex = 0;
        filter.SelectedIndexChanged += (_, _) => Guard(LoadPolicies);
        policyActions.Controls.Add(filter);
        policies.Controls.Add(policyGrid);
        policies.Controls.Add(policyActions);

        tabs.TabPages.Add(customers);
        tabs.TabPages.Add(policies);
        Controls.Add(tabs);
        Controls.Add(status);
        Load += (_, _) => Guard(RefreshLists);
    }

    private static GridView CreateView(GridControl grid)
    {
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsFind.AlwaysVisible = true;
        return view;
    }

    private static FlowLayoutPanel Toolbar() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6), WrapContents = true
    };

    private SimpleButton Button(string text, Action action)
    {
        var button = new SimpleButton { Text = text, AutoSize = true, MinimumSize = new Size(90, 30) };
        button.Click += (_, _) => Guard(action);
        return button;
    }

    private void RefreshLists()
    {
        customerGrid.DataSource = book.Customers().ToList();
        customerView.PopulateColumns();
        Caption(customerView, nameof(CustomerRow.Id), "Kayıt no");
        Caption(customerView, nameof(CustomerRow.FullName), "Ad soyad");
        LoadPolicies();
    }

    private void LoadPolicies()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var rows = filter.SelectedIndex switch
        {
            1 => book.Upcoming(today, 7),
            2 => book.Upcoming(today, 14),
            3 => book.Upcoming(today, 30),
            4 => book.Expired(today),
            _ => book.Policies()
        };
        policyGrid.DataSource = rows.ToList();
        policyView.PopulateColumns();
        Caption(policyView, nameof(PolicyRow.Id), "Kayıt no");
        if (policyView.Columns[nameof(PolicyRow.CustomerId)] is { } customerId) customerId.Visible = false;
        Caption(policyView, nameof(PolicyRow.CustomerName), "Müşteri");
        Caption(policyView, nameof(PolicyRow.Number), "Poliçe no");
        Caption(policyView, nameof(PolicyRow.Kind), "Tür");
        Caption(policyView, nameof(PolicyRow.StartsOn), "Başlangıç");
        Caption(policyView, nameof(PolicyRow.ExpiresOn), "Bitiş");
        Caption(policyView, nameof(PolicyRow.PreviousRenewalDelays), "Önceki gecikmeler");
        Caption(policyView, nameof(PolicyRow.Contacted), "İletişime geçildi");
        status.Text = $"{rows.Count} poliçe • Yerel ders demosu • Sadece örnek veri kullanın";
    }

    private static void Caption(GridView view, string field, string label)
    {
        if (view.Columns[field] is { } column) column.Caption = label;
    }

    private CustomerRow SelectedCustomer() => customerView.GetFocusedRow() as CustomerRow
        ?? throw new InvalidOperationException("Önce bir müşteri seçin.");
    private PolicyRow SelectedPolicy() => policyView.GetFocusedRow() as PolicyRow
        ?? throw new InvalidOperationException("Önce bir poliçe seçin.");

    private void EditCustomer(CustomerRow? row)
    {
        using var dialog = new EditorForm(row is null ? "Müşteri ekle" : "Müşteriyi düzenle");
        var name = new TextEdit { Text = row?.FullName ?? "" };
        dialog.Add("Ad soyad", name);
        dialog.OnSave(() => book.SaveCustomer(name.Text, row?.Id));
        if (dialog.ShowDialog(this) == DialogResult.OK) RefreshLists();
    }

    private void EditPolicy(PolicyRow? row)
    {
        var customers = book.Customers().ToList();
        if (customers.Count == 0) throw new InvalidOperationException("Önce bir müşteri ekleyin.");
        using var dialog = new EditorForm(row is null ? "Poliçe ekle" : "Poliçeyi düzenle");
        var customer = new LookUpEdit();
        customer.Properties.DataSource = customers;
        customer.Properties.DisplayMember = nameof(CustomerRow.FullName);
        customer.Properties.ValueMember = nameof(CustomerRow.Id);
        customer.Properties.NullText = "Müşteri seçin";
        if (row is not null) customer.EditValue = row.CustomerId;
        var number = new TextEdit { Text = row?.Number ?? "" };
        var kind = new ComboBoxEdit();
        kind.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        var kinds = Enum.GetValues<PolicyKind>();
        kind.Properties.Items.AddRange(kinds.Select(k => (object)k.ToString()).ToArray());
        kind.SelectedIndex = Array.IndexOf(kinds, row?.Kind ?? PolicyKind.Trafik);
        var start = new DateEdit { DateTime = row?.StartsOn.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today };
        var end = new DateEdit { DateTime = row?.ExpiresOn.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today.AddYears(1) };
        var delays = new SpinEdit { Value = row?.PreviousRenewalDelays ?? 0 };
        delays.Properties.IsFloatValue = false;
        delays.Properties.MinValue = 0;
        delays.Properties.MaxValue = 20;
        var contacted = new CheckEdit { Text = "İletişime geçildi", Checked = row?.Contacted ?? false };
        dialog.Add("Müşteri", customer);
        dialog.Add("Poliçe no", number);
        dialog.Add("Tür", kind);
        dialog.Add("Başlangıç", start);
        dialog.Add("Bitiş", end);
        dialog.Add("Önceki gecikme", delays);
        dialog.Add("Takip durumu", contacted);
        dialog.OnSave(() =>
        {
            if (customer.EditValue is not int id || kind.SelectedIndex < 0)
                throw new ArgumentException("Müşteri ve poliçe türü seçin.");
            if (start.EditValue is not DateTime startDate || end.EditValue is not DateTime endDate)
                throw new ArgumentException("Başlangıç ve bitiş tarihlerini girin.");
            book.SavePolicy(new(id, number.Text, kinds[kind.SelectedIndex],
                DateOnly.FromDateTime(startDate), DateOnly.FromDateTime(endDate), (int)delays.Value,
                contacted.Checked), row?.Id);
        });
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadPolicies();
    }

    private void DeleteCustomer()
    {
        var row = SelectedCustomer();
        if (!Confirm($"{row.FullName} silinsin mi?")) return;
        book.DeleteCustomer(row.Id);
        RefreshLists();
    }

    private void DeletePolicy()
    {
        var row = SelectedPolicy();
        if (!Confirm($"{row.Number} numaralı poliçe silinsin mi?")) return;
        book.DeletePolicy(row.Id);
        LoadPolicies();
    }

    private void Predict()
    {
        var result = RenewalModel.Predict(modelPath, SelectedPolicy(), DateOnly.FromDateTime(DateTime.Today));
        var label = result.Priority ? "Öncelikli takip" : "Rutin takip";
        XtraMessageBox.Show(this, $"{label}\n\nSentetik verili demo sonucu; gerçek yenileme olasılığı değildir.",
            "Yenileme önceliği", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private bool Confirm(string message) => XtraMessageBox.Show(this, message, "Silme onayı",
        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, ex.Message, "İşlem yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
