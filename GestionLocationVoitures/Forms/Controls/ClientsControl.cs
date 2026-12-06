using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms.Controls
{
    public class ClientsControl : UserControl
    {
        private readonly ClientService _clientService = new();
        private readonly Action _onDataChanged;
        private int? _selectedClientId;

        private TextBox txtSearch = null!;
        private TextBox txtNom = null!;
        private TextBox txtPrenom = null!;
        private TextBox txtTelephone = null!;
        private TextBox txtEmail = null!;
        private TextBox txtPermis = null!;
        private Button btnAjouter = null!;
        private Button btnModifier = null!;
        private Button btnSupprimer = null!;
        private DataGridView dgvClients = null!;

        public ClientsControl(Action onDataChanged)
        {
            _onDataChanged = onDataChanged;
            Dock = DockStyle.Fill;
            BackColor = UiTheme.MainBg;
            Padding = new Padding(16);
            InitializeUi();
            LoadData();
        }

        private void InitializeUi()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 155));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Carte Formulaire
            var formCard = UiTheme.CreateCardPanel();
            formCard.Dock = DockStyle.Fill;
            formCard.Margin = new Padding(0, 0, 0, 12);

            AddLabelAndBox(formCard, "Nom :", out txtNom, 16, 14, 170);
            AddLabelAndBox(formCard, "Prénom :", out txtPrenom, 205, 14, 170);
            AddLabelAndBox(formCard, "Téléphone :", out txtTelephone, 395, 14, 160);
            AddLabelAndBox(formCard, "Email :", out txtEmail, 575, 14, 210);
            AddLabelAndBox(formCard, "N° Permis :", out txtPermis, 805, 14, 150);

            btnAjouter = UiTheme.CreateActionButton("Ajouter", UiTheme.SuccessGreen, 120);
            btnModifier = UiTheme.CreateActionButton("Modifier", UiTheme.PrimaryBlue, 120);
            btnSupprimer = UiTheme.CreateActionButton("Supprimer", UiTheme.DangerRed, 120);
            var btnVider = UiTheme.CreateActionButton("Nouveau / Vider", UiTheme.NeutralSlate, 145);

            btnAjouter.Location = new Point(16, 88);
            btnModifier.Location = new Point(146, 88);
            btnSupprimer.Location = new Point(276, 88);
            btnVider.Location = new Point(406, 88);

            btnAjouter.Click += BtnAjouter_Click;
            btnModifier.Click += BtnModifier_Click;
            btnSupprimer.Click += BtnSupprimer_Click;
            btnVider.Click += (s, e) => ResetForm();

            formCard.Controls.AddRange(new Control[] { btnAjouter, btnModifier, btnSupprimer, btnVider });

            // Carte Liste + Recherche
            var listCard = UiTheme.CreateCardPanel();
            listCard.Dock = DockStyle.Fill;

            var topBar = new Panel { Dock = DockStyle.Top, Height = 42 };
            var lblSearch = new Label { Text = "Rechercher un client :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextPrimary, Location = new Point(0, 8), AutoSize = true };
            txtSearch = new TextBox { Location = new Point(155, 5), Width = 320, Font = UiTheme.RegularFont };
            txtSearch.TextChanged += (s, e) => LoadData();
            topBar.Controls.AddRange(new Control[] { lblSearch, txtSearch });

            dgvClients = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(dgvClients);
            dgvClients.CellClick += DgvClients_CellClick;

            listCard.Controls.Add(dgvClients);
            listCard.Controls.Add(topBar);

            layout.Controls.Add(formCard, 0, 0);
            layout.Controls.Add(listCard, 0, 1);
            Controls.Add(layout);

            UpdateButtonsState();
        }

        private static void AddLabelAndBox(Panel parent, string labelText, out TextBox box, int x, int y, int width)
        {
            var lbl = new Label { Text = labelText, Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(x, y), AutoSize = true };
            box = new TextBox { Location = new Point(x, y + 22), Width = width, Font = UiTheme.RegularFont };
            parent.Controls.Add(lbl);
            parent.Controls.Add(box);
        }

        public void LoadData()
        {
            var list = _clientService.GetAllClients(txtSearch?.Text);
            dgvClients.DataSource = list.Select(c => new
            {
                c.Id,
                c.Nom,
                c.Prenom,
                Telephone = c.Telephone,
                c.Email,
                Permis = c.NumeroPermis
            }).ToList();
        }

        private void DgvClients_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvClients.Rows[e.RowIndex];
            _selectedClientId = Convert.ToInt32(row.Cells["Id"].Value);
            txtNom.Text = row.Cells["Nom"].Value?.ToString() ?? "";
            txtPrenom.Text = row.Cells["Prenom"].Value?.ToString() ?? "";
            txtTelephone.Text = row.Cells["Telephone"].Value?.ToString() ?? "";
            txtEmail.Text = row.Cells["Email"].Value?.ToString() ?? "";
            txtPermis.Text = row.Cells["Permis"].Value?.ToString() ?? "";
            UpdateButtonsState();
        }

        private void BtnAjouter_Click(object? sender, EventArgs e)
        {
            try
            {
                _clientService.AddClient(txtNom.Text, txtPrenom.Text, txtTelephone.Text, txtEmail.Text, txtPermis.Text);
                ResetForm();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Validation Client", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnModifier_Click(object? sender, EventArgs e)
        {
            if (!_selectedClientId.HasValue) return;
            try
            {
                _clientService.UpdateClient(_selectedClientId.Value, txtNom.Text, txtPrenom.Text, txtTelephone.Text, txtEmail.Text, txtPermis.Text);
                ResetForm();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Modification Client", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnSupprimer_Click(object? sender, EventArgs e)
        {
            if (!_selectedClientId.HasValue) return;
            if (MessageBox.Show("Confirmer la suppression de ce client ?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _clientService.DeleteClient(_selectedClientId.Value);
                ResetForm();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Suppression impossible", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetForm()
        {
            _selectedClientId = null;
            txtNom.Clear();
            txtPrenom.Clear();
            txtTelephone.Clear();
            txtEmail.Clear();
            txtPermis.Clear();
            dgvClients.ClearSelection();
            UpdateButtonsState();
        }

        private void UpdateButtonsState()
        {
            btnAjouter.Enabled = !_selectedClientId.HasValue;
            btnModifier.Enabled = _selectedClientId.HasValue;
            btnSupprimer.Enabled = _selectedClientId.HasValue;
        }
    }
}
