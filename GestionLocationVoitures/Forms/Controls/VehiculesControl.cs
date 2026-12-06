using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestionLocationVoitures.Models;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms.Controls
{
    public class VehiculesControl : UserControl
    {
        private readonly VehiculeService _vehiculeService = new();
        private readonly Action _onDataChanged;
        private readonly Action<int>? _onClientBookVehicle;
        private int? _selectedVehiculeId;

        private TextBox txtSearch = null!;
        private ComboBox cmbFilterStatut = null!;
        private TextBox txtImmat = null!;
        private TextBox txtMarque = null!;
        private TextBox txtModele = null!;
        private NumericUpDown numKm = null!;
        private NumericUpDown numPrix = null!;
        private ComboBox cmbStatut = null!;
        private Button btnAjouter = null!;
        private Button btnModifier = null!;
        private Button btnSupprimer = null!;
        private Button btnClientReserver = null!;
        private DataGridView dgvVehicules = null!;

        public VehiculesControl(Action onDataChanged, Action<int>? onClientBookVehicle = null)
        {
            _onDataChanged = onDataChanged;
            _onClientBookVehicle = onClientBookVehicle;
            Dock = DockStyle.Fill;
            BackColor = UiTheme.MainBg;
            Padding = new Padding(16);
            InitializeUi();
            LoadData();
        }

        private void InitializeUi()
        {
            bool isAgent = UserSession.IsAgent;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = isAgent ? 2 : 1, ColumnCount = 1 };

            if (isAgent)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

                var formCard = UiTheme.CreateCardPanel();
                formCard.Dock = DockStyle.Fill;
                formCard.Margin = new Padding(0, 0, 0, 12);

                AddField(formCard, "Immatriculation :", out txtImmat, 16, 14, 150);
                AddField(formCard, "Marque :", out txtMarque, 180, 14, 150);
                AddField(formCard, "Modèle :", out txtModele, 345, 14, 150);

                var lblKm = new Label { Text = "Kilométrage :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(510, 14), AutoSize = true };
                numKm = new NumericUpDown { Location = new Point(510, 36), Width = 125, Maximum = 2000000, Increment = 500, Font = UiTheme.RegularFont };

                var lblPrix = new Label { Text = "Prix / Jour (DT) :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(650, 14), AutoSize = true };
                numPrix = new NumericUpDown { Location = new Point(650, 36), Width = 125, DecimalPlaces = 2, Maximum = 10000, Value = 100, Font = UiTheme.RegularFont };

                var lblStatut = new Label { Text = "Statut :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(790, 14), AutoSize = true };
                cmbStatut = new ComboBox { Location = new Point(790, 36), Width = 155, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };
                cmbStatut.DataSource = Enum.GetValues(typeof(StatutVehicule));

                btnAjouter = UiTheme.CreateActionButton("Ajouter", UiTheme.SuccessGreen, 120);
                btnModifier = UiTheme.CreateActionButton("Modifier", UiTheme.PrimaryBlue, 120);
                btnSupprimer = UiTheme.CreateActionButton("Supprimer", UiTheme.DangerRed, 120);
                var btnVider = UiTheme.CreateActionButton("Nouveau / Vider", UiTheme.NeutralSlate, 145);

                btnAjouter.Location = new Point(16, 92);
                btnModifier.Location = new Point(146, 92);
                btnSupprimer.Location = new Point(276, 92);
                btnVider.Location = new Point(406, 92);

                btnAjouter.Click += BtnAjouter_Click;
                btnModifier.Click += BtnModifier_Click;
                btnSupprimer.Click += BtnSupprimer_Click;
                btnVider.Click += (s, e) => ResetForm();

                formCard.Controls.AddRange(new Control[] { lblKm, numKm, lblPrix, numPrix, lblStatut, cmbStatut, btnAjouter, btnModifier, btnSupprimer, btnVider });
                layout.Controls.Add(formCard, 0, 0);
            }
            else
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            }

            // Carte Liste + Filtres
            var listCard = UiTheme.CreateCardPanel();
            listCard.Dock = DockStyle.Fill;

            var topBar = new Panel { Dock = DockStyle.Top, Height = 44 };
            var lblSearch = new Label { Text = "Rechercher :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextPrimary, Location = new Point(0, 10), AutoSize = true };
            txtSearch = new TextBox { Location = new Point(95, 7), Width = 260, Font = UiTheme.RegularFont };
            txtSearch.TextChanged += (s, e) => LoadData();
            topBar.Controls.AddRange(new Control[] { lblSearch, txtSearch });

            if (isAgent)
            {
                var lblFilter = new Label { Text = "Filtrer statut :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextPrimary, Location = new Point(380, 10), AutoSize = true };
                cmbFilterStatut = new ComboBox { Location = new Point(480, 7), Width = 170, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };
                cmbFilterStatut.Items.Add("Tous");
                foreach (var st in Enum.GetValues(typeof(StatutVehicule)))
                    cmbFilterStatut.Items.Add(st!);
                cmbFilterStatut.SelectedIndex = 0;
                cmbFilterStatut.SelectedIndexChanged += (s, e) => LoadData();
                topBar.Controls.AddRange(new Control[] { lblFilter, cmbFilterStatut });
            }
            else
            {
                btnClientReserver = UiTheme.CreateActionButton("Réserver le véhicule sélectionné", UiTheme.PrimaryBlue, 250);
                btnClientReserver.Location = new Point(380, 4);
                btnClientReserver.Enabled = false;
                btnClientReserver.Click += (s, e) =>
                {
                    if (_selectedVehiculeId.HasValue)
                        _onClientBookVehicle?.Invoke(_selectedVehiculeId.Value);
                };
                topBar.Controls.Add(btnClientReserver);
            }

            dgvVehicules = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(dgvVehicules);
            dgvVehicules.CellClick += DgvVehicules_CellClick;

            listCard.Controls.Add(dgvVehicules);
            listCard.Controls.Add(topBar);

            layout.Controls.Add(listCard, 0, isAgent ? 1 : 0);
            Controls.Add(layout);

            if (isAgent) UpdateButtonsState();
        }

        private static void AddField(Panel parent, string label, out TextBox box, int x, int y, int width)
        {
            var lbl = new Label { Text = label, Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(x, y), AutoSize = true };
            box = new TextBox { Location = new Point(x, y + 22), Width = width, Font = UiTheme.RegularFont };
            parent.Controls.Add(lbl);
            parent.Controls.Add(box);
        }

        public void LoadData()
        {
            StatutVehicule? filter = null;
            if (UserSession.IsAgent && cmbFilterStatut != null && cmbFilterStatut.SelectedIndex > 0 && cmbFilterStatut.SelectedItem is StatutVehicule st)
            {
                filter = st;
            }

            var list = _vehiculeService.GetVehicules(txtSearch?.Text, filter);
            dgvVehicules.DataSource = list.Select(v => new
            {
                v.Id,
                v.Immatriculation,
                v.Marque,
                v.Modele,
                Kilometrage = $"{v.Kilometrage:N0} km",
                KmRaw = v.Kilometrage,
                TarifJour = $"{v.PrixParJour:N2} DT",
                PrixRaw = v.PrixParJour,
                Statut = v.Statut.ToString()
            }).ToList();

            if (dgvVehicules.Columns.Contains("KmRaw")) dgvVehicules.Columns["KmRaw"]!.Visible = false;
            if (dgvVehicules.Columns.Contains("PrixRaw")) dgvVehicules.Columns["PrixRaw"]!.Visible = false;
        }

        private void DgvVehicules_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvVehicules.Rows[e.RowIndex];
            _selectedVehiculeId = Convert.ToInt32(row.Cells["Id"].Value);

            if (!UserSession.IsAgent)
            {
                if (btnClientReserver != null) btnClientReserver.Enabled = true;
                return;
            }

            txtImmat.Text = row.Cells["Immatriculation"].Value?.ToString() ?? "";
            txtMarque.Text = row.Cells["Marque"].Value?.ToString() ?? "";
            txtModele.Text = row.Cells["Modele"].Value?.ToString() ?? "";
            numKm.Value = Convert.ToDecimal(row.Cells["KmRaw"].Value);
            numPrix.Value = Convert.ToDecimal(row.Cells["PrixRaw"].Value);
            if (Enum.TryParse<StatutVehicule>(row.Cells["Statut"].Value?.ToString(), out var st))
                cmbStatut.SelectedItem = st;

            UpdateButtonsState();
        }

        private void BtnAjouter_Click(object? sender, EventArgs e)
        {
            try
            {
                _vehiculeService.AddVehicule(txtImmat.Text, txtMarque.Text, txtModele.Text, (int)numKm.Value, numPrix.Value);
                ResetForm();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ajout Véhicule", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnModifier_Click(object? sender, EventArgs e)
        {
            if (!_selectedVehiculeId.HasValue || cmbStatut.SelectedItem is not StatutVehicule st) return;
            try
            {
                _vehiculeService.UpdateVehicule(_selectedVehiculeId.Value, txtImmat.Text, txtMarque.Text, txtModele.Text, (int)numKm.Value, numPrix.Value, st);
                ResetForm();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Modification Véhicule", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnSupprimer_Click(object? sender, EventArgs e)
        {
            if (!_selectedVehiculeId.HasValue) return;
            if (MessageBox.Show("Confirmer la suppression de ce véhicule ?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _vehiculeService.DeleteVehicule(_selectedVehiculeId.Value);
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
            _selectedVehiculeId = null;
            txtImmat.Clear();
            txtMarque.Clear();
            txtModele.Clear();
            numKm.Value = 0;
            numPrix.Value = 100;
            cmbStatut.SelectedIndex = 0;
            dgvVehicules.ClearSelection();
            UpdateButtonsState();
        }

        private void UpdateButtonsState()
        {
            if (!UserSession.IsAgent) return;
            btnAjouter.Enabled = !_selectedVehiculeId.HasValue;
            btnModifier.Enabled = _selectedVehiculeId.HasValue;
            btnSupprimer.Enabled = _selectedVehiculeId.HasValue;
        }
    }
}